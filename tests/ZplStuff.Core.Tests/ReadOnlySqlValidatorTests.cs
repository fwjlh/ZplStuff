using Xunit;
using ZplStuff.Core;

namespace ZplStuff.Core.Tests;

public sealed class ReadOnlySqlValidatorTests
{
    [Theory]
    [InlineData("SELECT * FROM Labels")]
    [InlineData(" select Id from dbo.Labels; ")]
    [InlineData("/* safe query */ SELECT 'DELETE' AS Note")]
    [InlineData("WITH Recent AS (SELECT Id FROM Labels) SELECT Id FROM Recent")]
    [InlineData("SELECT [Update] FROM [Order]")]
    [InlineData("SELECT `UPDATE` FROM `Order`")]
    [InlineData("SELECT 1 -- DELETE is only a comment")]
    public void Validate_ReadOnlySelect_AllowsQuery(string query)
    {
        ReadOnlySqlValidator.Validate(query);
    }

    [Theory]
    [InlineData("SELECT '; DROP TABLE Labels' AS Note")]
    [InlineData("SELECT 1; -- trailing comment")]
    [InlineData("SELECT 1; /* trailing comment */")]
    [InlineData("SELECT [DROP] FROM Labels")]
    public void Validate_QuotedContentAndTrailingComments_AreAllowed(string query)
    {
        ReadOnlySqlValidator.Validate(query);
    }

    [Theory]
    [InlineData("SELECT [xp_cmdshell]('whoami')")]
    [InlineData("SELECT [sys].[xp_cmdshell]('whoami')")]
    [InlineData("SELECT \"xp_cmdshell\"('whoami')")]
    [InlineData("SELECT `xp_cmdshell`('whoami')")]
    [InlineData("SELECT [OPENROWSET]('provider', 'connection', 'SELECT 1')")]
    [InlineData("SELECT \"OPENQUERY\"(LinkedServer, 'SELECT 1')")]
    [InlineData("SELECT [OPENDATASOURCE]('provider', 'connection').Catalog.Schema.Table")]
    [InlineData("SELECT [load_extension]('extension.dll')")]
    [InlineData("SELECT sys.fn_xe_file_target_read_file('*.xel', NULL, NULL, NULL)")]
    [InlineData("SELECT [sys].[fn_get_audit_file]('*.sqlaudit', DEFAULT, DEFAULT)")]
    [InlineData("SELECT \"fn_trace_gettable\"('trace.trc', DEFAULT)")]
    [InlineData("SELECT [fn_dblog](NULL, NULL)")]
    [InlineData("SELECT [fn_dump_dblog](NULL, NULL, DEFAULT, DEFAULT, DEFAULT, DEFAULT, DEFAULT, DEFAULT, DEFAULT, DEFAULT, DEFAULT, DEFAULT, DEFAULT, DEFAULT, DEFAULT, DEFAULT, DEFAULT)")]
    [InlineData("SELECT [xp_cmdshell   ]('whoami')")]
    [InlineData("UPDATE Labels SET Name = 'x'")]
    [InlineData("DELETE FROM Labels")]
    [InlineData("INSERT INTO Labels VALUES (1)")]
    [InlineData("SELECT * INTO CopyOfLabels FROM Labels")]
    [InlineData("SELECT 1; DROP TABLE Labels")]
    [InlineData("EXEC dbo.DoSomething")]
    [InlineData("PRAGMA table_info(Labels)")]
    [InlineData("SELECT xp_cmdshell('whoami')")]
    [InlineData("SELECT * FROM OPENROWSET(BULK 'file.txt', SINGLE_CLOB) AS Data")]
    [InlineData("SELECT NEXT VALUE FOR dbo.LabelSequence")]
    [InlineData("WITH Changed AS (DELETE FROM Labels RETURNING Id) SELECT Id FROM Changed")]
    public void Validate_MutatingOrMultipleStatementQuery_Rejects(string query)
    {
        Assert.Throws<ArgumentException>(() => ReadOnlySqlValidator.Validate(query));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("-- comment only")]
    [InlineData("WITH Recent AS (SELECT Id FROM Labels)")]
    public void Validate_NonSelectOrIncompleteQuery_Rejects(string query)
    {
        Assert.Throws<ArgumentException>(() => ReadOnlySqlValidator.Validate(query));
    }

    [Fact]
    public void Validate_QueryAboveOneHundredThousandCharacters_RejectsBeforeTokenizing()
    {
        var query = "SELECT " + new string('x', 100_001);

        var exception = Assert.Throws<ArgumentException>(() => ReadOnlySqlValidator.Validate(query));

        Assert.Contains("100,000 characters", exception.Message);
    }

    [Fact]
    public void Validate_MoreThanTwentyThousandTokens_RejectsQuery()
    {
        var query = "SELECT " + string.Join(",", Enumerable.Repeat("x", 20_000));

        var exception = Assert.Throws<ArgumentException>(() => ReadOnlySqlValidator.Validate(query));

        Assert.Contains("20,000 token", exception.Message);
    }

    [Fact]
    public void Validate_QuotedIdentifiers_CountTowardTokenLimit()
    {
        var query = "SELECT " + string.Join(" ", Enumerable.Repeat("[Column]", 20_000));

        var exception = Assert.Throws<ArgumentException>(() => ReadOnlySqlValidator.Validate(query));

        Assert.Contains("20,000 token", exception.Message);
    }

    [Fact]
    public void Validate_BenignQuotedReservedIdentifier_RemainsAllowed()
    {
        ReadOnlySqlValidator.Validate("SELECT [DROP], \"UPDATE\", `DELETE` FROM Labels");
    }

    [Fact]
    public void Validate_ExcessiveNestedBlockComments_RejectsQuery()
    {
        var query = "SELECT 1 " + string.Concat(Enumerable.Repeat("/*", 257))
            + " comment " + string.Concat(Enumerable.Repeat("*/", 257));

        var exception = Assert.Throws<ArgumentException>(() => ReadOnlySqlValidator.Validate(query));

        Assert.Contains("nested block-comment depth", exception.Message);
    }

    [Fact]
    public void Validate_UnterminatedString_RejectsQuery()
    {
        Assert.Throws<ArgumentException>(() => ReadOnlySqlValidator.Validate("SELECT 'not closed"));
    }

    [Fact]
    public void Validate_UnterminatedBlockComment_RejectsQuery()
    {
        Assert.Throws<ArgumentException>(() => ReadOnlySqlValidator.Validate("SELECT 1 /* never closed"));
    }

    [Fact]
    public void Validate_PreCancelledRequest_StopsBeforeTokenizing()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            ReadOnlySqlValidator.Validate("SELECT " + new string('x', 90_000), cancellation.Token));
    }

}
