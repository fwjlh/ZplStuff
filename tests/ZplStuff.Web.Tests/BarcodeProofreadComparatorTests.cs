using Xunit;
using ZplStuff.Core;
using ZplStuff.Web.Proofreading;

namespace ZplStuff.Web.Tests;

public sealed class BarcodeProofreadComparatorTests
{
    [Fact]
    public void Compare_WhitespaceOnlyBarcodeValue_IsPreservedAsValidData()
    {
        var report = BarcodeProofreadComparator.Compare(
            [new ZplBarcodeExpectation("BC", "   ", null)],
            [new DetectedBarcode("CODE_128", "   ")]);

        Assert.Equal("passed", report.Verdict);
        Assert.Equal(1, report.MatchedCount);
    }

    [Fact]
    public void Compare_AllExpectedValuesDecoded_ReturnsPassed()
    {
        var expected = new[]
        {
            new ZplBarcodeExpectation("BC", "ABC123", null),
            new ZplBarcodeExpectation("BQ", "QR456", null)
        };
        var detected = new[]
        {
            new DetectedBarcode("CODE_128", "ABC123", new BarcodeImageLocation(12, 24, 180, 42, 800, 600)),
            new DetectedBarcode("QR_CODE", "QR456")
        };

        var report = BarcodeProofreadComparator.Compare(expected, detected);

        Assert.Equal("passed", report.Verdict);
        Assert.Equal(2, report.MatchedCount);
        Assert.Equal(2, report.Findings.Count);
        Assert.All(report.Findings, finding => Assert.Equal("matched", finding.Status));
        Assert.Equal(new BarcodeImageLocation(12, 24, 180, 42, 800, 600), report.Findings[0].Location);
    }

    [Fact]
    public void Compare_ValidZplUpcEField_MatchesDecodedUpcEValue()
    {
        var expected = ZplBarcodeExpectationExtractor.Extract(
            "^XA^B9N,100,Y,N,Y^FD1200000123^FS^XZ");

        var report = BarcodeProofreadComparator.Compare(
            expected, [new DetectedBarcode("UPC_E", "01212309")]);

        Assert.Equal("passed", report.Verdict);
        Assert.Equal(1, report.MatchedCount);
        Assert.Null(Assert.Single(expected).Limitation);
    }

    [Fact]
    public void Compare_ExpectedValueNotDecoded_ReturnsFailed()
    {
        var expected = new[] { new ZplBarcodeExpectation("BC", "EXPECTED", null) };

        var report = BarcodeProofreadComparator.Compare(
            expected, [new DetectedBarcode("CODE_128", "OTHER")]);

        Assert.Equal("failed", report.Verdict);
        Assert.Equal(1, report.MissingCount);
        Assert.Equal(1, report.UnexpectedCount);
        Assert.Contains(report.Findings, finding => finding.Status == "missing");
        Assert.Contains(report.Findings, finding => finding.Status == "unexpected");
    }

    [Fact]
    public void Compare_ValueMatchesButSymbologyDiffers_ReturnsFailed()
    {
        var expected = new[] { new ZplBarcodeExpectation("BC", "ABC123", null) };
        var detected = new[] { new DetectedBarcode("QR_CODE", "ABC123") };

        var report = BarcodeProofreadComparator.Compare(expected, detected);

        Assert.Equal("failed", report.Verdict);
        Assert.Equal(1, report.MissingCount);
        Assert.Equal(1, report.UnexpectedCount);
    }

    [Fact]
    public void Compare_UnsupportedDynamicField_ReturnsInconclusive()
    {
        var expected = new[] { new ZplBarcodeExpectation("BC", null, "Field uses ^FV variable data.") };

        var report = BarcodeProofreadComparator.Compare(expected, []);

        Assert.Equal("inconclusive", report.Verdict);
        Assert.Equal(1, report.InconclusiveCount);
    }

    [Fact]
    public void Compare_DynamicExpectedField_DoesNotMislabelDecodedValueAsUnexpected()
    {
        var expected = new[] { new ZplBarcodeExpectation("BC", null, "Field uses ^FV variable data.") };
        var detected = new[] { new DetectedBarcode("CODE_128", "RUNTIME_VALUE") };

        var report = BarcodeProofreadComparator.Compare(expected, detected);

        Assert.Equal("inconclusive", report.Verdict);
        Assert.Equal(0, report.UnexpectedCount);
        Assert.Equal(2, report.InconclusiveCount);
        Assert.Contains(report.Findings, finding => finding.Value == "RUNTIME_VALUE"
            && finding.Status == "inconclusive");
    }

    [Fact]
    public void Compare_NoBarcodeFields_ReturnsInconclusive()
    {
        var report = BarcodeProofreadComparator.Compare([], []);

        Assert.Equal("no-barcodes", report.Verdict);
    }

    [Fact]
    public void Compare_DuplicateExpectedValues_RequiresDuplicateDecodedValues()
    {
        var expected = new[]
        {
            new ZplBarcodeExpectation("BC", "DUPLICATE", null),
            new ZplBarcodeExpectation("B3", "DUPLICATE", null)
        };

        var report = BarcodeProofreadComparator.Compare(
            expected, [new DetectedBarcode("CODE_128", "DUPLICATE")]);

        Assert.Equal("failed", report.Verdict);
        Assert.Equal(1, report.MatchedCount);
        Assert.Equal(1, report.MissingCount);
    }

    [Fact]
    public void Compare_DuplicateExpectedValuesAndDetections_MatchesBothOccurrences()
    {
        var expected = new[]
        {
            new ZplBarcodeExpectation("BC", "DUPLICATE", null),
            new ZplBarcodeExpectation("BC", "DUPLICATE", null)
        };

        var report = BarcodeProofreadComparator.Compare(
            expected,
            [
                new DetectedBarcode("CODE_128", "DUPLICATE"),
                new DetectedBarcode("CODE_128", "DUPLICATE")
            ]);

        Assert.Equal("passed", report.Verdict);
        Assert.Equal(2, report.MatchedCount);
        Assert.Equal(0, report.MissingCount);
        Assert.Equal(0, report.UnexpectedCount);
    }

    [Fact]
    public void Compare_MissingFinding_IdentifiesZplBarcodeFieldNumber()
    {
        var expected = new[]
        {
            new ZplBarcodeExpectation("BC", "FIRST", null),
            new ZplBarcodeExpectation("BQ", "SECOND", null)
        };

        var report = BarcodeProofreadComparator.Compare(
            expected, [new DetectedBarcode("CODE_128", "FIRST")]);

        var missing = Assert.Single(report.Findings, finding => finding.Status == "missing");
        Assert.Contains("ZPL barcode field #2", missing.Message);
    }

    [Fact]
    public void Compare_InconclusiveFinding_IdentifiesZplBarcodeFieldNumber()
    {
        var expected = new[]
        {
            new ZplBarcodeExpectation("BC", "FIRST", null),
            new ZplBarcodeExpectation("BQ", null, "Field uses ^FV variable data.")
        };

        var report = BarcodeProofreadComparator.Compare(
            expected, [new DetectedBarcode("CODE_128", "FIRST")]);

        var inconclusive = Assert.Single(report.Findings, finding => finding.Status == "inconclusive");
        Assert.Contains("ZPL barcode field #2", inconclusive.Message);
    }

    [Fact]
    public void Compare_TooManyExpectedBarcodes_RejectsInputBeforeMatching()
    {
        var expected = Enumerable.Range(0, 2_001)
            .Select(index => new ZplBarcodeExpectation("BC", index.ToString(), null))
            .ToArray();

        var exception = Assert.Throws<ArgumentException>(
            () => BarcodeProofreadComparator.Compare(expected, []));

        Assert.Contains("2,000", exception.Message);
    }

    [Fact]
    public void Compare_TooManyDetectedBarcodes_RejectsInputBeforeMatching()
    {
        var detected = Enumerable.Range(0, 2_001)
            .Select(index => new DetectedBarcode("CODE_128", index.ToString()))
            .ToArray();

        var exception = Assert.Throws<ArgumentException>(
            () => BarcodeProofreadComparator.Compare([], detected));

        Assert.Contains("2,000", exception.Message);
    }

    [Fact]
    public void Compare_NullExpectedEntry_RejectsInput()
    {
        var expected = new ZplBarcodeExpectation[] { null! };

        var exception = Assert.Throws<ArgumentException>(
            () => BarcodeProofreadComparator.Compare(expected, []));

        Assert.Contains("empty entry", exception.Message);
    }

    [Fact]
    public void Compare_NullDetectedEntry_RejectsInput()
    {
        var detected = new DetectedBarcode[] { null! };

        var exception = Assert.Throws<ArgumentException>(
            () => BarcodeProofreadComparator.Compare([], detected));

        Assert.Contains("empty entry", exception.Message);
    }

    [Fact]
    public void Compare_ExpectationWithoutValueOrLimitation_IsInconclusive()
    {
        var report = BarcodeProofreadComparator.Compare(
            [new ZplBarcodeExpectation("BC", null, null)], []);

        Assert.Equal("inconclusive", report.Verdict);
        Assert.Equal(1, report.InconclusiveCount);
        Assert.Equal("inconclusive", Assert.Single(report.Findings).Status);
    }

    [Fact]
    public void Compare_DetectedBarcodeWithoutFormat_RejectsInput()
    {
        var detected = new[] { new DetectedBarcode(string.Empty, "VALUE") };

        var exception = Assert.Throws<ArgumentException>(
            () => BarcodeProofreadComparator.Compare([], detected));

        Assert.Contains("format and value", exception.Message);
    }

    [Fact]
    public void Compare_ExpectationWithoutCommand_IsInconclusive()
    {
        var report = BarcodeProofreadComparator.Compare(
            [new ZplBarcodeExpectation(string.Empty, "VALUE", null)], []);

        Assert.Equal("inconclusive", report.Verdict);
        Assert.Equal(1, report.InconclusiveCount);
    }

    [Fact]
    public void Compare_UnexpectedDecodedBarcode_ReturnsFailed()
    {
        var report = BarcodeProofreadComparator.Compare(
            [new ZplBarcodeExpectation("BC", "EXPECTED", null)],
            [
                new DetectedBarcode("CODE_128", "EXPECTED"),
                new DetectedBarcode("QR_CODE", "EXTRA")
            ]);

        Assert.Equal("failed", report.Verdict);
        Assert.Equal(1, report.UnexpectedCount);
    }

    [Fact]
    public void Compare_PreCancelledRequest_StopsBeforeWork()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => BarcodeProofreadComparator.Compare([], [], cancellation.Token));
    }

}