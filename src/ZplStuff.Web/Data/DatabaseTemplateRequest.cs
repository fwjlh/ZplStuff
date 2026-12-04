namespace ZplStuff.Web.Data;

public sealed record DatabaseTemplateRequest(
    string ConnectionName,
    string Query,
    IReadOnlyDictionary<string, string?> Parameters,
    string Template);
