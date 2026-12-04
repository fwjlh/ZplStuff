using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;
using Xunit;
using ZplStuff.Web.Rendering;

namespace ZplStuff.Web.Tests;

public sealed class LabelaryPngStructureTests
{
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

    [Fact]
    public async Task Verify_PngPaletteAfterTransparency_RejectsResponse()
    {
        var png = CreatePng();
        png[25] = 2;
        WritePngChunkCrc(png, 8, 13);
        png = InsertPngChunk(png, "tRNS", [0, 0, 0, 0, 0, 0]);
        png = InsertPngChunk(png, "PLTE", [1, 2, 3]);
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
