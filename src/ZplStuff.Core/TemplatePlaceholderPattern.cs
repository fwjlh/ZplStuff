using System.Text.RegularExpressions;

namespace ZplStuff.Core;

internal static partial class TemplatePlaceholderPattern
{
    [GeneratedRegex(@"\{\{\s*([A-Za-z_][A-Za-z0-9_.-]{0,127})\s*\}\}", RegexOptions.CultureInvariant)]
    internal static partial Regex GetRegex();
}
