using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Configuration;
using System.IO;
using Xunit;
using ZplStuff.Web.Printing;

namespace ZplStuff.Web.Tests;

public sealed class PrinterServiceTests
{
    [Fact]
    public async Task TestConnectionAsync_ConnectsWithoutSendingPrinterData()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(port);
        var acceptTask = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            var buffer = new byte[1];
            return await stream.ReadAsync(buffer);
        });

        var result = await service.TestConnectionAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        var receivedBytes = await acceptTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("Test", result.ProfileName);
        Assert.Equal("127.0.0.1", result.Host);
        Assert.Equal(port, result.Port);
        Assert.Equal(0, receivedBytes);
    }
    [Fact]
    public async Task IdentifyZebraAsync_SendsReadOnlyProductNameQueryAndParsesResponse()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(port);
        var peerTask = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            using var received = new MemoryStream();
            var buffer = new byte[1];
            while (await stream.ReadAsync(buffer) > 0)
            {
                received.WriteByte(buffer[0]);
                if (buffer[0] == (byte)'\n')
                    break;
            }
            await stream.WriteAsync(Encoding.ASCII.GetBytes("\"ZT411\"\r\n"));
            return Encoding.ASCII.GetString(received.ToArray());
        });

        var result = await service.IdentifyZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        var command = await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("! U1 getvar \"device.product_name\"\r\n", command);
        Assert.Equal("identified", result.Outcome);
        Assert.Equal("ZT411", result.ProductName);
    }

    [Fact]
    public async Task IdentifyZebraAsync_ReportsUnsupportedSettingWithoutGuessingDevice()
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
            await stream.WriteAsync(Encoding.ASCII.GetBytes("\"?\"\r\n"));
        });

        var result = await service.IdentifyZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("unsupported", result.Outcome);
        Assert.Null(result.ProductName);
    }

    [Fact]
    public async Task IdentifyZebraAsync_ReportsNoResponseWhenPeerClosesConnection()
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
        });

        var result = await service.IdentifyZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("no-response", result.Outcome);
        Assert.Null(result.ProductName);
    }
    [Fact]
    public async Task IdentifyZebraAsync_RejectsOversizedResponseWithoutTruncatingIdentity()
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
            await stream.WriteAsync(Encoding.ASCII.GetBytes("\"" + new string('A', 600) + "\"\r\n"));
        });

        var result = await service.IdentifyZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("unexpected-response", result.Outcome);
        Assert.Null(result.ProductName);
    }
    [Fact]
    public async Task InspectZebraAsync_QueriesModelFirmwareAndSystemStatusWithoutPrinting()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(port);
        var peerTask = Task.Run(async () =>
        {
            var commands = new List<string>();
            foreach (var response in new[]
            {
                "\"ZT411,V75.20.19Z,12,8192KB,Cutter\"\r\n",
                "\"1\",\"1\",\"00000000\",\"00000004\",\"0\",\"00000000\",\"00000000\"\r\n"
            })
            {
                using var client = await listener.AcceptTcpClientAsync();
                await using var stream = client.GetStream();
                using var received = new MemoryStream();
                var buffer = new byte[1];
                while (await stream.ReadAsync(buffer) > 0)
                {
                    received.WriteByte(buffer[0]);
                    if (buffer[0] == (byte)'\n') break;
                }
                commands.Add(Encoding.ASCII.GetString(received.ToArray()));
                await stream.WriteAsync(Encoding.ASCII.GetBytes(response));
            }
            return commands;
        });

        var result = await service.InspectZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        var commands = await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal(new[]
        {
            "! U1 getvar \"device.host_identification\"\r\n",
            "! U1 getvar \"zpl.system_status\"\r\n"
        }, commands);
        Assert.Equal("identified", result.Outcome);
        Assert.Equal("ZT411", result.Model);
        Assert.Equal("V75.20.19Z", result.Firmware);
        Assert.Equal("12", result.PrintheadDotsPerMm);
        Assert.Equal("8192KB", result.Memory);
        Assert.Equal("Cutter", result.Options);
        Assert.Equal("\"1\",\"1\",\"00000000\",\"00000004\",\"0\",\"00000000\",\"00000000\"", result.SystemStatusRaw);
    }

    [Fact]
    public async Task InspectZebraAsync_ContinuesToStatusWhenIdentityQueryTimesOut()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(port);
        var peerTask = Task.Run(async () =>
        {
            using (var silentClient = await listener.AcceptTcpClientAsync())
            {
                await using var stream = silentClient.GetStream();
                var buffer = new byte[1];
                while (await stream.ReadAsync(buffer) > 0 && buffer[0] != (byte)'\n') { }
                await Task.Delay(TimeSpan.FromMilliseconds(2300));
            }

            using var statusClient = await listener.AcceptTcpClientAsync();
            await using var statusStream = statusClient.GetStream();
            var statusBuffer = new byte[1];
            while (await statusStream.ReadAsync(statusBuffer) > 0 && statusBuffer[0] != (byte)'\n') { }
            await statusStream.WriteAsync(Encoding.ASCII.GetBytes("\"0,0,00000000,00000000,0,00000000,00000000\"\r\n"));
        });

        var result = await service.InspectZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(4));

        Assert.Equal("inconclusive", result.Outcome);
        Assert.Null(result.Model);
        Assert.NotNull(result.SystemStatusRaw);
    }

    [Fact]
    public async Task InspectZebraAsync_ReportsUnsupportedAndMalformedDetailsWithoutGuessing()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(port);
        var peerTask = Task.Run(async () =>
        {
            foreach (var response in new[] { "\"?\"\r\n", "\"?\"\r\n" })
            {
                using var client = await listener.AcceptTcpClientAsync();
                await using var stream = client.GetStream();
                var buffer = new byte[1];
                while (await stream.ReadAsync(buffer) > 0 && buffer[0] != (byte)'\n') { }
                await stream.WriteAsync(Encoding.ASCII.GetBytes(response));
            }
        });

        var result = await service.InspectZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("unsupported", result.Outcome);
        Assert.Null(result.Model);
        Assert.Null(result.Firmware);
        Assert.Equal("\"?\"", result.SystemStatusRaw);
        Assert.Contains("does not expose", result.Detail);
    }

    [Fact]
    public async Task InspectZebraAsync_RejectsOversizedIdentityResponse()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(port);
        var peerTask = Task.Run(async () =>
        {
            foreach (var response in new[]
            {
                "\"" + new string('A', 600) + "\"\r\n",
                "\"0,0,00000000,00000000,0,00000000,00000000\"\r\n"
            })
            {
                using var client = await listener.AcceptTcpClientAsync();
                await using var stream = client.GetStream();
                var buffer = new byte[1];
                while (await stream.ReadAsync(buffer) > 0 && buffer[0] != (byte)'\n') { }
                await stream.WriteAsync(Encoding.ASCII.GetBytes(response));
            }
        });

        var result = await service.InspectZebraAsync(
            new PrinterConnectionTestRequest("Test"), CancellationToken.None);
        await peerTask.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("unexpected-response", result.Outcome);
        Assert.Null(result.Model);
    }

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
    public async Task GetProfiles_SavedProfileOverridesEnvironmentProfile()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            using var store = new PrinterProfileStore(directory);
            await store.SaveAsync(
                new PrinterProfileSaveRequest("Test", "printer.example.com", 9200),
                CancellationToken.None);
            var settings = new Dictionary<string, string?>
            {
                ["PrinterProfiles:Test:Host"] = "127.0.0.1",
                ["PrinterProfiles:Test:Port"] = "9100"
            };
            var service = new PrinterService(
                new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), store);

            var profile = Assert.Single(await service.GetProfilesAsync(CancellationToken.None));

            Assert.Equal("printer.example.com", profile.Host);
            Assert.Equal(9200, profile.Port);
            Assert.True(profile.IsSaved);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SendTestLabelAsync_UsesSavedPrinterProfile()
    {
        const string zpl = "^XA^FO10,10^FDSTORED^FS^XZ";
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        try
        {
            using var store = new PrinterProfileStore(directory);
            await store.SaveAsync(
                new PrinterProfileSaveRequest("SavedPrinter", "127.0.0.1", port),
                CancellationToken.None);
            var service = new PrinterService(new ConfigurationBuilder().Build(), store);
            var receiveTask = Task.Run(async () =>
            {
                using var client = await listener.AcceptTcpClientAsync();
                await using var stream = client.GetStream();
                using var received = new MemoryStream();
                await stream.CopyToAsync(received);
                return received.ToArray();
            });

            var result = await service.SendTestLabelAsync(
                new PrinterTestPrintRequest("SavedPrinter", zpl, true), CancellationToken.None);
            var bytes = await receiveTask.WaitAsync(TimeSpan.FromSeconds(3));

            Assert.Equal("SavedPrinter", result.ProfileName);
            Assert.Equal(Encoding.UTF8.GetBytes(zpl), bytes);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
    }

    [Theory]
    [InlineData("^XA^FO10,10^FDThis data says ^PQ9 and ^XA but is not a command^FS^XZ")]
    [InlineData("^CC! !XA!FO10,10!FDCustom prefix!FS!XZ")]
    public async Task SendTestLabelAsync_UsesParsedCommandsNotCommandLikeFieldText(string zpl)
    {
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
    public async Task GetProfiles_ReturnsConfiguredProfileDetails()
    {
        var service = CreateService(9100);

        var profile = Assert.Single(await service.GetProfilesAsync(CancellationToken.None));

        Assert.Equal("Test", profile.Name);
        Assert.Equal("127.0.0.1", profile.Host);
        Assert.Equal(9100, profile.Port);
        Assert.False(profile.IsSaved);
    }

    [Fact]
    public async Task GetProfiles_IncludesSavedProfiles()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            using var store = new PrinterProfileStore(directory);
            await store.SaveAsync(
                new PrinterProfileSaveRequest("Warehouse", "printer.example.com", 9100),
                CancellationToken.None);
            var configuration = new ConfigurationBuilder().Build();
            var service = new PrinterService(configuration, store);

            var profile = Assert.Single(await service.GetProfilesAsync(CancellationToken.None));

            Assert.Equal("Warehouse", profile.Name);
            Assert.True(profile.IsSaved);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
    }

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
            while (await stream.ReadAsync(buffer) > 0 && buffer[0] != (byte)'\\n') { }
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
            while (await stream.ReadAsync(buffer) > 0 && buffer[0] != (byte)'\\n') { }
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
