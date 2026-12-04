using System.Text.Json;
using Xunit;
using ZplStuff.Web.Templates;

namespace ZplStuff.Web.Tests;

public sealed class TemplateStorageHardeningTests
{
    [Fact]
    public async Task ListAsync_RejectsDefinitionFileSymbolicLinks()
    {
        var root = CreateDirectory();
        var outside = CreateDirectory();
        try
        {
            var templates = Path.Combine(root, "Templates");
            Directory.CreateDirectory(templates);
            var target = Path.Combine(outside, "definition.json");
            await File.WriteAllTextAsync(target, "{}");
            var id = Guid.NewGuid().ToString("N");
            if (!TryCreateFileLink(Path.Combine(templates, id + ".json"), target))
                return;

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(root).ListAsync(CancellationToken.None));
        }
        finally
        {
            DeleteDirectory(root);
            DeleteDirectory(outside);
        }
    }

    [Fact]
    public async Task ListVersionsAsync_RejectsVersionFileSymbolicLinks()
    {
        var root = CreateDirectory();
        var outside = CreateDirectory();
        try
        {
            var id = Guid.NewGuid().ToString("N");
            var versions = Path.Combine(root, "Templates", id, "Versions");
            Directory.CreateDirectory(versions);
            var target = Path.Combine(outside, "version.json");
            await File.WriteAllTextAsync(target, "{}");
            if (!TryCreateFileLink(Path.Combine(versions, "0001.json"), target))
                return;

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(root).ListVersionsAsync(id, CancellationToken.None));
        }
        finally
        {
            DeleteDirectory(root);
            DeleteDirectory(outside);
        }
    }

    [Fact]
    public async Task DeleteAsync_RejectsLinkedVersionAndPreservesExternalFile()
    {
        var root = CreateDirectory();
        var outside = CreateDirectory();
        try
        {
            var id = Guid.NewGuid().ToString("N");
            var store = new TemplateDefinitionStore(root);
            await store.SaveAsync(Request(id), CancellationToken.None);
            var target = Path.Combine(outside, "keep.json");
            await File.WriteAllTextAsync(target, "keep");
            var version = Path.Combine(root, "Templates", id, "Versions", "external.json");
            if (!TryCreateFileLink(version, target))
                return;

            await Assert.ThrowsAsync<InvalidDataException>(() => store.DeleteAsync(id, CancellationToken.None));
            Assert.Equal("keep", await File.ReadAllTextAsync(target));
            Assert.True(File.Exists(Path.Combine(root, "Templates", id + ".json")));
        }
        finally
        {
            DeleteDirectory(root);
            DeleteDirectory(outside);
        }
    }

    [Fact]
    public async Task SaveAsync_RejectsLinkedEntryDuringStorageAccounting()
    {
        var root = CreateDirectory();
        var outside = CreateDirectory();
        try
        {
            var templates = Path.Combine(root, "Templates");
            Directory.CreateDirectory(templates);
            var target = Path.Combine(outside, "payload.bin");
            await File.WriteAllTextAsync(target, "outside");
            if (!TryCreateFileLink(Path.Combine(templates, "linked.bin"), target))
                return;

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(root).SaveAsync(Request(null), CancellationToken.None));
        }
        finally
        {
            DeleteDirectory(root);
            DeleteDirectory(outside);
        }
    }

    [Fact]
    public async Task ListAsync_RejectsMoreThanFiveHundredDefinitions()
    {
        var root = CreateDirectory();
        try
        {
            var templates = Path.Combine(root, "Templates");
            Directory.CreateDirectory(templates);
            for (var index = 0; index <= 500; index++)
                await File.WriteAllTextAsync(Path.Combine(templates, Guid.NewGuid().ToString("N") + ".json"), "{}");

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(root).ListAsync(CancellationToken.None));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task ListVersionsAsync_RejectsMoreThanOneHundredVersions()
    {
        var root = CreateDirectory();
        try
        {
            var id = Guid.NewGuid().ToString("N");
            var versions = Path.Combine(root, "Templates", id, "Versions");
            Directory.CreateDirectory(versions);
            for (var index = 1; index <= 101; index++)
                await File.WriteAllTextAsync(Path.Combine(versions, index.ToString("D4") + ".json"), "{}");

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(root).ListVersionsAsync(id, CancellationToken.None));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task SaveAsync_BoundsExistingDefinitionCountBeforeEnumeratingAllFiles()
    {
        var root = CreateDirectory();
        try
        {
            var templates = Path.Combine(root, "Templates");
            Directory.CreateDirectory(templates);
            for (var index = 0; index <= 500; index++)
                await File.WriteAllTextAsync(Path.Combine(templates, Guid.NewGuid().ToString("N") + ".json"), "{}");

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new TemplateDefinitionStore(root).SaveAsync(Request(null), CancellationToken.None));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task ListAsync_RejectsNonGuidDefinitionFilenames()
    {
        var root = CreateDirectory();
        try
        {
            var templates = Path.Combine(root, "Templates");
            Directory.CreateDirectory(templates);
            await File.WriteAllTextAsync(Path.Combine(templates, "unexpected.json"), "{}");

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(root).ListAsync(CancellationToken.None));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task ListVersionsAsync_RejectsNonNumericVersionFilenames()
    {
        var root = CreateDirectory();
        try
        {
            var id = Guid.NewGuid().ToString("N");
            var versions = Path.Combine(root, "Templates", id, "Versions");
            Directory.CreateDirectory(versions);
            await File.WriteAllTextAsync(Path.Combine(versions, "latest.json"), "{}");

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(root).ListVersionsAsync(id, CancellationToken.None));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task GetAsync_RejectsDefinitionIdThatDoesNotMatchItsFilename()
    {
        var root = CreateDirectory();
        try
        {
            var id = Guid.NewGuid().ToString("N");
            var otherId = Guid.NewGuid().ToString("N");
            await WriteDefinitionAsync(root, id, Definition(otherId));

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(root).GetAsync(id, CancellationToken.None));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task GetVersionAsync_RejectsVersionThatDoesNotMatchItsFilename()
    {
        var root = CreateDirectory();
        try
        {
            var id = Guid.NewGuid().ToString("N");
            await WriteVersionAsync(root, id, 1, Definition(id, version: 2));

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(root).GetVersionAsync(id, 1, CancellationToken.None));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task GetAsync_ConvertsMalformedJsonIntoInvalidData()
    {
        var root = CreateDirectory();
        try
        {
            var id = Guid.NewGuid().ToString("N");
            var templates = Path.Combine(root, "Templates");
            Directory.CreateDirectory(templates);
            await File.WriteAllTextAsync(Path.Combine(templates, id + ".json"), "{");

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(root).GetAsync(id, CancellationToken.None));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Theory]
    [MemberData(nameof(InvalidStoredDefinitions))]
    public async Task GetAsync_RejectsPersistedDefinitionsOutsideTheWriteContract(TemplateDefinition definition)
    {
        var root = CreateDirectory();
        try
        {
            await WriteDefinitionAsync(root, definition.Id, definition);

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new TemplateDefinitionStore(root).GetAsync(definition.Id, CancellationToken.None));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    public static IEnumerable<object[]> InvalidStoredDefinitions()
    {
        var id = Guid.NewGuid().ToString("N");
        var valid = Definition(id);
        yield return [valid with { Name = "" }];
        yield return [valid with { Name = new string('n', 101) }];
        yield return [valid with { Zpl = "" }];
        yield return [valid with { Zpl = new string('z', 1_000_001) }];
        yield return [valid with { WidthInches = 12.1 }];
        yield return [valid with { HeightInches = 24.1 }];
        yield return [valid with { Dpi = 305 }];
        yield return [valid with { Version = 101 }];
        yield return [valid with { UpdatedUtc = default }];
        yield return [valid with { SampleData = null! }];
        yield return [valid with { SampleData = new Dictionary<string, string?> { ["Bad Name"] = "x" } }];
        yield return [valid with { SampleData = new Dictionary<string, string?> { ["Field"] = "^XA" } }];
        yield return [valid with { SampleData = Enumerable.Range(0, 501).ToDictionary(i => "V" + i, _ => (string?)"x") }];
        yield return [valid with { SampleData = new Dictionary<string, string?> { ["First"] = new string('a', 600_000), ["Second"] = new string('b', 400_000) } }];
    }

    private static TemplateDefinition Definition(string id, int version = 1) =>
        new(id, "Shipping", version, "^XA^XZ", 4, 6, 203,
            new Dictionary<string, string?> { ["OrderId"] = "A-100" }, DateTimeOffset.UtcNow);

    private static TemplateSaveRequest Request(string? id) =>
        new(id, "Shipping", "^XA^XZ", 4, 6, 203,
            new Dictionary<string, string?> { ["OrderId"] = "A-100" });

    private static async Task WriteDefinitionAsync(string root, string id, TemplateDefinition definition)
    {
        var directory = Path.Combine(root, "Templates");
        Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(Path.Combine(directory, id + ".json"), JsonSerializer.Serialize(definition, JsonOptions));
    }

    private static async Task WriteVersionAsync(string root, string id, int version, TemplateDefinition definition)
    {
        var directory = Path.Combine(root, "Templates", id, "Versions");
        Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(Path.Combine(directory, version.ToString("D4") + ".json"), JsonSerializer.Serialize(definition, JsonOptions));
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static bool TryCreateFileLink(string link, string target)
    {
        try
        {
            File.CreateSymbolicLink(link, target);
            return true;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException
            or PlatformNotSupportedException or IOException)
        {
            return false;
        }
    }

    private static string CreateDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "ZplStuff-Hardening-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, true);
    }
}
