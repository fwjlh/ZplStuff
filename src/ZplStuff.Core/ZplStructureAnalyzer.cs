namespace ZplStuff.Core;

public static class ZplStructureAnalyzer
{
    public static IReadOnlyList<ZplDiagnostic> Analyze(IReadOnlyList<ZplCommandToken> commands, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commands);
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = new List<ZplDiagnostic>();
        ZplCommandToken? openFormat = null;

        foreach (var command in commands)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!command.IsCommandPrefix)
                continue;

            if (command.Code == "XA")
            {
                if (openFormat is not null)
                {
                    if (!ZplDiagnosticCollector.TryAdd(diagnostics, CreateDiagnostic(
                        "ZPL003",
                        "Nested ^XA encountered before the previous label was closed.",
                        command)))
                        break;
                }
                else
                {
                    openFormat = command;
                }
            }
            else if (command.Code == "XZ")
            {
                if (openFormat is null)
                {
                    if (!ZplDiagnosticCollector.TryAdd(diagnostics, CreateDiagnostic(
                        "ZPL004",
                        "Unexpected ^XZ format end without an open ^XA label.",
                        command)))
                        break;
                }
                else
                {
                    openFormat = null;
                }
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (openFormat is not null && diagnostics.Count < ZplDiagnosticCollector.MaximumDiagnostics)
        {
            ZplDiagnosticCollector.TryAdd(diagnostics, CreateDiagnostic(
                "ZPL005",
                "Missing ^XZ format end.",
                openFormat));
        }

        return diagnostics;
    }

    private static ZplDiagnostic CreateDiagnostic(
        string code,
        string message,
        ZplCommandToken command) =>
        new(code, message, command.Offset, command.Line, command.Column, ZplDiagnosticSeverity.Error);
}
