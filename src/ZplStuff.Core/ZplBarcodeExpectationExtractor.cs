namespace ZplStuff.Core;

public sealed record ZplBarcodeExpectation(
    string Command,
    string? Value,
    string? Limitation);

public static class ZplBarcodeExpectationExtractor
{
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

        var tokenization = ZplCommandTokenizer.Tokenize(zpl);
        var labelRange = SelectLabel(zpl, tokenization.Commands, labelIndex);
        if (labelRange is null)
            return [];

        var expectations = new List<ZplBarcodeExpectation>();
        var commands = tokenization.Commands
            .Where(command => command.Offset >= labelRange.Start && command.Offset < labelRange.End)
            .ToArray();

        for (var index = 0; index < commands.Count; index++)
        {
            var command = commands[index];
            if (!command.IsCommandPrefix || !BarcodeCommands.Contains(command.Code))
                continue;

            if (!SupportedBarcodeCommands.Contains(command.Code))
            {
                expectations.Add(new ZplBarcodeExpectation(
                    command.Code, null, "ZPL barcode command " + command.Code + " is not yet compared."));
                continue;
            }

            expectations.Add(ReadBarcodeField(zpl, commands, index));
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
        int barcodeIndex)
    {
        var barcode = commands[barcodeIndex];
        for (var index = barcodeIndex + 1; index < commands.Count; index++)
        {
            var command = commands[index];
            if (command.Code == "FS")
                return new ZplBarcodeExpectation(barcode.Code, null, "Barcode field has no data command.");

            if (command.Code == "FH")
                continue;
            if (command.Code is not ("FD" or "FV"))
                return new ZplBarcodeExpectation(barcode.Code, null, "Barcode command is not followed by a field-data command.");

            if (command.Code == "FV")
                return new ZplBarcodeExpectation(barcode.Code, null, "Field uses ^FV variable data.");

            if (HasHexadecimalFieldEncoding(commands, barcodeIndex, index))
                return new ZplBarcodeExpectation(barcode.Code, null, "Field uses ^FH hexadecimal encoding.");

            var terminator = FindFieldTerminator(commands, index);
            if (terminator is null)
                return new ZplBarcodeExpectation(barcode.Code, null, "Field terminator ^FS is missing.");

            var value = zpl[(command.Offset + 3)..terminator.Offset];
            if (barcode.Code == "BC" && ContainsCode128Control(value))
                return new ZplBarcodeExpectation(barcode.Code, null, "Code 128 field uses subset or function control codes.");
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

    private static bool HasHexadecimalFieldEncoding(
        IReadOnlyList<ZplCommandToken> commands,
        int barcodeIndex,
        int fieldIndex)
    {
        var fieldStart = barcodeIndex;
        while (fieldStart > 0 && commands[fieldStart - 1].Code is not ("FS" or "XA" or "XZ"))
            fieldStart--;

        for (var index = fieldStart; index < fieldIndex; index++)
        {
            if (commands[index].Code == "FH")
                return true;
        }

        return false;
    }

    private static ZplCommandToken? FindFieldTerminator(
        IReadOnlyList<ZplCommandToken> commands,
        int fieldIndex)
    {
        for (var index = fieldIndex + 1; index < commands.Count; index++)
        {
            if (commands[index].Code == "FS")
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

    private static bool ContainsCode128Control(string value)
    {
        for (var index = 0; index < value.Length - 1; index++)
        {
            if (value[index] == '>' && (value[index + 1] == ':' || value[index + 1] == ';'
                || char.IsAsciiDigit(value[index + 1])))
                return true;
        }

        return false;
    }
}