using BinaryKits.Zpl.Viewer;

namespace ZplStuff.Web.Rendering;

public sealed record RenderResponse(IReadOnlyList<string> ImagesBase64, IReadOnlyList<string> Warnings, IReadOnlyList<string> UnsupportedCommands);

public static class LocalZplRenderer
{
    private const int MaximumZplCharacters = 1_000_000;
    private const double MaximumPixelArea = 12_000_000;
    private const int MaximumLabelsPerPreview = 20;

    public static RenderResponse Render(RenderRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(request);
        var widthMillimetres = request.WidthInches * 25.4;
        var heightMillimetres = request.HeightInches * 25.4;
        var dotsPerMillimetre = request.Dpi / 25.4;
        var pixelArea = request.WidthInches * request.Dpi * request.HeightInches * request.Dpi;
        var printerStorage = new PrinterStorage();
        var analysis = new ZplAnalyzer(printerStorage).Analyze(request.Zpl);
        if (analysis.LabelInfos is null || analysis.LabelInfos.Length == 0)
        {
            var warnings = analysis.Errors?.ToList() ?? ["No complete label was found. Check for ^XA and ^XZ."];
            return new RenderResponse([], warnings, analysis.UnknownCommands ?? []);
        }

        if (analysis.LabelInfos.Length > MaximumLabelsPerPreview)
            throw new ArgumentException("A maximum of 20 labels can be previewed at once.");
        if (pixelArea * analysis.LabelInfos.Length > MaximumPixelArea)
            throw new ArgumentException("The selected labels and DPI would create an excessively large combined image.");

        var drawer = new ZplElementDrawer(printerStorage);
        var images = analysis.LabelInfos.Select(label => Convert.ToBase64String(drawer.Draw(
            label.ZplElements, widthMillimetres, heightMillimetres, (int)Math.Round(dotsPerMillimetre)))).ToArray();
        return new RenderResponse(images, analysis.Errors ?? [], analysis.UnknownCommands ?? []);
    }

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
