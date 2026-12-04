using Xunit;
using ZplStuff.Core;

namespace ZplStuff.Core.Tests;

public sealed class ZplBarcodeExpectationLimitTests
{
    [Fact]
    public void Extract_MoreThanTwoThousandBarcodeFields_RejectsLabel()
    {
        var zpl = "^XA"
            + string.Concat(Enumerable.Repeat("^BCN,100,Y,N,N^FDVALUE^FS", 2_001))
            + "^XZ";

        var exception = Assert.Throws<ArgumentException>(
            () => ZplBarcodeExpectationExtractor.Extract(zpl));

        Assert.Contains("2,000", exception.Message);
    }
}
