namespace ZplStuff.Core;

public sealed record ZplInspection(
    int CommandCount,
    bool HasFormatStart,
    bool HasFormatEnd,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<ZplDiagnostic> Diagnostics);

public static class ZplInspector
{
    public static ZplInspection Inspect(string? zpl)
    {
        if (string.IsNullOrWhiteSpace(zpl))
            return new ZplInspection(0, false, false, ["ZPL is empty."], []);

        var tokenization = ZplCommandTokenizer.Tokenize(zpl);
        var hasStart = tokenization.Commands.Any(IsFormatStart);
        var hasEnd = tokenization.Commands.Any(IsFormatEnd);
        var diagnostics = ZplDiagnosticCollector.Limit(
            tokenization.Diagnostics
                .Concat(ZplStructureAnalyzer.Analyze(tokenization.Commands))
                .Concat(ZplParameterAnalyzer.Analyze(zpl!, tokenization.Commands)));
        var warnings = diagnostics.Select(diagnostic => diagnostic.Message).Distinct().ToList();

        if (!hasStart)
            warnings.Add("Missing ^XA format start.");
        if (!hasEnd && !warnings.Contains("Missing ^XZ format end."))
            warnings.Add("Missing ^XZ format end.");

        return new ZplInspection(tokenization.Commands.Count, hasStart, hasEnd, warnings, diagnostics);
    }

    private static bool IsFormatStart(ZplCommandToken command) =>
        command.IsCommandPrefix && command.Code == "XA";

    private static bool IsFormatEnd(ZplCommandToken command) =>
        command.IsCommandPrefix && command.Code == "XZ";
}
