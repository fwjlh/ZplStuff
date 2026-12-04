using System.Text;
using System.Text.Json;

namespace ZplStuff.Web.Printing;

public sealed class PrinterProfileStore(string dataDirectory) : IDisposable
{
    private const int MaximumProfiles = 50;
    private const int MaximumFileBytes = 1_000_000;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private readonly SemaphoreSlim operationGate = new(1, 1);
    private readonly string filePath = Path.GetFullPath(Path.Combine(dataDirectory, "Printers", "profiles.json"));

    public async Task<IReadOnlyList<PrinterProfile>> ListAsync(CancellationToken cancellationToken)
    {
        var profiles = await ReadProfilesAsync(cancellationToken);
        return profiles.OrderBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public async Task<PrinterProfile?> GetAsync(string name, CancellationToken cancellationToken)
    {
        if (!IsValidProfileName(name))
            return null;
        var profiles = await ReadProfilesAsync(cancellationToken);
        return profiles.FirstOrDefault(profile => profile.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    public async Task SaveAsync(PrinterProfileSaveRequest request, CancellationToken cancellationToken)
    {
        ValidateRequest(request);
        await operationGate.WaitAsync(cancellationToken);
        try
        {
            var profiles = (await ReadProfilesAsync(cancellationToken)).ToList();
            var index = profiles.FindIndex(profile =>
                profile.Name.Equals(request.Name, StringComparison.OrdinalIgnoreCase));
            var updated = new PrinterProfile(request.Name, request.Host, request.Port, true);
            if (index >= 0)
                profiles[index] = updated;
            else
            {
                if (profiles.Count >= MaximumProfiles)
                    throw new InvalidOperationException("A maximum of 50 saved printer profiles is supported.");
                profiles.Add(updated);
            }

            await WriteAtomicallyAsync(profiles, cancellationToken);
        }
        finally
        {
            operationGate.Release();
        }
    }

    public async Task DeleteAsync(string name, CancellationToken cancellationToken)
    {
        if (!IsValidProfileName(name))
            throw new ArgumentException("The printer profile name is invalid.", nameof(name));

        await operationGate.WaitAsync(cancellationToken);
        try
        {
            var profiles = (await ReadProfilesAsync(cancellationToken)).ToList();
            var removed = profiles.RemoveAll(profile =>
                profile.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (removed == 0)
                throw new KeyNotFoundException("The saved printer profile was not found.");

            await WriteAtomicallyAsync(profiles, cancellationToken);
        }
        finally
        {
            operationGate.Release();
        }
    }

    public void Dispose() => operationGate.Dispose();

    private async Task<IReadOnlyList<PrinterProfile>> ReadProfilesAsync(CancellationToken cancellationToken)
    {
        EnsureSafeStoragePath(filePath);
        if (!File.Exists(filePath))
            return Array.Empty<PrinterProfile>();

        var json = await ReadBoundedJsonAsync(cancellationToken);
        List<PrinterProfile> profiles;
        try
        {
            profiles = JsonSerializer.Deserialize<List<PrinterProfile>>(json, JsonOptions)
                ?? throw new InvalidDataException("The saved printer profile file is invalid.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The saved printer profile file is not valid JSON.", exception);
        }

        ValidateProfiles(profiles);
        return profiles.Select(profile => profile with { IsSaved = true }).ToArray();
    }

    private async Task<string> ReadBoundedJsonAsync(CancellationToken cancellationToken)
    {
        EnsureSafeStoragePath(filePath);
        RestrictUnixPermissions(filePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        await using var stream = new FileStream(
            filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 8192,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        if (stream.Length > MaximumFileBytes)
            throw new InvalidDataException("The saved printer profile file exceeds the 1 MB limit.");

        using var content = new MemoryStream();
        var buffer = new byte[8192];
        while (true)
        {
            var read = await stream.ReadAsync(buffer, cancellationToken);
            if (read == 0)
                break;
            if (content.Length + read > MaximumFileBytes)
                throw new InvalidDataException("The saved printer profile file exceeds the 1 MB limit.");
            content.Write(buffer, 0, read);
        }

        try
        {
            return StrictUtf8.GetString(content.ToArray());
        }
        catch (DecoderFallbackException exception)
        {
            throw new InvalidDataException("The saved printer profile file is not valid UTF-8.", exception);
        }
    }

    private async Task WriteAtomicallyAsync(
        IReadOnlyList<PrinterProfile> profiles,
        CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(profiles, JsonOptions);
        if (Encoding.UTF8.GetByteCount(json) > MaximumFileBytes)
            throw new InvalidOperationException("The saved printer profile file exceeds the 1 MB limit.");

        var directory = Path.GetDirectoryName(filePath)!;
        EnsureSafeStoragePath(filePath);
        Directory.CreateDirectory(directory);
        RestrictUnixPermissions(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var temporaryPath = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        EnsureSafeStoragePath(temporaryPath);
        try
        {
            await File.WriteAllTextAsync(temporaryPath, json, cancellationToken);
            RestrictUnixPermissions(temporaryPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            EnsureSafeStoragePath(filePath);
            File.Move(temporaryPath, filePath, true);
            RestrictUnixPermissions(filePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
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

    private static void EnsureSafeStoragePath(string targetPath)
    {
        var fullPath = Path.GetFullPath(targetPath);
        var root = Path.GetPathRoot(fullPath)
            ?? throw new InvalidDataException("The saved printer profile path has no filesystem root.");
        var current = root;
        var relativePath = Path.GetRelativePath(root, fullPath);
        foreach (var segment in relativePath.Split(
            [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            var fileInfo = new FileInfo(current);
            var directoryInfo = new DirectoryInfo(current);
            if (fileInfo.LinkTarget is not null || directoryInfo.LinkTarget is not null)
                throw new InvalidDataException("Saved printer profiles cannot use symbolic links or filesystem reparse points.");
            if (!File.Exists(current) && !Directory.Exists(current))
                continue;

            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Saved printer profiles cannot use symbolic links or filesystem reparse points.");
        }
    }

    private static void ValidateProfiles(IReadOnlyList<PrinterProfile> profiles)
    {
        if (profiles.Count > MaximumProfiles)
            throw new InvalidDataException("The saved printer profile file contains too many profiles.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var profile in profiles)
        {
            if (profile is null)
                throw new InvalidDataException("The saved printer profile file contains an empty entry.");

            try
            {
                ValidateRequest(new PrinterProfileSaveRequest(profile.Name, profile.Host, profile.Port));
            }
            catch (ArgumentException exception)
            {
                throw new InvalidDataException("The saved printer profile file contains an invalid profile.", exception);
            }

            if (!names.Add(profile.Name))
                throw new InvalidDataException("The saved printer profile file contains duplicate names.");
        }
    }

    private static void ValidateRequest(PrinterProfileSaveRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!IsValidProfileName(request.Name))
            throw new ArgumentException("Printer profile names must start with a letter or underscore and contain only letters, digits, hyphens or underscores.");
        if (!IsValidPrinterHost(request.Host))
            throw new ArgumentException("Enter a valid printer host name or IP address.");
        if (request.Port is < 1 or > 65535)
            throw new ArgumentException("Printer port must be between 1 and 65,535.");
    }

    private static bool IsValidPrinterHost(string host) => PrinterHostValidator.IsValid(host);

    private static bool IsValidProfileName(string name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Length <= 64
        && (char.IsAsciiLetter(name[0]) || name[0] == '_')
        && name.Skip(1).All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
}
