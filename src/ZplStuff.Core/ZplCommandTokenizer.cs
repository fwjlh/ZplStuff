namespace ZplStuff.Core;

public enum ZplDiagnosticSeverity
{
    Warning,
    Error
}

public sealed record ZplDiagnostic(
    string Code,
    string Message,
    int Offset,
    int Line,
    int Column,
    ZplDiagnosticSeverity Severity);

public sealed record ZplCommandToken(
    char Introducer,
    string Code,
    int Offset,
    int Line,
    int Column,
    bool IsCommandPrefix);

public sealed record ZplTokenization(
    IReadOnlyList<ZplCommandToken> Commands,
    IReadOnlyList<ZplDiagnostic> Diagnostics);

public static class ZplCommandTokenizer
{
    public static ZplTokenization Tokenize(string? source)
    {
        if (string.IsNullOrEmpty(source))
            return new ZplTokenization([], []);

        var commands = new List<ZplCommandToken>();
        var diagnostics = new List<ZplDiagnostic>();
        var index = 0;
        var line = 1;
        var column = 1;
        var commandPrefix = '^';
        var controlPrefix = '~';

        while (index < source.Length)
        {
            var introducer = source[index];
            if (introducer != commandPrefix && introducer != controlPrefix)
            {
                Advance(introducer, ref line, ref column);
                index++;
                continue;
            }

            var commandLine = line;
            var commandColumn = column;
            if (!TryReadCode(source, index, out var code))
            {
                diagnostics.Add(new ZplDiagnostic(
                    "ZPL001",
                    $"Invalid command introducer at line {line}, column {column}.",
                    index,
                    line,
                    column,
                    ZplDiagnosticSeverity.Error));
                Advance(source[index], ref line, ref column);
                index++;
                continue;
            }

            commands.Add(new ZplCommandToken(
                introducer, code, index, line, column, introducer == commandPrefix));
            Advance(source[index], ref line, ref column);
            Advance(source[index + 1], ref line, ref column);
            Advance(source[index + 2], ref line, ref column);
            index += 3;

            if (introducer == commandPrefix && IsFieldPayloadCommand(code))
            {
                var terminator = string.Concat(commandPrefix, "FS");
                var terminatorIndex = source.IndexOf(terminator, index, StringComparison.OrdinalIgnoreCase);
                if (terminatorIndex < 0)
                {
                    diagnostics.Add(new ZplDiagnostic(
                        "ZPL002",
                        $"Unterminated {commandPrefix}{code} field beginning at line {commandLine}, column {commandColumn}; expected {terminator}.",
                        index - 3,
                        commandLine,
                        commandColumn,
                        ZplDiagnosticSeverity.Error));
                    AdvanceToEnd(source, ref index, ref line, ref column);
                    break;
                }

                while (index < terminatorIndex)
                {
                    Advance(source[index], ref line, ref column);
                    index++;
                }

                continue;
            }

            if (code == "CC" && index < source.Length)
            {
                commandPrefix = source[index];
                Advance(source[index], ref line, ref column);
                index++;
            }
            else if (code == "CT" && index < source.Length)
            {
                controlPrefix = source[index];
                Advance(source[index], ref line, ref column);
                index++;
            }
        }

        return new ZplTokenization(commands, diagnostics);
    }

    private static bool IsFieldPayloadCommand(string code) =>
        code is "FD" or "FV" or "FX" or "GF";

    private static void AdvanceToEnd(string source, ref int index, ref int line, ref int column)
    {
        while (index < source.Length)
        {
            Advance(source[index], ref line, ref column);
            index++;
        }
    }

    private static void Advance(char value, ref int line, ref int column)
    {
        if (value == '\n')
        {
            line++;
            column = 1;
        }
        else
        {
            column++;
        }
    }

    private static bool TryReadCode(string source, int index, out string code)
    {
        code = string.Empty;
        if (index + 2 >= source.Length)
            return false;

        var first = source[index + 1];
        var second = source[index + 2];
        if (!IsCommandCharacter(first) || !IsCommandCharacter(second))
            return false;

        code = string.Concat(char.ToUpperInvariant(first), char.ToUpperInvariant(second));
        return true;
    }

    private static bool IsCommandCharacter(char value) =>
        value is >= 'A' and <= 'Z'
        or >= 'a' and <= 'z'
        or >= '0' and <= '9'
        or '@';
}
