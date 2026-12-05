using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Xunit;
using ZplStuff.Web.Data;

namespace ZplStuff.Web.Tests;

public sealed class DatabaseQueryServiceTests
{
    [Fact]
    public async Task QueryAsync_UsesParametersAndReturnsRows()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await CreateDatabaseAsync(databasePath);
            var service = CreateService(databasePath);

            var result = await service.QueryAsync(
                new DatabaseQueryRequest(
                    "Test",
                    "SELECT Id, Name FROM Labels WHERE Id = @Id",
                    new Dictionary<string, string?> { ["Id"] = "2" }),
                CancellationToken.None);

            var row = Assert.Single(result.Rows);
            Assert.Equal("2", row["Id"]);
            Assert.Equal("Second", row["Name"]);
            Assert.Equal(1, result.RowCount);
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Fact]
    public async Task GetProfiles_EncryptedProfileOverridesSameNamedEnvironmentProfile()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            using var store = new DatabaseProfileStore(directory);
            await store.UnlockAsync("correct horse battery staple", CancellationToken.None);
            await store.SaveProfileAsync(
                new DatabaseProfileSaveRequest("Warehouse", "Sqlite", "Data Source=encrypted.db"),
                CancellationToken.None);
            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:Warehouse"] = "Server=environment",
                ["DatabaseProviders:Warehouse"] = "SqlServer"
            };
            var service = new DatabaseQueryService(
                new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), store);

            var profile = Assert.Single(service.GetProfiles());

            Assert.Equal("Sqlite", profile.Provider);
            Assert.True(profile.IsEncrypted);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task TestConnectionAsync_SucceedsForConfiguredSqliteProfile()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await CreateDatabaseAsync(databasePath);
            var service = CreateService(databasePath);

            await service.TestConnectionAsync("Test", CancellationToken.None);
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Fact]
    public async Task TestConnectionAsync_RejectsUnknownProfile()
    {
        var service = CreateService(Path.Combine(Path.GetTempPath(), "missing-" + Guid.NewGuid() + ".db"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.TestConnectionAsync("Missing", CancellationToken.None));
    }

    [Fact]
    public async Task TestConnectionAsync_UsesUnlockedEncryptedProfile()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        var profileDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            await CreateDatabaseAsync(databasePath);
            using var store = new DatabaseProfileStore(profileDirectory);
            await store.UnlockAsync("correct horse battery staple", CancellationToken.None);
            await store.SaveProfileAsync(
                new DatabaseProfileSaveRequest("PrivateWarehouse", "Sqlite", "Data Source=" + databasePath),
                CancellationToken.None);
            var configuration = new ConfigurationBuilder().Build();
            var service = new DatabaseQueryService(configuration, store);

            await service.TestConnectionAsync("PrivateWarehouse", CancellationToken.None);
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
            if (Directory.Exists(profileDirectory))
                Directory.Delete(profileDirectory, true);
        }
    }

    [Fact]
    public async Task QueryAsync_UsesSqliteMaterializedValuesForTextAndBinaryColumns()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await CreateDatabaseAsync(databasePath);
            var service = CreateService(databasePath);

            var result = await service.QueryAsync(
                new DatabaseQueryRequest(
                    "Test",
                    "SELECT Name, X'4142' AS Payload FROM Labels WHERE Id = 2",
                    new Dictionary<string, string?>()),
                CancellationToken.None);

            var row = Assert.Single(result.Rows);
            Assert.Equal("Second", row["Name"]);
            Assert.Equal("QUI=", row["Payload"]);
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Fact]
    public async Task QueryAsync_RejectsWriteQueryBeforeOpeningDatabase()
    {
        var service = CreateService(Path.Combine(Path.GetTempPath(), "not-created-" + Guid.NewGuid() + ".db"));

        await Assert.ThrowsAsync<ArgumentException>(() => service.QueryAsync(
            new DatabaseQueryRequest("Test", "DELETE FROM Labels", new Dictionary<string, string?>()),
            CancellationToken.None));
    }

    [Fact]
    public void GetProfiles_ListsOnlySupportedNamedProfiles()
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Warehouse"] = "Data Source=warehouse.db",
            ["DatabaseProviders:Warehouse"] = "Sqlite",
            ["ConnectionStrings:Bad Name"] = "Data Source=ignored.db",
            ["DatabaseProviders:Bad Name"] = "Sqlite",
            ["ConnectionStrings:Legacy"] = "Server=example",
            ["DatabaseProviders:Legacy"] = "Oracle"
        };
        var service = new DatabaseQueryService(
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(),
            new DatabaseProfileStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));

        var profile = Assert.Single(service.GetProfiles());

        Assert.Equal("Warehouse", profile.Name);
        Assert.Equal("Sqlite", profile.Provider);
    }

    [Fact]
    public async Task QueryAsync_RejectsInvalidProfileName()
    {
        var service = CreateService(Path.Combine(Path.GetTempPath(), "missing-" + Guid.NewGuid() + ".db"));

        await Assert.ThrowsAsync<ArgumentException>(() => service.QueryAsync(
            new DatabaseQueryRequest("Bad Name", "SELECT 1", new Dictionary<string, string?>()),
            CancellationToken.None));
    }

    [Fact]
    public async Task QueryAsync_RejectsQueryAboveOneHundredThousandCharacters()
    {
        var service = CreateService(Path.Combine(Path.GetTempPath(), "missing-" + Guid.NewGuid() + ".db"));

        await Assert.ThrowsAsync<ArgumentException>(() => service.QueryAsync(
            new DatabaseQueryRequest("Test", "SELECT " + new string('x', 100_001), new Dictionary<string, string?>()),
            CancellationToken.None));
    }

    [Fact]
    public async Task QueryAsync_RejectsMoreThanOneHundredParameters()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await CreateDatabaseAsync(databasePath);
            var service = CreateService(databasePath);
            var parameters = Enumerable.Range(0, 101)
                .ToDictionary(index => "Value" + index, index => (string?)index.ToString());

            await Assert.ThrowsAsync<ArgumentException>(() => service.QueryAsync(
                new DatabaseQueryRequest("Test", "SELECT 1", parameters), CancellationToken.None));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Fact]
    public async Task QueryAsync_RejectsParameterValuesAboveAggregateLimit()
    {
        var service = CreateService(Path.Combine(Path.GetTempPath(), "missing-" + Guid.NewGuid() + ".db"));
        var parameters = new Dictionary<string, string?>
        {
            ["First"] = new string('a', 60_000),
            ["Second"] = new string('b', 40_001)
        };
        await Assert.ThrowsAsync<ArgumentException>(() => service.QueryAsync(
            new DatabaseQueryRequest("Test", "SELECT 1", parameters), CancellationToken.None));
    }

    [Fact]
    public async Task QueryAsync_RejectsNonAsciiParameterNames()
    {
        var service = CreateService(Path.Combine(Path.GetTempPath(), "missing-" + Guid.NewGuid() + ".db"));
        await Assert.ThrowsAsync<ArgumentException>(() => service.QueryAsync(
            new DatabaseQueryRequest("Test", "SELECT 1", new Dictionary<string, string?> { ["ÅValue"] = "1" }),
            CancellationToken.None));
    }

    [Fact]
    public async Task QueryAsync_RejectsDuplicateColumnNames()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await CreateDatabaseAsync(databasePath);
            var service = CreateService(databasePath);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.QueryAsync(
                new DatabaseQueryRequest("Test", "SELECT 1 AS Value, 2 AS value", new Dictionary<string, string?>()),
                CancellationToken.None));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Fact]
    public async Task QueryAsync_RejectsMissingProfile()
    {
        var service = CreateService(Path.Combine(Path.GetTempPath(), "not-created-" + Guid.NewGuid() + ".db"));

        await Assert.ThrowsAsync<ArgumentException>(() => service.QueryAsync(
            new DatabaseQueryRequest("Missing", "SELECT 1", new Dictionary<string, string?>()),
            CancellationToken.None));
    }

    [Fact]
    public async Task QueryAsync_RejectsMoreThanOneHundredColumns()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await CreateDatabaseAsync(databasePath);
            var service = CreateService(databasePath);
            var columns = string.Join(", ", Enumerable.Range(0, 101).Select(index => "1 AS C" + index));
            var query = "SELECT " + columns;

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.QueryAsync(
                new DatabaseQueryRequest("Test", query, new Dictionary<string, string?>()),
                CancellationToken.None));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Fact]
    public async Task QueryAsync_RejectsMoreThanFiveHundredRows()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await using (var connection = new SqliteConnection("Data Source=" + databasePath))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = "CREATE TABLE Numbers (Value INTEGER); WITH RECURSIVE Series(Value) AS (SELECT 1 UNION ALL SELECT Value + 1 FROM Series WHERE Value < 501) INSERT INTO Numbers SELECT Value FROM Series;";
                await command.ExecuteNonQueryAsync();
            }

            var service = CreateService(databasePath);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.QueryAsync(
                new DatabaseQueryRequest("Test", "SELECT Value FROM Numbers", new Dictionary<string, string?>()),
                CancellationToken.None));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Fact]
    public async Task QueryAsync_FormatsNullAndBinaryValues()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await CreateDatabaseAsync(databasePath);
            var service = CreateService(databasePath);

            var result = await service.QueryAsync(
                new DatabaseQueryRequest("Test", "SELECT NULL AS Missing, X'4142' AS Payload", new Dictionary<string, string?>()),
                CancellationToken.None);

            var row = Assert.Single(result.Rows);
            Assert.Null(row["Missing"]);
            Assert.Equal("QUI=", row["Payload"]);
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Theory]
    [InlineData("SELECT 1 AS \"\"")]
    [InlineData("SELECT 1 AS \"bad\nname\"")]
    public async Task QueryAsync_RejectsInvalidColumnNames(string query)
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await CreateDatabaseAsync(databasePath);
            var service = CreateService(databasePath);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.QueryAsync(
                new DatabaseQueryRequest("Test", query, new Dictionary<string, string?>()),
                CancellationToken.None));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Fact]
    public async Task QueryAsync_RejectsColumnNamesAboveTwoHundredFiftySixCharacters()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await CreateDatabaseAsync(databasePath);
            var service = CreateService(databasePath);
            var query = "SELECT 1 AS \"" + new string('A', 257) + "\"";

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.QueryAsync(
                new DatabaseQueryRequest("Test", query, new Dictionary<string, string?>()),
                CancellationToken.None));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Fact]
    public async Task QueryAsync_RejectsResultAboveFiveMegabytes()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await CreateDatabaseAsync(databasePath);
            var service = CreateService(databasePath);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.QueryAsync(
                new DatabaseQueryRequest("Test", "SELECT hex(zeroblob(3000000)) AS LargeValue", new Dictionary<string, string?>()),
                CancellationToken.None));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Fact]
    public async Task QueryAsync_RejectsBinaryValueWhoseBase64WouldExceedResultLimit()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await CreateDatabaseAsync(databasePath);
            var service = CreateService(databasePath);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.QueryAsync(
                new DatabaseQueryRequest("Test", "SELECT zeroblob(3750000) AS Payload", new Dictionary<string, string?>()),
                CancellationToken.None));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Fact]
    public async Task QueryAsync_RejectsInvalidParameterName()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await CreateDatabaseAsync(databasePath);
            var service = CreateService(databasePath);

            await Assert.ThrowsAsync<ArgumentException>(() => service.QueryAsync(
                new DatabaseQueryRequest("Test", "SELECT 1", new Dictionary<string, string?> { ["Id;DROP"] = "1" }),
                CancellationToken.None));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Fact]
    public async Task QueryAsync_RejectsDuplicateParameterNamesIgnoringPrefixAndCase()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            await CreateDatabaseAsync(databasePath);
            var service = CreateService(databasePath);

            await Assert.ThrowsAsync<ArgumentException>(() => service.QueryAsync(
                new DatabaseQueryRequest("Test", "SELECT 1", new Dictionary<string, string?>
                {
                    ["Id"] = "1",
                    ["@id"] = "2"
                }),
                CancellationToken.None));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    [Fact]
    public void SqlServerConnectionBuilder_DisablesCredentialConnectionPooling()
    {
        var builder = DatabaseQueryService.CreateSqlServerConnectionStringBuilder(
            "Server=localhost;Database=Labels;User Id=label-user;Password=not-a-real-password");

        Assert.False(builder.Pooling);
        Assert.False(builder.PersistSecurityInfo);
        Assert.Equal(ApplicationIntent.ReadOnly, builder.ApplicationIntent);
        Assert.Equal(15, builder.ConnectTimeout);
    }

    private static DatabaseQueryService CreateService(string databasePath)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Test"] = "Data Source=" + databasePath,
            ["DatabaseProviders:Test"] = "Sqlite"
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new DatabaseQueryService(
            configuration,
            new DatabaseProfileStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));
    }

    private static async Task CreateDatabaseAsync(string databasePath)
    {
        await using var connection = new SqliteConnection("Data Source=" + databasePath + ";Pooling=False");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE Labels (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL); INSERT INTO Labels VALUES (1, 'First'), (2, 'Second');";
        await command.ExecuteNonQueryAsync();
    }

    private static void DeleteDatabaseFiles(string databasePath)
    {
        if (File.Exists(databasePath))
            File.Delete(databasePath);
        if (File.Exists(databasePath + "-shm"))
            File.Delete(databasePath + "-shm");
        if (File.Exists(databasePath + "-wal"))
            File.Delete(databasePath + "-wal");
    }

    [Fact]
    public async Task QueryAsync_PreCancelledRequest_StopsBeforeOpeningConnection()
    {
        var service = CreateService(Path.Combine(Path.GetTempPath(), "missing-" + Guid.NewGuid() + ".db"));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.QueryAsync(
            new DatabaseQueryRequest("Test", "SELECT 1", new Dictionary<string, string?>()),
            cancellation.Token));
    }

    [Fact]
    public async Task TestConnectionAsync_PreCancelledRequest_StopsBeforeOpeningConnection()
    {
        var service = CreateService(Path.Combine(Path.GetTempPath(), "missing-" + Guid.NewGuid() + ".db"));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.TestConnectionAsync("Test", cancellation.Token));
    }

}
