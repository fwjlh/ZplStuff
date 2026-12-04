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

    public static BarcodeProofreadResponse Scan(string imageBase64)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imageBase64);
        if (imageBase64.Length > MaximumEncodedLength)
            throw new ArgumentException("The image exceeds the proof-read size limit.");

        var imageBytes = DecodeImageBytes(imageBase64);
        using var stream = new MemoryStream(imageBytes, writable: false);
        using var codec = SKCodec.Create(stream);
        if (codec is null)
            throw new ArgumentException("The supplied data is not a supported image.");

        if (codec.FrameCount > 1)
            throw new ArgumentException("Animated images are not supported for barcode proof-reading.");

        var imageInfo = codec.Info;
        if (imageInfo.Width <= 0 || imageInfo.Height <= 0)
            throw new ArgumentException("The supplied image has invalid dimensions.");
        if ((long)imageInfo.Width * imageInfo.Height > MaximumPixelCount)
            throw new ArgumentException("The image dimensions exceed the proof-read limit.");

        using var bitmap = SKBitmap.Decode(codec);
        if (bitmap is null)
            throw new ArgumentException("The supplied image could not be decoded.");

        var reader = CreateReader();
        var results = reader.DecodeMultiple(bitmap) ?? [];
        if (results.Length > MaximumDetectedBarcodes)
            throw new ArgumentException("The image contains more than 2,000 detected barcodes.");

        var barcodes = results
            .Where(result => !string.IsNullOrWhiteSpace(result.Text))
            .Select(result => CreateDetectedBarcode(result, bitmap.Width, bitmap.Height))
            .OrderBy(result => result.Location?.Y ?? double.MaxValue)
            .ThenBy(result => result.Location?.X ?? double.MaxValue)
            .ThenBy(result => result.Format, StringComparer.Ordinal)
            .ThenBy(result => result.Value, StringComparer.Ordinal)
            .ToArray();

        return new BarcodeProofreadResponse(barcodes.Length > 0, barcodes);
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
        var finitePoints = points.Where(point => float.IsFinite(point.X) && float.IsFinite(point.Y)).ToArray();
        if (finitePoints.Length == 0) return null;

        var xs = finitePoints.Select(point => Math.Clamp((double)point.X, 0, imageWidth)).ToArray();
        var ys = finitePoints.Select(point => Math.Clamp((double)point.Y, 0, imageHeight)).ToArray();
        var left = Math.Clamp(xs.Min(), 0, imageWidth - 1);
        var top = Math.Clamp(ys.Min(), 0, imageHeight - 1);
        var rawWidth = xs.Max() - xs.Min();
        var rawHeight = ys.Max() - ys.Min();
        if (rawWidth <= 0 && rawHeight <= 0)
            return null;

        var width = Math.Min(Math.Max(1, rawWidth), imageWidth - left);
        var height = Math.Min(Math.Max(1, rawHeight), imageHeight - top);
        return new BarcodeImageLocation(left, top, width, height, imageWidth, imageHeight);
    }

    private static byte[] DecodeImageBytes(string imageBase64)
    {
        byte[] imageBytes;
        try
        {
            imageBytes = Convert.FromBase64String(imageBase64);
        }
        catch (FormatException)
        {
            throw new ArgumentException("The image data is not valid Base64.");
        }

        if (imageBytes.Length == 0 || imageBytes.Length > MaximumImageBytes)
            throw new ArgumentException("The image exceeds the proof-read size limit.");

        return imageBytes;
    }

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