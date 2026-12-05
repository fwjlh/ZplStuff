using ZplStuff.Core;

namespace ZplStuff.Web.Printing;

internal static class PrinterTestPrintSafety
{
    private static readonly HashSet<string> ForbiddenCommands = new(StringComparer.Ordinal)
    {
        "DF", "DG", "DS", "DT", "DU", "DY", "EG", "ID", "IS", "JB", "JU",
        "JA", "JC", "JR", "JX", "PP", "PS", "WC", "WD", "WL", "SD", "HS"
    };

    public static void Validate(ZplTokenization tokenization)
    {
        ArgumentNullException.ThrowIfNull(tokenization);
        if (tokenization.Commands.Any(command =>
            !command.IsCommandPrefix || ForbiddenCommands.Contains(command.Code)))
            throw new ArgumentException(
                "Test labels cannot contain printer-control, configuration or persistent-storage commands.");
    }
}
