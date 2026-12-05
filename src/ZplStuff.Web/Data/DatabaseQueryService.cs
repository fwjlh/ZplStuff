using System.Data;
using System.Data.Common;
using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using ZplStuff.Core;

namespace ZplStuff.Web.Data;

public sealed class DatabaseQueryService(IConfiguration configuration, DatabaseProfileStore profileStore)
{
    private const int MaximumQueryCharacters = 100_000;
    private const int MaximumRows = 500;
    private const int MaximumColumns = 100;
    private const int MaximumColumnNameCharacters = 256;
    private const int MaximumResultCharacters = 5_000_000;
    private const int MaximumParameterCharacters = 100_000;
    private const int CommandTimeoutSeconds = 30;

    public IReadOnlyList<DatabaseProfile> GetProfiles()
    {
        var profiles = configuration.GetSection("ConnectionStrings").GetChildren()
            .Where(profile => !string.IsNullOrWhiteSpace(profile.Value) && IsValidConnectionName(profile.Key))
            .Select(profile => new DatabaseProfile(
                profile.Key,
                configuration[$"DatabaseProviders:{profile.Key}"] ?? "SqlServer"))
            .Where(profile => IsSupportedProvider(profile.Provider))
            .ToDictionary(profile => profile.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var profile in profileStore.ListProfiles())
            profiles[profile.Name] = profile;

        return profiles.Values
            .OrderBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<DatabaseQueryResult> QueryAsync(
        DatabaseQueryRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        ValidateRequest(request, cancellationToken);
        ReadOnlySqlValidator.Validate(request.Query, cancellationToken);

        var storedProfile = profileStore.GetProfile(request.ConnectionName);
        var connectionString = storedProfile?.ConnectionString
            ?? configuration.GetConnectionString(request.ConnectionName);
        var provider = storedProfile?.Provider
            ?? configuration[$"DatabaseProviders:{request.ConnectionName}"]
            ?? "SqlServer";
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("The selected database profile is not configured or the encrypted profile store is locked.");

        await using var connection = CreateConnection(provider, connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = request.Query;
        command.CommandType = CommandType.Text;
        command.CommandTimeout = CommandTimeoutSeconds;
        AddParameters(command, request.Parameters, cancellationToken);

        await using var reader = await command.ExecuteReaderAsync(
            CommandBehavior.SingleResult | CommandBehavior.SequentialAccess, cancellationToken);
        if (reader.FieldCount > MaximumColumns)
            throw new InvalidOperationException("The query returned more than 100 columns. Select only the fields needed for the label.");
        var rows = new List<IReadOnlyDictionary<string, string?>>();
        var resultCharacters = 0;

        while (await reader.ReadAsync(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (rows.Count == MaximumRows)
                throw new InvalidOperationException("The query returned more than 500 rows. Add a narrower filter.");
            var row = ReadRow(reader, ref resultCharacters, cancellationToken);
            rows.Add(row);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new DatabaseQueryResult(rows, rows.Count);
    }

    public async Task TestConnectionAsync(string profileName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsValidConnectionName(profileName))
            throw new ArgumentException("Select a valid configured database profile.");

        var storedProfile = profileStore.GetProfile(profileName);
        var connectionString = storedProfile?.ConnectionString
            ?? configuration.GetConnectionString(profileName);
        var provider = storedProfile?.Provider
            ?? configuration[$"DatabaseProviders:{profileName}"]
            ?? "SqlServer";
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("The selected database profile is not configured or the encrypted profile store is locked.");

        await using var connection = CreateConnection(provider, connectionString);
        await connection.OpenAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1";
        command.CommandType = CommandType.Text;
        command.CommandTimeout = 15;
        var result = await command.ExecuteScalarAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (result is null || result == DBNull.Value)
            throw new InvalidOperationException("The database did not return the connection test result.");
    }

    private static DbConnection CreateConnection(string provider, string connectionString)
    {
        return provider.ToUpperInvariant() switch
        {
            "SQLSERVER" => CreateSqlServerConnection(connectionString),
            "SQLITE" => CreateSqliteConnection(connectionString),
            _ => throw new ArgumentException("The selected database provider is not supported.")
        };
    }

    internal static SqlConnection CreateSqlServerConnection(string connectionString)
    {
        var builder = CreateSqlServerConnectionStringBuilder(connectionString);
        var authenticationMethod = builder.Authentication.ToString();
        if (!SqlServerEntraAuthentication.IsEntraAuthentication(authenticationMethod))
            return new SqlConnection(builder.ConnectionString);
        if (!SqlServerEntraAuthentication.Supports(authenticationMethod))
            throw new NotSupportedException(
                "This Microsoft Entra authentication mode is not implemented by the broker-free token callback. Use Active Directory Default, Managed Identity, Workload Identity or Service Principal.");
        if (builder.IntegratedSecurity)
            throw new InvalidOperationException(
                "Microsoft Entra token authentication cannot be combined with Integrated Security.");

        builder.Remove("Authentication");
        return new SqlConnection(builder.ConnectionString)
        {
            AccessTokenCallback = SqlServerEntraAuthentication.CreateCallback(authenticationMethod)
        };
    }

    internal static SqlConnectionStringBuilder CreateSqlServerConnectionStringBuilder(string connectionString) =>
        new(connectionString)
        {
            ApplicationIntent = ApplicationIntent.ReadOnly,
            ConnectTimeout = 15,
            Pooling = false,
            PersistSecurityInfo = false
        };

    private static DbConnection CreateSqliteConnection(string connectionString)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString)
        {
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        };
        return new SqliteConnection(builder.ConnectionString);
    }

    private static void AddParameters(
        DbCommand command,
        IReadOnlyDictionary<string, string?> parameters,
        CancellationToken cancellationToken)
    {
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in parameters)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var name = entry.Key.StartsWith('@') ? entry.Key[1..] : entry.Key;
            if (!IsValidParameterName(name))
                throw new ArgumentException("SQL parameter names must start with a letter or underscore and contain only letters, digits or underscores.");
            if (!usedNames.Add(name))
                throw new ArgumentException("SQL parameter names must be unique, ignoring case.");

            var parameter = command.CreateParameter();
            parameter.ParameterName = "@" + name;
            parameter.Value = entry.Value is null ? DBNull.Value : entry.Value;
            command.Parameters.Add(parameter);
        }
    }

    private static bool IsValidParameterName(string name) =>
        name.Length is > 0 and <= 128
        && (char.IsAsciiLetter(name[0]) || name[0] == '_')
        && name.Skip(1).All(character => char.IsAsciiLetterOrDigit(character) || character == '_');

    private static IReadOnlyDictionary<string, string?> ReadRow(
        DbDataReader reader,
        ref int resultCharacters,
        CancellationToken cancellationToken)
    {
        var row = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < reader.FieldCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var columnName = reader.GetName(index);
            if (string.IsNullOrWhiteSpace(columnName)
                || columnName.Length > MaximumColumnNameCharacters
                || columnName.Any(char.IsControl))
                throw new InvalidOperationException("The query returned a blank, oversized or invalid column name.");
            if (row.ContainsKey(columnName))
                throw new InvalidOperationException("The query returned duplicate column names. Add unique aliases.");

            var remainingCharacters = MaximumResultCharacters - resultCharacters - columnName.Length;
            if (remainingCharacters < 0)
                throw new InvalidOperationException("The query result exceeded the 5 MB data limit.");
            var value = ReadColumnValue(reader, index, remainingCharacters, cancellationToken);
            if (value?.Length > remainingCharacters)
                throw new InvalidOperationException("The query result exceeded the 5 MB data limit.");
            row.Add(columnName, value);
            resultCharacters += columnName.Length + (value?.Length ?? 0);
        }

        return row;
    }

    private static string? ReadColumnValue(DbDataReader reader, int index, int remainingCharacters, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (reader.IsDBNull(index))
            return null;
        if (reader is SqliteDataReader)
            return ReadSqliteColumnValue(reader, index, remainingCharacters, cancellationToken);
        if (reader.GetFieldType(index) == typeof(string))
        {
            var length = reader.GetChars(index, 0, null, 0, 0);
            cancellationToken.ThrowIfCancellationRequested();
            if (length > remainingCharacters)
                throw new InvalidOperationException("The query result exceeded the 5 MB data limit.");
            var characters = new char[(int)length];
            cancellationToken.ThrowIfCancellationRequested();
            reader.GetChars(index, 0, characters, 0, characters.Length);
            cancellationToken.ThrowIfCancellationRequested();
            return new string(characters);
        }

        if (reader.GetFieldType(index) == typeof(byte[]))
        {
            var length = reader.GetBytes(index, 0, null, 0, 0);
            cancellationToken.ThrowIfCancellationRequested();
            var maximumBytes = (long)(remainingCharacters / 4) * 3;
            if (length > maximumBytes)
                throw new InvalidOperationException("The query result exceeded the 5 MB data limit.");
            var bytes = new byte[(int)length];
            cancellationToken.ThrowIfCancellationRequested();
            reader.GetBytes(index, 0, bytes, 0, bytes.Length);
            cancellationToken.ThrowIfCancellationRequested();
            return Convert.ToBase64String(bytes);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var fieldType = reader.GetFieldType(index);
        if (!IsSupportedScalarType(fieldType))
            throw new InvalidOperationException("The query returned a data type that cannot be safely converted for label data.");

        var scalar = reader.GetValue(index);
        cancellationToken.ThrowIfCancellationRequested();
        return FormatValue(scalar);
    }

    private static string? ReadSqliteColumnValue(
        DbDataReader reader,
        int index,
        int remainingCharacters,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var value = reader.GetValue(index);
        cancellationToken.ThrowIfCancellationRequested();
        if (value is string text)
        {
            if (text.Length > remainingCharacters)
                throw new InvalidOperationException("The query result exceeded the 5 MB data limit.");
            return text;
        }

        if (value is byte[] bytes)
        {
            var maximumBytes = (long)(remainingCharacters / 4) * 3;
            if (bytes.LongLength > maximumBytes)
                throw new InvalidOperationException("The query result exceeded the 5 MB data limit.");
            return Convert.ToBase64String(bytes);
        }

        if (!IsSupportedScalarType(value.GetType()))
            throw new InvalidOperationException("The query returned a data type that cannot be safely converted for label data.");
        return FormatValue(value);
    }

    private static bool IsSupportedScalarType(Type type) =>
        type == typeof(bool) || type == typeof(byte) || type == typeof(sbyte)
        || type == typeof(short) || type == typeof(ushort) || type == typeof(int)
        || type == typeof(uint) || type == typeof(long) || type == typeof(ulong)
        || type == typeof(float) || type == typeof(double) || type == typeof(decimal)
        || type == typeof(char) || type == typeof(DateTime) || type == typeof(DateTimeOffset)
        || type == typeof(Guid) || type == typeof(TimeSpan);

    private static string? FormatValue(object value)
    {
        if (value is DBNull)
            return null;
        if (value is byte[] bytes)
            return Convert.ToBase64String(bytes);
        if (value is DateTime dateTime)
            return dateTime.ToString("O", CultureInfo.InvariantCulture);
        if (value is DateTimeOffset dateTimeOffset)
            return dateTimeOffset.ToString("O", CultureInfo.InvariantCulture);
        if (value is Guid guid)
            return guid.ToString("D", CultureInfo.InvariantCulture);
        if (value is TimeSpan timeSpan)
            return timeSpan.ToString("c", CultureInfo.InvariantCulture);
        if (value.GetType() == typeof(string))
            return (string)value;
        if (value is IFormattable formatted && IsSupportedScalarType(value.GetType()))
            return formatted.ToString(null, CultureInfo.InvariantCulture);
        throw new InvalidOperationException("The query returned a data type that cannot be safely converted for label data.");
    }

    private static bool IsSupportedProvider(string provider) =>
        provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase)
        || provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase);

    private static bool IsValidConnectionName(string name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Length <= 64
        && name.All(character => char.IsLetterOrDigit(character) || character is '_' or '-');

    private static void ValidateRequest(DatabaseQueryRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsValidConnectionName(request.ConnectionName))
            throw new ArgumentException("Select a valid configured database profile.");
        if (string.IsNullOrWhiteSpace(request.Query) || request.Query.Length > MaximumQueryCharacters)
            throw new ArgumentException("SQL must contain between 1 and 100,000 characters.");
        ArgumentNullException.ThrowIfNull(request.Parameters);
        if (request.Parameters.Count > 100)
            throw new ArgumentException("A maximum of 100 SQL parameters is supported.");

        var parameterCharacters = 0;
        var usedParameterNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var parameter in request.Parameters)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var parameterName = parameter.Key.StartsWith('@') ? parameter.Key[1..] : parameter.Key;
            if (!IsValidParameterName(parameterName))
                throw new ArgumentException("SQL parameter names must start with a letter or underscore and contain only letters, digits or underscores.");
            if (!usedParameterNames.Add(parameterName))
                throw new ArgumentException("SQL parameter names must be unique, ignoring case.");
            if (parameter.Value is null)
                continue;
            if (parameter.Value.Length > MaximumParameterCharacters - parameterCharacters)
                throw new ArgumentException("SQL parameter values exceed the 100,000 character total limit.");
            parameterCharacters += parameter.Value.Length;
        }
    }
}
