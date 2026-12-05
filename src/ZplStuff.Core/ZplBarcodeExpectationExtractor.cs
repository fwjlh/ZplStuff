namespace ZplStuff.Core;

public sealed record ZplBarcodeExpectation(
    string Command,
    string? Value,
    string? Limitation);

public static class ZplBarcodeExpectationExtractor
{
    private const int MaximumZplCharacters = 1_000_000;
    private const int MaximumBarcodeExpectations = 2_000;
    private static readonly IReadOnlyDictionary<int, int> ZebraWindowsCodePages = new Dictionary<int, int>
    {
        [31] = 1250,
        [33] = 1251,
        [34] = 1253,
        [35] = 1254,
        [36] = 1255
    };

    private static readonly IReadOnlyDictionary<int, HashSet<byte>> UndefinedWindowsCodePageBytes =
        new Dictionary<int, HashSet<byte>>
        {
            [33] = [0x98]
        };

    private static readonly HashSet<string> BarcodeCommands = new(StringComparer.Ordinal)
    {
        "B1", "B2", "B3", "B7", "B8", "B9", "BA", "BC", "BD", "BE",
        "BI", "BJ", "BK", "BL", "BM", "BO", "BP", "BQ", "BR", "BS",
        "BU", "BX", "BZ"
    };

    private static readonly HashSet<string> SupportedBarcodeCommands = new(StringComparer.Ordinal)
    {
        "B2", "B3", "B7", "B8", "B9", "BA", "BC", "BE", "BK", "BO", "BQ", "BU", "BX"
    };

    public static IReadOnlyList<ZplBarcodeExpectation> Extract(string? zpl, int labelIndex = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(labelIndex);
        if (string.IsNullOrEmpty(zpl))
            return [];
        if (zpl.Length > MaximumZplCharacters)
            throw new ArgumentException("The ZPL source exceeds the 1 MB barcode-analysis limit.", nameof(zpl));

        var tokenization = ZplCommandTokenizer.Tokenize(zpl);
        var labelRange = SelectLabel(zpl, tokenization.Commands, labelIndex);
        if (labelRange is null)
            return [];

        var expectations = new List<ZplBarcodeExpectation>();
        var commands = tokenization.Commands
            .Where(command => command.Offset >= labelRange.Start && command.Offset < labelRange.End)
            .ToArray();

        for (var index = 0; index < commands.Length; index++)
        {
            var command = commands[index];
            if (!command.IsCommandPrefix || !BarcodeCommands.Contains(command.Code))
                continue;

            if (expectations.Count == MaximumBarcodeExpectations)
                throw new ArgumentException("A maximum of 2,000 barcode fields can be proof-read per label.", nameof(zpl));

            if (!SupportedBarcodeCommands.Contains(command.Code))
            {
                expectations.Add(new ZplBarcodeExpectation(
                    command.Code, null, "ZPL barcode command " + command.Code + " is not yet compared."));
                continue;
            }

            expectations.Add(ReadBarcodeField(zpl, commands, tokenization.Commands, index));
        }

        return expectations;
    }

    private static LabelRange? SelectLabel(
        string zpl,
        IReadOnlyList<ZplCommandToken> commands,
        int labelIndex)
    {
        var labels = new List<LabelRange>();
        var labelStart = -1;

        foreach (var command in commands)
        {
            if (!command.IsCommandPrefix)
                continue;
            if (command.Code == "XA")
            {
                labelStart = command.Offset;
                continue;
            }
            if (command.Code != "XZ" || labelStart < 0)
                continue;

            labels.Add(new LabelRange(labelStart, command.Offset + 3));
            labelStart = -1;
        }

        if (labels.Count == 0)
            return labelIndex == 0 ? new LabelRange(0, zpl.Length) : null;

        return labelIndex < labels.Count ? labels[labelIndex] : null;
    }

    private sealed record LabelRange(int Start, int End);

    private static ZplBarcodeExpectation ReadBarcodeField(
        string zpl,
        IReadOnlyList<ZplCommandToken> commands,
        IReadOnlyList<ZplCommandToken> allCommands,
        int barcodeIndex)
    {
        var barcode = commands[barcodeIndex];
        for (var index = barcodeIndex + 1; index < commands.Count; index++)
        {
            var command = commands[index];
            if (!command.IsCommandPrefix)
                continue;

            if (command.Code == "FS")
                return new ZplBarcodeExpectation(barcode.Code, null, "Barcode field has no data command.");

            if (command.Code == "FH")
                continue;
            if (command.Code is not ("FD" or "FV"))
                return new ZplBarcodeExpectation(barcode.Code, null, "Barcode command is not followed by a field-data command.");

            if (command.Code == "FV")
                return new ZplBarcodeExpectation(barcode.Code, null, "Field uses ^FV variable data.");

            var terminator = FindFieldTerminator(commands, index);
            if (terminator is null)
                return new ZplBarcodeExpectation(barcode.Code, null, "Field terminator ^FS is missing.");

            var value = zpl[(command.Offset + 3)..terminator.Offset];
            var decodedField = DecodeHexField(new FieldDataContext(zpl, commands, allCommands, barcodeIndex, index, value));
            if (decodedField.Limitation is not null)
                return new ZplBarcodeExpectation(barcode.Code, null, decodedField.Limitation);
            value = decodedField.Value!;
            if (barcode.Code == "BC")
            {
                var code128 = NormalizeCode128(zpl, commands, barcodeIndex, value);
                if (code128.Limitation is not null)
                    return new ZplBarcodeExpectation(barcode.Code, null, code128.Limitation);
                value = code128.Value!;
            }
            if (barcode.Code == "B9")
            {
                if (!TryNormalizeUpcE(value, out var upcEValue))
                    return new ZplBarcodeExpectation(barcode.Code, null, "UPC-E ^B9 requires a valid 10-digit full UPC-A payload that can be zero-suppressed.");
                return new ZplBarcodeExpectation(barcode.Code, upcEValue, null);
            }
            return new ZplBarcodeExpectation(barcode.Code, NormalizeFieldValue(barcode.Code, value), null);
        }

        return new ZplBarcodeExpectation(barcode.Code, null, "Barcode field has no ^FD data.");
    }

    private sealed record FieldDataContext(
        string Source,
        IReadOnlyList<ZplCommandToken> Commands,
        IReadOnlyList<ZplCommandToken> AllCommands,
        int BarcodeIndex,
        int FieldIndex,
        string Value);

    private sealed record FieldValueResult(string? Value, string? Limitation);

    private static FieldValueResult DecodeHexField(FieldDataContext context)
    {
        var fieldStart = FindFieldStart(context.Commands, context.BarcodeIndex);
        var hexIndex = -1;
        for (var index = fieldStart; index < context.FieldIndex; index++)
        {
            if (context.Commands[index].Code == "FH")
                hexIndex = index;
        }

        var characterSet = ZplBarcodeCharacterSetReader.Read(
            context.Source, context.AllCommands, context.Commands[context.FieldIndex].Offset);
        if (characterSet.Limitation is not null)
            return new FieldValueResult(null, characterSet.Limitation);

        if (hexIndex < 0)
            return characterSet.Remapping.Count == 0
                ? new FieldValueResult(context.Value, null)
                : DecodePlainField(context.Value, characterSet);

        var indicator = ReadHexIndicator(context, hexIndex);
        if (indicator.Limitation is not null)
            return indicator;

        return DecodeHexEscapes(context.Value, indicator.Value![0], characterSet);
    }

    private static int FindFieldStart(
        IReadOnlyList<ZplCommandToken> commands,
        int barcodeIndex)
    {
        var fieldStart = barcodeIndex;
        while (fieldStart > 0
            && (!commands[fieldStart - 1].IsCommandPrefix
                || commands[fieldStart - 1].Code is not ("FS" or "XA" or "XZ")))
            fieldStart--;
        return fieldStart;
    }

    private static FieldValueResult ReadHexIndicator(FieldDataContext context, int hexIndex)
    {
        var command = context.Commands[hexIndex];
        var nextOffset = context.Commands[hexIndex + 1].Offset;
        var parameter = context.Source[(command.Offset + 3)..nextOffset];
        var specified = new string(parameter.Where(character => !char.IsWhiteSpace(character)).ToArray());
        if (specified.Length == 0)
            return new FieldValueResult("_", null);
        if (specified.Length != 1)
            return new FieldValueResult(null, "The ^FH escape indicator must be a single character.");

        var indicator = specified[0];
        var controlPrefix = GetControlPrefix(context, hexIndex);
        if (indicator > 0x7f
            || char.IsControl(indicator)
            || char.IsWhiteSpace(indicator)
            || indicator == command.Introducer
            || indicator == controlPrefix)
            return new FieldValueResult(null, "The ^FH escape indicator conflicts with a ZPL command prefix.");

        return new FieldValueResult(indicator.ToString(), null);
    }

    private static char GetControlPrefix(FieldDataContext context, int commandIndex)
    {
        var controlPrefix = '~';
        var fieldOffset = context.Commands[commandIndex].Offset;
        for (var index = 0; index < context.AllCommands.Count; index++)
        {
            var command = context.AllCommands[index];
            if (command.Offset >= fieldOffset)
                break;
            if (!command.IsCommandPrefix || command.Code != "CT")
                continue;

            var nextOffset = index + 1 < context.AllCommands.Count
                ? context.AllCommands[index + 1].Offset
                : context.Source.Length;
            var parameter = context.Source[(command.Offset + 3)..nextOffset];
            var specified = new string(parameter.Where(character => !char.IsWhiteSpace(character)).ToArray());
            if (specified.Length == 1)
                controlPrefix = specified[0];
        }

        return controlPrefix;
    }

    private static FieldValueResult DecodePlainField(
        string value,
        ZplBarcodeCharacterSet characterSet)
    {
        if (value.Any(character => character > 0x7f))
            return new FieldValueResult(null, "Custom ^CI remapping requires ASCII or ^FH byte-oriented field data.");

        var bytes = System.Text.Encoding.ASCII.GetBytes(value);
        return DecodeFieldBytes(
            bytes, characterSet.CodePage, characterSet.Remapping, new System.Text.StringBuilder(value.Length));
    }

    private static FieldValueResult DecodeHexEscapes(
        string value, char indicator, ZplBarcodeCharacterSet characterSet)
    {
        var decoded = new System.Text.StringBuilder(value.Length);
        var bytes = new List<byte>();
        for (var index = 0; index < value.Length; index++)
        {
            if (value[index] == indicator)
            {
                if (index + 2 >= value.Length)
                    return new FieldValueResult(null, "The ^FH field ends with an incomplete hexadecimal escape.");

                if (!TryReadHexByte(value, index + 1, out var decodedByte))
                    return new FieldValueResult(null, "The ^FH field contains a malformed hexadecimal escape.");

                bytes.Add(decodedByte);
                index += 2;
                continue;
            }

            if (value[index] > 0x7f)
            {
                var flushed = DecodeFieldBytes(bytes, characterSet.CodePage, characterSet.Remapping, decoded);
                if (flushed.Limitation is not null)
                    return flushed;
                bytes.Clear();
                decoded.Append(value[index]);
                continue;
            }

            bytes.Add((byte)value[index]);
        }

        var result = DecodeFieldBytes(bytes, characterSet.CodePage, characterSet.Remapping, decoded);
        return result.Limitation is not null
            ? result
            : new FieldValueResult(decoded.ToString(), null);
    }

    private static FieldValueResult DecodeFieldBytes(
        IReadOnlyCollection<byte> bytes,
        int characterSet,
        IReadOnlyDictionary<byte, byte> remapping,
        System.Text.StringBuilder destination)
    {
        if (bytes.Count == 0)
            return new FieldValueResult(destination.ToString(), null);

        var payload = bytes.Select(value => remapping.TryGetValue(value, out var mapped) ? mapped : value).ToArray();
        if (payload.All(value => value <= 0x7f) && characterSet is not (29 or 30) && characterSet is not (>= 0 and <= 12))
        {
            if (characterSet is not (0 or 13 or 27 or 28 or 31 or 33 or 34 or 35 or 36))
                return new FieldValueResult(
                    null, "ASCII ^FH bytes use a ^CI character set that is not yet compared.");
            destination.Append(System.Text.Encoding.ASCII.GetString(payload));
            return new FieldValueResult(destination.ToString(), null);
        }

        if (characterSet == 13)
        {
            foreach (var value in payload)
                destination.Append(value <= 0x7f ? (char)value : ZplBarcodeCharacterTables.CodePage850Extended[value - 0x80]);
            return new FieldValueResult(destination.ToString(), null);
        }

        if (characterSet is >= 0 and <= 12)
        {
            var overrides = ZplBarcodeCharacterTables.ZebraNationalSetOverrides[characterSet];
            foreach (var value in payload)
            {
                var replacementIndex = ZplBarcodeCharacterTables.ZebraNationalSetBytePositions.IndexOf((int)value);
                if (replacementIndex >= 0)
                    destination.Append(overrides[replacementIndex]);
                else
                    destination.Append(value <= 0x7f ? (char)value : ZplBarcodeCharacterTables.CodePage850Extended[value - 0x80]);
            }
            return new FieldValueResult(destination.ToString(), null);
        }

        if (characterSet == 27)
            return DecodeWindows1252(payload, destination);

        if (characterSet is 29 or 30)
        {
            if (payload.Length % 2 != 0)
                return new FieldValueResult(null, "^FH contains an odd number of bytes for UTF-16 ^CI" + characterSet + ".");

            try
            {
                var utf16 = new System.Text.UnicodeEncoding(
                    bigEndian: characterSet == 29,
                    byteOrderMark: false,
                    throwOnInvalidBytes: true);
                destination.Append(utf16.GetString(payload));
                return new FieldValueResult(destination.ToString(), null);
            }
            catch (System.Text.DecoderFallbackException)
            {
                return new FieldValueResult(null, "^FH contains invalid UTF-16 bytes for ^CI" + characterSet + ".");
            }
        }

        if (ZebraWindowsCodePages.TryGetValue(characterSet, out var codePage))
        {
            if (UndefinedWindowsCodePageBytes.TryGetValue(characterSet, out var undefinedBytes)
                && payload.Any(undefinedBytes.Contains))
                return new FieldValueResult(null, "^FH contains an undefined or invalid byte for Zebra ^CI" + characterSet + ".");

            try
            {
                var encoding = System.Text.CodePagesEncodingProvider.Instance.GetEncoding(
                    codePage,
                    System.Text.EncoderFallback.ExceptionFallback,
                    System.Text.DecoderFallback.ExceptionFallback);
                if (encoding is null)
                    return new FieldValueResult(null, "The Zebra ^CI" + characterSet + " code page is unavailable in this runtime.");

                destination.Append(encoding.GetString(payload));
                return new FieldValueResult(destination.ToString(), null);
            }
            catch (System.Text.DecoderFallbackException)
            {
                return new FieldValueResult(null, "^FH contains an undefined or invalid byte for Zebra ^CI" + characterSet + ".");
            }
        }

        if (characterSet != 28)
            return new FieldValueResult(
                null, "^FH contains non-ASCII bytes; active ^CI code page is not yet compared.");

        try
        {
            var utf8 = new System.Text.UTF8Encoding(false, true);
            destination.Append(utf8.GetString(payload));
            return new FieldValueResult(destination.ToString(), null);
        }
        catch (System.Text.DecoderFallbackException)
        {
            return new FieldValueResult(null, "^FH contains invalid UTF-8 bytes for ^CI28.");
        }
    }

    private static FieldValueResult DecodeWindows1252(
        IReadOnlyList<byte> payload,
        System.Text.StringBuilder destination)
    {
        foreach (var value in payload)
        {
            if (value is >= 0x80 and <= 0x9f)
            {
                var mapped = ZplBarcodeCharacterTables.Windows1252Middle[value - 0x80];
                if (mapped == '\uFFFD')
                    return new FieldValueResult(null, "^FH contains an undefined Windows-1252 byte for ^CI27.");
                destination.Append(mapped);
                continue;
            }

            destination.Append((char)value);
        }

        return new FieldValueResult(destination.ToString(), null);
    }

    private static bool TryReadHexByte(string value, int offset, out byte decodedByte)
    {
        decodedByte = 0;
        if (!byte.TryParse(
            value.AsSpan(offset, 2),
            System.Globalization.NumberStyles.HexNumber,
            System.Globalization.CultureInfo.InvariantCulture,
            out decodedByte))
            return false;

        return true;
    }

    private static ZplCommandToken? FindFieldTerminator(
        IReadOnlyList<ZplCommandToken> commands,
        int fieldIndex)
    {
        for (var index = fieldIndex + 1; index < commands.Count; index++)
        {
            if (commands[index].IsCommandPrefix && commands[index].Code == "FS")
                return commands[index];
        }

        return null;
    }

    private static bool TryNormalizeUpcE(string value, out string normalizedValue)
    {
        normalizedValue = string.Empty;
        if (value.Length != 10 || value.Any(character => !char.IsAsciiDigit(character)))
            return false;

        var manufacturer = value[..5];
        var product = value[5..];
        string compressedValue;

        if (manufacturer[2] is '0' or '1' or '2'
            && manufacturer[3..] == "00"
            && product[..2] == "00")
        {
            compressedValue = manufacturer[..2] + product[2..] + manufacturer[2];
        }
        else if (manufacturer[3..] == "00" && product[..3] == "000")
        {
            compressedValue = manufacturer[..3] + product[3..] + manufacturer[2];
        }
        else if (manufacturer[4] == '0' && product[..4] == "0000")
        {
            compressedValue = manufacturer[..4] + product[4] + manufacturer[3];
        }
        else if (manufacturer[4] != '0' && product[..4] == "0000" && product[4] is >= '5' and <= '9')
        {
            compressedValue = manufacturer + product[4];
        }
        else
        {
            return false;
        }

        var upcA = AppendCalculatedCheckDigit("BU", "0" + value);
        normalizedValue = "0" + compressedValue + upcA[^1];
        return true;
    }

    private static string NormalizeFieldValue(string barcodeCommand, string value)
    {
        if (barcodeCommand == "BQ" && IsQrModePrefix(value))
            return value[3..];
        if (barcodeCommand is "B8" or "BE" or "BU")
            return AppendCalculatedCheckDigit(barcodeCommand, value);

        return value;
    }

    private static bool IsQrModePrefix(string value) =>
        value.Length >= 3
        && value[1] == 'A'
        && value[2] == ','
        && value[0] is 'L' or 'M' or 'Q' or 'H';

    private static string AppendCalculatedCheckDigit(string command, string value)
    {
        var baseLength = command switch
        {
            "B8" => 7,
            "BE" => 12,
            "BU" => 11,
            _ => 0
        };
        if (value.Length != baseLength || value.Any(character => !char.IsAsciiDigit(character)))
            return value;

        var sum = 0;
        for (var index = value.Length - 1; index >= 0; index--)
        {
            var distanceFromRight = value.Length - 1 - index;
            var weight = distanceFromRight % 2 == 0 ? 3 : 1;
            sum += (value[index] - '0') * weight;
        }

        var checkDigit = (10 - sum % 10) % 10;
        return string.Concat(value, checkDigit.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private static FieldValueResult NormalizeCode128(
        string zpl,
        IReadOnlyList<ZplCommandToken> commands,
        int barcodeIndex,
        string value)
    {
        var mode = ReadCode128Mode(zpl, commands, barcodeIndex);
        if (mode != "N")
            return new FieldValueResult(null, "Code 128 mode " + mode + " is not yet compared.");

        var normalized = new System.Text.StringBuilder(value.Length);
        var subset = 'B';
        for (var index = 0; index < value.Length; index++)
        {
            if (value[index] != '>')
            {
                normalized.Append(value[index]);
                continue;
            }

            if (index + 1 >= value.Length)
                return new FieldValueResult(null, "Code 128 field ends with an incomplete invocation code.");

            var invocation = value[++index];
            if (!TryApplyCode128Invocation(invocation, index == 1, ref subset, normalized))
                return new FieldValueResult(null, "Code 128 field uses an invocation or function code that is not yet compared.");
        }

        return new FieldValueResult(normalized.ToString(), null);
    }

    private static string ReadCode128Mode(
        string zpl,
        IReadOnlyList<ZplCommandToken> commands,
        int barcodeIndex)
    {
        var command = commands[barcodeIndex];
        var nextCommand = commands[barcodeIndex + 1];
        var parameters = zpl[(command.Offset + 3)..nextCommand.Offset].Split(',');
        if (parameters.Length < 6 || string.IsNullOrWhiteSpace(parameters[5]))
            return "N";

        return parameters[5].Trim().ToUpperInvariant();
    }

    private static bool TryApplyCode128Invocation(
        char invocation,
        bool isFirstInvocation,
        ref char subset,
        System.Text.StringBuilder normalized)
    {
        switch (invocation)
        {
            case '9' when isFirstInvocation:
                subset = 'A';
                return true;
            case ':' when isFirstInvocation:
                subset = 'B';
                return true;
            case ';' when isFirstInvocation:
                subset = 'C';
                return true;
            case '5':
                subset = 'C';
                return true;
            case '6':
                subset = 'B';
                return true;
            case '7':
                subset = 'A';
                return true;
            case '8':
                normalized.Append((char)29);
                return true;
            case '0' when subset is 'A' or 'B':
                normalized.Append('>');
                return true;
            case '=' when subset == 'B':
                normalized.Append('~');
                return true;
            default:
                return false;
        }
    }
}