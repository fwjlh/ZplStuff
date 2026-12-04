using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Configuration;
using Xunit;
using ZplStuff.Web.Printing;

namespace ZplStuff.Web.Tests;

public sealed class PrinterServiceBoundaryTests
{
    [Fact]
    public async Task IdentifyZebraAsync_RejectsResponseWithoutLineTerminator()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(port);
        var peerTask = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            var buffer = new byte[1];
            while (await stream.ReadAsync(buffer) > 0 && buffer[0] != (byte)'\n') { }
            await stream.WriteAsync(Encoding.ASCII.GetBytes("\"ZT411\""));
        });

        var result = await service.IdentifyZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("unexpected-response", result.Outcome);
        Assert.Null(result.ProductName);
        Assert.Contains("completing", result.Detail);
    }

    [Fact]
    public async Task IdentifyZebraAsync_RejectsBinaryResponseBytes()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(port);
        var peerTask = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            var buffer = new byte[1];
            while (await stream.ReadAsync(buffer) > 0 && buffer[0] != (byte)'\n') { }
            await stream.WriteAsync(new byte[] { (byte)'"', (byte)'Z', 0xff, (byte)'"', 13, 10 });
        });

        var result = await service.IdentifyZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("unexpected-response", result.Outcome);
        Assert.Null(result.ProductName);
        Assert.Contains("binary", result.Detail);
    }

    [Fact]
    public async Task GetProfilesAsync_IgnoresInvalidConfiguredHostsAndPorts()
    {
        var settings = new Dictionary<string, string?>
        {
            ["PrinterProfiles:Valid:Host"] = "printer.example.com",
            ["PrinterProfiles:Valid:Port"] = "9100",
            ["PrinterProfiles:UriHost:Host"] = "http://printer.example.com",
            ["PrinterProfiles:UriHost:Port"] = "9100",
            ["PrinterProfiles:SignedPort:Host"] = "printer.example.com",
            ["PrinterProfiles:SignedPort:Port"] = "+9100"
        };
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            using var store = new PrinterProfileStore(directory);
            var service = new PrinterService(
                new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), store);

            var profile = Assert.Single(await service.GetProfilesAsync(CancellationToken.None));

            Assert.Equal("Valid", profile.Name);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task GetProfilesAsync_LimitsConfiguredProfilesToFifty()
    {
        var settings = Enumerable.Range(0, 60).SelectMany(index => new[]
        {
            new KeyValuePair<string, string?>($"PrinterProfiles:Printer{index:D2}:Host", "printer.example.com"),
            new KeyValuePair<string, string?>($"PrinterProfiles:Printer{index:D2}:Port", "9100")
        }).ToDictionary(pair => pair.Key, pair => pair.Value);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            using var store = new PrinterProfileStore(directory);
            var service = new PrinterService(
                new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), store);

            var profiles = await service.GetProfilesAsync(CancellationToken.None);

            Assert.Equal(50, profiles.Count);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task InspectZebraAsync_RejectsUnterminatedIdentityResponse()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(port);
        var peerTask = Task.Run(async () =>
        {
            var responses = new[]
            {
                Encoding.ASCII.GetBytes("\"ZT411,V75.20.19Z,12,8192KB,Cutter\""),
                Encoding.ASCII.GetBytes("\"1,1,00000000,00000004,0,00000000,00000000\"\r\n")
            };
            foreach (var response in responses)
            {
                using var client = await listener.AcceptTcpClientAsync();
                await using var stream = client.GetStream();
                var buffer = new byte[1];
                while (await stream.ReadAsync(buffer) > 0 && buffer[0] != (byte)'\n') { }
                await stream.WriteAsync(response);
            }
        });

        var result = await service.InspectZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("inconclusive", result.Outcome);
        Assert.Null(result.Model);
        Assert.Contains("line terminator", result.Detail);
    }

    [Fact]
    public async Task InspectZebraAsync_RejectsBinarySystemStatusResponse()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(port);
        var peerTask = Task.Run(async () =>
        {
            var responses = new[]
            {
                Encoding.ASCII.GetBytes("\"ZT411,V75.20.19Z,12,8192KB,Cutter\"\r\n"),
                new byte[] { (byte)'"', (byte)'1', 0xff, (byte)'"', 13, 10 }
            };
            foreach (var response in responses)
            {
                using var client = await listener.AcceptTcpClientAsync();
                await using var stream = client.GetStream();
                var buffer = new byte[1];
                while (await stream.ReadAsync(buffer) > 0 && buffer[0] != (byte)'\n') { }
                await stream.WriteAsync(response);
            }
        });

        var result = await service.InspectZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("identified", result.Outcome);
        Assert.Equal("ZT411", result.Model);
        Assert.Contains("non-ASCII", result.Detail);
    }

    [Fact]
    public async Task InspectZebraAsync_RejectsUnterminatedSystemStatusResponse()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(port);
        var peerTask = Task.Run(async () =>
        {
            var responses = new[]
            {
                Encoding.ASCII.GetBytes("\"ZT411,V75.20.19Z,12,8192KB,Cutter\"\r\n"),
                Encoding.ASCII.GetBytes("\"1,1,00000000,00000004,0,00000000,00000000\"")
            };
            foreach (var response in responses)
            {
                using var client = await listener.AcceptTcpClientAsync();
                await using var stream = client.GetStream();
                var buffer = new byte[1];
                while (await stream.ReadAsync(buffer) > 0 && buffer[0] != (byte)'\n') { }
                await stream.WriteAsync(response);
            }
        });

        var result = await service.InspectZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("identified", result.Outcome);
        Assert.Equal("ZT411", result.Model);
        Assert.Contains("line terminator", result.Detail);
        Assert.Null(result.SystemStatusRaw);
    }

    [Fact]
    public async Task IdentifyZebraAsync_RejectsEmbeddedCarriageReturn()
    {
        var (service, peerTask) = StartIdentityPeer("\"ZT\r411\"\r\n");

        var result = await service.IdentifyZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("unexpected-response", result.Outcome);
        Assert.Null(result.ProductName);
    }

    [Fact]
    public async Task IdentifyZebraAsync_RejectsProductNameAboveOneHundredTwentyEightCharacters()
    {
        var (service, peerTask) = StartIdentityPeer("\"" + new string('A', 129) + "\"\r\n");

        var result = await service.IdentifyZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("unexpected-response", result.Outcome);
        Assert.Null(result.ProductName);
    }

    [Fact]
    public async Task InspectZebraAsync_RejectsUnquotedIdentity()
    {
        var (service, peerTask) = StartInspectionPeer(
            "ZT411,V75.20.19Z,12,8192KB,Cutter\r\n",
            "\"ZT411,V75.20.19Z,7,8192KB,Cutter\"\r\n");

        var result = await service.InspectZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("inconclusive", result.Outcome);
        Assert.Null(result.Model);
    }

    [Fact]
    public async Task InspectZebraAsync_RejectsUnsupportedPrintheadResolution()
    {
        var (service, peerTask) = StartInspectionPeer(
            "\"ZT411,V75.20.19Z,7,8192KB,Cutter\"\r\n",
            "\"1\",\"1\",\"00000000\",\"00000004\",\"0\",\"00000000\",\"00000000\"\r\n");

        var result = await service.InspectZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("inconclusive", result.Outcome);
        Assert.Null(result.Model);
        Assert.Null(result.PrintheadDotsPerMm);
    }

    [Fact]
    public async Task IdentifyZebraAsync_RejectsEmbeddedQuotesInProductName()
    {
        var (service, peerTask) = StartIdentityPeer("\"ZT\"411\"\r\n");

        var result = await service.IdentifyZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("unexpected-response", result.Outcome);
        Assert.Null(result.ProductName);
    }

    [Fact]
    public async Task InspectZebraAsync_DiscardsMalformedSystemStatusFields()
    {
        var (service, peerTask) = StartInspectionPeer(
            "\"ZT411,V75.20.19Z,12,8192KB,Cutter\"\r\n",
            "\"1\",\"1\",\"00000000\"\r\n");

        var result = await service.InspectZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("identified", result.Outcome);
        Assert.Null(result.SystemStatusRaw);
        Assert.Contains("seven-field", result.Detail);
    }

    [Fact]
    public async Task InspectZebraAsync_RejectsEmbeddedCarriageReturnInStatus()
    {
        var (service, peerTask) = StartInspectionPeer(
            "\"ZT411,V75.20.19Z,12,8192KB,Cutter\"\r\n",
            "\"1\",\"1\",\"00000000\",\"00000004\",\"0\",\"00000000\",\"00000000\rX\"\r\n");

        var result = await service.InspectZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("identified", result.Outcome);
        Assert.Null(result.SystemStatusRaw);
        Assert.Contains("non-ASCII", result.Detail);
    }

    private static (PrinterService Service, Task PeerTask) StartIdentityPeer(string response) =>
        StartPeer(new[] { response });

    private static (PrinterService Service, Task PeerTask) StartInspectionPeer(string identity, string status) =>
        StartPeer(new[] { identity, status });

    private static (PrinterService Service, Task PeerTask) StartPeer(string[] responses)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(port);
        var peerTask = Task.Run(async () =>
        {
            try
            {
                foreach (var response in responses)
                {
                    using var client = await listener.AcceptTcpClientAsync();
                    await using var stream = client.GetStream();
                    var command = new byte[1];
                    while (await stream.ReadAsync(command) > 0 && command[0] != (byte)'\n') { }
                    await stream.WriteAsync(Encoding.ASCII.GetBytes(response));
                }
            }
            finally
            {
                listener.Stop();
            }
        });
        return (service, peerTask);
    }

    private static PrinterService CreateService(int port)
    {
        var settings = new Dictionary<string, string?>
        {
            ["PrinterProfiles:Test:Host"] = "127.0.0.1",
            ["PrinterProfiles:Test:Port"] = port.ToString()
        };
        return new PrinterService(
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(),
            new PrinterProfileStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));
    }

}
