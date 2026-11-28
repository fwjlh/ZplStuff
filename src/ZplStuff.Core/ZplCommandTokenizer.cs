namespace ZplStuff.Core;

public sealed record ZplCommandToken(char Introducer, string Code, int Offset, int Line, int Column);

public sealed record ZplTokenization(
    IReadOnlyList<ZplCommandToken> Commands,
    IReadOnlyList<string> Diagnostics);

public static class ZplCommandTokenizer
{
    public static ZplTokenization Tokenize(string? source)
    {
        if (string.IsNullOrEmpty(source))
            return new ZplTokenization([], []);

        var commands = new List<ZplCommandToken>();
        var diagnostics = new List<string>();
        var index = 0;
        var line = 1;
        var column = 1;

        while (index < source.Length)
        {
            if (source[index] is not ('^' or '~'))
            {
                Advance(source[index], ref line, ref column);
                index++;
                continue;
            }

            var commandLine = line;
            var commandColumn = column;
            if (!TryReadCode(source, index, out var code))
            {
                diagnostics.Add($"Invalid command introducer at line {line}, column {column}.");
                Advance(source[index], ref line, ref column);
                index++;
                continue;
            }

            var introducer = source[index];
            commands.Add(new ZplCommandToken(introducer, code, index, line, column));
            Advance(source[index], ref line, ref column);
            Advance(source[index + 1], ref line, ref column);
            Advance(source[index + 2], ref line, ref column);
            index += 3;

            if (introducer == '^' && IsFieldPayloadCommand(code))
            {
                var terminator = source.IndexOf("^FS", index, StringComparison.OrdinalIgnoreCase);
                if (terminator < 0)
                {
                    diagnostics.Add($"Unterminated ^{code} field beginning at line {commandLine}, column {commandColumn}; expected ^FS.");
                    AdvanceToEnd(source, ref index, ref line, ref column);
                    break;
                }

                while (index < terminator)
                {
                    Advance(source[index], ref line, ref column);
                    index++;
                }
            }
        }

        return new ZplTokenization(commands, diagnostics);
    }

    private static bool IsFieldPayloadCommand(string code) =>
        code is "FD" or "FV" or "FX";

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
