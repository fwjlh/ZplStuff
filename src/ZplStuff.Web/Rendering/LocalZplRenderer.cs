using Bitbeans.Zpl.Viewer;
using Bitbeans.Zpl.Viewer.ElementDrawers;
using Bitbeans.Zpl.Viewer.Models;
using SkiaSharp;
using ZplStuff.Core;

namespace ZplStuff.Web.Rendering;

public sealed record RenderResponse(IReadOnlyList<string> ImagesBase64, IReadOnlyList<string> Warnings, IReadOnlyList<string> UnsupportedCommands);

public static class LocalZplRenderer
{
    private const int MaximumZplCharacters = 1_000_000;
    private const double MaximumPixelArea = 12_000_000;
    private const int MaximumLabelsPerPreview = 20;
    private const int MaximumTotalPngBytes = 15_000_000;
    private const int MaximumTotalEncodedImageCharacters = 18_000_000;
    private static readonly char[] HexIndicators = ['_', '!', '#', '$', '%', '&', '+', '=', ':', ';', '?', '@'];

    public static RenderResponse Render(RenderRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(request);
        cancellationToken.ThrowIfCancellationRequested();

        var tokenization = ZplCommandTokenizer.Tokenize(request.Zpl, cancellationToken);
        if (CountLabelStarts(tokenization, cancellationToken) > MaximumLabelsPerPreview)
            throw new ArgumentException("A maximum of 20 labels can be previewed at once.");

        var widthMillimetres = request.WidthInches * 25.4;
        var heightMillimetres = request.HeightInches * 25.4;
        var dotsPerMillimetre = request.Dpi / 25.4;
        var pixelArea = request.WidthInches * request.Dpi * request.HeightInches * request.Dpi;
        if (pixelArea > MaximumPixelArea)
            throw new ArgumentException("The selected label size and DPI would create an excessively large image.");

        cancellationToken.ThrowIfCancellationRequested();
        var rendererSource = ProtectFieldDataForViewer(request.Zpl, tokenization.Commands, cancellationToken);
        var printerStorage = new PrinterStorage();
        var analysis = new ZplAnalyzer(printerStorage).Analyze(rendererSource);
        cancellationToken.ThrowIfCancellationRequested();
        if (analysis.LabelInfos is null || analysis.LabelInfos.Length == 0)
        {
            var warnings = analysis.Errors?.ToList() ?? ["No complete label was found. Check for ^XA and ^XZ."];
            return new RenderResponse([], warnings, analysis.UnknownCommands ?? []);
        }

        if (analysis.LabelInfos.Length > MaximumLabelsPerPreview)
            throw new ArgumentException("A maximum of 20 labels can be previewed at once.");
        if (pixelArea * analysis.LabelInfos.Length > MaximumPixelArea)
            throw new ArgumentException("The selected labels and DPI would create an excessively large combined image.");

        using var fontManager = new FontManager();
        var drawerOptions = new DrawerOptions(fontManager)
        {
            RenderFormat = SKEncodedImageFormat.Png,
            OpaqueBackground = true,
            BackgroundColor = SKColors.White,
            ReplaceDashWithEnDash = false,
            ReplaceUnderscoreWithEnSpace = false
        };
        using var drawer = new ZplElementDrawer(printerStorage, drawerOptions);
        var images = new List<string>(analysis.LabelInfos.Length);
        var totalImageBytes = 0;
        var totalEncodedCharacters = 0;
        foreach (var label in analysis.LabelInfos)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var image = drawer.Draw(
                label.ZplElements, widthMillimetres, heightMillimetres, (int)Math.Round(dotsPerMillimetre));
            cancellationToken.ThrowIfCancellationRequested();
            totalImageBytes += image.Length;
            if (totalImageBytes > MaximumTotalPngBytes)
                throw new ArgumentException("The rendered PNG output exceeds the 15 MB image limit.");
            var encodedLength = ((long)image.Length + 2) / 3 * 4;
            if (encodedLength > MaximumTotalEncodedImageCharacters - totalEncodedCharacters)
                throw new ArgumentException("The encoded preview images exceed the 18 MB response limit.");
            totalEncodedCharacters += (int)encodedLength;
            images.Add(Convert.ToBase64String(image));
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new RenderResponse(images, analysis.Errors ?? [], analysis.UnknownCommands ?? []);
    }

    private static int CountLabelStarts(ZplTokenization tokenization, CancellationToken cancellationToken)
    {
        var count = 0;
        foreach (var command in tokenization.Commands)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (command.IsCommandPrefix && command.Code == "XA")
                count++;
        }
        return count;
    }

    private static string ProtectFieldDataForViewer(
        string source,
        IReadOnlyList<ZplCommandToken> commands,
        CancellationToken cancellationToken)
    {
        var output = new System.Text.StringBuilder(source.Length);
        var copiedThrough = 0;
        var commandPrefix = '^';
        var controlPrefix = '~';
        char? fieldHexIndicator = null;

        for (var index = 0; index < commands.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var command = commands[index];
            if (command.IsCommandPrefix && command.Code == "FH")
            {
                fieldHexIndicator = ReadFieldHexIndicator(source, command.Offset + 3, commandPrefix, controlPrefix);
                if (fieldHexIndicator == '~')
                {
                    output.Append(source, copiedThrough, command.Offset - copiedThrough);
                    output.Append(source, command.Offset, 3).Append('_');
                    copiedThrough = command.Offset + 4;
                }
            }

            if (command.IsCommandPrefix && command.Code == "GF"
                && command.Offset + 3 < source.Length
                && char.ToUpperInvariant(source[command.Offset + 3]) is 'B' or 'C')
            {
                throw new ArgumentException("The local renderer does not support binary ^GF formats B/C; use ASCII format A or Labelary verification.");
            }

            if (command.IsCommandPrefix && command.Code is "FD" or "FV")
            {
                var separatorIndex = FindFieldSeparator(commands, index + 1);
                if (separatorIndex >= 0)
                {
                    var dataStart = command.Offset + 3;
                    var dataEnd = commands[separatorIndex].Offset;
                    var data = source.AsSpan(dataStart, dataEnd - dataStart);
                    if (ContainsActivePrefix(data, commandPrefix, controlPrefix, cancellationToken))
                    {
                        if (commandPrefix > byte.MaxValue || controlPrefix > byte.MaxValue)
                            throw new ArgumentException("The local renderer cannot safely preserve non-byte command/control prefixes in field data.");
                        var hasExistingIndicator = fieldHexIndicator.HasValue;
                        var indicator = fieldHexIndicator == '~'
                            ? '_'
                            : fieldHexIndicator ?? SelectHexIndicator(commandPrefix, controlPrefix);
                        if (indicator == commandPrefix || indicator == controlPrefix)
                            throw new ArgumentException("The local renderer cannot safely use a field-hex indicator that is also an active command/control prefix.");
                        output.Append(source, copiedThrough, command.Offset - copiedThrough);
                        if (!hasExistingIndicator)
                            output.Append(commandPrefix).Append("FH").Append(indicator);
                        output.Append(source, command.Offset, dataStart - command.Offset);
                        AppendEscapedFieldData(
                            output, data, indicator, commandPrefix, controlPrefix, hasExistingIndicator, cancellationToken);
                        copiedThrough = dataEnd;
                    }
                }
                else
                {
                    RejectUnterminatedPayloadWithActivePrefix(
                        source, command.Offset + 3, commandPrefix, controlPrefix, cancellationToken);
                }
                fieldHexIndicator = null;
            }
            else if (command.IsCommandPrefix && command.Code == "FX")
            {
                var separatorIndex = FindFieldSeparator(commands, index + 1);
                if (separatorIndex >= 0)
                {
                    var dataStart = command.Offset + 3;
                    var dataEnd = commands[separatorIndex].Offset;
                    var data = source.AsSpan(dataStart, dataEnd - dataStart);
                    if (ContainsActivePrefix(data, commandPrefix, controlPrefix, cancellationToken))
                    {
                        output.Append(source, copiedThrough, command.Offset - copiedThrough);
                        output.Append(source, command.Offset, dataStart - command.Offset);
                        AppendNeutralizedComment(output, data, commandPrefix, controlPrefix, cancellationToken);
                        copiedThrough = dataEnd;
                    }
                }
                else
                {
                    RejectUnterminatedPayloadWithActivePrefix(
                        source, command.Offset + 3, commandPrefix, controlPrefix, cancellationToken);
                }
            }

            if (command.IsCommandPrefix && command.Code == "CC" && command.Offset + 3 < source.Length)
                commandPrefix = source[command.Offset + 3];
            else if (command.IsCommandPrefix && command.Code == "CT" && command.Offset + 3 < source.Length)
                controlPrefix = source[command.Offset + 3];
            if (command.IsCommandPrefix && command.Code == "FS")
                fieldHexIndicator = null;
        }

        output.Append(source, copiedThrough, source.Length - copiedThrough);
        return copiedThrough == 0 ? source : output.ToString();
    }

    private static void RejectUnterminatedPayloadWithActivePrefix(
        string source,
        int dataStart,
        char commandPrefix,
        char controlPrefix,
        CancellationToken cancellationToken)
    {
        if (ContainsActivePrefix(source.AsSpan(dataStart), commandPrefix, controlPrefix, cancellationToken))
            throw new ArgumentException("The local renderer cannot safely process an unterminated field/comment containing command/control prefixes.");
    }

    private static int FindFieldSeparator(IReadOnlyList<ZplCommandToken> commands, int start)
    {
        for (var index = start; index < commands.Count; index++)
        {
            if (commands[index].IsCommandPrefix && commands[index].Code == "FS")
                return index;
        }
        return -1;
    }

    private static void AppendNeutralizedComment(
        System.Text.StringBuilder output,
        ReadOnlySpan<char> data,
        char commandPrefix,
        char controlPrefix,
        CancellationToken cancellationToken)
    {
        for (var index = 0; index < data.Length; index++)
        {
            if ((index & 4095) == 0)
                cancellationToken.ThrowIfCancellationRequested();
            var character = data[index];
            output.Append(character == commandPrefix || character == controlPrefix ? ' ' : character);
        }
    }

    private static bool ContainsActivePrefix(
        ReadOnlySpan<char> data,
        char commandPrefix,
        char controlPrefix,
        CancellationToken cancellationToken)
    {
        for (var index = 0; index < data.Length; index++)
        {
            if ((index & 4095) == 0)
                cancellationToken.ThrowIfCancellationRequested();
            if (data[index] == commandPrefix || data[index] == controlPrefix)
                return true;
        }
        return false;
    }

    private static char SelectHexIndicator(char commandPrefix, char controlPrefix) =>
        HexIndicators.First(indicator => indicator != commandPrefix && indicator != controlPrefix);

    private static char ReadFieldHexIndicator(
        string source,
        int parameterIndex,
        char commandPrefix,
        char controlPrefix)
    {
        if (parameterIndex >= source.Length)
            return '_';

        var candidate = source[parameterIndex];
        if (candidate < ' ' || candidate >= '~'
            || candidate == '^'
            || candidate == commandPrefix
            || candidate == controlPrefix)
            return '_';

        return candidate;
    }

    private static void AppendEscapedFieldData(
        System.Text.StringBuilder output,
        ReadOnlySpan<char> data,
        char indicator,
        char commandPrefix,
        char controlPrefix,
        bool preserveExistingEscapes,
        CancellationToken cancellationToken)
    {
        for (var index = 0; index < data.Length; index++)
        {
            if ((index & 4095) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            var character = data[index];
            if (preserveExistingEscapes && character == indicator
                && index + 2 < data.Length
                && IsHexDigit(data[index + 1])
                && IsHexDigit(data[index + 2]))
            {
                if (IsActivePrefix(data[index + 1], commandPrefix, controlPrefix)
                    || IsActivePrefix(data[index + 2], commandPrefix, controlPrefix))
                    throw new ArgumentException("An existing ^FH escape contains an active command/control prefix and cannot be safely rendered.");
                output.Append(character).Append(data[index + 1]).Append(data[index + 2]);
                index += 2;
                continue;
            }

            if (character == indicator || character == commandPrefix || character == controlPrefix)
                AppendHexEscape(output, indicator, character, commandPrefix, controlPrefix);
            else
                output.Append(character);
        }
    }

    private static void AppendHexEscape(
        System.Text.StringBuilder output,
        char indicator,
        char character,
        char commandPrefix,
        char controlPrefix)
    {
        var hexadecimal = ((int)character).ToString("X2", System.Globalization.CultureInfo.InvariantCulture);
        if (hexadecimal.Any(value => IsActivePrefix(value, commandPrefix, controlPrefix)))
            throw new ArgumentException("The active command/control prefix collides with a ^FH hexadecimal escape digit.");
        output.Append(indicator).Append(hexadecimal);
    }

    private static bool IsHexDigit(char value) =>
        value is >= '0' and <= '9'
        or >= 'A' and <= 'F'
        or >= 'a' and <= 'f';

    private static bool IsActivePrefix(char value, char commandPrefix, char controlPrefix) =>
        value == commandPrefix || value == controlPrefix;

    private static void ValidateRequest(RenderRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Zpl))
            throw new ArgumentException("Enter some ZPL before previewing.");
        if (request.Zpl.Length > MaximumZplCharacters)
            throw new ArgumentException("The ZPL source exceeds the 1 MB character limit.");
        if (!double.IsFinite(request.WidthInches) || request.WidthInches is < 0.5 or > 12)
            throw new ArgumentException("Label width must be between 0.5 and 12 inches.");
        if (!double.IsFinite(request.HeightInches) || request.HeightInches is < 0.5 or > 24)
            throw new ArgumentException("Label height must be between 0.5 and 24 inches.");
        if (request.Dpi is not (203 or 300 or 600))
            throw new ArgumentException("Select a supported printer resolution: 203, 300 or 600 DPI.");
    }
}
