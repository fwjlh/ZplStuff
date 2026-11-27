using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace ZplStuff.Web.Printing;

public sealed partial class PrinterService(
    IConfiguration configuration,
    PrinterProfileStore profileStore)
{
    private const int MaximumZplCharacters = 1_000_000;
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(5);

    [GeneratedRegex(@"\^XA", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex StartCommandPattern();

    [GeneratedRegex(@"\^XZ", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex EndCommandPattern();

    [GeneratedRegex(@"\^PQ", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PrintQuantityCommandPattern();

    [GeneratedRegex(@"\{\{[^}]+\}\}", RegexOptions.CultureInvariant)]
    private static partial Regex UnresolvedPlaceholderPattern();

    [GeneratedRegex(@"\^PQ\s*(\d+)(?=,|\^|$|\s)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PrintQuantityPattern();

    public async Task<IReadOnlyList<PrinterProfile>> GetProfilesAsync(CancellationToken cancellationToken)
    {
        var profiles = configuration.GetSection("PrinterProfiles").GetChildren()
            .Select(section => TryGetConfiguredProfile(section.Key))
            .Where(profile => profile is not null)
            .Select(profile => profile!)
            .ToDictionary(profile => profile.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var savedProfile in await profileStore.ListAsync(cancellationToken))
            profiles[savedProfile.Name] = savedProfile;

        return profiles.Values
            .OrderBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<PrinterSendResult> SendTestLabelAsync(
        PrinterTestPrintRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!request.Confirmed)
            throw new ArgumentException("Explicit confirmation is required before sending a test label.");
        ValidateTestLabel(request.Zpl);

        var profile = await profileStore.GetAsync(request.ProfileName, cancellationToken)
            ?? TryGetConfiguredProfile(request.ProfileName)
            ?? throw new ArgumentException("The selected printer profile is not configured.");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(SendTimeout);
        using var client = new TcpClient { NoDelay = true };
        await client.ConnectAsync(profile.Host, profile.Port, timeout.Token);
        await using var stream = client.GetStream();
        var payload = new UTF8Encoding(false).GetBytes(request.Zpl);
        await stream.WriteAsync(payload, timeout.Token);
        await stream.FlushAsync(timeout.Token);

        return new PrinterSendResult(profile.Name, payload.Length, DateTimeOffset.UtcNow);
    }

    private PrinterProfile? TryGetConfiguredProfile(string name)
    {
        if (!IsValidProfileName(name))
            return null;

        var section = configuration.GetSection("PrinterProfiles").GetSection(name);
        var host = section["Host"];
        if (string.IsNullOrWhiteSpace(host) || host.Length > 253 || Uri.CheckHostName(host) == UriHostNameType.Unknown)
            return null;
        if (!int.TryParse(section["Port"], out var port) || port is < 1 or > 65535)
            return null;

        return new PrinterProfile(name, host, port);
    }

    private static void ValidateTestLabel(string zpl)
    {
        if (string.IsNullOrWhiteSpace(zpl) || zpl.Length > MaximumZplCharacters)
            throw new ArgumentException("Test ZPL must contain between 1 and 1,000,000 characters.");
        if (UnresolvedPlaceholderPattern().IsMatch(zpl))
            throw new ArgumentException("Resolve all template placeholders before test printing.");

        if (StartCommandPattern().Matches(zpl).Count != 1
            || EndCommandPattern().Matches(zpl).Count != 1
            || zpl.IndexOf("^XA", StringComparison.OrdinalIgnoreCase) > zpl.IndexOf("^XZ", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("A test print must contain exactly one ^XA...^XZ label.");

        var commands = PrintQuantityCommandPattern().Matches(zpl);
        var quantities = PrintQuantityPattern().Matches(zpl);
        if (commands.Count > 1
            || commands.Count == 1 && (quantities.Count != 1
                || !int.TryParse(quantities[0].Groups[1].Value, out var quantity)
                || quantity != 1))
            throw new ArgumentException("A test print must request exactly one label using ^PQ1 or omit ^PQ.");
    }

    private static bool IsValidProfileName(string name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Length <= 64
        && (char.IsAsciiLetter(name[0]) || name[0] == '_')
        && name.Skip(1).All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-');
}
