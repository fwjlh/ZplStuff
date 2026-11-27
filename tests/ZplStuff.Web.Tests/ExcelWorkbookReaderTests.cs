using NPOI.HSSF.UserModel;
using NPOI.XSSF.UserModel;
using Xunit;
using ZplStuff.Web.Excel;

namespace ZplStuff.Web.Tests;

public sealed class ExcelWorkbookReaderTests
{
    [Fact]
    public void Read_XlsxWorkbook_ReturnsHeadersAndRows()
    {
        using var workbook = new XSSFWorkbook();
        var sheet = workbook.CreateSheet("Labels");
        var headers = sheet.CreateRow(0);
        headers.CreateCell(0).SetCellValue("OrderId");
        headers.CreateCell(1).SetCellValue("Customer");
        var row = sheet.CreateRow(1);
        row.CreateCell(0).SetCellValue(10042);
        row.CreateCell(1).SetCellValue("Example Customer");
        using var stream = new MemoryStream();
        workbook.Write(stream);
        stream.Position = 0;

        var result = new ExcelWorkbookReader().Read(stream, "orders.xlsx");

        Assert.Equal("Labels", result.SheetName);
        Assert.Equal(new[] { "OrderId", "Customer" }, result.Columns);
        var data = Assert.Single(result.Rows);
        Assert.Equal("10042", data["OrderId"]);
        Assert.Equal("Example Customer", data["Customer"]);
    }

    [Fact]
    public void Read_XlsWorkbook_ReturnsLegacyBinaryWorkbookRows()
    {
        using var workbook = new HSSFWorkbook();
        var sheet = workbook.CreateSheet("Legacy");
        var headers = sheet.CreateRow(0);
        headers.CreateCell(0).SetCellValue("Code");
        headers.CreateCell(1).SetCellValue("Quantity");
        var row = sheet.CreateRow(1);
        row.CreateCell(0).SetCellValue("A-10");
        row.CreateCell(1).SetCellValue(25);
        using var stream = new MemoryStream();
        workbook.Write(stream);
        stream.Position = 0;

        var result = new ExcelWorkbookReader().Read(stream, "legacy.xls");

        Assert.Equal("Legacy", result.SheetName);
        var data = Assert.Single(result.Rows);
        Assert.Equal("A-10", data["Code"]);
        Assert.Equal("25", data["Quantity"]);
    }

    [Fact]
    public void Read_XlsxWithXlsExtension_RejectsMismatchedSignature()
    {
        using var workbook = new XSSFWorkbook();
        workbook.CreateSheet("Labels").CreateRow(0).CreateCell(0).SetCellValue("Id");
        using var stream = new MemoryStream();
        workbook.Write(stream);
        stream.Position = 0;

        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "mismatch.xls"));
    }

    [Fact]
    public void Read_XlsWithXlsxExtension_RejectsMismatchedSignature()
    {
        using var workbook = new HSSFWorkbook();
        workbook.CreateSheet("Labels").CreateRow(0).CreateCell(0).SetCellValue("Id");
        using var stream = new MemoryStream();
        workbook.Write(stream);
        stream.Position = 0;

        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "mismatch.xlsx"));
    }

    [Fact]
    public void Read_DuplicateHeaders_RejectsWorkbook()
    {
        using var workbook = new XSSFWorkbook();
        var sheet = workbook.CreateSheet("Labels");
        var headers = sheet.CreateRow(0);
        headers.CreateCell(0).SetCellValue("Id");
        headers.CreateCell(1).SetCellValue("id");
        using var stream = new MemoryStream();
        workbook.Write(stream);
        stream.Position = 0;

        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "duplicate.xlsx"));
    }

    [Fact]
    public void Read_HeaderWithSpaces_RejectsWorkbook()
    {
        using var workbook = new XSSFWorkbook();
        workbook.CreateSheet("Labels").CreateRow(0).CreateCell(0).SetCellValue("Order ID");
        using var stream = new MemoryStream();
        workbook.Write(stream);
        stream.Position = 0;

        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "headers.xlsx"));
    }

    [Fact]
    public void Read_BlankHeaderBeforeDataColumn_RejectsWorkbook()
    {
        using var workbook = new XSSFWorkbook();
        var sheet = workbook.CreateSheet("Labels");
        var headers = sheet.CreateRow(0);
        headers.CreateCell(0).SetCellValue("Id");
        headers.CreateCell(2).SetCellValue("Sku");
        using var stream = new MemoryStream();
        workbook.Write(stream);
        stream.Position = 0;

        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "gap.xlsx"));
    }

    [Fact]
    public void Read_DataOutsideNamedHeaderColumns_RejectsWorkbook()
    {
        using var workbook = new XSSFWorkbook();
        var sheet = workbook.CreateSheet("Labels");
        sheet.CreateRow(0).CreateCell(0).SetCellValue("Id");
        var row = sheet.CreateRow(1);
        row.CreateCell(0).SetCellValue("100");
        row.CreateCell(1).SetCellValue("Unheaded value");
        using var stream = new MemoryStream();
        workbook.Write(stream);
        stream.Position = 0;

        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "extra-column.xlsx"));
    }

    [Fact]
    public void Read_MoreThanFiveHundredRows_RejectsWorkbook()
    {
        using var workbook = new XSSFWorkbook();
        var sheet = workbook.CreateSheet("Labels");
        sheet.CreateRow(0).CreateCell(0).SetCellValue("Id");
        for (var rowIndex = 1; rowIndex <= 501; rowIndex++)
            sheet.CreateRow(rowIndex).CreateCell(0).SetCellValue(rowIndex);
        using var stream = new MemoryStream();
        workbook.Write(stream);
        stream.Position = 0;

        Assert.Throws<ArgumentException>(() => new ExcelWorkbookReader().Read(stream, "large.xlsx"));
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
}
