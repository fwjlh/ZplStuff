namespace ZplStuff.Core;

internal static class ZplDiagnosticCollector
{
    public const int MaximumDiagnostics = 2_000;

    public static IReadOnlyList<ZplDiagnostic> Limit(IEnumerable<ZplDiagnostic> source)
    {
        var diagnostics = new List<ZplDiagnostic>();
        foreach (var diagnostic in source)
            if (!TryAdd(diagnostics, diagnostic))
                break;
        return diagnostics;
    }

    public static bool TryAdd(List<ZplDiagnostic> diagnostics, ZplDiagnostic diagnostic)
    {
        if (diagnostics.Count >= MaximumDiagnostics)
            return false;

        if (diagnostics.Count == MaximumDiagnostics - 1)
        {
            diagnostics.Add(new ZplDiagnostic(
                "ZPL008",
                "Additional diagnostics were suppressed after reaching the 2,000 diagnostic limit.",
                diagnostic.Offset,
                diagnostic.Line,
                diagnostic.Column,
                ZplDiagnosticSeverity.Error));
            return false;
        }

        diagnostics.Add(diagnostic);
        return true;
    }
}
