using System.Buffers.Binary;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text;

namespace ZplStuff.Web.Rendering;

public sealed record LabelaryVerification(string ImageBase64, int LabelCount);

public static class LabelaryVerifier
{
    private const int MaximumZplCharacters = 1_000_000;
    private const int MaximumImageBytes = 20_000_000;
    private const int MaximumPngChunks = 4_096;
    private const int MaximumLabelCount = 100;
    private const double MaximumPixelArea = 12_000_000;
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly uint[] PngCrcTable = CreatePngCrcTable();

    public static async Task<LabelaryVerification> VerifyAsync(
        HttpClient client,
        RenderRequest request,
        CancellationToken cancellationToken,
        int labelIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(request, labelIndex);
        var dpmm = request.Dpi switch { 203 => 8, 300 => 12, 600 => 24, _ => 0 };
        var width = request.WidthInches.ToString("0.###", CultureInfo.InvariantCulture);
        var height = request.HeightInches.ToString("0.###", CultureInfo.InvariantCulture);
        var address = $"https://api.labelary.com/v1/printers/{dpmm}dpmm/labels/{width}x{height}/{labelIndex}";

        using var message = new HttpRequestMessage(HttpMethod.Post, address);
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("image/png"));
        message.Content = new StringContent(request.Zpl, Encoding.UTF8, "application/x-www-form-urlencoded");
        using var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        if (response.StatusCode != System.Net.HttpStatusCode.OK)
        {
            throw new HttpRequestException($"Labelary returned HTTP {(int)response.StatusCode}.");
        }

        if (response.Content.Headers.ContentLength is > MaximumImageBytes)
        {
            throw new HttpRequestException("Labelary's response exceeded the 20 MB image limit.");
        }

        if (!string.Equals(response.Content.Headers.ContentType?.MediaType, "image/png", StringComparison.OrdinalIgnoreCase))
        {
            throw new HttpRequestException("Labelary did not return a PNG image.");
        }

        var count = ReadLabelCount(response);
        var image = await ReadLimitedAsync(response, cancellationToken);
        if (!IsStructurallyValidPng(image))
            throw new HttpRequestException("Labelary's response did not contain a complete PNG image.");

        return new LabelaryVerification(Convert.ToBase64String(image), count);
    }

    private static int ReadLabelCount(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("X-Total-Count", out var values))
            return 1;
        var headers = values.ToArray();
        if (headers.Length != 1
            || !int.TryParse(headers[0], NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            || count is < 1 or > MaximumLabelCount)
            throw new HttpRequestException("Labelary returned an invalid label-count header.");
        return count;
    }

    private static bool IsStructurallyValidPng(ReadOnlySpan<byte> image)
    {
        if (image.Length < PngSignature.Length + 25
            || !image[..PngSignature.Length].SequenceEqual(PngSignature))
            return false;

        var offset = PngSignature.Length;
        var firstChunk = true;
        var chunkCount = 0;
        var hasImageDataChunk = false;
        var hasImageDataPayload = false;
        var hasImageDataEnded = false;
        var hasPalette = false;
        var paletteEntries = 0;
        var hasTransparency = false;
        byte colorType = 0;
        byte bitDepth = 0;
        while (offset <= image.Length - 12)
        {
            if (++chunkCount > MaximumPngChunks)
                return false;

            var chunkLength = BinaryPrimitives.ReadUInt32BigEndian(image.Slice(offset, 4));
            if (chunkLength > int.MaxValue || chunkLength > (uint)(image.Length - offset - 12))
                return false;

            var length = (int)chunkLength;
            var type = image.Slice(offset + 4, 4);
            if (!IsValidChunkType(type))
                return false;
            var chunkData = image.Slice(offset + 8, length);
            var expectedCrc = BinaryPrimitives.ReadUInt32BigEndian(image.Slice(offset + 8 + length, 4));
            if (CalculatePngCrc(image.Slice(offset + 4, length + 4)) != expectedCrc)
                return false;

            var isHeader = type.SequenceEqual("IHDR"u8);
            var isPalette = type.SequenceEqual("PLTE"u8);
            var isTransparency = type.SequenceEqual("tRNS"u8);
            var isImageData = type.SequenceEqual("IDAT"u8);
            var isEnd = type.SequenceEqual("IEND"u8);
            if (firstChunk)
            {
                if (!isHeader || length != 13)
                    return false;
                var width = BinaryPrimitives.ReadUInt32BigEndian(chunkData[..4]);
                var height = BinaryPrimitives.ReadUInt32BigEndian(chunkData.Slice(4, 4));
                bitDepth = chunkData[8];
                colorType = chunkData[9];
                var validBitDepth = colorType switch
                {
                    0 => bitDepth is 1 or 2 or 4 or 8 or 16,
                    2 => bitDepth is 8 or 16,
                    3 => bitDepth is 1 or 2 or 4 or 8,
                    4 => bitDepth is 8 or 16,
                    6 => bitDepth is 8 or 16,
                    _ => false
                };
                if (width == 0 || height == 0 || (double)width * height > MaximumPixelArea
                    || !validBitDepth || chunkData[10] != 0 || chunkData[11] != 0 || chunkData[12] > 1)
                    return false;
                firstChunk = false;
            }
            else if (isHeader || isEnd && length != 0)
            {
                return false;
            }

            if (isPalette)
            {
                if (hasPalette || hasTransparency || hasImageDataChunk || colorType is 0 or 4
                    || length is < 3 or > 768 || length % 3 != 0)
                    return false;
                if (colorType == 3 && length / 3 > (1 << bitDepth))
                    return false;
                hasPalette = true;
                paletteEntries = length / 3;
            }
            else if (isTransparency)
            {
                if (hasTransparency || hasImageDataChunk
                    || colorType == 3 && (!hasPalette || length > paletteEntries)
                    || !IsValidTransparencyChunk(colorType, length))
                    return false;
                hasTransparency = true;
            }
            else if (isImageData)
            {
                if (hasImageDataEnded || colorType == 3 && !hasPalette)
                    return false;
                hasImageDataChunk = true;
                hasImageDataPayload |= length > 0;
            }
            else if (hasImageDataChunk)
            {
                hasImageDataEnded = true;
            }

            if (!IsKnownCriticalChunk(type))
                return false;
            offset += length + 12;
            if (isEnd)
                return hasImageDataPayload && offset == image.Length;
        }

        return false;
    }

    private static bool IsValidChunkType(ReadOnlySpan<byte> type)
    {
        if (type.Length != 4)
            return false;
        foreach (var value in type)
            if (!((value >= (byte)'A' && value <= (byte)'Z')
                || (value >= (byte)'a' && value <= (byte)'z')))
                return false;
        return (type[2] & 0x20) == 0;
    }

    private static bool IsKnownCriticalChunk(ReadOnlySpan<byte> type) =>
        (type[0] & 0x20) != 0
        || type.SequenceEqual("IHDR"u8)
        || type.SequenceEqual("PLTE"u8)
        || type.SequenceEqual("IDAT"u8)
        || type.SequenceEqual("IEND"u8);

    private static bool IsValidTransparencyChunk(byte colorType, int length) =>
        colorType switch
        {
            0 => length == 2,
            2 => length == 6,
            3 => length is > 0 and <= 256,
            _ => false
        };

    private static uint CalculatePngCrc(ReadOnlySpan<byte> data)
    {
        var crc = uint.MaxValue;
        foreach (var value in data)
            crc = PngCrcTable[(int)((crc ^ value) & 0xff)] ^ (crc >> 8);
        return crc ^ uint.MaxValue;
    }

    private static uint[] CreatePngCrcTable()
    {
        var table = new uint[256];
        for (var index = 0; index < table.Length; index++)
        {
            var value = (uint)index;
            for (var bit = 0; bit < 8; bit++)
                value = (value & 1) == 1 ? 0xedb88320 ^ (value >> 1) : value >> 1;
            table[index] = value;
        }

        return table;
    }

    private static async Task<byte[]> ReadLimitedAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var destination = new MemoryStream();
        var buffer = new byte[81920];
        int bytesRead;

        while ((bytesRead = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (destination.Length + bytesRead > MaximumImageBytes)
                throw new HttpRequestException("Labelary's response exceeded the 20 MB image limit.");

            await destination.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
        }

        return destination.ToArray();
    }

    private static void ValidateRequest(RenderRequest request, int labelIndex)
    {
        if (labelIndex is < 0 or > 99)
            throw new ArgumentException("Labelary label index must be between 0 and 99.");
        if (string.IsNullOrWhiteSpace(request.Zpl))
            throw new ArgumentException("Enter some ZPL before requesting verification.");
        if (request.Zpl.Length > MaximumZplCharacters)
            throw new ArgumentException("The ZPL source exceeds the 1 MB character limit.");
        if (!double.IsFinite(request.WidthInches) || request.WidthInches is < 0.5 or > 15)
            throw new ArgumentException("Labelary width must be between 0.5 and 15 inches.");
        if (!double.IsFinite(request.HeightInches) || request.HeightInches is < 0.5 or > 15)
            throw new ArgumentException("Labelary height must be between 0.5 and 15 inches.");
        if (request.Dpi is not (203 or 300 or 600))
            throw new ArgumentException("Select a supported printer resolution: 203, 300 or 600 DPI.");
        var pixelArea = request.WidthInches * request.Dpi * request.HeightInches * request.Dpi;
        if (pixelArea > MaximumPixelArea)
            throw new ArgumentException("The selected label size and DPI would create an excessively large verification image.");
    }
}
