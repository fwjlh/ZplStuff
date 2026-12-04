namespace ZplStuff.Web.Templates;

public sealed record TemplateSaveRequest(
    string? Id,
    string Name,
    string Zpl,
    double WidthInches,
    double HeightInches,
    int Dpi,
    IReadOnlyDictionary<string, string?> SampleData);

public sealed record TemplateDefinition(
    string Id,
    string Name,
    int Version,
    string Zpl,
    double WidthInches,
    double HeightInches,
    int Dpi,
    IReadOnlyDictionary<string, string?> SampleData,
    DateTimeOffset UpdatedUtc);

public sealed record TemplateListItem(
    string Id,
    string Name,
    int Version,
    DateTimeOffset UpdatedUtc);

public sealed record TemplateVersionItem(
    int Version,
    DateTimeOffset SavedUtc);
