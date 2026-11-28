namespace ZplStuff.Core;

public static class ZplStructureAnalyzer
{
    public static IReadOnlyList<ZplDiagnostic> Analyze(IReadOnlyList<ZplCommandToken> commands)
    {
        ArgumentNullException.ThrowIfNull(commands);

        var diagnostics = new List<ZplDiagnostic>();
        ZplCommandToken? openFormat = null;

        foreach (var command in commands)
        {
            if (!command.IsCommandPrefix)
                continue;

            if (command.Code == "XA")
            {
                if (openFormat is not null)
                {
                    diagnostics.Add(CreateDiagnostic(
                        "ZPL003",
                        "Nested ^XA encountered before the previous label was closed.",
                        command));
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
                    diagnostics.Add(CreateDiagnostic(
                        "ZPL004",
                        "Unexpected ^XZ format end without an open ^XA label.",
                        command));
                }
                else
                {
                    openFormat = null;
                }
            }
        }

        if (openFormat is not null)
        {
            diagnostics.Add(CreateDiagnostic(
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
