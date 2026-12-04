using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Xunit;
using ZplStuff.Web.Rendering;

namespace ZplStuff.Web.Tests;

public sealed class LabelaryPngOrderingTests
{
    private const string ValidPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==";

    [Fact]
    public async Task Verify_EmptyIdatStillStartsTheImageDataSequence()
    {
        var png = InsertAfter(DecodePng(), "IHDR", CreateChunk("IDAT", []));
        png = InsertAfter(png, "IDAT", CreateChunk("tEXt", []));

        await AssertRejected(png);
    }

    [Fact]
    public async Task Verify_PaletteAfterEmptyIdatIsRejected()
    {
        var png = SetColourType(DecodePng(), 2);
        png = InsertAfter(png, "IHDR", CreateChunk("IDAT", []));
        png = InsertAfter(png, "IDAT", CreateChunk("PLTE", [1, 2, 3]));

        await AssertRejected(png);
    }

    [Fact]
    public async Task Verify_TransparencyAfterEmptyIdatIsRejected()
    {
        var png = SetColourType(DecodePng(), 2);
        png = InsertAfter(png, "IHDR", CreateChunk("IDAT", []));
        png = InsertAfter(png, "IDAT", CreateChunk("tRNS", [0, 0, 0, 0, 0, 0]));

        await AssertRejected(png);
    }

    [Fact]
    public async Task Verify_IndexedImageRequiresPaletteBeforeEvenAnEmptyIdat()
    {
        var png = SetColourType(DecodePng(), 3);
        png = InsertAfter(png, "IHDR", CreateChunk("IDAT", []));

        await AssertRejected(png);
    }

    [Fact]
    public async Task Verify_PngWithMoreThanFourThousandNinetySixChunksIsRejected()
    {
        var png = DecodePng();
        using var output = new MemoryStream();
        output.Write(png, 0, 33);
        var ancillary = CreateChunk("tEXt", []);
        for (var index = 0; index < 4_095; index++)
            output.Write(ancillary);
        output.Write(png, 33, png.Length - 33);

        await AssertRejected(output.ToArray());
    }

    [Theory]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.Accepted)]
    [InlineData(HttpStatusCode.PartialContent)]
    [InlineData(HttpStatusCode.Redirect)]
    public async Task Verify_RejectsEveryStatusOtherThanOk(HttpStatusCode statusCode)
    {
        using var client = CreateClient(statusCode, DecodePng());

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(
                client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    [Fact]
    public async Task Verify_RejectsLabelCountAboveTheMaximumPageIndex()
    {
        using var client = new HttpClient(new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = CreatePngContent(DecodePng())
            };
            response.Headers.Add("X-Total-Count", "101");
            return response;
        }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(
                client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    [Fact]
    public async Task Verify_NullClientIsRejectedAsArgumentError()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            LabelaryVerifier.VerifyAsync(
                null!, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    [Fact]
    public async Task Verify_NullRequestIsRejectedAsArgumentError()
    {
        using var client = CreateClient(HttpStatusCode.OK, DecodePng());

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            LabelaryVerifier.VerifyAsync(client, null!, CancellationToken.None));
    }

    private static byte[] DecodePng() => Convert.FromBase64String(ValidPng);

    private static byte[] SetColourType(byte[] png, byte colourType)
    {
        png[25] = colourType;
        WriteCrc(png, 8, 13);
        return png;
    }

    private static byte[] InsertAfter(byte[] png, string afterType, byte[] chunk)
    {
        var offset = 8;
        while (offset <= png.Length - 12)
        {
            var length = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset, 4));
            var type = Encoding.ASCII.GetString(png, offset + 4, 4);
            offset += length + 12;
            if (!string.Equals(type, afterType, StringComparison.Ordinal))
                continue;

            var result = new byte[png.Length + chunk.Length];
            png.AsSpan(0, offset).CopyTo(result);
            chunk.CopyTo(result, offset);
            png.AsSpan(offset).CopyTo(result.AsSpan(offset + chunk.Length));
            return result;
        }

        throw new InvalidOperationException("The requested PNG chunk was not found.");
    }

    private static byte[] CreateChunk(string type, byte[] data)
    {
        var chunk = new byte[data.Length + 12];
        BinaryPrimitives.WriteUInt32BigEndian(chunk, (uint)data.Length);
        Encoding.ASCII.GetBytes(type).CopyTo(chunk, 4);
        data.CopyTo(chunk, 8);
        WriteCrc(chunk, 0, data.Length);
        return chunk;
    }

    private static void WriteCrc(byte[] png, int offset, int dataLength)
    {
        var crc = uint.MaxValue;
        for (var index = offset + 4; index < offset + 8 + dataLength; index++)
        {
            crc ^= png[index];
            for (var bit = 0; bit < 8; bit++)
                crc = (crc & 1) == 1 ? 0xedb88320 ^ (crc >> 1) : crc >> 1;
        }

        BinaryPrimitives.WriteUInt32BigEndian(
            png.AsSpan(offset + 8 + dataLength, 4), crc ^ uint.MaxValue);
    }

    private static async Task AssertRejected(byte[] png)
    {
        using var client = CreateClient(HttpStatusCode.OK, png);
        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(
                client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    private static HttpClient CreateClient(HttpStatusCode statusCode, byte[] png) =>
        new(new StubHandler(_ => new HttpResponseMessage(statusCode)
        {
            Content = CreatePngContent(png)
        }));

    private static ByteArrayContent CreatePngContent(byte[] png)
    {
        var content = new ByteArrayContent(png);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return content;
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
