namespace ZplStuff.Core;

internal sealed record ZplBarcodeCharacterSet(
    int CodePage,
    IReadOnlyDictionary<byte, byte> Remapping,
    string? Limitation);

internal static class ZplBarcodeCharacterSetReader
{
    private const int MaximumRemappingPairs = 256;
    private static readonly IReadOnlyDictionary<byte, byte> EmptyRemapping =
        new Dictionary<byte, byte>();

    public static ZplBarcodeCharacterSet Read(
        string source,
        IReadOnlyList<ZplCommandToken> commands,
        int fieldOffset)
    {
        var current = new ZplBarcodeCharacterSet(0, EmptyRemapping, null);
        for (var index = 0; index < commands.Count; index++)
        {
            var command = commands[index];
            if (command.Offset >= fieldOffset)
                break;
            if (!command.IsCommandPrefix || command.Code != "CI")
                continue;

            var end = index + 1 < commands.Count ? commands[index + 1].Offset : source.Length;
            current = Parse(source[(command.Offset + 3)..end]);
        }

        return current;
    }

    private static ZplBarcodeCharacterSet Parse(string parameterText)
    {
        var parameters = parameterText.Split(',');
        if (!TryParseInteger(parameters[0], out var codePage))
            return Invalid("The ^CI character-set parameter is invalid.");

        if (parameters.Length == 1)
            return new ZplBarcodeCharacterSet(codePage, EmptyRemapping, null);

        if (codePage is < 0 or > 13)
            return Invalid("Zebra custom ^CI remapping is documented only for character sets 0-13.");

        var pairCount = parameters.Length - 1;
        if (pairCount % 2 != 0 || pairCount / 2 > MaximumRemappingPairs)
            return Invalid("Custom ^CI remapping requires no more than 256 complete source/destination pairs.");

        var remapping = new Dictionary<byte, byte>();
        for (var index = 1; index < parameters.Length; index += 2)
        {
            if (!TryParseByte(parameters[index], out var source)
                || !TryParseByte(parameters[index + 1], out var destination))
                return Invalid("Custom ^CI remapping values must be decimal bytes from 0 through 255.");

            if (!remapping.TryAdd(destination, source))
                return Invalid("Custom ^CI remapping contains a duplicate destination byte.");
        }

        return new ZplBarcodeCharacterSet(codePage, remapping, null);
    }

    private static bool TryParseInteger(string value, out int parsed) =>
        int.TryParse(
            value.Trim(),
            System.Globalization.NumberStyles.Integer,
            System.Globalization.CultureInfo.InvariantCulture,
            out parsed);

    private static bool TryParseByte(string value, out byte parsed) =>
        byte.TryParse(
            value.Trim(),
            System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture,
            out parsed);

    private static ZplBarcodeCharacterSet Invalid(string limitation) =>
        new(-1, EmptyRemapping, limitation);
}
