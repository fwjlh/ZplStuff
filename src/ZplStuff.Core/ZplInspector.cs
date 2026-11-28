namespace ZplStuff.Core;

public sealed record ZplInspection(
    int CommandCount,
    bool HasFormatStart,
    bool HasFormatEnd,
    IReadOnlyList<string> Warnings);

public static class ZplInspector
{
    public static ZplInspection Inspect(string? zpl)
    {
        if (string.IsNullOrWhiteSpace(zpl))
            return new ZplInspection(0, false, false, ["ZPL is empty."]);

        var tokenization = ZplCommandTokenizer.Tokenize(zpl);
        var hasStart = tokenization.Commands.Any(IsFormatStart);
        var hasEnd = tokenization.Commands.Any(IsFormatEnd);
        var warnings = tokenization.Diagnostics.ToList();

        if (!hasStart)
            warnings.Add("Missing ^XA format start.");
        if (!hasEnd)
            warnings.Add("Missing ^XZ format end.");

        return new ZplInspection(tokenization.Commands.Count, hasStart, hasEnd, warnings);
    }

    private static bool IsFormatStart(ZplCommandToken command) =>
        command.Introducer == '^' && command.Code == "XA";

    private static bool IsFormatEnd(ZplCommandToken command) =>
        command.Introducer == '^' && command.Code == "XZ";
}
