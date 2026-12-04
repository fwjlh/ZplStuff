using SkiaSharp;
using Xunit;
using ZplStuff.Web.Proofreading;
using ZplStuff.Web.Rendering;

namespace ZplStuff.Web.Tests;

public sealed class BarcodeProofreaderTests
{
    [Fact]
    public void Scan_Base64ContainingWhitespace_RejectsRequest()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => BarcodeProofreader.Scan("YWJj\n"));

        Assert.Contains("must not contain whitespace", exception.Message);
    }

    [Fact]
    public void Scan_BmpImage_RejectsUnsupportedFormat()
    {
        const string imageBase64 = "Qk06AAAAAAAAADYAAAAoAAAAAQAAAAEAAAABABgAAAAAAAQAAAATCwAAEwsAAAAAAAAAAAAAAAD/AA==";

        var exception = Assert.Throws<ArgumentException>(
            () => BarcodeProofreader.Scan(imageBase64));

        Assert.Contains("PNG and JPEG", exception.Message);
    }

    [Fact]
    public void Scan_ImageWithExcessiveSingleDimension_RejectsBeforeBitmapDecode()
    {
        using var bitmap = new SKBitmap(12_001, 1);
        using var encoded = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        var imageBase64 = Convert.ToBase64String(encoded.ToArray());

        var exception = Assert.Throws<ArgumentException>(
            () => BarcodeProofreader.Scan(imageBase64));

        Assert.Contains("dimensions", exception.Message);
    }

    [Fact]
    public void Scan_EmptyImageData_RejectsRequest()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => BarcodeProofreader.Scan(string.Empty));

        Assert.Contains("imageBase64", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Scan_InvalidBase64_RejectsRequest()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => BarcodeProofreader.Scan("not-base64!"));

        Assert.Contains("Base64", exception.Message);
    }

    [Fact]
    public void Scan_WhitespacePaddedOversizeBase64_RejectsBeforeDecode()
    {
        var oversized = new string(' ', 1) + new string('A', 10_000_000);
        var exception = Assert.Throws<ArgumentException>(() => BarcodeProofreader.Scan(oversized));
        Assert.Contains("size limit", exception.Message);
    }

    [Fact]
    public void Scan_NonImageBytes_RejectsRequest()
    {
        var encoded = Convert.ToBase64String("not an image"u8.ToArray());

        var exception = Assert.Throws<ArgumentException>(
            () => BarcodeProofreader.Scan(encoded));

        Assert.Contains("supported image", exception.Message);
    }

    [Fact]
    public void Scan_JpegExport_DetectsExpectedBarcode()
    {
        const string value = "JPEG123456";
        const string zpl = "^XA^FO20,20^BY2,3,100^BCN,100,Y,N,N^FDJPEG123456^FS^XZ";
        var rendered = LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, 203));
        var pngBytes = Convert.FromBase64String(Assert.Single(rendered.ImagesBase64));
        using var bitmap = SKBitmap.Decode(pngBytes);
        Assert.NotNull(bitmap);
        using var jpeg = bitmap.Encode(SKEncodedImageFormat.Jpeg, 92);
        var jpegBase64 = Convert.ToBase64String(jpeg.ToArray());

        var result = BarcodeProofreader.Scan(jpegBase64);

        Assert.Contains(result.Barcodes, barcode =>
            barcode.Format == "CODE_128" && barcode.Value == value);
    }

    [Fact]
    public void Scan_RenderedTextOnlyLabel_ReturnsNoBarcodes()
    {
        const string zpl = "^XA^FO20,20^A0N,30,30^FDNO BARCODE^FS^XZ";
        var rendered = LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, 203));
        var imageBase64 = Assert.Single(rendered.ImagesBase64);

        var result = BarcodeProofreader.Scan(imageBase64);

        Assert.False(result.IsReadable);
        Assert.Empty(result.Barcodes);
    }

    [Fact]
    public void Scan_RenderedRepeatedBarcodeValues_PreservesEachPhysicalOccurrence()
    {
        const string value = "DUPLICATE123";
        const string zpl = "^XA^FO20,20^BY2,3,100^BCN,100,Y,N,N^FDDUPLICATE123^FS"
            + "^FO20,200^BY2,3,100^BCN,100,Y,N,N^FDDUPLICATE123^FS^XZ";
        var rendered = LocalZplRenderer.Render(new RenderRequest(zpl, 4, 4, 203));
        var imageBase64 = Assert.Single(rendered.ImagesBase64);

        var result = BarcodeProofreader.Scan(imageBase64);

        var matches = result.Barcodes
            .Where(barcode => barcode.Format == "CODE_128" && barcode.Value == value)
            .ToArray();
        Assert.Equal(2, matches.Length);
    }

    [Fact]
    public void Scan_EncodedImageAboveLimit_RejectsRequest()
    {
        var oversized = Convert.ToBase64String(new byte[7_500_001]);

        var exception = Assert.Throws<ArgumentException>(
            () => BarcodeProofreader.Scan(oversized));

        Assert.Contains("size limit", exception.Message);
    }

    [Fact]
    public void Scan_RenderedCode128Label_DetectsExpectedBarcode()
    {
        const string value = "ABC123456789";
        const string zpl = "^XA^FO20,20^BY2,3,100^BCN,100,Y,N,N^FDABC123456789^FS^XZ";
        var rendered = LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, 203));
        var imageBase64 = Assert.Single(rendered.ImagesBase64);

        var result = BarcodeProofreader.Scan(imageBase64);

        Assert.True(result.IsReadable);
        var detected = Assert.Single(result.Barcodes, barcode =>
            barcode.Format == "CODE_128" && barcode.Value == value);
        Assert.NotNull(detected.Location);
        Assert.True(detected.Location.Width > 0);
        Assert.True(detected.Location.Height > 0);
        Assert.True(detected.Location.ImageWidth > 0);
        Assert.True(detected.Location.ImageHeight > 0);
        Assert.InRange(detected.Location.X, 0, detected.Location.ImageWidth);
        Assert.InRange(detected.Location.Y, 0, detected.Location.ImageHeight);
        Assert.True(detected.Location.X + detected.Location.Width <= detected.Location.ImageWidth);
        Assert.True(detected.Location.Y + detected.Location.Height <= detected.Location.ImageHeight);
    }

    [Fact]
    public void Scan_PreCancelledRequest_StopsBeforeWork()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => BarcodeProofreader.Scan("not-base64", cancellation.Token));
    }


    [Theory]
    [InlineData("AAA")]
    [InlineData("AAAA=AAA")]
    [InlineData("AAAA===")]
    [InlineData("AA A")]
    [InlineData("data:image/png;base64,AAAA")]
    public void Scan_NonCanonicalBase64_RejectsBeforeImageDecode(string value)
    {
        var exception = Assert.Throws<ArgumentException>(() => BarcodeProofreader.Scan(value));

        Assert.Contains("Base64", exception.Message);
    }

    [Fact]
    public void Scan_UnknownImageSignature_RejectsBeforeCodecDecode()
    {
        var bytes = new byte[] { 0, 1, 2, 3, 4, 5, 6, 7 };
        var encoded = Convert.ToBase64String(bytes);

        var exception = Assert.Throws<ArgumentException>(() => BarcodeProofreader.Scan(encoded));

        Assert.Contains("PNG and JPEG", exception.Message);
    }

    [Fact]
    public void Scan_PngSignatureWithJpegPayload_RejectsFormatMismatch()
    {
        const string zpl = "^XA^FO20,20^BY2,3,100^BCN,100,Y,N,N^FDSIGNATURE123^FS^XZ";
        var rendered = LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, 203));
        var png = Convert.FromBase64String(Assert.Single(rendered.ImagesBase64));
        using var bitmap = SKBitmap.Decode(png);
        Assert.NotNull(bitmap);
        using var jpeg = bitmap.Encode(SKEncodedImageFormat.Jpeg, 92);
        var jpegBytes = jpeg.ToArray();
        var forged = new byte[png.Length];
        png.CopyTo(forged, 0);
        new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }.CopyTo(forged, 0);
        var exception = Assert.Throws<ArgumentException>(() =>
            BarcodeProofreader.Scan(Convert.ToBase64String(forged)));

        Assert.Contains("signature", exception.Message);
        Assert.NotEmpty(jpegBytes);
    }

    [Theory]
    [InlineData(203)]
    [InlineData(300)]
    [InlineData(600)]
    public void Scan_RenderedCode128AtSupportedDpi_DetectsExpectedBarcode(int dpi)
    {
        const string value = "DPI123456";
        const string zpl = "^XA^FO20,20^BY2,3,100^BCN,100,Y,N,N^FDDPI123456^FS^XZ";
        var rendered = LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, dpi));

        var result = BarcodeProofreader.Scan(Assert.Single(rendered.ImagesBase64));

        Assert.Contains(result.Barcodes, barcode =>
            barcode.Format == "CODE_128" && barcode.Value == value);
    }

    [Fact]
    public void Scan_RotatedCode128Label_DetectsExpectedBarcode()
    {
        const string value = "ROTATED123";
        const string zpl = "^XA^FO20,20^BY2,3,100^BCN,100,Y,N,N^FDROTATED123^FS^XZ";
        var rendered = LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, 203));
        var png = Convert.FromBase64String(Assert.Single(rendered.ImagesBase64));
        using var source = SKBitmap.Decode(png);
        Assert.NotNull(source);
        using var rotated = new SKBitmap(source.Height, source.Width);
        using (var canvas = new SKCanvas(rotated))
        {
            canvas.Translate(source.Height, 0);
            canvas.RotateDegrees(90);
            canvas.DrawBitmap(source, 0, 0);
            canvas.Flush();
        }
        using var encoded = rotated.Encode(SKEncodedImageFormat.Png, 100);

        var result = BarcodeProofreader.Scan(Convert.ToBase64String(encoded.ToArray()));

        Assert.Contains(result.Barcodes, barcode =>
            barcode.Format == "CODE_128" && barcode.Value == value);
    }

}