using Xunit;
using ZplStuff.Web.Templates;

namespace ZplStuff.Web.Tests;

public sealed class TemplateDefinitionStoreTests
{
    [Fact]
    public async Task SaveAsync_CreatesTemplateAndPersistsAcrossStoreInstances()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new TemplateDefinitionStore(directory);
            var saved = await store.SaveAsync(CreateRequest(null, "Shipping", "Version one"), CancellationToken.None);
            var reopened = new TemplateDefinitionStore(directory);
            var loaded = await reopened.GetAsync(saved.Id, CancellationToken.None);

            Assert.Equal(1, saved.Version);
            Assert.NotNull(loaded);
            Assert.Equal("Shipping", loaded.Name);
            Assert.Equal("Version one", loaded.Zpl);
            Assert.Equal("A-100", loaded.SampleData["OrderId"]);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveAsync_CreatesImmutableVersionHistory()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new TemplateDefinitionStore(directory);
            var first = await store.SaveAsync(CreateRequest(null, "Shipping", "Version one"), CancellationToken.None);
            var second = await store.SaveAsync(CreateRequest(first.Id, "Shipping", "Version two"), CancellationToken.None);
            var versions = await store.ListVersionsAsync(first.Id, CancellationToken.None);
            var historical = await store.GetVersionAsync(first.Id, 1, CancellationToken.None);

            Assert.Equal(2, second.Version);
            Assert.Equal(new[] { 2, 1 }, versions.Select(version => version.Version));
            Assert.Equal("Version one", historical?.Zpl);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveAsync_RestoringHistoricalContentCreatesANewVersion()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new TemplateDefinitionStore(directory);
            var first = await store.SaveAsync(CreateRequest(null, "Shipping", "Version one"), CancellationToken.None);
            await store.SaveAsync(CreateRequest(first.Id, "Shipping", "Version two"), CancellationToken.None);
            var historical = await store.GetVersionAsync(first.Id, 1, CancellationToken.None);
            var restored = await store.SaveAsync(new TemplateSaveRequest(
                first.Id,
                historical!.Name,
                historical.Zpl,
                historical.WidthInches,
                historical.HeightInches,
                historical.Dpi,
                historical.SampleData), CancellationToken.None);

            Assert.Equal(3, restored.Version);
            Assert.Equal("Version one", restored.Zpl);
            Assert.Equal(new[] { 3, 2, 1 }, (await store.ListVersionsAsync(first.Id, CancellationToken.None)).Select(item => item.Version));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task DeleteAsync_RemovesTemplateAndAllVersions()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new TemplateDefinitionStore(directory);
            var first = await store.SaveAsync(CreateRequest(null, "Shipping", "Version one"), CancellationToken.None);
            await store.SaveAsync(CreateRequest(first.Id, "Shipping", "Version two"), CancellationToken.None);

            var deleted = await store.DeleteAsync(first.Id, CancellationToken.None);

            Assert.True(deleted);
            Assert.Null(await store.GetAsync(first.Id, CancellationToken.None));
            Assert.Empty(await store.ListVersionsAsync(first.Id, CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task DeleteAsync_MissingTemplateReturnsFalse()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new TemplateDefinitionStore(directory);

            var deleted = await store.DeleteAsync(Guid.NewGuid().ToString("N"), CancellationToken.None);

            Assert.False(deleted);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveAsync_RejectsPathTraversalIdentifiers()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new TemplateDefinitionStore(directory);
            await Assert.ThrowsAsync<ArgumentException>(() =>
                store.SaveAsync(CreateRequest("../outside", "Bad", "ZPL"), CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveAsync_RejectsMoreThanOneHundredVersions()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new TemplateDefinitionStore(directory);
            var current = await store.SaveAsync(CreateRequest(null, "Shipping", "Version 1"), CancellationToken.None);
            for (var version = 2; version <= 100; version++)
                current = await store.SaveAsync(CreateRequest(current.Id, "Shipping", "Version " + version), CancellationToken.None);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                store.SaveAsync(CreateRequest(current.Id, "Shipping", "Version 101"), CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveAsync_RejectsSampleDataAboveAggregateLimit()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var data = new Dictionary<string, string?>
            {
                ["First"] = new string('a', 600_000),
                ["Second"] = new string('b', 400_000)
            };
            var request = new TemplateSaveRequest(null, "Shipping", "^XA^XZ", 4, 6, 203, data);

            await Assert.ThrowsAsync<ArgumentException>(() =>
                new TemplateDefinitionStore(directory).SaveAsync(request, CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task GetAsync_RejectsSavedDefinitionAboveThreeMegabytes()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var id = Guid.NewGuid().ToString("N");
            var templateDirectory = Path.Combine(directory, "Templates");
            Directory.CreateDirectory(templateDirectory);
            await File.WriteAllBytesAsync(Path.Combine(templateDirectory, id + ".json"), new byte[3_000_001]);

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(directory).GetAsync(id, CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveAsync_RejectsStorageAboveFiveHundredMegabytes()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var templateDirectory = Path.Combine(directory, "Templates");
            Directory.CreateDirectory(templateDirectory);
            await using (var oversized = new FileStream(
                Path.Combine(templateDirectory, "unexpected.bin"), FileMode.CreateNew, FileAccess.Write))
                oversized.SetLength(500_000_001);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new TemplateDefinitionStore(directory).SaveAsync(
                    CreateRequest(null, "Shipping", "Version one"), CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveAsync_RejectsUnsupportedDpi()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new TemplateDefinitionStore(directory);
            var request = new TemplateSaveRequest(null, "Shipping", "^XA^XZ", 4, 6, 305, new Dictionary<string, string?>());
            await Assert.ThrowsAsync<ArgumentException>(() => store.SaveAsync(request, CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveAsync_RejectsMoreThanFiveHundredSampleVariables()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new TemplateDefinitionStore(directory);
            var data = Enumerable.Range(0, 501)
                .ToDictionary(index => "Value" + index, _ => (string?)"x");
            var request = new TemplateSaveRequest(null, "Shipping", "^XA^XZ", 4, 6, 203, data);
            await Assert.ThrowsAsync<ArgumentException>(() => store.SaveAsync(request, CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Theory]
    [InlineData("^FS^XZ")]
    [InlineData("~JA")]
    public async Task SaveAsync_RejectsZplCommandIntroducersInSampleValues(string value)
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new TemplateDefinitionStore(directory);
            var request = new TemplateSaveRequest(
                null, "Shipping", "^XA^FD{{OrderId}}^FS^XZ", 4, 6, 203,
                new Dictionary<string, string?> { ["OrderId"] = value });

            await Assert.ThrowsAsync<ArgumentException>(() =>
                store.SaveAsync(request, CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveAsync_RejectsInvalidSampleVariableNames()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new TemplateDefinitionStore(directory);
            var request = new TemplateSaveRequest(null, "Shipping", "^XA^XZ", 4, 6, 203,
                new Dictionary<string, string?> { ["Bad Name"] = "value" });

            await Assert.ThrowsAsync<ArgumentException>(() => store.SaveAsync(request, CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveAsync_RejectsTemplateDirectorySymbolicLink()
    {
        var directory = CreateTemporaryDirectory();
        var outside = CreateTemporaryDirectory();
        try
        {
            var link = Path.Combine(directory, "Templates");
            try
            {
                Directory.CreateSymbolicLink(link, outside);
            }
            catch (Exception exception) when (exception is UnauthorizedAccessException
                or PlatformNotSupportedException or IOException)
            {
                return;
            }

            var store = new TemplateDefinitionStore(directory);
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                store.SaveAsync(CreateRequest(null, "Shipping", "Version one"), CancellationToken.None));
            Assert.Empty(Directory.EnumerateFileSystemEntries(outside));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
            if (Directory.Exists(outside))
                Directory.Delete(outside, true);
        }
    }

    [Fact]
    public async Task SaveAsync_RejectsTemplateIdDirectorySymbolicLink()
    {
        var directory = CreateTemporaryDirectory();
        var outside = CreateTemporaryDirectory();
        try
        {
            var id = Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(Path.Combine(directory, "Templates"));
            try
            {
                Directory.CreateSymbolicLink(Path.Combine(directory, "Templates", id), outside);
            }
            catch (Exception exception) when (exception is UnauthorizedAccessException
                or PlatformNotSupportedException or IOException)
            {
                return;
            }

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(directory).SaveAsync(
                    CreateRequest(id, "Shipping", "Version one"), CancellationToken.None));
            Assert.Empty(Directory.EnumerateFileSystemEntries(outside));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
            if (Directory.Exists(outside))
                Directory.Delete(outside, true);
        }
    }

    [Fact]
    public async Task GetAsync_RejectsDefinitionFileSymbolicLink()
    {
        var directory = CreateTemporaryDirectory();
        var outside = CreateTemporaryDirectory();
        try
        {
            var id = Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(Path.Combine(directory, "Templates"));
            var target = Path.Combine(outside, "definition.json");
            await File.WriteAllTextAsync(target, "{}");
            try
            {
                File.CreateSymbolicLink(Path.Combine(directory, "Templates", id + ".json"), target);
            }
            catch (Exception exception) when (exception is UnauthorizedAccessException
                or PlatformNotSupportedException or IOException)
            {
                return;
            }

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(directory).GetAsync(id, CancellationToken.None));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
            if (Directory.Exists(outside))
                Directory.Delete(outside, true);
        }
    }

    [Fact]
    public async Task SaveAsync_RestrictsTemplateFilesAndDirectoryToOwnerOnUnix()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new TemplateDefinitionStore(directory);
            var saved = await store.SaveAsync(CreateRequest(null, "Private", "Version one"), CancellationToken.None);
            if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS() && !OperatingSystem.IsFreeBSD())
                return;

            var templatesDirectory = Path.Combine(directory, "Templates");
            var definitionPath = Path.Combine(templatesDirectory, saved.Id + ".json");
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                File.GetUnixFileMode(templatesDirectory));
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite,
                File.GetUnixFileMode(definitionPath));
            var versionDirectory = Path.Combine(templatesDirectory, saved.Id, "Versions");
            var versionPath = Path.Combine(versionDirectory, "0001.json");
            var templateIdDirectory = Path.Combine(templatesDirectory, saved.Id);
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                File.GetUnixFileMode(templateIdDirectory));
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                File.GetUnixFileMode(versionDirectory));
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite,
                File.GetUnixFileMode(versionPath));
            Assert.Empty(Directory.EnumerateFiles(templatesDirectory, "*.tmp", SearchOption.AllDirectories));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static TemplateSaveRequest CreateRequest(string? id, string name, string zpl) =>
        new(id, name, zpl, 4, 6, 203, new Dictionary<string, string?> { ["OrderId"] = "A-100" });

    private static string CreateTemporaryDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), "ZplStuff-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }
}
