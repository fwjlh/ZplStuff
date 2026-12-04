using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ZplStuff.Web.Storage;

namespace ZplStuff.Web.Data;

public sealed class DatabaseProfileStore(string dataDirectory) : IDisposable
{
    private const int KeySizeBytes = 32;
    private const int SaltSizeBytes = 16;
    private const int NonceSizeBytes = 12;
    private const int TagSizeBytes = 16;
    private const int Pbkdf2Iterations = 600_000;
    private const int MaximumProfiles = 50;
    private const int MaximumConnectionStringCharacters = 4_096;
    private const int MaximumStoreBytes = 1_000_000;
    private static readonly byte[] AssociatedData = Encoding.UTF8.GetBytes("ZplStuff.DatabaseProfiles.v1");
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };
    private readonly SemaphoreSlim operationGate = new(1, 1);
    private readonly object stateLock = new();
    private readonly string filePath = Path.GetFullPath(Path.Combine(dataDirectory, "Connections", "profiles.json"));
    private byte[]? masterKey;
    private byte[]? salt;
    private List<DatabaseConnectionProfile>? profiles;

    public DatabaseProfileStatus GetStatus()
    {
        EnsureSafeStoragePath(filePath);
        lock (stateLock)
            return new DatabaseProfileStatus(File.Exists(filePath), profiles is not null, profiles?.Count ?? 0);
    }

    public IReadOnlyList<DatabaseProfile> ListProfiles()
    {
        lock (stateLock)
        {
            return profiles?.Select(profile => new DatabaseProfile(profile.Name, profile.Provider, true))
                .OrderBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray() ?? Array.Empty<DatabaseProfile>();
        }
    }

    public DatabaseConnectionProfile? GetProfile(string name)
    {
        lock (stateLock)
            return profiles?.FirstOrDefault(profile => profile.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    public async Task UnlockAsync(string password, CancellationToken cancellationToken)
    {
        ValidatePassword(password);
        lock (stateLock)
        {
            if (profiles is not null)
                return;
        }

        await operationGate.WaitAsync(cancellationToken);
        try
        {
            lock (stateLock)
            {
                if (profiles is not null)
                    return;
            }

            var stored = await ReadEncryptedStoreAsync(cancellationToken);
            byte[] currentSalt;
            try
            {
                currentSalt = stored is null
                    ? RandomNumberGenerator.GetBytes(SaltSizeBytes)
                    : Convert.FromBase64String(stored.Salt);
            }
            catch (FormatException exception)
            {
                throw new InvalidDataException("The encrypted database profile store has an invalid salt.", exception);
            }
            if (currentSalt.Length != SaltSizeBytes)
                throw new InvalidDataException("The encrypted database profile store has an invalid salt.");
            var key = DeriveKey(password, currentSalt);
            List<DatabaseConnectionProfile> decrypted;
            try
            {
                decrypted = stored is null
                    ? []
                    : DecryptProfiles(stored, key);
                ValidateProfiles(decrypted);
                if (stored is null)
                    await WriteEncryptedStoreAsync(decrypted, key, currentSalt, cancellationToken);
            }
            catch (CryptographicException)
            {
                CryptographicOperations.ZeroMemory(key);
                throw new ArgumentException("The database profile master password is incorrect.");
            }
            catch
            {
                CryptographicOperations.ZeroMemory(key);
                throw;
            }

            lock (stateLock)
            {
                ClearSecrets();
                masterKey = key;
                salt = currentSalt;
                profiles = decrypted;
            }
        }
        finally
        {
            operationGate.Release();
        }
    }

    public async Task SaveProfileAsync(
        DatabaseProfileSaveRequest request,
        CancellationToken cancellationToken)
    {
        ValidateProfileRequest(request);
        await operationGate.WaitAsync(cancellationToken);
        try
        {
            var current = GetUnlockedState();
            var updated = current.Profiles.ToList();
            var existingIndex = updated.FindIndex(profile =>
                profile.Name.Equals(request.Name, StringComparison.OrdinalIgnoreCase));
            var profile = new DatabaseConnectionProfile(
                request.Name.Trim(),
                request.Provider,
                request.ConnectionString);
            if (existingIndex >= 0)
                updated[existingIndex] = profile;
            else
            {
                if (updated.Count >= MaximumProfiles)
                    throw new InvalidOperationException("A maximum of 50 database profiles is supported.");
                updated.Add(profile);
            }

            ValidateProfiles(updated);
            await WriteEncryptedStoreAsync(updated, current.Key, current.Salt, cancellationToken);
            lock (stateLock)
                profiles = updated;
        }
        finally
        {
            operationGate.Release();
        }
    }

    public async Task DeleteProfileAsync(string name, CancellationToken cancellationToken)
    {
        if (!IsValidProfileName(name))
            throw new ArgumentException("The database profile name is invalid.", nameof(name));

        await operationGate.WaitAsync(cancellationToken);
        try
        {
            var current = GetUnlockedState();
            var updated = current.Profiles
                .Where(profile => !profile.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (updated.Count == current.Profiles.Count)
                throw new KeyNotFoundException("The database profile was not found.");

            await WriteEncryptedStoreAsync(updated, current.Key, current.Salt, cancellationToken);
            lock (stateLock)
                profiles = updated;
        }
        finally
        {
            operationGate.Release();
        }
    }

    public async Task LockAsync(CancellationToken cancellationToken)
    {
        await operationGate.WaitAsync(cancellationToken);
        try
        {
            lock (stateLock)
                ClearSecrets();
        }
        finally
        {
            operationGate.Release();
        }
    }

    public void Dispose()
    {
        lock (stateLock)
            ClearSecrets();
        operationGate.Dispose();
    }

    private async Task<EncryptedProfileFile?> ReadEncryptedStoreAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(filePath))
            return null;
        var json = await ReadBoundedStoreAsync(cancellationToken);
        try
        {
            var stored = JsonSerializer.Deserialize<EncryptedProfileFile>(json, JsonOptions);
            if (stored is null || string.IsNullOrWhiteSpace(stored.Salt)
                || string.IsNullOrWhiteSpace(stored.Nonce) || string.IsNullOrWhiteSpace(stored.Tag)
                || string.IsNullOrWhiteSpace(stored.Ciphertext))
                throw new InvalidDataException("The encrypted database profile store is invalid.");
            return stored;
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The encrypted database profile store is not valid JSON.", exception);
        }
    }

    private async Task<string> ReadBoundedStoreAsync(CancellationToken cancellationToken)
    {
        EnsureSafeStoragePath(filePath);
        RestrictUnixPermissions(filePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        await using var stream = new FileStream(
            filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 8192,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        if (stream.Length > MaximumStoreBytes)
            throw new InvalidDataException("The encrypted database profile store exceeds the 1 MB limit.");

        using var content = new MemoryStream();
        var buffer = new byte[8192];
        while (true)
        {
            var read = await stream.ReadAsync(buffer, cancellationToken);
            if (read == 0)
                break;
            if (content.Length + read > MaximumStoreBytes)
                throw new InvalidDataException("The encrypted database profile store exceeds the 1 MB limit.");
            content.Write(buffer, 0, read);
        }

        try
        {
            return StrictUtf8.GetString(content.ToArray());
        }
        catch (DecoderFallbackException exception)
        {
            throw new InvalidDataException("The encrypted database profile store is not valid UTF-8.", exception);
        }
    }

    private static List<DatabaseConnectionProfile> DecryptProfiles(
        EncryptedProfileFile stored,
        byte[] key)
    {
        if (stored.Salt.Length != 24 || stored.Nonce.Length != 16 || stored.Tag.Length != 24
            || stored.Ciphertext.Length > ((MaximumStoreBytes + 2) / 3) * 4)
            throw new InvalidDataException("The encrypted database profile store has invalid fields.");

        byte[] nonce;
        byte[] tag;
        byte[] ciphertext;
        try
        {
            nonce = Convert.FromBase64String(stored.Nonce);
            tag = Convert.FromBase64String(stored.Tag);
            ciphertext = Convert.FromBase64String(stored.Ciphertext);
        }
        catch (FormatException exception)
        {
            throw new InvalidDataException("The encrypted database profile store has invalid fields.", exception);
        }

        if (nonce.Length != NonceSizeBytes || tag.Length != TagSizeBytes || ciphertext.Length > MaximumStoreBytes)
            throw new InvalidDataException("The encrypted database profile store has invalid fields.");

        var plaintext = new byte[ciphertext.Length];
        try
        {
            using var aes = new AesGcm(key, TagSizeBytes);
            aes.Decrypt(nonce, ciphertext, tag, plaintext, AssociatedData);
            try
            {
                return JsonSerializer.Deserialize<List<DatabaseConnectionProfile>>(plaintext, JsonOptions)
                    ?? throw new InvalidDataException("The decrypted database profile list is invalid.");
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException("The decrypted database profile list is invalid JSON.", exception);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    private async Task WriteEncryptedStoreAsync(
        IReadOnlyList<DatabaseConnectionProfile> items,
        byte[] key,
        byte[] currentSalt,
        CancellationToken cancellationToken)
    {
        var plaintext = JsonSerializer.SerializeToUtf8Bytes(items, JsonOptions);
        if (plaintext.Length > MaximumStoreBytes)
            throw new InvalidOperationException("The encrypted database profile store exceeds the 1 MB limit.");

        var nonce = RandomNumberGenerator.GetBytes(NonceSizeBytes);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSizeBytes];
        try
        {
            using var aes = new AesGcm(key, TagSizeBytes);
            aes.Encrypt(nonce, plaintext, ciphertext, tag, AssociatedData);
            var envelope = new EncryptedProfileFile(
                Convert.ToBase64String(currentSalt),
                Convert.ToBase64String(nonce),
                Convert.ToBase64String(tag),
                Convert.ToBase64String(ciphertext));
            var json = JsonSerializer.Serialize(envelope, JsonOptions);
            await WriteAtomicallyAsync(json, cancellationToken);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    private async Task WriteAtomicallyAsync(string json, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(filePath)!;
        EnsureSafeStoragePath(filePath);
        Directory.CreateDirectory(directory);
        RestrictUnixPermissions(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var temporaryPath = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        EnsureSafeStoragePath(temporaryPath);
        try
        {
            await PrivateFileWriter.WriteNewAsync(temporaryPath, Encoding.UTF8.GetBytes(json), cancellationToken);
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

    private (List<DatabaseConnectionProfile> Profiles, byte[] Key, byte[] Salt) GetUnlockedState()
    {
        lock (stateLock)
        {
            if (profiles is null || masterKey is null || salt is null)
                throw new InvalidOperationException("Unlock the encrypted database profile store first.");
            return (profiles, masterKey, salt);
        }
    }

    private void ClearSecrets()
    {
        if (masterKey is not null)
            CryptographicOperations.ZeroMemory(masterKey);
        masterKey = null;
        salt = null;
        profiles = null;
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
            ?? throw new InvalidDataException("The encrypted profile store path has no filesystem root.");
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
                throw new InvalidDataException("The encrypted profile store cannot use symbolic links or filesystem reparse points.");
            if (!File.Exists(current) && !Directory.Exists(current))
                continue;

            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("The encrypted profile store cannot use symbolic links or filesystem reparse points.");
        }
    }

    private static byte[] DeriveKey(string password, byte[] currentSalt) =>
        Rfc2898DeriveBytes.Pbkdf2(
            password, currentSalt, Pbkdf2Iterations, HashAlgorithmName.SHA256, KeySizeBytes);

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 12 or > 1_024)
            throw new ArgumentException("The master password must contain 12–1,024 characters.");
    }

    private static void ValidateProfileRequest(DatabaseProfileSaveRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!IsValidProfileName(request.Name))
            throw new ArgumentException("Profile names must start with a letter or underscore and contain only letters, digits, hyphens or underscores.");
        if (request.Provider is not ("SqlServer" or "Sqlite"))
            throw new ArgumentException("Choose SqlServer or Sqlite as the database provider.");
        if (string.IsNullOrWhiteSpace(request.ConnectionString)
            || request.ConnectionString.Length > MaximumConnectionStringCharacters)
            throw new ArgumentException("Connection strings must contain 1–4,096 characters.");
    }

    private static void ValidateProfiles(IReadOnlyList<DatabaseConnectionProfile> items)
    {
        if (items.Count > MaximumProfiles)
            throw new InvalidDataException("The encrypted database profile store contains too many profiles.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var profile in items)
        {
            ValidateProfileRequest(new DatabaseProfileSaveRequest(
                profile.Name, profile.Provider, profile.ConnectionString));
            if (!names.Add(profile.Name))
                throw new InvalidDataException("The encrypted database profile store contains duplicate profile names.");
        }
    }

    private static bool IsValidProfileName(string name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Length <= 64
        && (char.IsAsciiLetter(name[0]) || name[0] == '_')
        && name.Skip(1).All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');

    private sealed record EncryptedProfileFile(string Salt, string Nonce, string Tag, string Ciphertext);
}
