using System.Globalization;
using System.Text;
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
    private const int MaximumVariableCharacters = 1_000_000;
    private const int MaximumOutputCharacters = 5_000_000;

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_.-]{0,127}$", RegexOptions.CultureInvariant)]
    private static partial Regex VariableNamePattern();

    public static TemplateRenderResult Render(
        string template,
        IReadOnlyDictionary<string, string?> values,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(values);
        ValidateTemplate(template);
        cancellationToken.ThrowIfCancellationRequested();
        var availableValues = CreateAvailableValues(values, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return Substitute(template, availableValues, cancellationToken);
    }

    private static void ValidateTemplate(string template)
    {
        if (template.Length > MaximumTemplateCharacters)
            throw new ArgumentException("The template exceeds the 1 MB character limit.", nameof(template));
    }

    private static Dictionary<string, string> CreateAvailableValues(
        IReadOnlyDictionary<string, string?> values,
        CancellationToken cancellationToken)
    {
        if (values.Count > MaximumVariableCount)
            throw new ArgumentException("A maximum of 500 variables is supported.", nameof(values));

        var availableValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var totalCharacters = 0;
        foreach (var entry in values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!VariableNamePattern().IsMatch(entry.Key))
                throw new ArgumentException("Variable names must use valid placeholder identifiers.", nameof(values));
            if (!seenNames.Add(entry.Key))
                throw new ArgumentException("Variable names must be unique, ignoring case.", nameof(values));

            if (entry.Value?.IndexOfAny(['^', '~']) >= 0)
                throw new ArgumentException("Variable values cannot contain ZPL command introducers '^' or '~'.", nameof(values));

            var valueLength = entry.Value?.Length ?? 0;
            var remainingCharacters = MaximumVariableCharacters - totalCharacters;
            if (entry.Key.Length > remainingCharacters
                || valueLength > remainingCharacters - entry.Key.Length)
                throw new ArgumentException("Variable data exceeds the 1 MB character limit.", nameof(values));
            totalCharacters += entry.Key.Length + valueLength;
            if (entry.Value is not null)
                availableValues.Add(entry.Key, entry.Value);
        }

        return availableValues;
    }

    private static TemplateRenderResult Substitute(
        string template,
        IReadOnlyDictionary<string, string> availableValues,
        CancellationToken cancellationToken)
    {
        var output = new StringBuilder();
        var usedVariables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var missingVariables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var commands = ZplCommandTokenizer.Tokenize(template, cancellationToken).Commands;
        var prefixes = new ActivePrefixes();
        var cursor = 0;

        foreach (Match match in TemplatePlaceholderPattern.GetRegex().Matches(template))
        {
            cancellationToken.ThrowIfCancellationRequested();
            UpdateActivePrefixes(template, match, commands, prefixes);
            AppendBounded(output, template.AsSpan(cursor, match.Index - cursor));
            var variableName = match.Groups[1].Value;
            if (availableValues.TryGetValue(variableName, out var value))
            {
                usedVariables.Add(variableName);
                var format = match.Groups[2].Success ? match.Groups[2].Value : string.Empty;
                var formattedValue = FormatValue(variableName, value, format);
                if (formattedValue.Contains(prefixes.CommandPrefix) || formattedValue.Contains(prefixes.ControlPrefix))
                    throw new ArgumentException(
                        $"Variable '{variableName}' contains an active ZPL command or control prefix.", nameof(values));
                AppendBounded(output, formattedValue);
            }
            else
            {
                missingVariables.Add(variableName);
                AppendBounded(output, match.Value.AsSpan());
            }

            cursor = match.Index + match.Length;
        }

        cancellationToken.ThrowIfCancellationRequested();
        AppendBounded(output, template.AsSpan(cursor));
        cancellationToken.ThrowIfCancellationRequested();
        var unusedVariables = availableValues.Keys
            .Where(name => !usedVariables.Contains(name))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new TemplateRenderResult(
            output.ToString(),
            missingVariables.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray(),
            unusedVariables);
    }

    private static void UpdateActivePrefixes(
        string template,
        Match match,
        IReadOnlyList<ZplCommandToken> commands,
        ActivePrefixes prefixes)
    {
        while (prefixes.CommandIndex < commands.Count && commands[prefixes.CommandIndex].Offset < match.Index)
        {
            var command = commands[prefixes.CommandIndex++];
            if (command.Introducer != prefixes.CommandPrefix || command.Code is not ("CC" or "CT"))
                continue;

            var prefixOffset = command.Offset + 3;
            if (prefixOffset >= match.Index && prefixOffset < match.Index + match.Length)
                throw new ArgumentException(
                    "Template variables cannot define ZPL command or control prefixes.", nameof(template));
            if (prefixOffset >= template.Length)
                continue;

            if (command.Code == "CC")
                prefixes.CommandPrefix = template[prefixOffset];
            else
                prefixes.ControlPrefix = template[prefixOffset];
        }
    }

    private sealed class ActivePrefixes
    {
        public int CommandIndex { get; set; }
        public char CommandPrefix { get; set; } = '^';
        public char ControlPrefix { get; set; } = '~';
    }

    private static string FormatValue(string name, string value, string format)
    {
        if (format.Length == 0)
            return value;
        if (format.Equals("upper", StringComparison.OrdinalIgnoreCase))
            return value.ToUpperInvariant();
        if (format.Equals("lower", StringComparison.OrdinalIgnoreCase))
            return value.ToLowerInvariant();

        if (format.StartsWith("number", StringComparison.OrdinalIgnoreCase))
        {
            var numberFormat = format.StartsWith("number:", StringComparison.OrdinalIgnoreCase)
                ? format[7..]
                : "G";
            if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                throw new ArgumentException($"Variable '{name}' must contain a valid invariant-culture number.");
            try
            {
                return number.ToString(numberFormat, CultureInfo.InvariantCulture);
            }
            catch (FormatException exception)
            {
                throw new ArgumentException($"Variable '{name}' has an invalid number format.", exception);
            }
        }

        if (format.StartsWith("date", StringComparison.OrdinalIgnoreCase))
        {
            var dateFormat = format.StartsWith("date:", StringComparison.OrdinalIgnoreCase)
                ? format[5..]
                : "yyyy-MM-dd";
            if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date))
                throw new ArgumentException($"Variable '{name}' must contain a valid invariant-culture date.");
            try
            {
                return date.ToString(dateFormat, CultureInfo.InvariantCulture);
            }
            catch (FormatException exception)
            {
                throw new ArgumentException($"Variable '{name}' has an invalid date format.", exception);
            }
        }

        throw new ArgumentException($"Variable '{name}' uses an unsupported format rule.");
    }

    private static void AppendBounded(StringBuilder output, ReadOnlySpan<char> value)
    {
        if (value.Length > MaximumOutputCharacters - output.Length)
            throw new ArgumentException("The substituted ZPL exceeds the 5 MB output limit.");
        output.Append(value);
    }
}
