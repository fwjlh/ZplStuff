using System.Text.Json;
using ZplStuff.Web.Storage;

namespace ZplStuff.Web.Templates;

public sealed class TemplateDefinitionStore(string dataDirectory)
{
    private const int MaximumTemplates = 500;
    private const int MaximumVersions = 100;
    private const long MaximumTotalStorageBytes = 500_000_000;
    private const int MaximumZplCharacters = 1_000_000;
    private const long MaximumDefinitionFileBytes = 3_000_000;
    private const int MaximumSampleValues = 500;
    private const int MaximumSampleCharacters = 1_000_000;
    private const int MaximumStorageFiles = MaximumTemplates * (MaximumVersions + 1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };
    private readonly SemaphoreSlim writeGate = new(1, 1);

    public async Task<TemplateDefinition> SaveAsync(
        TemplateSaveRequest request,
        CancellationToken cancellationToken)
    {
        ValidateRequest(request);
        var id = ResolveId(request.Id);
        await writeGate.WaitAsync(cancellationToken);
        try
        {
            var definitionPath = GetDefinitionPath(id);
            var current = await ReadDefinitionAsync(definitionPath, cancellationToken, id);
            if (current is null && await CountTemplatesAsync(cancellationToken) >= MaximumTemplates)
                throw new InvalidOperationException("A maximum of 500 saved templates is supported.");

            var version = (current?.Version ?? 0) + 1;
            if (version > MaximumVersions)
                throw new InvalidOperationException("The template reached the 100 version history limit.");

            var updated = new TemplateDefinition(
                id,
                request.Name.Trim(),
                version,
                request.Zpl,
                request.WidthInches,
                request.HeightInches,
                request.Dpi,
                request.SampleData.ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.OrdinalIgnoreCase),
                DateTimeOffset.UtcNow);

            var versionsDirectory = GetVersionsDirectory(id);
            await EnsureStorageLimitAsync(definitionPath, current, updated, cancellationToken);
            Directory.CreateDirectory(versionsDirectory);
            if (current is not null)
                await WriteAtomicallyAsync(GetVersionPath(id, current.Version), current, cancellationToken);
            await WriteAtomicallyAsync(GetVersionPath(id, updated.Version), updated, cancellationToken);
            await WriteAtomicallyAsync(definitionPath, updated, cancellationToken);
            return updated;
        }
        finally
        {
            writeGate.Release();
        }
    }

    public async Task<IReadOnlyList<TemplateListItem>> ListAsync(CancellationToken cancellationToken)
    {
        var directory = GetTemplatesDirectory();
        if (!Directory.Exists(directory))
            return [];

        var files = Directory.EnumerateFiles(directory, "*.json", SearchOption.TopDirectoryOnly)
            .Take(MaximumTemplates + 1)
            .ToArray();
        if (files.Length > MaximumTemplates)
            throw new InvalidDataException("Saved template storage contains more than 500 definitions.");
        var templates = new List<TemplateListItem>();
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var expectedId = Path.GetFileNameWithoutExtension(file);
            if (!Guid.TryParseExact(expectedId, "N", out _))
                throw new InvalidDataException("Saved template storage contains an invalid definition filename.");
            var definition = await ReadDefinitionAsync(file, cancellationToken, expectedId);
            if (definition is not null)
                templates.Add(new TemplateListItem(definition.Id, definition.Name, definition.Version, definition.UpdatedUtc));
        }

        return templates.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        var templateId = ValidateId(id);
        await writeGate.WaitAsync(cancellationToken);
        try
        {
            var definitionPath = GetDefinitionPath(templateId);
            if (!File.Exists(definitionPath))
                return false;

            var versionsDirectory = GetVersionsDirectory(templateId);
            if (Directory.Exists(versionsDirectory))
                TemplateStorageSafety.EnsureSafeVersionDeletionTree(dataDirectory, versionsDirectory);

            File.Delete(definitionPath);
            if (Directory.Exists(versionsDirectory))
                Directory.Delete(versionsDirectory, true);

            var templateDirectory = Path.GetDirectoryName(versionsDirectory)!;
            if (Directory.Exists(templateDirectory)
                && !Directory.EnumerateFileSystemEntries(templateDirectory).Any())
                Directory.Delete(templateDirectory);

            return true;
        }
        finally
        {
            writeGate.Release();
        }
    }

    public Task<TemplateDefinition?> GetAsync(string id, CancellationToken cancellationToken)
    {
        var templateId = ValidateId(id);
        return ReadDefinitionAsync(GetDefinitionPath(templateId), cancellationToken, templateId);
    }

    public async Task<IReadOnlyList<TemplateVersionItem>> ListVersionsAsync(
        string id,
        CancellationToken cancellationToken)
    {
        var directory = GetVersionsDirectory(ValidateId(id));
        if (!Directory.Exists(directory))
            return [];

        var files = Directory.EnumerateFiles(directory, "*.json", SearchOption.TopDirectoryOnly)
            .Take(MaximumVersions + 1)
            .ToArray();
        if (files.Length > MaximumVersions)
            throw new InvalidDataException("Saved template history contains more than 100 versions.");
        var versions = new List<TemplateVersionItem>();
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var fileVersion = Path.GetFileNameWithoutExtension(file);
            if (!int.TryParse(fileVersion, System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var expectedVersion)
                || expectedVersion is < 1 or > MaximumVersions)
                throw new InvalidDataException("Saved template history contains an invalid version filename.");
            var expectedId = Directory.GetParent(directory)?.Name
                ?? throw new InvalidDataException("The saved template history path is invalid.");
            var definition = await ReadDefinitionAsync(file, cancellationToken, expectedId, expectedVersion);
            if (definition is not null)
                versions.Add(new TemplateVersionItem(definition.Version, definition.UpdatedUtc));
        }

        return versions.OrderByDescending(item => item.Version).ToArray();
    }

    public Task<TemplateDefinition?> GetVersionAsync(
        string id,
        int version,
        CancellationToken cancellationToken)
    {
        if (version is < 1 or > MaximumVersions)
            throw new ArgumentException("The requested template version is invalid.", nameof(version));
        var templateId = ValidateId(id);
        return ReadDefinitionAsync(GetVersionPath(templateId, version), cancellationToken, templateId, version);
    }

    private async Task EnsureStorageLimitAsync(
        string definitionPath,
        TemplateDefinition? current,
        TemplateDefinition updated,
        CancellationToken cancellationToken)
    {
        var currentVersionPath = current is null ? null : GetVersionPath(current.Id, current.Version);
        var newVersionPath = GetVersionPath(updated.Id, updated.Version);
        var replacedBytes = GetFileLength(definitionPath)
            + (currentVersionPath is null ? 0 : GetFileLength(currentVersionPath))
            + GetFileLength(newVersionPath);
        var addedBytes = GetJsonByteCount(updated) * 2L
            + (current is null ? 0 : GetJsonByteCount(current));
        var existingBytes = await GetStorageBytesAsync(cancellationToken);
        var existingAfterReplacement = Math.Max(0, existingBytes - replacedBytes);
        if (existingAfterReplacement > MaximumTotalStorageBytes
            || addedBytes > MaximumTotalStorageBytes - existingAfterReplacement)
            throw new InvalidOperationException("Saved template storage is limited to 500 MB. Remove old templates or choose another data directory.");
    }

    private async Task<long> GetStorageBytesAsync(CancellationToken cancellationToken)
    {
        var directory = GetTemplatesDirectory();
        if (!Directory.Exists(directory))
            return 0;
        return await Task.Run(() => MeasureStorageBytes(directory, cancellationToken), cancellationToken);
    }

    private long MeasureStorageBytes(string directory, CancellationToken cancellationToken)
    {
        long totalBytes = 0;
        var fileCount = 0;
        foreach (var path in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            fileCount++;
            if (fileCount > MaximumStorageFiles)
                throw new InvalidOperationException("Saved template storage contains too many files. Remove unexpected files before saving.");
            TemplateStorageSafety.EnsureNoReparsePoints(dataDirectory, path);
            var fileLength = new FileInfo(path).Length;
            if (fileLength > long.MaxValue - totalBytes)
                return long.MaxValue;
            totalBytes += fileLength;
        }

        return totalBytes;
    }

    private static long GetFileLength(string path) =>
        File.Exists(path) ? new FileInfo(path).Length : 0;

    private static int GetJsonByteCount(TemplateDefinition definition) =>
        JsonSerializer.SerializeToUtf8Bytes(definition, JsonOptions).Length;

    private string GetTemplatesDirectory()
    {
        var path = Path.Combine(dataDirectory, "Templates");
        TemplateStorageSafety.EnsureNoReparsePoints(dataDirectory, path);
        return path;
    }

    private string GetDefinitionPath(string id)
    {
        var path = Path.Combine(GetTemplatesDirectory(), id + ".json");
        TemplateStorageSafety.EnsureNoReparsePoints(dataDirectory, path);
        return path;
    }

    private string GetVersionsDirectory(string id)
    {
        var path = Path.Combine(GetTemplatesDirectory(), id, "Versions");
        TemplateStorageSafety.EnsureNoReparsePoints(dataDirectory, path);
        return path;
    }

    private string GetVersionPath(string id, int version)
    {
        var path = Path.Combine(GetVersionsDirectory(id), version.ToString("D4", System.Globalization.CultureInfo.InvariantCulture) + ".json");
        TemplateStorageSafety.EnsureNoReparsePoints(dataDirectory, path);
        return path;
    }

private async Task<int> CountTemplatesAsync(CancellationToken cancellationToken)
    {
        var directory = GetTemplatesDirectory();
        if (!Directory.Exists(directory))
            return 0;
        return await Task.Run(() =>
        {
            var count = Directory.EnumerateFiles(directory, "*.json", SearchOption.TopDirectoryOnly)
                .Take(MaximumTemplates + 1)
                .Count();
            if (count > MaximumTemplates)
                throw new InvalidOperationException("Saved template storage already contains more than 500 definitions.");
            return count;
        }, cancellationToken);
    }

    private async Task<TemplateDefinition?> ReadDefinitionAsync(
        string path,
        CancellationToken cancellationToken,
        string expectedId,
        int? expectedVersion = null)
    {
        TemplateStorageSafety.EnsureNoReparsePoints(dataDirectory, path);
        if (!File.Exists(path))
            return null;

        var bytes = await ReadDefinitionBytesAsync(path, cancellationToken);
        TemplateDefinition definition;
        try
        {
            definition = JsonSerializer.Deserialize<TemplateDefinition>(bytes, JsonOptions)
                ?? throw new InvalidDataException("The saved template file is invalid.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The saved template file is not valid JSON.", exception);
        }

        TemplateStorageSafety.ValidateDefinition(definition, expectedId, expectedVersion);
        return definition;
    }

    private static async Task<byte[]> ReadDefinitionBytesAsync(string path, CancellationToken cancellationToken)
    {
        await using var source = new FileStream(
            path, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        using var destination = new MemoryStream();
        var buffer = new byte[64 * 1024];
        int bytesRead;
        while ((bytesRead = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (bytesRead > MaximumDefinitionFileBytes - destination.Length)
                throw new InvalidDataException("The saved template file exceeds the 3 MB size limit.");
            await destination.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
        }

        return destination.ToArray();
    }

    private async Task WriteAtomicallyAsync(
        string path,
        TemplateDefinition definition,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        TemplateStorageSafety.EnsureNoReparsePoints(dataDirectory, directory);
        RestrictUnixPermissions(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var parentDirectory = Directory.GetParent(directory)?.FullName;
        if (parentDirectory is not null
            && !Path.GetFullPath(parentDirectory).Equals(Path.GetFullPath(dataDirectory),
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            RestrictUnixPermissions(parentDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            TemplateStorageSafety.EnsureNoReparsePoints(dataDirectory, temporaryPath);
            var json = JsonSerializer.SerializeToUtf8Bytes(definition, JsonOptions);
            await PrivateFileWriter.WriteNewAsync(temporaryPath, json, cancellationToken);
            TemplateStorageSafety.EnsureNoReparsePoints(dataDirectory, path);
            File.Move(temporaryPath, path, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static void RestrictUnixPermissions(string path, UnixFileMode permissions)
    {
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS() || OperatingSystem.IsFreeBSD())
            File.SetUnixFileMode(path, permissions);
    }

    internal static void ValidateRequest(TemplateSaveRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100)
            throw new ArgumentException("Template names must contain 1–100 characters.");
        if (string.IsNullOrWhiteSpace(request.Zpl) || request.Zpl.Length > MaximumZplCharacters)
            throw new ArgumentException("Template ZPL must contain between 1 and 1,000,000 characters.");
        if (!double.IsFinite(request.WidthInches) || request.WidthInches is < 0.5 or > 12)
            throw new ArgumentException("Template width must be between 0.5 and 12 inches.");
        if (!double.IsFinite(request.HeightInches) || request.HeightInches is < 0.5 or > 24)
            throw new ArgumentException("Template height must be between 0.5 and 24 inches.");
        if (request.Dpi is not (203 or 300 or 600))
            throw new ArgumentException("Template DPI must be 203, 300 or 600.");
        ArgumentNullException.ThrowIfNull(request.SampleData);
        if (request.SampleData.Count > MaximumSampleValues)
            throw new ArgumentException("A maximum of 500 sample variables is supported.");
        if (request.SampleData.Keys.Any(key => !IsValidSampleName(key)))
            throw new ArgumentException("Sample variable names must start with a letter or underscore and contain only letters, digits, dots, hyphens or underscores.");
        if (request.SampleData.Keys.Distinct(StringComparer.OrdinalIgnoreCase).Count() != request.SampleData.Count)
            throw new ArgumentException("Sample variable names must be unique, ignoring case.");
        if (request.SampleData.Values.Any(value => value?.IndexOfAny(['^', '~']) >= 0))
            throw new ArgumentException("Sample values cannot contain ZPL command introducers '^' or '~'.");
        var totalCharacters = 0;
        foreach (var entry in request.SampleData)
        {
            var valueLength = entry.Value?.Length ?? 0;
            var remainingCharacters = MaximumSampleCharacters - totalCharacters;
            if (entry.Key.Length > remainingCharacters
                || valueLength > remainingCharacters - entry.Key.Length)
                throw new ArgumentException("Template sample data exceeds the 1 MB limit.");
            totalCharacters += entry.Key.Length + valueLength;
        }
    }

    private static bool IsValidSampleName(string name) =>
        name.Length is > 0 and <= 128
        && (IsAsciiLetter(name[0]) || name[0] == '_')
        && name.Skip(1).All(character => IsAsciiLetter(character) || char.IsAsciiDigit(character) || character is '.' or '-' or '_');

    private static bool IsAsciiLetter(char character) =>
        character is >= 'A' and <= 'Z' or >= 'a' and <= 'z';

    private static string ResolveId(string? id) =>
        string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : ValidateId(id);

    private static string ValidateId(string id)
    {
        if (!Guid.TryParseExact(id, "N", out var parsed))
            throw new ArgumentException("The template identifier is invalid.", nameof(id));
        return parsed.ToString("N");
    }
}
