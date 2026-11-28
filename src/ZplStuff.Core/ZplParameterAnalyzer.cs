using System.Globalization;

namespace ZplStuff.Core;

/// <summary>Performs conservative validation of well-understood ZPL command parameters.</summary>
public static class ZplParameterAnalyzer
{
    public static IReadOnlyList<ZplDiagnostic> Analyze(
        string source,
        IReadOnlyList<ZplCommandToken> commands)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(commands);

        var diagnostics = new List<ZplDiagnostic>();
        for (var index = 0; index < commands.Count; index++)
        {
            var command = commands[index];
            if (!command.IsCommandPrefix || command.Code != "FO")
                continue;

            var parameterStart = command.Offset + 3;
            var parameterEnd = index + 1 < commands.Count
                ? commands[index + 1].Offset
                : source.Length;
            if (parameterStart > parameterEnd || parameterEnd > source.Length)
                continue;

            var parameters = source[parameterStart..parameterEnd].Trim();
            if (IsValidFieldOrigin(parameters))
                continue;

            diagnostics.Add(new ZplDiagnostic(
                "ZPL006",
                "Invalid ^FO field origin. Expected integer x,y coordinates and an optional justification value from 0 to 2.",
                command.Offset,
                command.Line,
                command.Column,
                ZplDiagnosticSeverity.Error));
        }

        return diagnostics;
    }

    private static bool IsValidFieldOrigin(string parameters)
    {
        var parts = parameters.Split(',');
        if (parts.Length is < 2 or > 3)
            return false;

        if (!IsInteger(parts[0]) || !IsInteger(parts[1]))
            return false;

        return parts.Length == 2
            || int.TryParse(parts[2].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var justification)
                && justification is >= 0 and <= 2;
    }

    private static bool IsInteger(string value) =>
        int.TryParse(value.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _);
}
