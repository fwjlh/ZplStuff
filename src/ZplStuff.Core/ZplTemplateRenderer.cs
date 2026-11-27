using System.Text.RegularExpressions;

namespace ZplStuff.Core;

public sealed record TemplateRenderResult(
    string Zpl,
    IReadOnlyList<string> MissingVariables,
    IReadOnlyList<string> UnusedVariables);

public static partial class ZplTemplateRenderer
{
    private const int MaximumTemplateCharacters = 1_000_000;
    private const int MaximumVariableCount = 500;

    [GeneratedRegex(@"\{\{\s*([A-Za-z_][A-Za-z0-9_.-]*)\s*\}\}", RegexOptions.CultureInvariant)]
    private static partial Regex PlaceholderPattern();

    public static TemplateRenderResult Render(
        string template,
        IReadOnlyDictionary<string, string?> values)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(values);

        if (template.Length > MaximumTemplateCharacters)
            throw new ArgumentException("The template exceeds the 1 MB character limit.", nameof(template));
        if (values.Count > MaximumVariableCount)
            throw new ArgumentException("A maximum of 500 variables is supported.", nameof(values));

        var availableValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in values)
        {
            if (string.IsNullOrWhiteSpace(entry.Key))
                throw new ArgumentException("Variable names cannot be empty.", nameof(values));
            if (entry.Value is not null)
                availableValues[entry.Key] = entry.Value;
        }

        var usedVariables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var missingVariables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var output = PlaceholderPattern().Replace(template, match =>
        {
            var variableName = match.Groups[1].Value;
            if (!availableValues.TryGetValue(variableName, out var value))
            {
                missingVariables.Add(variableName);
                return match.Value;
            }

            usedVariables.Add(variableName);
            return value;
        });

        var unusedVariables = availableValues.Keys
            .Where(name => !usedVariables.Contains(name))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new TemplateRenderResult(
            output,
            missingVariables.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray(),
            unusedVariables);
    }
}
