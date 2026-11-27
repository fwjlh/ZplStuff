using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Configuration;
using Xunit;
using ZplStuff.Web.Printing;

namespace ZplStuff.Web.Tests;

public sealed class PrinterServiceTests
{
    [Fact]
    public async Task SendTestLabelAsync_SendsExactlyOneConfirmedLabel()
    {
        const string zpl = "^XA^FO10,10^FDTEST^FS^PQ1^XZ";
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(port);
        var receiveTask = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            using var received = new MemoryStream();
            await stream.CopyToAsync(received);
            return received.ToArray();
        });

        var result = await service.SendTestLabelAsync(
            new PrinterTestPrintRequest("Test", zpl, true), CancellationToken.None);
        var bytes = await receiveTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("Test", result.ProfileName);
        Assert.Equal(Encoding.UTF8.GetByteCount(zpl), result.BytesSent);
        Assert.Equal(Encoding.UTF8.GetBytes(zpl), bytes);
    }

    [Fact]
    public async Task SendTestLabelAsync_RequiresExplicitConfirmation()
    {
        var service = CreateService(9100);

        await Assert.ThrowsAsync<ArgumentException>(() => service.SendTestLabelAsync(
            new PrinterTestPrintRequest("Test", "^XA^XZ", false), CancellationToken.None));
    }

    [Fact]
    public async Task SendTestLabelAsync_RejectsUnresolvedTemplatePlaceholders()
    {
        var service = CreateService(9100);

        await Assert.ThrowsAsync<ArgumentException>(() => service.SendTestLabelAsync(
            new PrinterTestPrintRequest("Test", "^XA^FO10,10^FD{{OrderId}}^FS^XZ", true), CancellationToken.None));
    }

    [Fact]
    public async Task SendTestLabelAsync_RejectsMultipleLabels()
    {
        var service = CreateService(9100);

        await Assert.ThrowsAsync<ArgumentException>(() => service.SendTestLabelAsync(
            new PrinterTestPrintRequest("Test", "^XA^XZ^XA^XZ", true), CancellationToken.None));
    }

    [Fact]
    public async Task SendTestLabelAsync_RejectsPrintQuantityAboveOne()
    {
        var service = CreateService(9100);

        await Assert.ThrowsAsync<ArgumentException>(() => service.SendTestLabelAsync(
            new PrinterTestPrintRequest("Test", "^XA^PQ2^XZ", true), CancellationToken.None));
    }

    [Theory]
    [InlineData("^XA^PQ^XZ")]
    [InlineData("^XA^PQ1.5^XZ")]
    [InlineData("^XA^PQ1^PQ1^XZ")]
    public async Task SendTestLabelAsync_RejectsMalformedPrintQuantity(string zpl)
    {
        var service = CreateService(9100);

        await Assert.ThrowsAsync<ArgumentException>(() => service.SendTestLabelAsync(
            new PrinterTestPrintRequest("Test", zpl, true), CancellationToken.None));
    }

    [Fact]
    public async Task SendTestLabelAsync_RejectsUnconfiguredProfile()
    {
        var service = CreateService(9100);

        await Assert.ThrowsAsync<ArgumentException>(() => service.SendTestLabelAsync(
            new PrinterTestPrintRequest("Missing", "^XA^XZ", true), CancellationToken.None));
    }

    [Fact]
    public void GetProfiles_ReturnsNamesWithoutNetworkAddresses()
    {
        var service = CreateService(9100);

        var profile = Assert.Single(service.GetProfiles());

        Assert.Equal("Test", profile);
    }

    private static PrinterService CreateService(int port)
    {
        var settings = new Dictionary<string, string?>
        {
            ["PrinterProfiles:Test:Host"] = "127.0.0.1",
            ["PrinterProfiles:Test:Port"] = port.ToString()
        };
        return new PrinterService(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
    }
}
