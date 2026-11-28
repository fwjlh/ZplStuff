using ZplStuff.Core;

namespace ZplStuff.Web.Proofreading;

public sealed record BarcodeProofreadFinding(
    string Status,
    string Format,
    string Value,
    string Message);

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

        foreach (var item in expected)
        {
            if (item.Limitation is not null)
            {
                inconclusiveCount++;
                findings.Add(new BarcodeProofreadFinding(
                    "inconclusive", item.Command, string.Empty, item.Limitation));
                continue;
            }

            var matchIndex = unmatched.FindIndex(barcode =>
                string.Equals(barcode.Value, item.Value, StringComparison.Ordinal));

            if (matchIndex < 0)
            {
                missingCount++;
                findings.Add(new BarcodeProofreadFinding(
                    "missing", item.Command, item.Value ?? string.Empty,
                    "The expected barcode value was not decoded."));
                continue;
            }

            unmatched.RemoveAt(matchIndex);
            matchedCount++;
            findings.Add(new BarcodeProofreadFinding(
                "matched", item.Command, item.Value ?? string.Empty,
                "Decoded value matches the ZPL field data."));
        }

        foreach (var barcode in unmatched)
        {
            findings.Add(new BarcodeProofreadFinding(
                "unexpected", barcode.Format, barcode.Value,
                "A barcode was decoded but no matching static ZPL value was found."));
        }

        var unexpectedCount = unmatched.Count;
        var verdict = GetVerdict(expected.Count, matchedCount, missingCount, unexpectedCount, inconclusiveCount);
        return new BarcodeProofreadReport(
            verdict, expected.Count, matchedCount, missingCount,
            unexpectedCount, inconclusiveCount, findings);
    }

    private static string GetVerdict(
        int expectedCount,
        int matchedCount,
        int missingCount,
        int unexpectedCount,
        int inconclusiveCount)
    {
        if (missingCount > 0 || unexpectedCount > 0)
            return "failed";
        if (expectedCount == 0 || inconclusiveCount > 0)
            return "inconclusive";
        return matchedCount == expectedCount ? "passed" : "inconclusive";
    }
}