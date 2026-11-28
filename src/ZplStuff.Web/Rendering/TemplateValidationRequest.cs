namespace ZplStuff.Web.Rendering;

public sealed record TemplateValidationRequest(
    string Template,
    IReadOnlyDictionary<string, string?> Values);
