using System.Text.RegularExpressions;
namespace ZplStuff.Core;
public sealed record ZplInspection(int CommandCount, bool HasFormatStart, bool HasFormatEnd, IReadOnlyList<string> Warnings);
public static partial class ZplInspector
{
    [GeneratedRegex(@"\^[A-Z@][A-Z0-9@]", RegexOptions.CultureInvariant)]
    private static partial Regex CommandPattern();
    public static ZplInspection Inspect(string? zpl)
    {
        if (string.IsNullOrWhiteSpace(zpl)) return new ZplInspection(0, false, false, ["ZPL is empty."]);
        var hasStart = zpl.Contains("^XA", StringComparison.Ordinal);
        var hasEnd = zpl.Contains("^XZ", StringComparison.Ordinal);
        var warnings = new List<string>();
        if (!hasStart) warnings.Add("Missing ^XA format start.");
        if (!hasEnd) warnings.Add("Missing ^XZ format end.");
        return new ZplInspection(CommandPattern().Matches(zpl).Count, hasStart, hasEnd, warnings);
    }
}