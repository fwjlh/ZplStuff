using System.Net;
using System.Net.Http.Headers;
using Xunit;
using ZplStuff.Web.Rendering;

namespace ZplStuff.Web.Tests;

public sealed class LocalZplRendererTests
{
    [Fact]
    public void Render_EmptySource_RejectsRequest()
    {
        var request = new RenderRequest("", 4, 6, 203);

        var exception = Assert.Throws<ArgumentException>(() => LocalZplRenderer.Render(request));

        Assert.Equal("Enter some ZPL before previewing.", exception.Message);
    }

    [Fact]
    public void Render_OverlongSource_RejectsRequest()
    {
        var request = new RenderRequest(new string('A', 1_000_001), 4, 6, 203);

        var exception = Assert.Throws<ArgumentException>(() => LocalZplRenderer.Render(request));

        Assert.Contains("1 MB", exception.Message);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(0.49)]
    [InlineData(12.01)]
    public void Render_InvalidWidth_RejectsRequest(double width)
    {
        var request = new RenderRequest("^XA^XZ", width, 6, 203);

        Assert.Contains("width", Assert.Throws<ArgumentException>(() => LocalZplRenderer.Render(request)).Message);
    }

    [Theory]
    [InlineData(double.PositiveInfinity)]
    [InlineData(0.49)]
    [InlineData(24.01)]
    public void Render_InvalidHeight_RejectsRequest(double height)
    {
        var request = new RenderRequest("^XA^XZ", 4, height, 203);

        Assert.Contains("height", Assert.Throws<ArgumentException>(() => LocalZplRenderer.Render(request)).Message);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(305)]
    public void Render_UnsupportedDpi_RejectsRequest(int dpi)
    {
        var request = new RenderRequest("^XA^XZ", 4, 6, dpi);

        Assert.Contains("resolution", Assert.Throws<ArgumentException>(() => LocalZplRenderer.Render(request)).Message);
    }

    [Fact]
    public void Render_ExcessivePixelArea_RejectsRequest()
    {
        var request = new RenderRequest("^XA^XZ", 12, 24, 600);

        Assert.Contains("excessively large", Assert.Throws<ArgumentException>(() => LocalZplRenderer.Render(request)).Message);
    }

    [Fact]
    public void Render_MoreThanTwentyLabels_RejectsRequest()
    {
        var zpl = string.Concat(Enumerable.Repeat("^XA^XZ", 21));
        var request = new RenderRequest(zpl, 4, 2, 203);

        Assert.Contains("20 labels", Assert.Throws<ArgumentException>(() => LocalZplRenderer.Render(request)).Message);
    }

    [Fact]
    public void Render_CombinedLabelPixelArea_RejectsRequest()
    {
        var zpl = string.Concat(Enumerable.Repeat("^XA^XZ", 13));
        var request = new RenderRequest(zpl, 4, 6, 203);

        Assert.Contains("combined image", Assert.Throws<ArgumentException>(() => LocalZplRenderer.Render(request)).Message);
    }

    [Fact]
    public void Render_MoreThanTwentyLabels_RejectsBeforeParsing()
    {
        var zpl = string.Concat(Enumerable.Repeat("^XA^XZ", 21));

        var exception = Assert.Throws<ArgumentException>(() =>
            LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, 203)));

        Assert.Contains("20 labels", exception.Message);
    }


    [Fact]
    public void Render_LabelStartTextInsideFieldData_DoesNotCountAsAdditionalLabels()
    {
        var zpl = "^XA^FO10,10^FD" + string.Concat(Enumerable.Repeat("^XA", 21)) + "^FS^XZ";

        var result = LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, 203));

        Assert.Single(result.ImagesBase64);
    }

    [Fact]
    public void Render_TwoCompleteLabels_ReturnsTwoPngImages()
    {
        var zpl = "^XA^FO20,20^A0N,30,30^FDONE^FS^XZ"
            + "^XA^FO20,20^A0N,30,30^FDTWO^FS^XZ";

        var result = LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, 203));

        Assert.Equal(2, result.ImagesBase64.Count);
        foreach (var encodedImage in result.ImagesBase64)
        {
            var image = Convert.FromBase64String(encodedImage);
            Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, image[..8]);
        }
    }

    [Fact]
    public void Render_HyphenIsNotSubstitutedWithEnDash()
    {
        const string hyphen = "^XA^FO20,20^A0N,30,30^FDA-B^FS^XZ";
        const string enDash = "^XA^FO20,20^A0N,30,30^FDA–B^FS^XZ";

        var hyphenResult = LocalZplRenderer.Render(new RenderRequest(hyphen, 4, 2, 203));
        var enDashResult = LocalZplRenderer.Render(new RenderRequest(enDash, 4, 2, 203));

        Assert.NotEqual(
            Assert.Single(enDashResult.ImagesBase64),
            Assert.Single(hyphenResult.ImagesBase64));
    }

    [Fact]
    public void Render_FieldDataContainingCommandPrefix_PreservesLiteralText()
    {
        const string literalPrefix = "^XA^FO20,20^A0N,30,30^FDHELLO ^XA WORLD^FS^XZ";
        const string explicitlyHexEncoded = "^XA^FO20,20^A0N,30,30^FH_^FDHELLO _5EXA WORLD^FS^XZ";

        var literalResult = LocalZplRenderer.Render(new RenderRequest(literalPrefix, 4, 2, 203));
        var encodedResult = LocalZplRenderer.Render(new RenderRequest(explicitlyHexEncoded, 4, 2, 203));

        Assert.Equal(
            Convert.FromBase64String(Assert.Single(encodedResult.ImagesBase64)),
            Convert.FromBase64String(Assert.Single(literalResult.ImagesBase64)));
    }

    [Fact]
    public void Render_FieldDataWithExistingHexIndicator_PreservesExistingEscapes()
    {
        const string mixedFieldData = "^XA^FO20,20^A0N,30,30^FH!^FDHELLO!5E^XA WORLD^FS^XZ";
        const string explicitlyEncoded = "^XA^FO20,20^A0N,30,30^FH!^FDHELLO!5E!5EXA WORLD^FS^XZ";

        var mixedResult = LocalZplRenderer.Render(new RenderRequest(mixedFieldData, 4, 2, 203));
        var encodedResult = LocalZplRenderer.Render(new RenderRequest(explicitlyEncoded, 4, 2, 203));

        Assert.Equal(
            Convert.FromBase64String(Assert.Single(encodedResult.ImagesBase64)),
            Convert.FromBase64String(Assert.Single(mixedResult.ImagesBase64)));
    }

    [Fact]
    public void Render_CustomControlPrefixCanUseTildeAsFieldHexIndicator()
    {
        const string source = "^CT!^XA^FO20,20^A0N,30,30^FH~^FDHELLO ^XA WORLD^FS^XZ";
        const string explicitlyEncoded = "^CT!^XA^FO20,20^A0N,30,30^FH~^FDHELLO ~5EXA WORLD^FS^XZ";

        var sourceResult = LocalZplRenderer.Render(new RenderRequest(source, 4, 2, 203));
        var encodedResult = LocalZplRenderer.Render(new RenderRequest(explicitlyEncoded, 4, 2, 203));

        Assert.Equal(
            Convert.FromBase64String(Assert.Single(encodedResult.ImagesBase64)),
            Convert.FromBase64String(Assert.Single(sourceResult.ImagesBase64)));
    }

    [Fact]
    public void Render_FieldHexIndicatorDoesNotLeakAcrossCommentSeparator()
    {
        const string source = "^XA^FH!^FXcomment^FS^FO20,20^A0N,30,30^FDHELLO ^XA WORLD^FS^XZ";
        const string expected = "^XA^FH!^FXcomment^FS^FO20,20^A0N,30,30^FH_^FDHELLO _5EXA WORLD^FS^XZ";

        var sourceResult = LocalZplRenderer.Render(new RenderRequest(source, 4, 2, 203));
        var expectedResult = LocalZplRenderer.Render(new RenderRequest(expected, 4, 2, 203));

        Assert.Equal(
            Convert.FromBase64String(Assert.Single(expectedResult.ImagesBase64)),
            Convert.FromBase64String(Assert.Single(sourceResult.ImagesBase64)));
    }

    [Fact]
    public void Render_CommentContainingCommandPrefix_DoesNotAlterLabel()
    {
        const string commented = "^XA^FO20,20^A0N,30,30^FDHELLO^FS^FX ignored ^XA marker^FS^FO20,60^A0N,30,30^FDWORLD^FS^XZ";
        const string plainComment = "^XA^FO20,20^A0N,30,30^FDHELLO^FS^FX ignored  marker^FS^FO20,60^A0N,30,30^FDWORLD^FS^XZ";

        var commentedResult = LocalZplRenderer.Render(new RenderRequest(commented, 4, 2, 203));
        var plainResult = LocalZplRenderer.Render(new RenderRequest(plainComment, 4, 2, 203));

        Assert.Equal(
            Convert.FromBase64String(Assert.Single(plainResult.ImagesBase64)),
            Convert.FromBase64String(Assert.Single(commentedResult.ImagesBase64)));
    }

    [Theory]
    [InlineData('B')]
    [InlineData('C')]
    public void Render_BinaryGraphicFormat_RejectsUnsupportedPayload(char format)
    {
        var zpl = $"^XA^FO0,0^GF{format},1,1,1,\u0001^FS^XZ";

        var exception = Assert.Throws<ArgumentException>(() =>
            LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, 203)));

        Assert.Contains("binary ^GF formats B/C", exception.Message);
    }

    [Fact]
    public void Render_UnterminatedFieldWithCommandPrefix_RejectsUnsafePayload()
    {
        const string zpl = "^XA^FO20,20^A0N,30,30^FDHELLO ^XA WORLD^XZ";

        var exception = Assert.Throws<ArgumentException>(() =>
            LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, 203)));

        Assert.Contains("unterminated field/comment", exception.Message);
    }

    [Fact]
    public void Render_NonByteCommandPrefixInsideFieldData_RejectsUnsafeEncoding()
    {
        var zpl = "^CC\u0100\u0100XA\u0100FO20,20\u0100A0N,30,30\u0100FD\u0100XA\u0100FS\u0100XZ";

        var exception = Assert.Throws<ArgumentException>(() =>
            LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, 203)));

        Assert.Contains("non-byte command/control prefixes", exception.Message);
    }

    [Fact]
    public void Render_ValidTextLabel_ReturnsPngImage()
    {
        var request = new RenderRequest("^XA^FO20,20^A0N,30,30^FDTEST^FS^XZ", 4, 2, 203);

        var result = LocalZplRenderer.Render(request);

        var image = Convert.FromBase64String(Assert.Single(result.ImagesBase64));
        Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, image[..8]);
    }
    [Fact]
    public void Render_PreCancelledRequest_StopsBeforeRendererWork()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() =>
            LocalZplRenderer.Render(new RenderRequest("^XA^XZ", 4, 2, 203), cancellation.Token));
    }

}
