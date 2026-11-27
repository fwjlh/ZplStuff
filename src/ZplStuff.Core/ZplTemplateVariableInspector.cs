using System.Text.RegularExpressions;

namespace ZplStuff.Core;

public sealed record TemplateVariable(string Name, int Occurrences);

public static class ZplTemplateVariableInspector
{
    private const int MaximumTemplateCharacters = 1_000_000;
    private const int MaximumVariableCount = 500;

    public static IReadOnlyList<TemplateVariable> Inspect(string template)
    {
        ArgumentNullException.ThrowIfNull(template);
        if (template.Length > MaximumTemplateCharacters)
            throw new ArgumentException("The template exceeds the 1 MB character limit.", nameof(template));

        var occurrences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var names = new List<string>();
        foreach (Match match in TemplatePlaceholderPattern.GetRegex().Matches(template))
        {
            var name = match.Groups[1].Value;
            if (!occurrences.TryAdd(name, 1))
            {
                occurrences[name]++;
                continue;
            }

            if (names.Count == MaximumVariableCount)
                throw new ArgumentException("A maximum of 500 variables is supported.", nameof(template));

            names.Add(name);
        }

        return names.Select(name => new TemplateVariable(name, occurrences[name])).ToArray();
    }
}
