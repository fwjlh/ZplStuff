using Xunit;
using ZplStuff.Web.Excel;

namespace ZplStuff.Web.Tests;

public sealed class ExcelWorkbookReaderTests
{
    [Fact]
    public void Read_XlsxWorkbook_ReturnsHeadersAndRows()
    {
        using var stream = OpenXmlTestWorkbook.Create(
            new[] { "OrderId", "Customer" },
            new[] { "10042", "Example Customer" });
        var result = new ExcelWorkbookReader().Read(stream, "orders.xlsx");
        Assert.Equal("Labels", result.SheetName);
        Assert.Equal(new[] { "OrderId", "Customer" }, result.Columns);
        var data = Assert.Single(result.Rows);
        Assert.Equal("10042", data["OrderId"]);
        Assert.Equal("Example Customer", data["Customer"]);
    }

    [Fact]
    public void Read_XlsxWithXlsExtension_RejectsMismatchedSignature()
    {
        using var stream = OpenXmlTestWorkbook.Create(new[] { "Id" });
        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "mismatch.xls"));
    }

    [Fact]
    public void Read_DuplicateHeaders_RejectsWorkbook()
    {
        using var stream = OpenXmlTestWorkbook.Create(new[] { "Id", "id" });
        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "duplicate.xlsx"));
    }

    [Fact]
    public void Read_HeaderWithSpaces_RejectsWorkbook()
    {
        using var stream = OpenXmlTestWorkbook.Create(new[] { "Order ID" });
        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "headers.xlsx"));
    }

    [Fact]
    public void Read_BlankHeaderBeforeDataColumn_RejectsWorkbook()
    {
        using var stream = OpenXmlTestWorkbook.Create(new[] { "Id", "", "Sku" });
        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "gap.xlsx"));
    }

    [Fact]
    public void Read_DataOutsideNamedHeaderColumns_RejectsWorkbook()
    {
        using var stream = OpenXmlTestWorkbook.Create(
            new[] { "Id" },
            new[] { "100", "Unheaded value" });
        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "extra-column.xlsx"));
    }

    [Fact]
    public void Read_MoreThanFiveHundredRows_RejectsWorkbook()
    {
        var rows = new string[502][];
        rows[0] = new[] { "Id" };
        for (var rowIndex = 1; rowIndex < rows.Length; rowIndex++)
            rows[rowIndex] = new[] { rowIndex.ToString(System.Globalization.CultureInfo.InvariantCulture) };
        using var stream = OpenXmlTestWorkbook.Create(rows);
        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "large.xlsx"));
    }

    [Fact]
    public void Read_RejectsHeaderAboveOneHundredTwentyEightCharacters()
    {
        using var stream = OpenXmlTestWorkbook.Create(new[] { "A" + new string('B', 128) });

        var exception = Assert.Throws<ArgumentException>(() =>
            new ExcelWorkbookReader().Read(stream, "long-header.xlsx"));

        Assert.Contains("128 characters", exception.Message);
    }

    [Fact]
    public void Read_RejectsAggregateDataAboveFiveMegabytes()
    {
        var headers = Enumerable.Range(0, 100).Select(index => "Column" + index).ToArray();
        var valueRow = Enumerable.Repeat(new string('x', 32_000), 100).ToArray();
        using var stream = OpenXmlTestWorkbook.Create(headers, valueRow, valueRow);

        var exception = Assert.Throws<ArgumentException>(() =>
            new ExcelWorkbookReader().Read(stream, "large-data.xlsx"));

        Assert.Contains("5 MB", exception.Message);
    }

    [Fact]
    public void Read_NullFileName_RejectsInputWithoutNullReference()
    {
        using var stream = OpenXmlTestWorkbook.Create(new[] { "Id" });
        Assert.Throws<ArgumentNullException>(() =>
            new ExcelWorkbookReader().Read(stream, null!));
    }

    [Theory]
    [InlineData("../orders.xlsx")]
    [InlineData("folder\\orders.xlsx")]
    [InlineData("bad\u0001name.xlsx")]
    [InlineData("orders.xlsx" + "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")]
    public void Read_RejectsUnsafeUploadedFileNames(string fileName)
    {
        using var stream = OpenXmlTestWorkbook.Create(new[] { "Id" });
        Assert.Throws<ArgumentException>(() =>
            new ExcelWorkbookReader().Read(stream, fileName));
    }

    [Fact]
    public void Read_UnsupportedExtension_RejectsFile()
    {
        using var stream = new MemoryStream(new byte[] { 1, 2, 3 });
        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "data.csv"));
    }

    [Fact]
    public void Read_WorkbookAboveTenMegabytes_RejectsFile()
    {
        using var stream = new MemoryStream(new byte[10_000_001]);
        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "large.xls"));
    }

    [Fact]
    public void Read_RejectsInternalPathLongerThanFiveHundredTwelveCharacters()
    {
        AssertRejectedEntry("xl/" + new string('a', 510));
    }

    [Fact]
    public void Read_RejectsRootedInternalPath()
    {
        AssertRejectedEntry("/xl/evil.xml");
    }

    [Fact]
    public void Read_RejectsBackslashInternalPath()
    {
        AssertRejectedEntry("xl\\\\evil.xml");
    }

    [Fact]
    public void Read_RejectsEmptyInternalPathSegment()
    {
        AssertRejectedEntry("xl//evil.xml");
    }

    [Theory]
    [InlineData("xl/../evil.xml")]
    [InlineData("xl/./evil.xml")]
    public void Read_RejectsDotAndTraversalPathSegments(string path)
    {
        AssertRejectedEntry(path);
    }

    [Theory]
    [InlineData("xl/C:evil.xml")]
    [InlineData("xl/\u0001evil.xml")]
    public void Read_RejectsColonAndControlCharactersInPaths(string path)
    {
        AssertRejectedEntry(path);
    }

    [Fact]
    public void Read_RejectsCaseInsensitiveDuplicateInternalPaths()
    {
        AssertRejectedEntry("XL/WORKBOOK.XML");
    }

    [Fact]
    public void Read_RejectsSingleExpandedEntryAboveTwentyMegabytes()
    {
        AssertRejectedEntry("xl/large.bin", new string('x', 20_000_001));
    }

    [Fact]
    public void Read_RejectsDirectoryEntryContainingFileData()
    {
        AssertRejectedEntry("xl/unexpected/", "not a directory");
    }

    [Fact]
    public void Read_RejectsUnixSymbolicLinkEntries()
    {
        AssertRejectedEntry("xl/link.xml", "target", unchecked((int)0xA1FF0000));
    }


    [Fact]
    public void Read_RejectsEntryWhoseActualExpansionExceedsDeclaredLength()
    {
        using var stream = OpenXmlTestWorkbook.Create(new[] { "Id" });
        OpenXmlTestWorkbook.SetDeclaredExpandedLength(
            stream, "xl/worksheets/sheet1.xml", 1);

        var exception = Assert.Throws<ArgumentException>(() =>
            new ExcelWorkbookReader().Read(stream, "underreported-entry.xlsx"));

        Assert.Contains("declared or permitted", exception.Message);
    }

    [Fact]
    public void Read_RejectsEntryWhoseActualExpansionIsShorterThanDeclaredLength()
    {
        using var stream = OpenXmlTestWorkbook.Create(new[] { "Id" });
        OpenXmlTestWorkbook.SetDeclaredExpandedLength(
            stream, "xl/worksheets/sheet1.xml", 1_000_000);

        var exception = Assert.Throws<ArgumentException>(() =>
            new ExcelWorkbookReader().Read(stream, "overreported-entry.xlsx"));

        Assert.Contains("does not match its declared size", exception.Message);
    }

    [Fact]
    public void Read_PreCancelledRequest_StopsBeforeInspectingWorkbook()
    {
        using var stream = OpenXmlTestWorkbook.Create(new[] { "Id" });
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() =>
            new ExcelWorkbookReader().Read(stream, "cancelled.xlsx", cancellation.Token));
    }

    [Fact]
    public void Read_CancellationDuringArchiveValidation_StopsDecompression()
    {
        using var workbook = OpenXmlTestWorkbook.Create(new[] { "Id" }, new[] { "1" }, new[] { "2" });
        using var cancellation = new CancellationTokenSource();
        using var stream = new CancellingReadStream(workbook, cancellation, 8);
        Assert.Throws<OperationCanceledException>(() =>
            new ExcelWorkbookReader().Read(stream, "cancel-during-zip.xlsx", cancellation.Token));
    }

    private sealed class CancellingReadStream(Stream inner, CancellationTokenSource cancellation, int threshold) : Stream
    {
        private int reads;
        public override bool CanRead => inner.CanRead;
        public override bool CanSeek => inner.CanSeek;
        public override bool CanWrite => false;
        public override long Length => inner.Length;
        public override long Position { get => inner.Position; set => inner.Position = value; }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = inner.Read(buffer, offset, count);
            CancelAfterRead();
            return read;
        }
        public override int Read(Span<byte> buffer)
        {
            var read = inner.Read(buffer);
            CancelAfterRead();
            return read;
        }
        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                inner.Dispose();
            base.Dispose(disposing);
        }
        private void CancelAfterRead()
        {
            if (++reads >= threshold)
                cancellation.Cancel();
        }
    }

    private static void AssertRejectedEntry(
        string path,
        string content = "",
        int externalAttributes = 0)
    {
        using var stream = OpenXmlTestWorkbook.CreateWithEntries(
            new[] { new[] { "Id" } },
            (path, content, externalAttributes));

        Assert.Throws<ArgumentException>(() =>
            new ExcelWorkbookReader().Read(stream, "unsafe.xlsx"));
    }


    [Fact]
    public void Read_RejectsPathSegmentAboveTwoHundredFiftyFiveCharacters()
    {
        AssertRejectedEntry("xl/" + new string('a', 256));
    }

    [Theory]
    [InlineData("xl/trailing.")]
    [InlineData("xl/trailing ")]
    public void Read_RejectsPathSegmentsEndingWithDotOrSpace(string path)
    {
        AssertRejectedEntry(path);
    }

    [Theory]
    [InlineData("xl/directory", unchecked((int)0x41ED0000))]
    [InlineData("xl/file/", unchecked((int)0x81A40000))]
    [InlineData("xl/dos-directory", 0x10)]
    public void Read_RejectsPathAndDirectoryMetadataMismatch(string path, int externalAttributes)
    {
        AssertRejectedEntry(path, string.Empty, externalAttributes);
    }

    [Fact]
    public void Read_RejectsNonEmptyEntryWithZeroCompressedLength()
    {
        using var stream = OpenXmlTestWorkbook.CreateWithEntries(
            new[] { new[] { "Id" } },
            ("xl/bad.bin", "payload", 0));
        OpenXmlTestWorkbook.ZeroCompressedLength(stream, "xl/bad.bin");

        Assert.Throws<ArgumentException>(() =>
            new ExcelWorkbookReader().Read(stream, "bad-compressed-size.xlsx"));
    }

}