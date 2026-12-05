using System.Net.Sockets;
using System.Text;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using ZplStuff.Core;

namespace ZplStuff.Web.Printing;

public sealed partial class PrinterService(
    IConfiguration configuration,
    PrinterProfileStore profileStore)
{
    private const int MaximumZplCharacters = 1_000_000;
    private const int MaximumConfiguredProfiles = 50;
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ConnectionTestTimeout = TimeSpan.FromSeconds(3);
    private const int MaximumSgdResponseBytes = 512;
    private const int MaximumProductNameCharacters = 128;
    private static readonly int[] SupportedPrintheadDotsPerMm = [6, 8, 12, 24];

    [GeneratedRegex(@"\{\{[^}]+\}\}", RegexOptions.CultureInvariant)]
    private static partial Regex UnresolvedPlaceholderPattern();

    public async Task<IReadOnlyList<PrinterProfile>> GetProfilesAsync(CancellationToken cancellationToken)
    {
        var profiles = configuration.GetSection("PrinterProfiles").GetChildren()
            .Select(section => TryGetConfiguredProfile(section.Key))
            .Where(profile => profile is not null)
            .Select(profile => profile!)
            .Take(MaximumConfiguredProfiles)
            .GroupBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var savedProfile in await profileStore.ListAsync(cancellationToken))
            profiles[savedProfile.Name] = savedProfile;

        return profiles.Values
            .OrderBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<PrinterConnectionTestResult> TestConnectionAsync(
        PrinterConnectionTestRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var profile = await profileStore.GetAsync(request.ProfileName, cancellationToken)
            ?? TryGetConfiguredProfile(request.ProfileName)
            ?? throw new ArgumentException("The selected printer profile is not configured.");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ConnectionTestTimeout);
        using var client = new TcpClient { NoDelay = true };
        var stopwatch = Stopwatch.StartNew();
        await client.ConnectAsync(profile.Host, profile.Port, timeout.Token);
        stopwatch.Stop();
        return new PrinterConnectionTestResult(
            profile.Name, profile.Host, profile.Port,
            stopwatch.ElapsedMilliseconds, DateTimeOffset.UtcNow);
    }

    public async Task<PrinterIdentityResult> IdentifyZebraAsync(
        PrinterConnectionTestRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var profile = await profileStore.GetAsync(request.ProfileName, cancellationToken)
            ?? TryGetConfiguredProfile(request.ProfileName)
            ?? throw new ArgumentException("The selected printer profile is not configured.");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ConnectionTestTimeout);
        using var client = new TcpClient { NoDelay = true };
        await client.ConnectAsync(profile.Host, profile.Port, timeout.Token);
        await using var stream = client.GetStream();
        var command = Encoding.ASCII.GetBytes("! U1 getvar \"device.product_name\"\r\n");
        await stream.WriteAsync(command, timeout.Token);
        await stream.FlushAsync(timeout.Token);

        var response = new byte[MaximumSgdResponseBytes];
        var length = 0;
        var lineTerminated = false;
        try
        {
            while (length < response.Length)
            {
                var read = await stream.ReadAsync(response.AsMemory(length, 1), timeout.Token);
                if (read == 0)
                    break;
                if (response[length] == (byte)'\n')
                {
                    lineTerminated = true;
                    break;
                }
                length += read;
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new PrinterIdentityResult(profile.Name, profile.Host, profile.Port, "no-response", null,
                "No response was received to the read-only Zebra SGD query before the three-second timeout.", DateTimeOffset.UtcNow);
        }

        if (length == response.Length)
            return new PrinterIdentityResult(profile.Name, profile.Host, profile.Port, "unexpected-response", null,
                "The endpoint response reached the 512-byte identification limit and was discarded.", DateTimeOffset.UtcNow);

        if (!lineTerminated && length == 0)
            return new PrinterIdentityResult(profile.Name, profile.Host, profile.Port, "no-response", null,
                "The connection closed without returning a device product name.", DateTimeOffset.UtcNow);
        if (!lineTerminated)
            return new PrinterIdentityResult(profile.Name, profile.Host, profile.Port, "unexpected-response", null,
                "The endpoint closed or stopped responding before completing the SGD response line.", DateTimeOffset.UtcNow);
        if (!IsValidSgdLine(response.AsSpan(0, length)))
            return new PrinterIdentityResult(profile.Name, profile.Host, profile.Port, "unexpected-response", null,
                "The SGD response contained non-ASCII control or binary data.", DateTimeOffset.UtcNow);

        var text = Encoding.ASCII.GetString(response, 0, length).Trim();
        if (text.Length == 0)
            return new PrinterIdentityResult(profile.Name, profile.Host, profile.Port, "no-response", null,
                "The connection closed without returning a device product name.", DateTimeOffset.UtcNow);
        if (text == String.Concat('"', "?", '"'))
            return new PrinterIdentityResult(profile.Name, profile.Host, profile.Port, "unsupported", null,
                "The device did not recognise the device.product_name setting; Zebra Link-OS identity is not confirmed.", DateTimeOffset.UtcNow);
        if (text.Length >= 2 && text[0] == '"' && text[^1] == '"')
        {
            var productName = text[1..^1];
            if (productName.Length is > 0 and <= MaximumProductNameCharacters
                && productName.All(character => character is >= ' ' and <= '~' && character != '"')
                && !char.IsWhiteSpace(productName[0]) && !char.IsWhiteSpace(productName[^1]))
                return new PrinterIdentityResult(profile.Name, profile.Host, profile.Port, "identified", productName,
                    "The device returned a product name to the read-only Zebra SGD query. This is not a firmware, readiness or print-quality check.", DateTimeOffset.UtcNow);
        }

        return new PrinterIdentityResult(profile.Name, profile.Host, profile.Port, "unexpected-response", null,
            "The endpoint replied, but its response did not match the expected quoted Zebra SGD product-name format.", DateTimeOffset.UtcNow);
    }
    public async Task<PrinterInspectionResult> InspectZebraAsync(
        PrinterConnectionTestRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var profile = await profileStore.GetAsync(request.ProfileName, cancellationToken)
            ?? TryGetConfiguredProfile(request.ProfileName)
            ?? throw new ArgumentException("The selected printer profile is not configured.");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));

        // Each SGD GET is sent as a separate request on its own TCP connection.
        // No ZPL format, setting mutation, print, or persistent configuration is sent.
        var identity = await ReadSgdValueAsync(profile, "device.host_identification", timeout.Token);
        var status = await ReadSgdValueAsync(profile, "zpl.system_status", timeout.Token);
        var identityFields = ParseHostIdentification(identity.Value);

        var outcome = identity.TooLarge
            ? "unexpected-response"
            : identityFields is not null
                ? "identified"
                : UnquoteSgdValue(identity.Value) == "?"
                    ? "unsupported"
                    : "inconclusive";

        return new PrinterInspectionResult(
            profile.Name,
            outcome,
            identityFields?.ElementAtOrDefault(0),
            identityFields?.ElementAtOrDefault(1),
            identityFields?.ElementAtOrDefault(2),
            identityFields?.ElementAtOrDefault(3),
            identityFields?.ElementAtOrDefault(4),
            IsValidSystemStatus(status.Value) || UnquoteSgdValue(status.Value) == "?" ? status.Value : null,
            DescribeSgdInspection(identity, status),
            DateTimeOffset.UtcNow);
    }

    private static async Task<(string? Value, bool TooLarge, bool Incomplete, bool InvalidEncoding)> ReadSgdValueAsync(
        PrinterProfile profile,
        string setting,
        CancellationToken cancellationToken)
    {
        using var responseTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        responseTimeout.CancelAfter(TimeSpan.FromSeconds(2));
        try
        {
            using var client = new TcpClient { NoDelay = true };
            await client.ConnectAsync(profile.Host, profile.Port, responseTimeout.Token);
            await using var stream = client.GetStream();
            var command = Encoding.ASCII.GetBytes("! U1 getvar \"" + setting + "\"\r\n");
            await stream.WriteAsync(command, responseTimeout.Token);
            await stream.FlushAsync(responseTimeout.Token);

            var response = new byte[MaximumSgdResponseBytes];
            var length = 0;
            var lineTerminated = false;
            while (length < response.Length)
            {
                var read = await stream.ReadAsync(response.AsMemory(length, 1), responseTimeout.Token);
                if (read == 0)
                    break;
                if (response[length] == (byte)'\n')
                {
                    lineTerminated = true;
                    break;
                }
                length += read;
            }

            if (length == response.Length)
                return (null, true, false, false);
            if (!lineTerminated)
                return (null, false, true, false);
            if (!IsValidSgdLine(response.AsSpan(0, length)))
                return (null, false, false, true);

            var value = Encoding.ASCII.GetString(response, 0, length).Trim();
            return (value.Length == 0 ? null : value, false, false, false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (null, false, false, false);
        }
    }

    private static string DescribeSgdInspection(
        (string? Value, bool TooLarge, bool Incomplete, bool InvalidEncoding) identity,
        (string? Value, bool TooLarge, bool Incomplete, bool InvalidEncoding) status)
    {
        if (identity.TooLarge)
            return "The device.host_identification response exceeded the 512-byte limit and was discarded.";
        if (identity.Incomplete)
            return "The device.host_identification response ended before its line terminator.";
        if (identity.InvalidEncoding)
            return "The device.host_identification response contained non-ASCII control or binary data.";
        if (status.TooLarge)
            return "The zpl.system_status response exceeded the 512-byte limit and was discarded.";
        if (status.Incomplete)
            return "The zpl.system_status response ended before its line terminator.";
        if (status.InvalidEncoding)
            return "The zpl.system_status response contained non-ASCII control or binary data.";
        if (status.Value is not null && UnquoteSgdValue(status.Value) != "?" && !IsValidSystemStatus(status.Value))
            return "The zpl.system_status response did not match the expected seven-field quoted status format.";
        if (UnquoteSgdValue(status.Value) == "?")
            return "The printer does not expose zpl.system_status through this SGD interface.";
        if (status.Value is null)
            return "No system-status response was received. Some printer states or firmware may suppress or omit status replies.";

        return "System status is returned as raw firmware-defined flags; it is not interpreted as proof that a print job will succeed.";
    }

    private static bool IsValidSgdLine(ReadOnlySpan<byte> response)
    {
        for (var index = 0; index < response.Length; index++)
        {
            var value = response[index];
            if (value == 13 && index == response.Length - 1)
                continue;
            if (value < 0x20 || value > 0x7e)
                return false;
        }
        return response.Length > 0;
    }

    private static bool IsValidSystemStatus(string? value)
    {
        if (value is null || value.Length < 2 || value[0] != '"' || value[^1] != '"')
            return false;

        var fields = value[1..^1].Split("\",\"");
        return fields.Length == 7 && fields.All(field =>
            field.Length is > 0 and <= 32
            && field.All(character => char.IsAsciiLetterOrDigit(character)));
    }

    private static string? UnquoteSgdValue(string? value)
    {
        if (value is { Length: >= 2 } && value[0] == '"' && value[^1] == '"')
            return value[1..^1];
        return value;
    }

    private static string[]? ParseHostIdentification(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || UnquoteSgdValue(value) == "?")
            return null;
        if (value.Length < 2 || value[0] != '\"' || value[^1] != '\"')
            return null;

        var identity = value[1..^1];
        if (identity.Contains('\"'))
            return null;

        var fields = identity.Split(',');
        if (fields.Length != 5 || fields.Any(field => string.IsNullOrWhiteSpace(field)))
            return null;

        var model = fields[0].Trim();
        var firmware = fields[1].Trim();
        var dotsPerMillimetre = fields[2].Trim();
        var memory = fields[3].Trim();
        var options = fields[4].Trim();
        if (model.Length > 64 || firmware.Length > 64 || dotsPerMillimetre.Length > 8
            || memory.Length > 32 || options.Length > 128
            || fields.Any(field => field.Any(character => character < ' ' || character > '~'))
            || !int.TryParse(dotsPerMillimetre, NumberStyles.None, CultureInfo.InvariantCulture, out var dotsPerMm)
            || !SupportedPrintheadDotsPerMm.Contains(dotsPerMm))
            return null;

        return [model, firmware, dotsPerMillimetre, memory, options];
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
        if (host is null || !PrinterHostValidator.IsValid(host))
            return null;
        if (!int.TryParse(section["Port"], NumberStyles.None, CultureInfo.InvariantCulture, out var port)
            || port is < 1 or > 65535)
            return null;

        return new PrinterProfile(name, host, port);
    }

    private static void ValidateTestLabel(string zpl)
    {
        if (string.IsNullOrWhiteSpace(zpl) || zpl.Length > MaximumZplCharacters)
            throw new ArgumentException("Test ZPL must contain between 1 and 1,000,000 characters.");
        if (UnresolvedPlaceholderPattern().IsMatch(zpl))
            throw new ArgumentException("Resolve all template placeholders before test printing.");

        var tokenization = ZplCommandTokenizer.Tokenize(zpl);
        PrinterTestPrintSafety.Validate(tokenization);
        var commands = tokenization.Commands.Where(command => command.IsCommandPrefix).ToArray();
        var starts = commands.Where(command => command.Code == "XA").ToArray();
        var ends = commands.Where(command => command.Code == "XZ").ToArray();
        if (starts.Length != 1 || ends.Length != 1
            || tokenization.Diagnostics.Count > 0
            || ZplStructureAnalyzer.Analyze(commands).Count > 0)
            throw new ArgumentException("A test print must contain exactly one structurally valid label.");

        var quantities = commands.Where(command => command.Code == "PQ").ToArray();
        if (quantities.Length > 1
            || quantities.Length == 1 && !HasSinglePrintQuantity(zpl, commands, quantities[0]))
            throw new ArgumentException("A test print must request exactly one label using ^PQ1 or omit ^PQ.");
    }

    private static bool HasSinglePrintQuantity(
        string zpl,
        IReadOnlyList<ZplCommandToken> commands,
        ZplCommandToken quantityCommand)
    {
        var valueStart = quantityCommand.Offset + 3;
        while (valueStart < zpl.Length && char.IsWhiteSpace(zpl[valueStart]))
            valueStart++;

        var valueEnd = valueStart;
        while (valueEnd < zpl.Length && char.IsAsciiDigit(zpl[valueEnd]))
            valueEnd++;

        if (valueEnd == valueStart
            || !int.TryParse(zpl.AsSpan(valueStart, valueEnd - valueStart), out var quantity)
            || quantity != 1)
            return false;

        if (valueEnd == zpl.Length || zpl[valueEnd] == ','
            || char.IsWhiteSpace(zpl[valueEnd]))
            return true;

        return commands.Any(command => command.Offset == valueEnd);
    }

    private static bool IsValidProfileName(string name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Length <= 64
        && (char.IsAsciiLetter(name[0]) || name[0] == '_')
        && name.Skip(1).All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-');
}
