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
    public async Task QueryAsync_RejectsWriteQueryBeforeOpeningDatabase()
    {
        var service = CreateService(Path.Combine(Path.GetTempPath(), "not-created-" + Guid.NewGuid() + ".db"));

        await Assert.ThrowsAsync<ArgumentException>(() => service.QueryAsync(
            new DatabaseQueryRequest("Test", "DELETE FROM Labels", new Dictionary<string, string?>()),
            CancellationToken.None));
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

    private static DatabaseQueryService CreateService(string databasePath)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Test"] = "Data Source=" + databasePath,
            ["DatabaseProviders:Test"] = "Sqlite"
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new DatabaseQueryService(configuration);
    }

    private static async Task CreateDatabaseAsync(string databasePath)
    {
        await using var connection = new SqliteConnection("Data Source=" + databasePath);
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
}
