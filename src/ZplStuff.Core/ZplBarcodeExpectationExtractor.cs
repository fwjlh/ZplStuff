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

    public static IReadOnlyList<ZplBarcodeExpectation> Extract(string? zpl, int labelIndex = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(labelIndex);
        if (string.IsNullOrEmpty(zpl))
            return [];

        var selectedLabel = SelectLabel(zpl, labelIndex);
        if (selectedLabel is null)
            return [];

        var tokenization = ZplCommandTokenizer.Tokenize(selectedLabel);
        var expectations = new List<ZplBarcodeExpectation>();
        var commands = tokenization.Commands;

        for (var index = 0; index < commands.Count; index++)
        {
            var command = commands[index];
            if (!command.IsCommandPrefix || !BarcodeCommands.Contains(command.Code))
                continue;

            var expectation = ReadBarcodeField(zpl, commands, index);
            expectations.Add(expectation);
        }

        return expectations;
    }

    private static string? SelectLabel(string zpl, int labelIndex)
    {
        var commands = ZplCommandTokenizer.Tokenize(zpl).Commands;
        var labels = new List<string>();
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

            labels.Add(zpl[labelStart..(command.Offset + 3)]);
            labelStart = -1;
        }

        if (labels.Count == 0)
            return labelIndex == 0 ? zpl : null;

        return labelIndex < labels.Count ? labels[labelIndex] : null;
    }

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
            return new ZplBarcodeExpectation(barcode.Code, NormalizeFieldValue(barcode.Code, value), null);
        }

        return new ZplBarcodeExpectation(barcode.Code, null, "Barcode field has no ^FD data.");
    }

    private static bool HasHexadecimalFieldEncoding(
        IReadOnlyList<ZplCommandToken> commands,
        int barcodeIndex,
        int fieldIndex)
    {
        for (var index = barcodeIndex + 1; index < fieldIndex; index++)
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

    private static string NormalizeFieldValue(string barcodeCommand, string value)
    {
        if (barcodeCommand == "BQ" && value.StartsWith("LA,", StringComparison.Ordinal))
            return value[3..];

        return value;
    }
}