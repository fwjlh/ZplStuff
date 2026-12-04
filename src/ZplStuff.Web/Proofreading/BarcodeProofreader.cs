using System.Security.Cryptography;
using SkiaSharp;
using ZXing;
using ZXing.Common;
using ZXing.SkiaSharp;

namespace ZplStuff.Web.Proofreading;

public sealed record BarcodeImageLocation(double X, double Y, double Width, double Height, int ImageWidth, int ImageHeight);

public sealed record DetectedBarcode(string Format, string Value, BarcodeImageLocation? Location = null);

public sealed record BarcodeProofreadResponse(
    bool IsReadable,
    IReadOnlyList<DetectedBarcode> Barcodes);

public static class BarcodeProofreader
{
    private const int MaximumEncodedLength = 10_000_000;
    private const int MaximumImageBytes = 7_500_000;
    private const long MaximumPixelCount = 12_000_000;
    private const int MaximumImageDimension = 12_000;
    private const int MaximumDetectedBarcodes = 2_000;
    private const int MaximumBarcodeValueCharacters = 4_096;

    private static readonly BarcodeFormat[] SupportedFormats =
    [
        BarcodeFormat.UPC_A,
        BarcodeFormat.UPC_E,
        BarcodeFormat.EAN_8,
        BarcodeFormat.EAN_13,
        BarcodeFormat.CODE_39,
        BarcodeFormat.CODE_93,
        BarcodeFormat.CODE_128,
        BarcodeFormat.ITF,
        BarcodeFormat.CODABAR,
        BarcodeFormat.QR_CODE,
        BarcodeFormat.DATA_MATRIX,
        BarcodeFormat.PDF_417,
        BarcodeFormat.AZTEC
    ];

    public static BarcodeProofreadResponse Scan(string imageBase64, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(imageBase64);
        if (imageBase64.Length > MaximumEncodedLength)
            throw new ArgumentException("The image exceeds the proof-read size limit.");
        if (imageBase64.Any(char.IsWhiteSpace))
            throw new ArgumentException("The image Base64 must not contain whitespace.");

        var imageBytes = DecodeImageBytes(imageBase64, cancellationToken);
        try
        {
            return ScanImageBytes(imageBytes, cancellationToken);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(imageBytes);
        }
    }

    private static BarcodeProofreadResponse ScanImageBytes(
        byte[] imageBytes,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var signature = IdentifyImageSignature(imageBytes);
        using var stream = new MemoryStream(imageBytes, writable: false);
        using var codec = SKCodec.Create(stream);
        if (codec is null)
            throw new ArgumentException("The supplied data is not a supported image.");
        if (codec.EncodedFormat != signature)
            throw new ArgumentException("The image signature does not match its encoded format.");
        if (codec.FrameCount > 1)
            throw new ArgumentException("Animated images are not supported for barcode proof-reading.");

        var imageInfo = codec.Info;
        if (imageInfo.Width <= 0 || imageInfo.Height <= 0
            || imageInfo.Width > MaximumImageDimension || imageInfo.Height > MaximumImageDimension)
            throw new ArgumentException("The supplied image dimensions exceed the proof-read limit.");
        if ((long)imageInfo.Width * imageInfo.Height > MaximumPixelCount)
            throw new ArgumentException("The image dimensions exceed the proof-read limit.");

        cancellationToken.ThrowIfCancellationRequested();
        using var bitmap = SKBitmap.Decode(codec);
        if (bitmap is null)
            throw new ArgumentException("The supplied image could not be decoded.");
        if (bitmap.Width != imageInfo.Width || bitmap.Height != imageInfo.Height)
            throw new ArgumentException("The decoded image dimensions do not match its image header.");

        cancellationToken.ThrowIfCancellationRequested();
        var results = CreateReader().DecodeMultiple(bitmap) ?? [];
        cancellationToken.ThrowIfCancellationRequested();
        if (results.Length > MaximumDetectedBarcodes)
            throw new ArgumentException("The image contains more than 2,000 detected barcodes.");

        var barcodes = new List<DetectedBarcode>(results.Length);
        foreach (var result in results)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (result is null)
                throw new ArgumentException("The image decoder returned an invalid barcode result.");
            if (!string.IsNullOrEmpty(result.Text))
                barcodes.Add(CreateDetectedBarcode(result, bitmap.Width, bitmap.Height));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var orderedBarcodes = barcodes
            .OrderBy(result => result.Location?.Y ?? double.MaxValue)
            .ThenBy(result => result.Location?.X ?? double.MaxValue)
            .ThenBy(result => result.Format, StringComparer.Ordinal)
            .ThenBy(result => result.Value, StringComparer.Ordinal)
            .ToArray();

        cancellationToken.ThrowIfCancellationRequested();
        return new BarcodeProofreadResponse(orderedBarcodes.Length > 0, orderedBarcodes);
    }

    private static SKEncodedImageFormat IdentifyImageSignature(ReadOnlySpan<byte> bytes)
    {
        ReadOnlySpan<byte> pngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
        if (bytes.StartsWith(pngSignature))
            return SKEncodedImageFormat.Png;
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return SKEncodedImageFormat.Jpeg;
        throw new ArgumentException("Only PNG and JPEG images are supported for barcode proof-reading.");
    }

    private static DetectedBarcode CreateDetectedBarcode(Result result, int imageWidth, int imageHeight)
    {
        if (result.Text.Length > MaximumBarcodeValueCharacters)
            throw new ArgumentException("A decoded barcode value exceeds the 4,096-character limit.");
        return new DetectedBarcode(
            result.BarcodeFormat.ToString(),
            result.Text,
            GetLocation(result.ResultPoints, imageWidth, imageHeight));
    }

    private static BarcodeImageLocation? GetLocation(ResultPoint[]? points, int imageWidth, int imageHeight)
    {
        if (points is not { Length: > 0 }) return null;
        var minimumX = double.PositiveInfinity;
        var minimumY = double.PositiveInfinity;
        var maximumX = double.NegativeInfinity;
        var maximumY = double.NegativeInfinity;
        foreach (var point in points)
        {
            if (!float.IsFinite(point.X) || !float.IsFinite(point.Y))
                continue;

            var x = Math.Clamp((double)point.X, 0, imageWidth);
            var y = Math.Clamp((double)point.Y, 0, imageHeight);
            minimumX = Math.Min(minimumX, x);
            minimumY = Math.Min(minimumY, y);
            maximumX = Math.Max(maximumX, x);
            maximumY = Math.Max(maximumY, y);
        }

        if (!double.IsFinite(minimumX) || !double.IsFinite(minimumY))
            return null;

        var left = Math.Clamp(minimumX, 0, imageWidth - 1);
        var top = Math.Clamp(minimumY, 0, imageHeight - 1);
        var rawWidth = maximumX - minimumX;
        var rawHeight = maximumY - minimumY;
        if (rawWidth <= 0 && rawHeight <= 0)
            return null;

        var width = Math.Min(Math.Max(1, rawWidth), imageWidth - left);
        var height = Math.Min(Math.Max(1, rawHeight), imageHeight - top);
        return new BarcodeImageLocation(left, top, width, height, imageWidth, imageHeight);
    }

    private static byte[] DecodeImageBytes(string imageBase64, CancellationToken cancellationToken)
    {
        if (imageBase64.Length % 4 != 0)
            throw new ArgumentException("The image data is not valid Base64.");

        var padding = CountAndValidateBase64Characters(imageBase64, cancellationToken);
        var decodedLength = imageBase64.Length / 4 * 3 - padding;
        if (decodedLength is <= 0 or > MaximumImageBytes)
            throw new ArgumentException("The image exceeds the proof-read size limit.");

        var imageBytes = new byte[decodedLength];
        if (!Convert.TryFromBase64String(imageBase64, imageBytes, out var bytesWritten)
            || bytesWritten != decodedLength
            || !HasCanonicalPaddingBits(imageBase64, padding))
        {
            CryptographicOperations.ZeroMemory(imageBytes);
            throw new ArgumentException("The image data is not valid canonical Base64.");
        }

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            return imageBytes;
        }
        catch
        {
            CryptographicOperations.ZeroMemory(imageBytes);
            throw;
        }
    }

    private static int CountAndValidateBase64Characters(
        string value,
        CancellationToken cancellationToken)
    {
        var padding = 0;
        for (var index = 0; index < value.Length; index++)
        {
            if ((index & 4095) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            var character = value[index];
            if (character is >= 'A' and <= 'Z'
                or >= 'a' and <= 'z'
                or >= '0' and <= '9'
                or '+' or '/')
            {
                if (padding > 0)
                    throw new ArgumentException("The image data is not valid Base64.");
                continue;
            }

            if (char.IsWhiteSpace(character))
                throw new ArgumentException("The image Base64 must not contain whitespace.");
            if (character != '=' || index < value.Length - 2)
                throw new ArgumentException("The image data is not valid Base64.");
            padding++;
            if (padding > 2)
                throw new ArgumentException("The image data is not valid Base64.");
        }

        return padding;
    }

    private static bool HasCanonicalPaddingBits(string value, int padding)
    {
        if (padding == 0)
            return true;
        var finalDataCharacter = value[value.Length - padding - 1];
        var finalDataValue = GetBase64Value(finalDataCharacter);
        return padding == 1
            ? (finalDataValue & 0b11) == 0
            : (finalDataValue & 0b1111) == 0;
    }

    private static int GetBase64Value(char character) =>
        character switch
        {
            >= 'A' and <= 'Z' => character - 'A',
            >= 'a' and <= 'z' => character - 'a' + 26,
            >= '0' and <= '9' => character - '0' + 52,
            '+' => 62,
            '/' => 63,
            _ => -1
        };

    private static BarcodeReader CreateReader()
    {
        return new BarcodeReader
        {
            AutoRotate = true,
            Options = new DecodingOptions
            {
                TryHarder = true,
                TryInverted = true,
                PossibleFormats = [.. SupportedFormats]
            }
        };
    }
}