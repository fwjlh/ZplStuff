namespace ZplStuff.Web.Printing;

internal static class PrinterHostValidator
{
    public static bool IsValid(string host)
    {
        if (string.IsNullOrWhiteSpace(host)
            || host.Length > 253
            || host.Any(char.IsWhiteSpace)
            || host.Any(character => character is '/' or '\\' or '@' or '#' or '?' or '%'))
            return false;

        if (System.Net.IPAddress.TryParse(host, out _))
            return true;

        var dnsName = host.EndsWith(".", StringComparison.Ordinal) ? host[..^1] : host;
        if (dnsName.Length is 0 or > 253)
            return false;

        string asciiName;
        try
        {
            asciiName = new System.Globalization.IdnMapping().GetAscii(dnsName);
        }
        catch (ArgumentException)
        {
            return false;
        }

        return asciiName.Length <= 253 && asciiName.Split('.').All(IsValidLabel);
    }

    private static bool IsValidLabel(string label) =>
        label.Length is > 0 and <= 63
        && char.IsAsciiLetterOrDigit(label[0])
        && char.IsAsciiLetterOrDigit(label[^1])
        && label.All(character => char.IsAsciiLetterOrDigit(character) || character == '-');
}
