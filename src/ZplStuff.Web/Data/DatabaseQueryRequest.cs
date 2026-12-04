namespace ZplStuff.Web.Data;

public sealed record DatabaseQueryRequest(
    string ConnectionName,
    string Query,
    IReadOnlyDictionary<string, string?> Parameters);

public sealed record DatabaseProfile(string Name, string Provider, bool IsEncrypted = false);

public sealed record DatabaseQueryResult(
    IReadOnlyList<IReadOnlyDictionary<string, string?>> Rows,
    int RowCount);
