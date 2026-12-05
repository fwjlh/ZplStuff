using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Configuration;
using Xunit;
using ZplStuff.Web.Printing;

namespace ZplStuff.Web.Tests;

public sealed class PrinterTestPrintSafetyTests
{
    [Theory]
    [InlineData("DF")]
    [InlineData("DG")]
    [InlineData("DS")]
    [InlineData("DT")]
    [InlineData("DU")]
    [InlineData("DY")]
    [InlineData("EG")]
    [InlineData("ID")]
    [InlineData("IS")]
    [InlineData("JB")]
    [InlineData("JU")]
    [InlineData("JA")]
    [InlineData("JC")]
    [InlineData("JR")]
    [InlineData("JX")]
    [InlineData("PP")]
    [InlineData("PS")]
    [InlineData("WC")]
    [InlineData("WD")]
    [InlineData("WL")]
    [InlineData("SD")]
    [InlineData("HS")]
    public async Task SendTestLabelAsync_RejectsPrinterControlAndPersistentCommands(string code)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var settings = new Dictionary<string, string?>
        {
            ["PrinterProfiles:Test:Host"] = "127.0.0.1",
            ["PrinterProfiles:Test:Port"] = port.ToString(System.Globalization.CultureInfo.InvariantCulture)
        };
        using var store = new PrinterProfileStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        var service = new PrinterService(
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), store);
        var isControlCommand = code is "JA" or "JC" or "JR" or "JX" or "PP" or "PS" or "WC" or "WD" or "WL" or "SD" or "HS";
        var introducer = isControlCommand ? "~" : "^";
        var zpl = "^XA" + introducer + code + "^XZ";

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            service.SendTestLabelAsync(new PrinterTestPrintRequest("Test", zpl, true), CancellationToken.None));

        Assert.Contains("printer-control", exception.Message);
        Assert.False(listener.Pending());
    }

    [Fact]
    public async Task SendTestLabelAsync_AllowsCommandLikeTextInsideFieldPayload()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var settings = new Dictionary<string, string?>
        {
            ["PrinterProfiles:Test:Host"] = "127.0.0.1",
            ["PrinterProfiles:Test:Port"] = port.ToString(System.Globalization.CultureInfo.InvariantCulture)
        };
        using var store = new PrinterProfileStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        var service = new PrinterService(
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), store);

        const string zpl = "^XA^FD^DF ^ID ~JA^FS^XZ";
        var receivedTask = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            using var received = new MemoryStream();
            await stream.CopyToAsync(received);
            return Encoding.UTF8.GetString(received.ToArray());
        });

        await service.SendTestLabelAsync(
            new PrinterTestPrintRequest("Test", zpl, true),
            CancellationToken.None);
        var receivedZpl = await receivedTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal(zpl, receivedZpl);
    }
}
