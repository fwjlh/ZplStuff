# Excel data import

ZplStuff reads legacy `.xls` and modern `.xlsx` workbooks with ExcelDataReader. It imports the **first worksheet** only and treats the first row as column headers.

## Workflow

1. Open the **Excel data source** panel.
2. Choose an `.xls` or `.xlsx` file and select **Import first worksheet**.
3. The imported rows are placed in the template JSON editor.
4. Use `{{ColumnName}}` placeholders in the ZPL template.
5. Select **Generate batch .zpl** to create one label per data row.

Excel is read in-process; the workbook is not saved on the server. Formulas are read from their cached values; the application does not recalculate formulas. Password-protected workbooks and macro-enabled formats are not supported.

## Import limits

- File size: 10 MB.
- XLSX expanded ZIP contents: 50 MB and at most 1,000 entries.
- First worksheet only.
- Header row required; headers must be unique, non-empty, at most 128 characters and valid template variable identifiers (for example `OrderId`, not `Order ID`).
- Maximum 100 columns.
- Maximum 500 non-empty data rows and 5,000 physical rows.
- Data outside named header columns is rejected.
- Maximum 32,000 characters per cell.
- Maximum 5 MB combined imported cell/header text.
- Entire HTTP request: 11 MB.

Legacy XLS files use the registered Windows-1252 fallback encoding when the file does not declare a usable code page.

The importer verifies that the file signature matches its `.xls` or `.xlsx` extension and uses ExcelDataReader single-pass mode so it does not scan the entire worksheet up front. It does not extract ZIP entries to disk. XLSX archive entry count and declared expanded size are checked before parsing. The parser is bounded by row, column, cell and aggregate-data limits.

## Library

- [ExcelDataReader 3.9.0](https://www.nuget.org/packages/ExcelDataReader/3.9.0) — MIT license.


## Request cancellation

Excel import receives the HTTP request-aborted token. Cancellation is checked before file inspection, between signature/archive stages, for each ZIP entry, during bounded ZIP decompression, before ExcelDataReader setup, and between worksheet rows and cells. The endpoint rethrows request cancellation instead of converting it into an invalid-workbook response.

The underlying ExcelDataReader row operation is synchronous and cannot be interrupted mid-call; cancellation is observed immediately before and after each call. ZIP expansion is read in 64 KB chunks so cancellation is observed during large entries.

The importer now has explicit cancellation regression tests for an already-cancelled request and cancellation while ZIP data is being validated.
