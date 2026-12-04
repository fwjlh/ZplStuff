namespace ZplStuff.Web.Data;

public sealed record DatabaseConnectionProfile(
    string Name,
    string Provider,
    string ConnectionString);

public sealed record DatabaseProfileSaveRequest(
    string Name,
    string Provider,
    string ConnectionString);

public sealed record DatabaseProfileUnlockRequest(string Password);

public sealed record DatabaseProfileTestRequest(string Name);

public sealed record DatabaseProfileStatus(
    bool HasEncryptedStore,
    bool IsUnlocked,
    int ProfileCount);
