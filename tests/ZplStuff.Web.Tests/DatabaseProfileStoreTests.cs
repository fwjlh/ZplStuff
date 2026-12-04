using System.Text.Json;
using Xunit;
using ZplStuff.Web.Data;

namespace ZplStuff.Web.Tests;

public sealed class DatabaseProfileStoreTests
{
    [Fact]
    public async Task Unlock_Save_LockAndReload_EncryptsConnectionStringsAtRest()
    {
        var directory = CreateTemporaryDirectory();
        const string password = "correct horse battery staple";
        const string connectionString = "Data Source=private-customer.db";
        try
        {
            using (var store = new DatabaseProfileStore(directory))
            {
                await store.UnlockAsync(password, CancellationToken.None);
                await store.SaveProfileAsync(
                    new DatabaseProfileSaveRequest("Warehouse", "Sqlite", connectionString),
                    CancellationToken.None);

                var file = await File.ReadAllTextAsync(Path.Combine(directory, "Connections", "profiles.json"));
                Assert.DoesNotContain(connectionString, file);
                Assert.DoesNotContain(password, file);
                Assert.True(store.GetStatus().IsUnlocked);

                await store.LockAsync(CancellationToken.None);
                Assert.False(store.GetStatus().IsUnlocked);
                Assert.Empty(store.ListProfiles());
            }

            using var reloaded = new DatabaseProfileStore(directory);
            await reloaded.UnlockAsync(password, CancellationToken.None);

            var profile = Assert.Single(reloaded.ListProfiles());
            Assert.Equal("Warehouse", profile.Name);
            Assert.Equal("Sqlite", profile.Provider);
            Assert.True(profile.IsEncrypted);
            Assert.Equal(connectionString, reloaded.GetProfile("warehouse")!.ConnectionString);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task UnlockAsync_WrongPassword_RejectsAccess()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using (var store = new DatabaseProfileStore(directory))
            {
                await store.UnlockAsync("correct horse battery staple", CancellationToken.None);
                await store.SaveProfileAsync(
                    new DatabaseProfileSaveRequest("Warehouse", "Sqlite", "Data Source=warehouse.db"),
                    CancellationToken.None);
                await store.LockAsync(CancellationToken.None);
            }

            using var lockedStore = new DatabaseProfileStore(directory);
            await Assert.ThrowsAsync<ArgumentException>(() =>
                lockedStore.UnlockAsync("incorrect password value", CancellationToken.None));
            Assert.Empty(lockedStore.ListProfiles());
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task UnlockAsync_RejectsTamperedEncryptedPayload()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using (var store = new DatabaseProfileStore(directory))
            {
                await store.UnlockAsync("correct horse battery staple", CancellationToken.None);
                await store.SaveProfileAsync(
                    new DatabaseProfileSaveRequest("Warehouse", "Sqlite", "Data Source=warehouse.db"),
                    CancellationToken.None);
                await store.LockAsync(CancellationToken.None);
            }

            var path = Path.Combine(directory, "Connections", "profiles.json");
            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            var root = document.RootElement;
            var ciphertext = Convert.FromBase64String(root.GetProperty("ciphertext").GetString()!);
            ciphertext[0] ^= 1;
            var tampered = JsonSerializer.Serialize(new
            {
                salt = root.GetProperty("salt").GetString(),
                nonce = root.GetProperty("nonce").GetString(),
                tag = root.GetProperty("tag").GetString(),
                ciphertext = Convert.ToBase64String(ciphertext)
            });
            await File.WriteAllTextAsync(path, tampered);

            using var reloaded = new DatabaseProfileStore(directory);
            await Assert.ThrowsAsync<ArgumentException>(() =>
                reloaded.UnlockAsync("correct horse battery staple", CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveProfileAsync_RequiresUnlockedStore()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new DatabaseProfileStore(directory);

            await Assert.ThrowsAsync<InvalidOperationException>(() => store.SaveProfileAsync(
                new DatabaseProfileSaveRequest("Warehouse", "Sqlite", "Data Source=warehouse.db"),
                CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveProfileAsync_UpdatesExistingNameIgnoringCase()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new DatabaseProfileStore(directory);
            await store.UnlockAsync("correct horse battery staple", CancellationToken.None);
            await store.SaveProfileAsync(
                new DatabaseProfileSaveRequest("Warehouse", "Sqlite", "Data Source=first.db"),
                CancellationToken.None);
            await store.SaveProfileAsync(
                new DatabaseProfileSaveRequest("warehouse", "Sqlite", "Data Source=second.db"),
                CancellationToken.None);

            Assert.Single(store.ListProfiles());
            Assert.Equal("Data Source=second.db", store.GetProfile("WAREHOUSE")!.ConnectionString);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveProfileAsync_RejectsInvalidProfileName()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new DatabaseProfileStore(directory);
            await store.UnlockAsync("correct horse battery staple", CancellationToken.None);

            await Assert.ThrowsAsync<ArgumentException>(() => store.SaveProfileAsync(
                new DatabaseProfileSaveRequest("Warehouse DB", "Sqlite", "Data Source=warehouse.db"),
                CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveProfileAsync_RejectsConnectionStringAboveFourKilobytes()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new DatabaseProfileStore(directory);
            await store.UnlockAsync("correct horse battery staple", CancellationToken.None);

            await Assert.ThrowsAsync<ArgumentException>(() => store.SaveProfileAsync(
                new DatabaseProfileSaveRequest("Warehouse", "Sqlite", new string('x', 4_097)),
                CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task DeleteProfileAsync_UnknownNameReturnsNotFound()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new DatabaseProfileStore(directory);
            await store.UnlockAsync("correct horse battery staple", CancellationToken.None);

            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                store.DeleteProfileAsync("Missing", CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveProfileAsync_RejectsUnsupportedProvider()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new DatabaseProfileStore(directory);
            await store.UnlockAsync("correct horse battery staple", CancellationToken.None);

            await Assert.ThrowsAsync<ArgumentException>(() => store.SaveProfileAsync(
                new DatabaseProfileSaveRequest("Warehouse", "Oracle", "Server=example"),
                CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task DeleteProfileAsync_RemovesEncryptedProfile()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new DatabaseProfileStore(directory);
            await store.UnlockAsync("correct horse battery staple", CancellationToken.None);
            await store.SaveProfileAsync(
                new DatabaseProfileSaveRequest("Warehouse", "Sqlite", "Data Source=warehouse.db"),
                CancellationToken.None);

            await store.DeleteProfileAsync("warehouse", CancellationToken.None);

            Assert.Empty(store.ListProfiles());
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task UnlockAsync_RejectsEncryptedStoreAboveOneMegabyte()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var connectionDirectory = Path.Combine(directory, "Connections");
            Directory.CreateDirectory(connectionDirectory);
            await File.WriteAllTextAsync(
                Path.Combine(connectionDirectory, "profiles.json"),
                new string('x', 1_000_001));
            using var store = new DatabaseProfileStore(directory);

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                store.UnlockAsync("correct horse battery staple", CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task UnlockAsync_RejectsInvalidUtf8Store()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var connectionDirectory = Path.Combine(directory, "Connections");
            Directory.CreateDirectory(connectionDirectory);
            await File.WriteAllBytesAsync(Path.Combine(connectionDirectory, "profiles.json"), [0x7b, 0xff, 0x7d]);
            using var store = new DatabaseProfileStore(directory);
            var exception = await Assert.ThrowsAsync<InvalidDataException>(
                () => store.UnlockAsync("correct horse battery staple", CancellationToken.None));
            Assert.Contains("UTF-8", exception.Message);
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public async Task UnlockAsync_RejectsShortMasterPassword()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new DatabaseProfileStore(directory);

            await Assert.ThrowsAsync<ArgumentException>(() =>
                store.UnlockAsync("short", CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveProfileAsync_RejectsMoreThanFiftyProfiles()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new DatabaseProfileStore(directory);
            await store.UnlockAsync("correct horse battery staple", CancellationToken.None);
            for (var index = 0; index < 50; index++)
            {
                await store.SaveProfileAsync(
                    new DatabaseProfileSaveRequest("Profile" + index, "Sqlite", "Data Source=db" + index + ".db"),
                    CancellationToken.None);
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => store.SaveProfileAsync(
                new DatabaseProfileSaveRequest("Profile50", "Sqlite", "Data Source=db50.db"),
                CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task UnlockAsync_RejectsConnectionsDirectorySymbolicLink()
    {
        var directory = CreateTemporaryDirectory();
        var outside = CreateTemporaryDirectory();
        try
        {
            try
            {
                Directory.CreateSymbolicLink(Path.Combine(directory, "Connections"), outside);
            }
            catch (Exception exception) when (exception is UnauthorizedAccessException
                or PlatformNotSupportedException or IOException)
            {
                return;
            }

            using var store = new DatabaseProfileStore(directory);
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                store.UnlockAsync("correct horse battery staple", CancellationToken.None));
            Assert.Empty(Directory.EnumerateFileSystemEntries(outside));
        }
        finally
        {
            Directory.Delete(directory, true);
            Directory.Delete(outside, true);
        }
    }

    [Fact]
    public async Task UnlockAsync_RejectsEncryptedStoreFileSymbolicLink()
    {
        var directory = CreateTemporaryDirectory();
        var outside = CreateTemporaryDirectory();
        try
        {
            var connectionDirectory = Path.Combine(directory, "Connections");
            Directory.CreateDirectory(connectionDirectory);
            var externalFile = Path.Combine(outside, "profiles.json");
            await File.WriteAllTextAsync(externalFile, "{}");
            try
            {
                File.CreateSymbolicLink(Path.Combine(connectionDirectory, "profiles.json"), externalFile);
            }
            catch (Exception exception) when (exception is UnauthorizedAccessException
                or PlatformNotSupportedException or IOException)
            {
                return;
            }

            using var store = new DatabaseProfileStore(directory);
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                store.UnlockAsync("correct horse battery staple", CancellationToken.None));
            Assert.Equal("{}", await File.ReadAllTextAsync(externalFile));
        }
        finally
        {
            Directory.Delete(directory, true);
            Directory.Delete(outside, true);
        }
    }

    [Fact]
    public void GetStatus_RejectsConnectionsDirectorySymbolicLink()
    {
        var directory = CreateTemporaryDirectory();
        var outside = CreateTemporaryDirectory();
        try
        {
            try
            {
                Directory.CreateSymbolicLink(Path.Combine(directory, "Connections"), outside);
            }
            catch (Exception exception) when (exception is UnauthorizedAccessException
                or PlatformNotSupportedException or IOException)
            {
                return;
            }

            using var store = new DatabaseProfileStore(directory);
            Assert.Throws<InvalidDataException>(() => store.GetStatus());
        }
        finally
        {
            Directory.Delete(directory, true);
            Directory.Delete(outside, true);
        }
    }

    [Fact]
    public async Task SaveProfileAsync_RestrictsVaultFilesToOwnerOnUnix()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new DatabaseProfileStore(directory);
            await store.UnlockAsync("correct horse battery staple", CancellationToken.None);
            await store.SaveProfileAsync(
                new DatabaseProfileSaveRequest("Warehouse", "Sqlite", "Data Source=warehouse.db"),
                CancellationToken.None);

            var connections = Path.Combine(directory, "Connections");
            Assert.Empty(Directory.EnumerateFiles(connections, "*.tmp", SearchOption.TopDirectoryOnly));
            if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS() && !OperatingSystem.IsFreeBSD())
                return;

            var file = Path.Combine(connections, "profiles.json");
            Assert.Equal(
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                File.GetUnixFileMode(connections));
            Assert.Equal(
                UnixFileMode.UserRead | UnixFileMode.UserWrite,
                File.GetUnixFileMode(file));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task UnlockAsync_ConcurrentCallsLeaveOneUnlockedStore()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            using var store = new DatabaseProfileStore(directory);
            var unlocks = Enumerable.Range(0, 8)
                .Select(_ => Task.Run(() => store.UnlockAsync(
                    "correct horse battery staple", CancellationToken.None)));

            await Task.WhenAll(unlocks);

            Assert.True(store.GetStatus().IsUnlocked);
            Assert.Empty(store.ListProfiles());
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
