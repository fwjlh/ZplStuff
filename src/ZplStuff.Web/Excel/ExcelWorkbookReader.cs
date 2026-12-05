using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using ExcelDataReader;

namespace ZplStuff.Web.Excel;

public sealed record ExcelImportResult(
    string SheetName,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyDictionary<string, string?>> Rows,
    int RowCount);

public sealed class ExcelWorkbookReader
{
    private const long MaximumWorkbookBytes = 10_000_000;
    private const long MaximumExpandedWorkbookBytes = 50_000_000;
    private const long MaximumSingleEntryExpandedBytes = 20_000_000;
    private const int MaximumEntryNameCharacters = 512;
    private const int MaximumPathSegmentCharacters = 255;
    private const int MaximumZipEntries = 1_000;
    private const int MaximumRows = 500;
    private const int MaximumPhysicalRows = 5_000;
    private const int MaximumColumns = 100;
    private const int MaximumCellCharacters = 32_000;
    private const int MaximumHeaderCharacters = 128;
    private const int MaximumResultCharacters = 5_000_000;

    public ExcelImportResult Read(Stream workbook, string fileName, CancellationToken cancellationToken = default)
    {
        try
        {
            return ReadCore(workbook, fileName, cancellationToken);
        }
        catch (XmlException exception)
        {
            throw new ArgumentException("The Excel workbook contains malformed worksheet XML.", nameof(workbook), exception);
        }
    }

    private static ExcelImportResult ReadCore(Stream workbook, string fileName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(workbook);
        if (!workbook.CanRead || !workbook.CanSeek)
            throw new ArgumentException("The workbook stream must be readable and seekable.", nameof(workbook));
        cancellationToken.ThrowIfCancellationRequested();
        if (workbook.Length > MaximumWorkbookBytes)
            throw new ArgumentException("The workbook exceeds the 10 MB upload limit.", nameof(workbook));

        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        if (fileName.Length > 255 || fileName.Any(char.IsControl)
            || fileName.Contains('/') || fileName.Contains('\\'))
            throw new ArgumentException("The uploaded workbook file name is invalid.", nameof(fileName));

        var extension = Path.GetExtension(fileName);
        if (!extension.Equals(".xls", StringComparison.OrdinalIgnoreCase)
            && !extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Choose an Excel .xls or .xlsx workbook.", nameof(fileName));

        workbook.Position = 0;
        cancellationToken.ThrowIfCancellationRequested();
        ValidateFileSignature(workbook, extension, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        workbook.Position = 0;
        if (extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            ValidateExpandedWorkbook(workbook, cancellationToken);

        workbook.Position = 0;
        cancellationToken.ThrowIfCancellationRequested();
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        cancellationToken.ThrowIfCancellationRequested();
        cancellationToken.ThrowIfCancellationRequested();
        using var reader = ExcelReaderFactory.CreateReader(workbook, new ExcelReaderConfiguration
        {
            LeaveOpen = true,
            FallbackEncoding = Encoding.GetEncoding(1252),
            SinglePassMode = true
        });

        cancellationToken.ThrowIfCancellationRequested();
        if (!reader.Read())
            throw new ArgumentException("The first worksheet is empty and has no header row.");

        if (reader.FieldCount > MaximumColumns)
            throw new ArgumentException("The first worksheet contains more than 100 columns.");

        var columns = ReadHeaders(reader, cancellationToken);
        var physicalRows = 0;
        var rows = new List<IReadOnlyDictionary<string, string?>>();
        var resultCharacters = 0;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!reader.Read())
                break;
            cancellationToken.ThrowIfCancellationRequested();
            physicalRows++;
            if (physicalRows > MaximumPhysicalRows)
                throw new ArgumentException("The first worksheet contains more than 5,000 physical rows.");
            var row = ReadRow(reader, columns, ref resultCharacters, cancellationToken);
            if (row.Count == 0)
                continue;
            rows.Add(row);
            if (rows.Count > MaximumRows)
                throw new ArgumentException("The workbook contains more than 500 data rows. Filter it before importing.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new ExcelImportResult(reader.Name, columns, rows, rows.Count);
    }

    private static IReadOnlyList<string> ReadHeaders(IExcelDataReader reader, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var rawHeaders = new string?[reader.FieldCount];
        for (var index = 0; index < reader.FieldCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var rawHeader = FormatCellValue(reader.GetValue(index))?.Trim();
            if (rawHeader?.Length > MaximumHeaderCharacters)
                throw new ArgumentException("Column headers cannot exceed 128 characters.");
            rawHeaders[index] = rawHeader;
        }
        var lastHeaderIndex = Array.FindLastIndex(rawHeaders, header => !string.IsNullOrWhiteSpace(header));
        if (lastHeaderIndex < 0)
            throw new ArgumentException("The first worksheet must start with a header row.");
        if (lastHeaderIndex + 1 > MaximumColumns)
            throw new ArgumentException("The workbook contains more than 100 columns.");

        var headers = new List<string>(lastHeaderIndex + 1);
        var usedHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index <= lastHeaderIndex; index++)
        {
            var header = rawHeaders[index];
            if (string.IsNullOrWhiteSpace(header))
                throw new ArgumentException("The first worksheet contains a blank column header before populated columns.");
            if (!IsValidHeader(header))
                throw new ArgumentException("Column headers must be valid template variables: start with a letter or underscore and use only letters, digits, dots, hyphens or underscores.");
            if (!usedHeaders.Add(header))
                throw new ArgumentException("The first worksheet contains duplicate column headers.");
            headers.Add(header);
        }

        return headers;
    }

    private static IReadOnlyDictionary<string, string?> ReadRow(
        IExcelDataReader reader,
        IReadOnlyList<string> columns,
        ref int resultCharacters,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (reader.FieldCount > MaximumColumns)
            throw new ArgumentException("The first worksheet contains more than 100 columns.");

        var row = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var hasValue = false;
        for (var index = columns.Count; index < reader.FieldCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!string.IsNullOrWhiteSpace(FormatCellValue(reader.GetValue(index))))
                throw new ArgumentException("The worksheet contains data outside the named header columns.");
        }

        for (var index = 0; index < columns.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var value = FormatCellValue(reader.GetValue(index));
            if (value?.Length > MaximumCellCharacters)
                throw new ArgumentException("A workbook cell exceeds the 32,000 character limit.");
            hasValue |= !string.IsNullOrWhiteSpace(value);
            var remainingCharacters = MaximumResultCharacters - resultCharacters;
            var valueLength = value?.Length ?? 0;
            if (columns[index].Length > remainingCharacters
                || valueLength > remainingCharacters - columns[index].Length)
                throw new ArgumentException("The imported workbook data exceeds the 5 MB limit.");
            resultCharacters += columns[index].Length + valueLength;
            row.Add(columns[index], value);
        }

        return hasValue ? row : new Dictionary<string, string?>();
    }

    private static bool IsValidHeader(string header) =>
        header.Length is > 0 and <= 128
        && (header[0] is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or '_')
        && header.Skip(1).All(character => character is >= 'A' and <= 'Z'
            or >= 'a' and <= 'z' or >= '0' and <= '9' or '.' or '-' or '_');

    private static string? FormatCellValue(object? value)
    {
        if (value is null)
            return null;
        if (value is DateTime dateTime)
            return dateTime.ToString("O", CultureInfo.InvariantCulture);
        if (value is DateTimeOffset dateTimeOffset)
            return dateTimeOffset.ToString("O", CultureInfo.InvariantCulture);
        if (value is TimeSpan timeSpan)
            return timeSpan.ToString("c", CultureInfo.InvariantCulture);
        if (value is byte[] bytes)
        {
            if (bytes.Length > (MaximumCellCharacters / 4) * 3)
                throw new ArgumentException("A workbook cell exceeds the 32,000 character limit.");
            return Convert.ToBase64String(bytes);
        }
        return Convert.ToString(value, CultureInfo.InvariantCulture);
    }

    private static void ValidateArchiveEntries(ZipArchive archive, CancellationToken cancellationToken)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in archive.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var name = entry.FullName;
            if (string.IsNullOrEmpty(name) || name.Length > MaximumEntryNameCharacters)
                throw new ArgumentException("The workbook contains an internal file name longer than 512 characters or an empty name.");
            if (name.StartsWith("/", StringComparison.Ordinal) || name.Contains('\\'))
                throw new ArgumentException("The workbook contains a rooted path or unsupported path separator.");
            if (name.Contains(':') || name.Any(char.IsControl))
                throw new ArgumentException("The workbook contains an internal path with a control character or colon.");

            var isDirectory = name.EndsWith("/", StringComparison.Ordinal);
            var normalizedName = isDirectory ? name[..^1] : name;
            var segments = normalizedName.Split('/');
            if (segments.Any(segment => segment.Length == 0))
                throw new ArgumentException("The workbook contains an internal path with an empty segment.");
            if (segments.Any(segment => segment is "." or ".."))
                throw new ArgumentException("The workbook contains an internal path with a dot or traversal segment.");
            if (segments.Any(segment => segment.Length > MaximumPathSegmentCharacters))
                throw new ArgumentException("A workbook path segment exceeds the 255-character limit.");
            if (segments.Any(segment => segment.EndsWith(".", StringComparison.Ordinal)
                || segment.EndsWith(" ", StringComparison.Ordinal)))
                throw new ArgumentException("Workbook path segments cannot end with a dot or space.");
            if (!names.Add(normalizedName))
                throw new ArgumentException("The workbook contains duplicate internal paths.");

            if (entry.Length > MaximumSingleEntryExpandedBytes)
                throw new ArgumentException("A workbook entry exceeds the 20 MB expanded-size limit.");
            if (entry.Length > 0 && entry.CompressedLength == 0)
                throw new ArgumentException("The workbook contains inconsistent compressed-size metadata.");
            if (isDirectory && entry.Length != 0)
                throw new ArgumentException("The workbook contains a directory entry with file content.");

            var unixFileType = (entry.ExternalAttributes >> 16) & 0xF000;
            if (unixFileType != 0 && unixFileType != 0x8000 && unixFileType != 0x4000)
                throw new ArgumentException("The workbook contains a symbolic link or unsupported special file entry.");
            var unixDirectory = unixFileType == 0x4000;
            var unixRegularFile = unixFileType == 0x8000;
            var dosDirectory = (entry.ExternalAttributes & 0x10) != 0;
            if ((unixDirectory || dosDirectory) && !isDirectory || unixRegularFile && isDirectory)
                throw new ArgumentException("The workbook path does not match its directory/file metadata.");
        }
    }


    private static void ValidateActualExpandedBytes(ZipArchive archive, CancellationToken cancellationToken)
    {
        long totalExpandedBytes = 0;
        var buffer = new byte[64 * 1024];
        foreach (var entry in archive.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            long entryExpandedBytes = 0;
            using var source = entry.Open();
            int bytesRead;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                bytesRead = source.Read(buffer, 0, buffer.Length);
                if (bytesRead == 0)
                    break;
                cancellationToken.ThrowIfCancellationRequested();
                if (bytesRead > entry.Length - entryExpandedBytes
                    || bytesRead > MaximumSingleEntryExpandedBytes - entryExpandedBytes
                    || bytesRead > MaximumExpandedWorkbookBytes - totalExpandedBytes)
                    throw new ArgumentException("The workbook expands beyond its declared or permitted ZIP entry sizes.");

                entryExpandedBytes += bytesRead;
                totalExpandedBytes += bytesRead;
            }

            if (entryExpandedBytes != entry.Length)
                throw new ArgumentException("A workbook ZIP entry's expanded data does not match its declared size.");
        }
    }

    private static void ValidateFileSignature(Stream workbook, string extension, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var signature = new byte[8];
        try
        {
            workbook.ReadExactly(signature);
            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (EndOfStreamException exception)
        {
            throw new ArgumentException("The file is too short to be a valid Excel workbook.", exception);
        }

        var isZipArchive = signature[0] == 0x50 && signature[1] == 0x4B
            && (signature[2..4].SequenceEqual(new byte[] { 0x03, 0x04 })
                || signature[2..4].SequenceEqual(new byte[] { 0x05, 0x06 })
                || signature[2..4].SequenceEqual(new byte[] { 0x07, 0x08 }));
        var isCompoundDocument = signature.SequenceEqual(new byte[]
        {
            0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1
        });

        if (extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) && !isZipArchive
            || extension.Equals(".xls", StringComparison.OrdinalIgnoreCase) && !isCompoundDocument)
            throw new ArgumentException("The file signature does not match its Excel extension.");
    }

    private static void ValidateExpandedWorkbook(Stream workbook, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            using var archive = new ZipArchive(workbook, ZipArchiveMode.Read, leaveOpen: true);
            cancellationToken.ThrowIfCancellationRequested();
            if (archive.Entries.Count > MaximumZipEntries)
                throw new ArgumentException("The workbook contains too many internal files.");
            ValidateArchiveEntries(archive, cancellationToken);
            ValidateActualExpandedBytes(archive, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (InvalidDataException exception)
        {
            throw new ArgumentException("The .xlsx file is not a valid workbook archive.", exception);
        }
    }
}
