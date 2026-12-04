using System.Text.RegularExpressions;

namespace ZplStuff.Core;

internal static partial class TemplatePlaceholderPattern
{
    [GeneratedRegex(
        @"\{\{\s*([A-Za-z_][A-Za-z0-9_.-]{0,127})(?:\s*\|\s*(upper|lower|number(?::[A-Za-z0-9#.,%+\-]{1,32})?|date(?::[A-Za-z0-9/ :._-]{1,32})?))?\s*\}\}",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    internal static partial Regex GetRegex();

    [GeneratedRegex(
        @"\{\{\s*([A-Za-z_][A-Za-z0-9_.-]{0,127})\s*\|\s*([^{}]{1,64})\s*\}\}",
        RegexOptions.CultureInvariant)]
    internal static partial Regex GetFormattingCandidateRegex();
}
