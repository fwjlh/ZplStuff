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
    private const int MaximumFormatDiagnostics = 2_000;
    public static TemplateValidationResult Validate(
        string template,
        IReadOnlyDictionary<string, string?> values,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(template);
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(values);
        if (template.Length > 1_000_000)
            throw new ArgumentException("The template exceeds the 1 MB character limit.", nameof(template));
        ValidateSampleData(values, cancellationToken);
        var sampleValues = values.ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.OrdinalIgnoreCase);
        var inspection = ZplInspector.Inspect(template, cancellationToken);
        var formatDiagnostics = new List<TemplateValidationIssue>();
        var positionOffset = 0;
        var currentLine = 1;
        var currentColumn = 1;
        foreach (System.Text.RegularExpressions.Match match in TemplatePlaceholderPattern.GetFormattingCandidateRegex().Matches(template))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (TemplatePlaceholderPattern.GetRegex().IsMatch(match.Value))
                continue;

            var (line, column) = GetPosition(
                template, match.Index, ref positionOffset, ref currentLine, ref currentColumn);
            if (formatDiagnostics.Count == MaximumFormatDiagnostics - 1)
            {
                formatDiagnostics.Add(new TemplateValidationIssue(
                    "TPL999",
                    "Further formatting diagnostics were suppressed after the 2,000-item limit.",
                    match.Index,
                    line,
                    column));
                break;
            }

            var name = match.Groups[1].Value;
            var rule = match.Groups[2].Value;
            formatDiagnostics.Add(new TemplateValidationIssue(
                "TPL001",
                $"Unsupported or malformed formatting rule '{rule}' for variable '{name}'.",
                match.Index,
                line,
                column));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var variables = ZplTemplateVariableInspector.Inspect(template, cancellationToken);
        var variableNames = variables.Select(variable => variable.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = variables
            .Where(variable => !sampleValues.TryGetValue(variable.Name, out var value) || value is null)
            .Select(variable => variable.Name)
            .ToArray();
        var unused = sampleValues.Keys
            .Where(name => !variableNames.Contains(name))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var dataDiagnostics = new List<string>();
        try
        {
            _ = ZplTemplateRenderer.Render(template, values, cancellationToken);
        }
        catch (ArgumentException exception)
        {
            dataDiagnostics.Add(exception.Message);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new TemplateValidationResult(
            inspection.Diagnostics,
            inspection.Warnings,
            missing,
            unused,
            formatDiagnostics,
            dataDiagnostics);
    }

    private static void ValidateSampleData(IReadOnlyDictionary<string, string?> values, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (values.Count > 500)
            throw new ArgumentException("A maximum of 500 sample variables is supported.", nameof(values));

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var totalCharacters = 0;
        foreach (var entry in values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!names.Add(entry.Key))
                throw new ArgumentException("Sample variable names must be unique, ignoring case.", nameof(values));
            var valueLength = entry.Value?.Length ?? 0;
            var remainingCharacters = 1_000_000 - totalCharacters;
            if (entry.Key.Length > remainingCharacters
                || valueLength > remainingCharacters - entry.Key.Length)
                throw new ArgumentException("Template sample data exceeds the 1 MB limit.", nameof(values));
            totalCharacters += entry.Key.Length + valueLength;
        }
    }

    private static (int Line, int Column) GetPosition(
        string source,
        int targetOffset,
        ref int currentOffset,
        ref int line,
        ref int column)
    {
        while (currentOffset < targetOffset)
        {
            if (source[currentOffset] == '\n')
            {
                line++;
                column = 1;
            }
            else
            {
                column++;
            }
            currentOffset++;
        }

        return (line, column);
    }
}
