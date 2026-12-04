using System.Buffers.Binary;\nusing System.Net;
using System.Net.Http.Headers;
using Xunit;
using ZplStuff.Web.Rendering;

namespace ZplStuff.Web.Tests;

public sealed class LabelaryVerifierTests
{
    [Fact]
    public async Task Verify_ValidRequest_PostsZplAndReturnsRemotePng()
    {
        const string zpl = "^XA^FO20,20^A0N,30,30^FDVERIFY^FS^XZ";
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==");
        HttpMethod? method = null;
        string? address = null;
        string? body = null;
        string? contentType = null;
        var handler = new StubHttpMessageHandler(async (request, cancellationToken) =>
        {
            method = request.Method;
            address = request.RequestUri?.ToString();
            body = await request.Content!.ReadAsStringAsync(cancellationToken);
            contentType = request.Content.Headers.ContentType?.MediaType;
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(png)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            response.Headers.Add("X-Total-Count", "2");
            return response;
        });
        using var client = new HttpClient(handler);

        var result = await LabelaryVerifier.VerifyAsync(
            client, new RenderRequest(zpl, 4, 6, 203), CancellationToken.None);

        Assert.Equal(HttpMethod.Post, method);
        Assert.Contains("/8dpmm/labels/4x6/0", address ?? string.Empty);
        Assert.Equal(zpl, body);
        Assert.Equal("application/x-www-form-urlencoded", contentType);
        Assert.Equal(2, result.LabelCount);
        Assert.Equal(png, Convert.FromBase64String(result.ImageBase64));
    }

    [Fact]
    public async Task Verify_HttpErrorDoesNotExposeRemoteBody()
    {
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent("sensitive remote details")
            })));

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));

        Assert.DoesNotContain("sensitive", exception.Message);
    }

    [Fact]
    public async Task Verify_NonPngContentType_RejectsResponse()
    {
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("not an image") };
            return Task.FromResult(response);
        }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    [Fact]
    public async Task Verify_InvalidPngSignature_RejectsResponse()
    {
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(new byte[8])
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return Task.FromResult(response);
        }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }


    [Fact]
    public async Task Verify_PngSignatureWithoutCompleteChunks_RejectsResponse()
    {
        var truncatedPng = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(truncatedPng)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return Task.FromResult(response);
        }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }


    [Fact]
    public async Task Verify_PngPixelAreaAboveLimit_RejectsResponse()
    {
        var oversizedPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==");
        BinaryPrimitives.WriteUInt32BigEndian(oversizedPng.AsSpan(16, 4), 4_000);
        BinaryPrimitives.WriteUInt32BigEndian(oversizedPng.AsSpan(20, 4), 4_000);
        WritePngChunkCrc(oversizedPng, 8, 13);
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(oversizedPng)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return Task.FromResult(response);
        }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    [Fact]
    public async Task Verify_ExcessiveRequestedPixelArea_RejectsBeforeNetwork()
    {
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
            throw new InvalidOperationException("The network must not be called.")));

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            LabelaryVerifier.VerifyAsync(
                client, new RenderRequest("^XA^XZ", 12, 12, 600), CancellationToken.None));

        Assert.Contains("excessively large", exception.Message);
    }

    [Fact]
    public async Task Verify_PngInvalidHeaderEncoding_RejectsResponse()
    {
        var malformedPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==");
        malformedPng[26] = 1;
        WritePngChunkCrc(malformedPng, 8, 13);
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(malformedPng)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return Task.FromResult(response);
        }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    [Fact]
    public async Task Verify_PngDuplicateHeaderChunk_RejectsResponse()
    {
        var validPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==");
        var duplicateHeader = validPng[8..33];
        var malformedPng = new byte[validPng.Length + duplicateHeader.Length];
        validPng[..33].CopyTo(malformedPng, 0);
        duplicateHeader.CopyTo(malformedPng, 33);
        validPng[33..].CopyTo(malformedPng, 58);
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(malformedPng)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return Task.FromResult(response);
        }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    [Fact]
    public async Task Verify_PngWithoutImageData_RejectsResponse()
    {
        var pngWithoutImageData = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAAAElFTkSuQmCC");
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(pngWithoutImageData)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return Task.FromResult(response);
        }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    [Fact]
    public async Task Verify_PngMissingTerminalEndChunk_RejectsResponse()
    {
        var pngWithoutEnd = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==");
        pngWithoutEnd = pngWithoutEnd[..^12];
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(pngWithoutEnd)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return Task.FromResult(response);
        }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }



    [Fact]
    public async Task Verify_PngChunkWithInvalidCrc_RejectsResponse()
    {
        var malformedPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==");
        malformedPng[malformedPng.Length - 17] ^= 0xff;
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(malformedPng)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return Task.FromResult(response);
        }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    [Fact]
    public async Task Verify_PngChunkLengthBeyondResponse_RejectsResponse()
    {
        var malformedPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==");
        malformedPng[8] = 0x7f;
        malformedPng[9] = 0xff;
        malformedPng[10] = 0xff;
        malformedPng[11] = 0xff;
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(malformedPng)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return Task.FromResult(response);
        }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    [Fact]
    public async Task Verify_CancelledRequest_PropagatesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        using var client = new HttpClient(new StubHttpMessageHandler((_, token) =>
            Task.FromCanceled<HttpResponseMessage>(token)));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            LabelaryVerifier.VerifyAsync(
                client, new RenderRequest("^XA^XZ", 4, 6, 203), cancellation.Token));
    }

    [Fact]
    public async Task Verify_ResponseAboveTwentyMegabytes_RejectsBeforeReading()
    {
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(new byte[20_000_001])
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return Task.FromResult(response);
        }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("not-a-number")]
    [InlineData("2,3")]
    public async Task Verify_InvalidLabelCountHeader_RejectsResponse(string labelCount)
    {
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==");
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(png) };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            response.Headers.Add("X-Total-Count", labelCount);
            return Task.FromResult(response);
        }));
        await Assert.ThrowsAsync<HttpRequestException>(() => LabelaryVerifier.VerifyAsync(
            client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    [Fact]
    public async Task Verify_DuplicateLabelCountHeaders_RejectsResponse()
    {
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==");
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(png) };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            response.Headers.Add("X-Total-Count", new[] { "2", "3" });
            return Task.FromResult(response);
        }));
        await Assert.ThrowsAsync<HttpRequestException>(() => LabelaryVerifier.VerifyAsync(
            client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    [Fact]
    public async Task Verify_MissingLabelCountHeader_DefaultsToOne()
    {
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==");
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(png)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return Task.FromResult(response);
        }));

        var result = await LabelaryVerifier.VerifyAsync(
            client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None);

        Assert.Equal(1, result.LabelCount);
    }

    [Fact]
    public async Task Verify_HeightAboveLabelaryLimit_RejectsBeforeNetwork()
    {
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
            throw new InvalidOperationException("The network must not be called.")));

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            LabelaryVerifier.VerifyAsync(
                client, new RenderRequest("^XA^XZ", 4, 16, 203), CancellationToken.None));

        Assert.Contains("height", exception.Message);
    }


    [Theory]
    [InlineData(0, "/labels/4x6/0")]
    [InlineData(1, "/labels/4x6/1")]
    [InlineData(9, "/labels/4x6/9")]
    public async Task Verify_LabelIndexRequestsTheSelectedLabel(int labelIndex, string expectedPath)
    {
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==");
        string? address = null;
        using var client = new HttpClient(new StubHttpMessageHandler((request, _) =>
        {
            address = request.RequestUri?.ToString();
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(png) };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            response.Headers.Add("X-Total-Count", "10");
            return Task.FromResult(response);
        }));

        var result = await LabelaryVerifier.VerifyAsync(
            client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None, labelIndex);

        Assert.Contains(expectedPath, address ?? string.Empty);
        Assert.Equal(10, result.LabelCount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(100)]
    public async Task Verify_InvalidLabelIndexRejectsBeforeNetwork(int labelIndex)
    {
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
            throw new InvalidOperationException("The network must not be called.")));

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            LabelaryVerifier.VerifyAsync(
                client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None, labelIndex));

        Assert.Contains("index", exception.Message);
    }

    [Fact]
    public async Task Verify_PngUnknownCriticalChunk_RejectsResponse()
    {
        var png = InsertPngChunk(CreatePng(), "ABCD", []);
        await AssertRejectedPng(png);
    }

    [Fact]
    public async Task Verify_PngInvalidChunkType_RejectsResponse()
    {
        var png = InsertPngChunk(CreatePng(), "A1CD", []);
        await AssertRejectedPng(png);
    }

    [Fact]
    public async Task Verify_PngReservedChunkTypeBit_RejectsResponse()
    {
        var png = InsertPngChunk(CreatePng(), "ABcD", []);
        await AssertRejectedPng(png);
    }

    [Fact]
    public async Task Verify_PngIndexedColourWithoutPalette_RejectsResponse()
    {
        var png = CreatePng();
        png[25] = 3;
        png[24] = 8;
        WritePngChunkCrc(png, 8, 13);
        await AssertRejectedPng(png);
    }

    [Fact]
    public async Task Verify_PngPaletteWithInvalidLength_RejectsResponse()
    {
        var png = CreatePng();
        png[25] = 3;
        png[24] = 2;
        WritePngChunkCrc(png, 8, 13);
        png = InsertPngChunk(png, "PLTE", [1, 2, 3, 4]);
        await AssertRejectedPng(png);
    }

    [Fact]
    public async Task Verify_PngDuplicatePalette_RejectsResponse()
    {
        var png = CreatePng();
        png[25] = 3;
        png[24] = 1;
        WritePngChunkCrc(png, 8, 13);
        png = InsertPngChunk(png, "PLTE", [1, 2, 3]);
        png = InsertPngChunk(png, "PLTE", [4, 5, 6]);
        await AssertRejectedPng(png);
    }

    [Fact]
    public async Task Verify_PngPaletteAfterImageData_RejectsResponse()
    {
        var png = CreatePng();
        png[25] = 3;
        png[24] = 1;
        WritePngChunkCrc(png, 8, 13);
        png = InsertPngChunk(png, "PLTE", [1, 2, 3], afterImageData: true);
        await AssertRejectedPng(png);
    }

    [Fact]
    public async Task Verify_PngPaletteForbiddenForGrayscale_RejectsResponse()
    {
        var png = CreatePng();
        png[25] = 0;
        WritePngChunkCrc(png, 8, 13);
        png = InsertPngChunk(png, "PLTE", [1, 2, 3]);
        await AssertRejectedPng(png);
    }

    [Fact]
    public async Task Verify_PngPaletteTransparencyBeforePalette_RejectsResponse()
    {
        var png = CreatePng();
        png[25] = 3;
        png[24] = 1;
        WritePngChunkCrc(png, 8, 13);
        png = InsertPngChunk(png, "tRNS", [0]);
        await AssertRejectedPng(png);
    }

    [Fact]
    public async Task Verify_PngTransparencyChunkAfterImageData_RejectsResponse()
    {
        var png = CreatePng();
        png[25] = 0;
        WritePngChunkCrc(png, 8, 13);
        png = InsertPngChunk(png, "tRNS", [0, 0], afterImageData: true);
        await AssertRejectedPng(png);
    }

    private static byte[] CreatePng() =>
        Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==");

    private static byte[] InsertPngChunk(
        byte[] png,
        string chunkType,
        byte[] data,
        bool afterImageData = false)
    {
        var insertionOffset = afterImageData ? png.Length - 12 : 33;
        var chunk = new byte[data.Length + 12];
        BinaryPrimitives.WriteUInt32BigEndian(chunk, (uint)data.Length);
        System.Text.Encoding.ASCII.GetBytes(chunkType).CopyTo(chunk, 4);
        data.CopyTo(chunk, 8);
        WritePngChunkCrc(chunk, 0, data.Length);
        var result = new byte[png.Length + chunk.Length];
        png.AsSpan(0, insertionOffset).CopyTo(result);
        chunk.CopyTo(result, insertionOffset);
        png.AsSpan(insertionOffset).CopyTo(result.AsSpan(insertionOffset + chunk.Length));
        return result;
    }

    private static async Task AssertRejectedPng(byte[] png)
    {
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(png)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return Task.FromResult(response);
        }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            LabelaryVerifier.VerifyAsync(client, new RenderRequest("^XA^XZ", 4, 6, 203), CancellationToken.None));
    }

    private static void WritePngChunkCrc(byte[] png, int chunkOffset, int dataLength)
    {
        var crc = uint.MaxValue;
        for (var index = chunkOffset + 4; index < chunkOffset + 8 + dataLength; index++)
        {
            crc ^= png[index];
            for (var bit = 0; bit < 8; bit++)
                crc = (crc & 1) == 1 ? 0xedb88320 ^ (crc >> 1) : crc >> 1;
        }

        BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(chunkOffset + 8 + dataLength, 4), crc ^ uint.MaxValue);
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => send(request, cancellationToken);
    }
}
