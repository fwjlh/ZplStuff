using System.Text.RegularExpressions;

namespace ZplStuff.Core;

public sealed record TemplateVariable(
    string Name,
    int Occurrences,
    string Type,
    IReadOnlyList<string> Formats);

public static class ZplTemplateVariableInspector
{
    private const int MaximumTemplateCharacters = 1_000_000;
    private const int MaximumVariableCount = 500;

    public static IReadOnlyList<TemplateVariable> Inspect(string template, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(template);
        cancellationToken.ThrowIfCancellationRequested();
        if (template.Length > MaximumTemplateCharacters)
            throw new ArgumentException("The template exceeds the 1 MB character limit.", nameof(template));

        var occurrences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var names = new List<string>();
        var formats = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (Match match in TemplatePlaceholderPattern.GetRegex().Matches(template))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var name = match.Groups[1].Value;
            if (!occurrences.TryAdd(name, 1))
            {
                occurrences[name]++;
            }
            else
            {
                if (names.Count == MaximumVariableCount)
                    throw new ArgumentException("A maximum of 500 variables is supported.", nameof(template));
                names.Add(name);
                formats.Add(name, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
            }

            formats[name].Add(match.Groups[2].Success ? match.Groups[2].Value : string.Empty);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return names.Select(name =>
        {
            var rules = formats[name]
                .Where(value => value.Length > 0)
                .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var types = formats[name].Select(GetValueType).Distinct(StringComparer.Ordinal).ToArray();
            var type = types.Length == 0 || types.Length == 1 && types[0] == "Text"
                ? "Text"
                : types.Length == 1 ? types[0] : "Mixed";
            return new TemplateVariable(name, occurrences[name], type, rules);
        }).ToArray();
    }

    private static string GetValueType(string format)
    {
        if (format.Length == 0
            || format.Equals("upper", StringComparison.OrdinalIgnoreCase)
            || format.Equals("lower", StringComparison.OrdinalIgnoreCase))
            return "Text";
        if (format.StartsWith("number", StringComparison.OrdinalIgnoreCase))
            return "Number";
        if (format.StartsWith("date", StringComparison.OrdinalIgnoreCase))
            return "Date";
        return "Text";
    }
}
