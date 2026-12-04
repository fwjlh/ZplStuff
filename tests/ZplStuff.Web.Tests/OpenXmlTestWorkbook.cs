using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace ZplStuff.Web.Tests;

internal static class OpenXmlTestWorkbook
{
    public static MemoryStream Create(params string[][] rows) => CreateWithEntries(rows);

    public static MemoryStream CreateWithEntries(
        string[][] rows,
        params (string Path, string Content, int ExternalAttributes)[] additionalEntries)
    {
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(archive, "[Content_Types].xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                "</Types>");
            Add(archive, "_rels/.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                "</Relationships>");
            Add(archive, "xl/workbook.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                "<sheets><sheet name=\"Labels\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            Add(archive, "xl/_rels/workbook.xml.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                "</Relationships>");
            var sheet = new StringBuilder(
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");
            for (var rowIndex = 0; rowIndex < rows.Length; rowIndex++)
            {
                sheet.Append("<row r=\"").Append(rowIndex + 1).Append("\">");
                for (var columnIndex = 0; columnIndex < rows[rowIndex].Length; columnIndex++)
                {
                    var reference = ColumnName(columnIndex) + (rowIndex + 1);
                    sheet.Append("<c r=\"").Append(reference).Append("\" t=\"inlineStr\"><is><t xml:space=\"preserve\">")
                        .Append(System.Security.SecurityElement.Escape(rows[rowIndex][columnIndex]))
                        .Append("</t></is></c>");
                }
                sheet.Append("</row>");
            }
            sheet.Append("</sheetData></worksheet>");
            Add(archive, "xl/worksheets/sheet1.xml", sheet.ToString());
            foreach (var additionalEntry in additionalEntries)
            {
                var entry = archive.CreateEntry(additionalEntry.Path, CompressionLevel.Optimal);
                entry.ExternalAttributes = additionalEntry.ExternalAttributes;
                using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
                writer.Write(additionalEntry.Content);
            }
        }
        stream.Position = 0;
        return stream;
    }

    public static void ZeroCompressedLength(MemoryStream stream, string path)
    {
        var bytes = stream.ToArray();
        for (var offset = 0; offset <= bytes.Length - 46; offset++)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset, 4)) != 0x02014b50)
                continue;
            var nameLength = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset + 28, 2));
            var entryNameEnd = offset + 46 + nameLength;
            if (entryNameEnd > bytes.Length)
                continue;
            var entryName = Encoding.UTF8.GetString(bytes, offset + 46, nameLength);
            if (!entryName.Equals(path, StringComparison.Ordinal))
                continue;

            bytes.AsSpan(offset + 20, 4).Clear();
            stream.Position = 0;
            stream.SetLength(0);
            stream.Write(bytes);
            stream.Position = 0;
            return;
        }

        throw new InvalidOperationException("The requested ZIP entry was not found in the central directory.");
    }


    public static void SetDeclaredExpandedLength(MemoryStream stream, string path, uint length)
    {
        var bytes = stream.ToArray();
        for (var offset = 0; offset <= bytes.Length - 46; offset++)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset, 4)) != 0x02014b50)
                continue;
            var nameLength = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset + 28, 2));
            var entryNameEnd = offset + 46 + nameLength;
            if (entryNameEnd > bytes.Length)
                continue;
            var entryName = Encoding.UTF8.GetString(bytes, offset + 46, nameLength);
            if (!entryName.Equals(path, StringComparison.Ordinal))
                continue;

            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset + 24, 4), length);
            stream.Position = 0;
            stream.SetLength(0);
            stream.Write(bytes);
            stream.Position = 0;
            return;
        }

        throw new InvalidOperationException("The requested ZIP entry was not found in the central directory.");
    }

    private static void Add(ZipArchive archive, string path, string content)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string ColumnName(int index)
    {
        var name = string.Empty;
        for (index++; index > 0; index = (index - 1) / 26)
            name = (char)('A' + (index - 1) % 26) + name;
        return name;
    }
}