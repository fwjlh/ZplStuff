using ZplStuff.Core;

namespace ZplStuff.Web.Proofreading;

public sealed record BarcodeProofreadFinding(
    string Status,
    string Format,
    string Value,
    string Message,
    BarcodeImageLocation? Location = null);

public sealed record BarcodeProofreadReport(
    string Verdict,
    int ExpectedCount,
    int MatchedCount,
    int MissingCount,
    int UnexpectedCount,
    int InconclusiveCount,
    IReadOnlyList<BarcodeProofreadFinding> Findings);

public static class BarcodeProofreadComparator
{
    public static BarcodeProofreadReport Compare(
        IReadOnlyList<ZplBarcodeExpectation> expected,
        IReadOnlyList<DetectedBarcode> detected)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(detected);

        var findings = new List<BarcodeProofreadFinding>();
        var unmatched = detected.ToList();
        var matchedCount = 0;
        var missingCount = 0;
        var inconclusiveCount = 0;

        for (var index = 0; index < expected.Count; index++)
        {
            var item = expected[index];
            var fieldNumber = index + 1;
            if (item.Limitation is not null)
            {
                inconclusiveCount++;
                findings.Add(new BarcodeProofreadFinding(
                    "inconclusive", item.Command, string.Empty,
                    $"ZPL barcode field #{fieldNumber}: {item.Limitation}"));
                continue;
            }

            var expectedFormat = GetExpectedFormat(item.Command);
            var matchIndex = unmatched.FindIndex(barcode =>
                string.Equals(barcode.Format, expectedFormat, StringComparison.Ordinal)
                && string.Equals(barcode.Value, item.Value, StringComparison.Ordinal));

            if (matchIndex < 0)
            {
                missingCount++;
                findings.Add(new BarcodeProofreadFinding(
                    "missing", expectedFormat, item.Value ?? string.Empty,
                    $"ZPL barcode field #{fieldNumber}: the expected barcode value was not decoded."));
                continue;
            }

            var matched = unmatched[matchIndex];
            unmatched.RemoveAt(matchIndex);
            matchedCount++;
            findings.Add(new BarcodeProofreadFinding(
                "matched", expectedFormat, item.Value ?? string.Empty,
                $"ZPL barcode field #{fieldNumber}: decoded value matches the ZPL field data.",
                matched.Location));
        }

        var hasUnresolvedExpectations = inconclusiveCount > 0;
        foreach (var barcode in unmatched)
        {
            var status = hasUnresolvedExpectations ? "inconclusive" : "unexpected";
            var message = hasUnresolvedExpectations
                ? "Decoded value could belong to a ZPL field whose value cannot be statically interpreted."
                : "A barcode was decoded but no matching static ZPL value was found.";
            findings.Add(new BarcodeProofreadFinding(status, barcode.Format, barcode.Value, message, barcode.Location));
        }

        if (hasUnresolvedExpectations)
            inconclusiveCount += unmatched.Count;
        var unexpectedCount = hasUnresolvedExpectations ? 0 : unmatched.Count;
        var verdict = GetVerdict(expected.Count, matchedCount, missingCount, unexpectedCount, inconclusiveCount);
        return new BarcodeProofreadReport(
            verdict, expected.Count, matchedCount, missingCount,
            unexpectedCount, inconclusiveCount, findings);
    }

    private static string GetExpectedFormat(string command) => command switch
    {
        "B2" => "ITF",
        "B3" => "CODE_39",
        "B7" => "PDF_417",
        "B8" => "EAN_8",
        "B9" => "UPC_E",
        "BA" => "CODE_93",
        "BC" => "CODE_128",
        "BE" => "EAN_13",
        "BK" => "CODABAR",
        "BO" => "AZTEC",
        "BQ" => "QR_CODE",
        "BU" => "UPC_A",
        "BX" => "DATA_MATRIX",
        _ => command
    };

    private static string GetVerdict(
        int expectedCount,
        int matchedCount,
        int missingCount,
        int unexpectedCount,
        int inconclusiveCount)
    {
        if (missingCount > 0 || unexpectedCount > 0)
            return "failed";
        if (expectedCount == 0 && inconclusiveCount == 0)
            return "no-barcodes";
        if (inconclusiveCount > 0)
            return "inconclusive";
        return matchedCount == expectedCount ? "passed" : "inconclusive";
    }
}