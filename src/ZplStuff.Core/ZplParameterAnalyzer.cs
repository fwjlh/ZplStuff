using System.Globalization;

namespace ZplStuff.Core;

/// <summary>Performs conservative validation of well-understood ZPL command parameters.</summary>
public static class ZplParameterAnalyzer
{
    public static IReadOnlyList<ZplDiagnostic> Analyze(
        string source,
        IReadOnlyList<ZplCommandToken> commands,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(commands);
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = new List<ZplDiagnostic>();
        for (var index = 0; index < commands.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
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

            if (!ZplDiagnosticCollector.TryAdd(diagnostics, new ZplDiagnostic(
                "ZPL006",
                "Invalid ^FO field origin. Expected optional integer x,y coordinates from 0 to 32000 and an optional justification value from 0 to 2.",
                command.Offset,
                command.Line,
                command.Column,
                ZplDiagnosticSeverity.Error)))
                break;
        }

        return diagnostics;
    }

    private static bool IsValidFieldOrigin(string parameters)
    {
        var parts = parameters.Split(',');
        if (parts.Length > 3)
            return false;

        if (parts.Length > 0 && !IsOptionalCoordinate(parts[0]))
            return false;
        if (parts.Length > 1 && !IsOptionalCoordinate(parts[1]))
            return false;

        return parts.Length < 3
            || string.IsNullOrWhiteSpace(parts[2])
            || int.TryParse(parts[2].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var justification)
                && justification is >= 0 and <= 2;
    }

    private static bool IsOptionalCoordinate(string value) =>
        string.IsNullOrWhiteSpace(value)
        || int.TryParse(value.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var coordinate)
            && coordinate is >= 0 and <= 32000;
}
