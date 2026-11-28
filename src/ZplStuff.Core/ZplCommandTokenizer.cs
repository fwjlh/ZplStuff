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
        var line = 1;
        var column = 1;

        for (var index = 0; index < source.Length; index++)
        {
            var current = source[index];
            if (current is '^' or '~')
            {
                if (!TryReadCode(source, index, out var code))
                {
                    diagnostics.Add($"Invalid command introducer at line {line}, column {column}.");
                }
                else
                {
                    commands.Add(new ZplCommandToken(current, code, index, line, column));
                    index += 2;
                    column += 2;
                }
            }

            if (current == '\n')
            {
                line++;
                column = 1;
            }
            else
            {
                column++;
            }
        }

        return new ZplTokenization(commands, diagnostics);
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
