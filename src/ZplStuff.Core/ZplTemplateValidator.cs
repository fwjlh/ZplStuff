namespace ZplStuff.Core;

public sealed record TemplateValidationIssue(
    string Code,
    string Message,
    int Offset,
    int Line,
    int Column);

public sealed record TemplateValidationResult(
    IReadOnlyList<ZplDiagnostic> ZplDiagnostics,
    IReadOnlyList<string> ZplWarnings,
    IReadOnlyList<string> MissingVariables,
    IReadOnlyList<string> UnusedVariables,
    IReadOnlyList<TemplateValidationIssue> FormatDiagnostics,
    IReadOnlyList<string> DataDiagnostics);

public static class ZplTemplateValidator
{
    public static TemplateValidationResult Validate(
        string template,
        IReadOnlyDictionary<string, string?> values)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(values);
        if (template.Length > 1_000_000)
            throw new ArgumentException("The template exceeds the 1 MB character limit.", nameof(template));
        if (values.Count > 500)
            throw new ArgumentException("A maximum of 500 sample variables is supported.", nameof(values));

        var inspection = ZplInspector.Inspect(template);
        var validMatches = TemplatePlaceholderPattern.GetRegex().Matches(template)
            .Select(match => (match.Index, match.Length))
            .ToHashSet();
        var formatDiagnostics = TemplatePlaceholderPattern.GetFormattingCandidateRegex()
            .Matches(template)
            .Cast<System.Text.RegularExpressions.Match>()
            .Where(match => !validMatches.Contains((match.Index, match.Length)))
            .Select(match =>
            {
                var (line, column) = GetPosition(template, match.Index);
                var name = match.Groups[1].Value;
                var rule = match.Groups[2].Value;
                return new TemplateValidationIssue(
                    "TPL001",
                    $"Unsupported or malformed formatting rule '{rule}' for variable '{name}'.",
                    match.Index,
                    line,
                    column);
            })
            .ToArray();

        var variables = ZplTemplateVariableInspector.Inspect(template);
        var variableNames = variables.Select(variable => variable.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sampleNames = values.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = variables
            .Where(variable => !sampleNames.Contains(variable.Name)
                || values.First(pair => pair.Key.Equals(variable.Name, StringComparison.OrdinalIgnoreCase)).Value is null)
            .Select(variable => variable.Name)
            .ToArray();
        var unused = values.Keys
            .Where(name => !variableNames.Contains(name))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var dataDiagnostics = new List<string>();
        try
        {
            _ = ZplTemplateRenderer.Render(template, values);
        }
        catch (ArgumentException exception)
        {
            dataDiagnostics.Add(exception.Message);
        }

        return new TemplateValidationResult(
            inspection.Diagnostics,
            inspection.Warnings,
            missing,
            unused,
            formatDiagnostics,
            dataDiagnostics);
    }

    private static (int Line, int Column) GetPosition(string source, int offset)
    {
        var line = 1;
        var column = 1;
        for (var index = 0; index < offset; index++)
        {
            if (source[index] == '\n')
            {
                line++;
                column = 1;
            }
            else
            {
                column++;
            }
        }

        return (line, column);
    }
}
