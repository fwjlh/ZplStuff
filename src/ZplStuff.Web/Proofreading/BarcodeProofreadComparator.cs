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
    private const int MaximumComparedBarcodes = 2_000;

    public static BarcodeProofreadReport Compare(
        IReadOnlyList<ZplBarcodeExpectation> expected,
        IReadOnlyList<DetectedBarcode> detected,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(detected);
        ValidateInput(expected, detected, cancellationToken);

        var detectionsByValue = IndexDetections(detected, cancellationToken);
        var matchedDetections = new bool[detected.Count];
        var findings = new List<BarcodeProofreadFinding>(expected.Count + detected.Count);
        var matchedCount = 0;
        var missingCount = 0;
        var inconclusiveCount = 0;

        for (var index = 0; index < expected.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var item = expected[index];
            var fieldNumber = index + 1;
            if (item.Limitation is not null || string.IsNullOrEmpty(item.Value)
                || string.IsNullOrWhiteSpace(item.Command))
            {
                inconclusiveCount++;
                findings.Add(new BarcodeProofreadFinding(
                    "inconclusive", item.Command ?? string.Empty, string.Empty,
                    $"ZPL barcode field #{fieldNumber}: {item.Limitation ?? "No static barcode value is available."}"));
                continue;
            }

            var expectedFormat = GetExpectedFormat(item.Command);
            var key = new BarcodeKey(expectedFormat, item.Value);
            if (!detectionsByValue.TryGetValue(key, out var indexes) || indexes.Count == 0)
            {
                missingCount++;
                findings.Add(new BarcodeProofreadFinding(
                    "missing", expectedFormat, item.Value,
                    $"ZPL barcode field #{fieldNumber}: the expected barcode value was not decoded."));
                continue;
            }

            var detectionIndex = indexes.Dequeue();
            matchedDetections[detectionIndex] = true;
            var matched = detected[detectionIndex];
            matchedCount++;
            findings.Add(new BarcodeProofreadFinding(
                "matched", expectedFormat, item.Value,
                $"ZPL barcode field #{fieldNumber}: decoded value matches the ZPL field data.",
                matched.Location));
        }

        var hasUnresolvedExpectations = inconclusiveCount > 0;
        var unexpectedCount = AddUnmatchedFindings(
            detected, matchedDetections, findings, hasUnresolvedExpectations, cancellationToken);
        if (hasUnresolvedExpectations)
            inconclusiveCount += unexpectedCount;

        cancellationToken.ThrowIfCancellationRequested();
        var finalUnexpectedCount = hasUnresolvedExpectations ? 0 : unexpectedCount;
        var verdict = GetVerdict(expected.Count, matchedCount, missingCount, finalUnexpectedCount, inconclusiveCount);
        return new BarcodeProofreadReport(
            verdict, expected.Count, matchedCount, missingCount,
            finalUnexpectedCount, inconclusiveCount, findings);
    }

    private static void ValidateInput(
        IReadOnlyList<ZplBarcodeExpectation> expected,
        IReadOnlyList<DetectedBarcode> detected,
        CancellationToken cancellationToken)
    {
        if (expected.Count > MaximumComparedBarcodes || detected.Count > MaximumComparedBarcodes)
            throw new ArgumentException("A maximum of 2,000 expected and detected barcodes can be compared.");
        foreach (var item in expected)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (item is null)
                throw new ArgumentException("The expected barcode list contains an empty entry.", nameof(expected));
        }
        foreach (var item in detected)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (item is null)
                throw new ArgumentException("The detected barcode list contains an empty entry.", nameof(detected));
            if (string.IsNullOrWhiteSpace(item.Format) || string.IsNullOrEmpty(item.Value))
                throw new ArgumentException("Detected barcodes must contain a format and value.", nameof(detected));
        }
    }

    private static Dictionary<BarcodeKey, Queue<int>> IndexDetections(
        IReadOnlyList<DetectedBarcode> detected,
        CancellationToken cancellationToken)
    {
        var index = new Dictionary<BarcodeKey, Queue<int>>();
        for (var itemIndex = 0; itemIndex < detected.Count; itemIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var item = detected[itemIndex];
            if (string.IsNullOrWhiteSpace(item.Format) || string.IsNullOrEmpty(item.Value))
                continue;

            var key = new BarcodeKey(item.Format, item.Value);
            if (!index.TryGetValue(key, out var positions))
            {
                positions = new Queue<int>();
                index.Add(key, positions);
            }

            positions.Enqueue(itemIndex);
        }

        return index;
    }

    private static int AddUnmatchedFindings(
        IReadOnlyList<DetectedBarcode> detected,
        IReadOnlyList<bool> matched,
        ICollection<BarcodeProofreadFinding> findings,
        bool hasUnresolvedExpectations,
        CancellationToken cancellationToken)
    {
        var unmatchedCount = 0;
        for (var index = 0; index < detected.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (matched[index])
                continue;

            unmatchedCount++;
            var barcode = detected[index];
            var status = hasUnresolvedExpectations ? "inconclusive" : "unexpected";
            var message = hasUnresolvedExpectations
                ? "Decoded value could belong to a ZPL field whose value cannot be statically interpreted."
                : "A barcode was decoded but no matching static ZPL value was found.";
            findings.Add(new BarcodeProofreadFinding(status, barcode.Format, barcode.Value, message, barcode.Location));
        }

        return unmatchedCount;
    }

    private readonly record struct BarcodeKey(string Format, string Value);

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
