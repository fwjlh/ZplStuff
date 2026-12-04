using Xunit;
using ZplStuff.Web.Printing;

namespace ZplStuff.Web.Tests;

public sealed class PrinterProfileStoreTests
{
    [Fact]
    public async Task SaveAndList_PersistsPrinterProfile()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new PrinterProfileStore(directory);
            await store.SaveAsync(
                new PrinterProfileSaveRequest("Warehouse", "printer.example.com", 9100),
                CancellationToken.None);

            var profile = Assert.Single(await store.ListAsync(CancellationToken.None));

            Assert.Equal("Warehouse", profile.Name);
            Assert.Equal("printer.example.com", profile.Host);
            Assert.Equal(9100, profile.Port);
            Assert.True(profile.IsSaved);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveAsync_UpdatesExistingNameIgnoringCase()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new PrinterProfileStore(directory);
            await store.SaveAsync(
                new PrinterProfileSaveRequest("Warehouse", "printer-a.example.com", 9100),
                CancellationToken.None);
            await store.SaveAsync(
                new PrinterProfileSaveRequest("warehouse", "printer-b.example.com", 9101),
                CancellationToken.None);

            var profile = Assert.Single(await store.ListAsync(CancellationToken.None));

            Assert.Equal("printer-b.example.com", profile.Host);
            Assert.Equal(9101, profile.Port);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task DeleteAsync_RemovesSavedProfile()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new PrinterProfileStore(directory);
            await store.SaveAsync(
                new PrinterProfileSaveRequest("Warehouse", "printer.example.com", 9100),
                CancellationToken.None);

            await store.DeleteAsync("warehouse", CancellationToken.None);

            Assert.Empty(await store.ListAsync(CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Theory]
    [InlineData("Bad Name", "printer.example.com", 9100)]
    [InlineData("Warehouse", "not a host", 9100)]
    [InlineData("Warehouse", "printer.example.com", 0)]
    [InlineData("Warehouse", "printer.example.com", 65536)]
    public async Task SaveAsync_RejectsInvalidProfileValues(string name, string host, int port)
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new PrinterProfileStore(directory);

            await Assert.ThrowsAsync<ArgumentException>(() => store.SaveAsync(
                new PrinterProfileSaveRequest(name, host, port), CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task DeleteAsync_UnknownProfileReturnsNotFound()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new PrinterProfileStore(directory);

            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                store.DeleteAsync("Missing", CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task ListAsync_RejectsMalformedProfileFile()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var profileDirectory = Path.Combine(directory, "Printers");
            Directory.CreateDirectory(profileDirectory);
            await File.WriteAllTextAsync(Path.Combine(profileDirectory, "profiles.json"), "{ invalid");

            using var store = new PrinterProfileStore(directory);

            await Assert.ThrowsAsync<InvalidDataException>(() => store.ListAsync(CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task ListAsync_RejectsProfileFileAboveOneMegabyte()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var profileDirectory = Path.Combine(directory, "Printers");
            Directory.CreateDirectory(profileDirectory);
            await File.WriteAllTextAsync(
                Path.Combine(profileDirectory, "profiles.json"),
                new string('x', 1_000_001));
            using var store = new PrinterProfileStore(directory);

            await Assert.ThrowsAsync<InvalidDataException>(() => store.ListAsync(CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Theory]
    [InlineData("http://printer.example.com")]
    [InlineData("printer.example.com:9100")]
    [InlineData("user@printer.example.com")]
    [InlineData("printer.example.com/path")]
    [InlineData("printer.example.com\\share")]
    [InlineData("printer.example.com\n")]
    public async Task SaveAsync_RejectsUriAndWhitespaceHostValues(string host)
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new PrinterProfileStore(directory);
            await Assert.ThrowsAsync<ArgumentException>(() => store.SaveAsync(
                new PrinterProfileSaveRequest("Warehouse", host, 9100), CancellationToken.None));
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public async Task ListAsync_RejectsInvalidUtf8ProfileFile()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var profileDirectory = Path.Combine(directory, "Printers");
            Directory.CreateDirectory(profileDirectory);
            await File.WriteAllBytesAsync(Path.Combine(profileDirectory, "profiles.json"), [0x7b, 0xff, 0x7d]);
            using var store = new PrinterProfileStore(directory);
            var exception = await Assert.ThrowsAsync<InvalidDataException>(
                () => store.ListAsync(CancellationToken.None));
            Assert.Contains("UTF-8", exception.Message);
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public async Task SaveAsync_RejectsMoreThanFiftyProfiles()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new PrinterProfileStore(directory);
            for (var index = 0; index < 50; index++)
            {
                await store.SaveAsync(
                    new PrinterProfileSaveRequest("Printer" + index, "printer.example.com", 9100 + index),
                    CancellationToken.None);
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => store.SaveAsync(
                new PrinterProfileSaveRequest("Printer50", "printer.example.com", 9160),
                CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Theory]
    [InlineData("printer..example.com")]
    [InlineData("-printer.example.com")]
    [InlineData("printer-.example.com")]
    [InlineData("printer_name.example.com")]
    [InlineData("printer.aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task SaveAsync_RejectsMalformedDnsLabels(string host)
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new PrinterProfileStore(directory);
            await Assert.ThrowsAsync<ArgumentException>(() => store.SaveAsync(
                new PrinterProfileSaveRequest("Warehouse", host, 9100), CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Theory]
    [InlineData("printer.example.com")]
    [InlineData("printer.example.com.")]
    [InlineData("münchen.example")]
    [InlineData("192.0.2.10")]
    [InlineData("2001:db8::10")]
    public async Task SaveAsync_AcceptsValidDnsIdnAndIpHosts(string host)
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new PrinterProfileStore(directory);
            await store.SaveAsync(
                new PrinterProfileSaveRequest("Warehouse", host, 9100), CancellationToken.None);

            var profile = Assert.Single(await store.ListAsync(CancellationToken.None));

            Assert.Equal(host, profile.Host);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task ListAsync_RejectsPrintersDirectorySymbolicLink()
    {
        var directory = CreateTemporaryDirectory();
        var outside = CreateTemporaryDirectory();
        try
        {
            try
            {
                Directory.CreateSymbolicLink(Path.Combine(directory, "Printers"), outside);
            }
            catch (Exception exception) when (exception is UnauthorizedAccessException
                or PlatformNotSupportedException or IOException)
            {
                return;
            }

            using var store = new PrinterProfileStore(directory);
            await Assert.ThrowsAsync<InvalidDataException>(() => store.ListAsync(CancellationToken.None));
            Assert.Empty(Directory.EnumerateFileSystemEntries(outside));
        }
        finally
        {
            Directory.Delete(directory, true);
            Directory.Delete(outside, true);
        }
    }

    [Fact]
    public async Task ListAsync_RejectsProfileFileSymbolicLink()
    {
        var directory = CreateTemporaryDirectory();
        var outside = CreateTemporaryDirectory();
        try
        {
            var profileDirectory = Path.Combine(directory, "Printers");
            Directory.CreateDirectory(profileDirectory);
            var externalFile = Path.Combine(outside, "profiles.json");
            await File.WriteAllTextAsync(externalFile, "[]");
            try
            {
                File.CreateSymbolicLink(Path.Combine(profileDirectory, "profiles.json"), externalFile);
            }
            catch (Exception exception) when (exception is UnauthorizedAccessException
                or PlatformNotSupportedException or IOException)
            {
                return;
            }

            using var store = new PrinterProfileStore(directory);
            await Assert.ThrowsAsync<InvalidDataException>(() => store.ListAsync(CancellationToken.None));
            Assert.Equal("[]", await File.ReadAllTextAsync(externalFile));
        }
        finally
        {
            Directory.Delete(directory, true);
            Directory.Delete(outside, true);
        }
    }

    [Fact]
    public async Task SaveAsync_RestrictsProfileFilesToOwnerOnUnix()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new PrinterProfileStore(directory);
            await store.SaveAsync(
                new PrinterProfileSaveRequest("Warehouse", "printer.example.com", 9100),
                CancellationToken.None);

            if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS() && !OperatingSystem.IsFreeBSD())
                return;

            var printers = Path.Combine(directory, "Printers");
            var file = Path.Combine(printers, "profiles.json");
            Assert.Equal(
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                File.GetUnixFileMode(printers));
            Assert.Equal(
                UnixFileMode.UserRead | UnixFileMode.UserWrite,
                File.GetUnixFileMode(file));
            Assert.Empty(Directory.EnumerateFiles(printers, "*.tmp", SearchOption.TopDirectoryOnly));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }
}
