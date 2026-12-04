namespace ZplStuff.Core;

public sealed record ZplInspection(
    int CommandCount,
    bool HasFormatStart,
    bool HasFormatEnd,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<ZplDiagnostic> Diagnostics);

public static class ZplInspector
{
    public static ZplInspection Inspect(string? zpl, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(zpl))
            return new ZplInspection(0, false, false, ["ZPL is empty."], []);

        var tokenization = ZplCommandTokenizer.Tokenize(zpl, cancellationToken);
        var hasStart = false;
        var hasEnd = false;
        foreach (var command in tokenization.Commands)
        {
            cancellationToken.ThrowIfCancellationRequested();
            hasStart |= IsFormatStart(command);
            hasEnd |= IsFormatEnd(command);
        }
        var structureDiagnostics = ZplStructureAnalyzer.Analyze(tokenization.Commands, cancellationToken);
        var parameterDiagnostics = ZplParameterAnalyzer.Analyze(zpl!, tokenization.Commands, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        var diagnostics = ZplDiagnosticCollector.Limit(
            tokenization.Diagnostics.Concat(structureDiagnostics).Concat(parameterDiagnostics));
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
