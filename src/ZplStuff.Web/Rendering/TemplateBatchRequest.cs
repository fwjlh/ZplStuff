namespace ZplStuff.Web.Rendering;

public sealed record TemplateBatchRequest(
    string Template,
    IReadOnlyList<IReadOnlyDictionary<string, string?>> Rows);
