namespace ZplStuff.Web.Rendering;

public sealed record TemplatePreviewRequest(
    string Template,
    IReadOnlyDictionary<string, string?> Values,
    double WidthInches,
    double HeightInches,
    int Dpi);
