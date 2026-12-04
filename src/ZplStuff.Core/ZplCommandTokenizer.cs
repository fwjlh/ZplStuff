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
    private const int MaximumSourceCharacters = 1_000_000;
    private const int MaximumCommands = 50_000;

    public static ZplTokenization Tokenize(string? source, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrEmpty(source))
            return new ZplTokenization([], []);
        if (source.Length > MaximumSourceCharacters)
            return new ZplTokenization([], [
                new ZplDiagnostic(
                    "ZPL000",
                    "The ZPL source exceeds the 1 MB character limit.",
                    0, 1, 1, ZplDiagnosticSeverity.Error)
            ]);

        var commands = new List<ZplCommandToken>();
        var diagnostics = new List<ZplDiagnostic>();
        var index = 0;
        var line = 1;
        var column = 1;
        var commandPrefix = '^';
        var controlPrefix = '~';

        while (index < source.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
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
                if (!ZplDiagnosticCollector.TryAdd(diagnostics, new ZplDiagnostic(
                    "ZPL001",
                    $"Invalid command introducer at line {line}, column {column}.",
                    index,
                    line,
                    column,
                    ZplDiagnosticSeverity.Error)))
                    break;

                Advance(source[index], ref line, ref column);
                index++;
                continue;
            }

            if (commands.Count == MaximumCommands)
            {
                ZplDiagnosticCollector.TryAdd(diagnostics, new ZplDiagnostic(
                    "ZPL007",
                    "The ZPL source exceeds the 50,000 command limit.",
                    index,
                    line,
                    column,
                    ZplDiagnosticSeverity.Error));
                break;
            }

            commands.Add(new ZplCommandToken(
                introducer, code, index, line, column, introducer == commandPrefix));
            Advance(source[index], ref line, ref column);
            Advance(source[index + 1], ref line, ref column);
            Advance(source[index + 2], ref line, ref column);
            index += 3;

            if (introducer == commandPrefix && code == "GF"
                && TrySkipBinaryGraphicPayload(source, ref index, ref line, ref column, cancellationToken, out var graphicError))
            {
                if (graphicError is not null)
                {
                    ZplDiagnosticCollector.TryAdd(diagnostics, new ZplDiagnostic(
                        "ZPL006",
                        graphicError,
                        index,
                        line,
                        column,
                        ZplDiagnosticSeverity.Error));
                    AdvanceToEnd(source, ref index, ref line, ref column, cancellationToken);
                    break;
                }

                continue;
            }

            if (introducer == commandPrefix && IsFieldPayloadCommand(code))
            {
                var terminator = string.Concat(commandPrefix, "FS");
                var terminatorIndex = FindFieldTerminator(source, index, commandPrefix, cancellationToken);
                if (terminatorIndex < 0)
                {
                    ZplDiagnosticCollector.TryAdd(diagnostics, new ZplDiagnostic(
                        "ZPL002",
                        $"Unterminated {commandPrefix}{code} field beginning at line {commandLine}, column {commandColumn}; expected {terminator}.",
                        index - 3,
                        commandLine,
                        commandColumn,
                        ZplDiagnosticSeverity.Error));
                    AdvanceToEnd(source, ref index, ref line, ref column, cancellationToken);
                    break;
                }

                while (index < terminatorIndex)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Advance(source[index], ref line, ref column);
                    index++;
                }

                continue;
            }

            if (introducer == commandPrefix && code == "CC" && index < source.Length)
            {
                commandPrefix = source[index];
                Advance(source[index], ref line, ref column);
                index++;
            }
            else if (introducer == commandPrefix && code == "CT" && index < source.Length)
            {
                controlPrefix = source[index];
                Advance(source[index], ref line, ref column);
                index++;
            }
        }

        return new ZplTokenization(commands, diagnostics);
    }

    private static bool TrySkipBinaryGraphicPayload(
        string source,
        ref int index,
        ref int line,
        ref int column,
        CancellationToken cancellationToken,
        out string? error)
    {
        error = null;
        if (index >= source.Length)
            return false;

        // ^GFB and ^GFC have a fixed one-character format parameter followed
        // immediately by a comma. Once B/C is present, malformed framing must
        // fail closed; falling back to ^GF's ASCII terminator scan could mistake
        // bytes after a damaged header for executable ZPL commands.
        var format = source[index];
        if (format is not ('B' or 'b' or 'C' or 'c'))
            return false;

        if (index + 1 >= source.Length || source[index + 1] != ',')
        {
            error = "Binary ^GF graphic data has a malformed compression header; the remaining source cannot be tokenized safely.";
            return true;
        }

        var firstComma = index + 1;

        var commaOffsets = new int[4];
        commaOffsets[0] = firstComma;
        var searchFrom = firstComma + 1;
        for (var comma = 1; comma < commaOffsets.Length; comma++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            commaOffsets[comma] = FindCharacter(source, ',', searchFrom, cancellationToken);
            if (commaOffsets[comma] < 0)
            {
                error = "Binary ^GF graphic data has an incomplete header; the remaining source cannot be tokenized safely.";
                return true;
            }

            searchFrom = commaOffsets[comma] + 1;
        }

        var byteCountText = source[(commaOffsets[0] + 1)..commaOffsets[1]].Trim();
        if (!int.TryParse(
                byteCountText,
                System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture,
                out var byteCount)
            || byteCount is < 1 or > 99999)
        {
            error = "Binary ^GF graphic data has an invalid byte count; the remaining source cannot be tokenized safely.";
            return true;
        }

        var payloadStart = commaOffsets[3] + 1;
        if (source.Length - payloadStart < byteCount)
        {
            error = "Binary ^GF graphic data is shorter than its declared byte count; the remaining source cannot be tokenized safely.";
            return true;
        }

        for (var offset = payloadStart; offset < payloadStart + byteCount; offset++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (source[offset] > 0xff)
            {
                error = "Binary ^GF payload contains a character outside the single-byte range; byte-accurate tokenization is unavailable.";
                return true;
            }
        }

        while (index < payloadStart + byteCount)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Advance(source[index], ref line, ref column);
            index++;
        }

        return true;
    }

    private static int FindFieldTerminator(string source, int start, char prefix, CancellationToken cancellationToken)
    {
        for (var index = start; index <= source.Length - 3; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (source[index] == prefix && char.ToUpperInvariant(source[index + 1]) == 'F'
                && char.ToUpperInvariant(source[index + 2]) == 'S')
                return index;
        }
        return -1;
    }

    private static int FindCharacter(string source, char target, int start, CancellationToken cancellationToken)
    {
        for (var index = start; index < source.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (source[index] == target)
                return index;
        }
        return -1;
    }

    private static bool IsFieldPayloadCommand(string code) =>
        code is "FD" or "FV" or "FX" or "GF";

    private static void AdvanceToEnd(string source, ref int index, ref int line, ref int column, CancellationToken cancellationToken)
    {
        while (index < source.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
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
