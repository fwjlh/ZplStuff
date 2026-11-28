using Xunit;
using ZplStuff.Core;

namespace ZplStuff.Core.Tests;

public sealed class ZplInspectorTests
{
    [Fact]
    public void Inspect_NullInput_ReturnsEmptyWarning()
    {
        var result = ZplInspector.Inspect(null);
        Assert.Equal(0, result.CommandCount);
        Assert.False(result.HasFormatStart);
        Assert.False(result.HasFormatEnd);
        Assert.Contains("ZPL is empty.", result.Warnings);
    }

    [Fact]
    public void Inspect_CompleteFormat_CountsCommandsAndHasNoWarnings()
    {
        var result = ZplInspector.Inspect("^XA^FO20,20^FDHello^FS^XZ");
        Assert.Equal(5, result.CommandCount);
        Assert.True(result.HasFormatStart);
        Assert.True(result.HasFormatEnd);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Inspect_MissingEnd_ReportsEndWarning()
    {
        var result = ZplInspector.Inspect("^XA^FO10,10");
        Assert.True(result.HasFormatStart);
        Assert.False(result.HasFormatEnd);
        Assert.Contains("Missing ^XZ format end.", result.Warnings);
    }

    [Fact]
    public void Inspect_MissingStart_ReportsStartWarning()
    {
        var result = ZplInspector.Inspect("^FDHello^FS^XZ");
        Assert.False(result.HasFormatStart);
        Assert.True(result.HasFormatEnd);
        Assert.Contains("Missing ^XA format start.", result.Warnings);
    }

    [Fact]
    public void Inspect_LowercaseCommands_AreRecognized()
    {
        var result = ZplInspector.Inspect("^xa^xz");

        Assert.True(result.HasFormatStart);
        Assert.True(result.HasFormatEnd);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Inspect_CustomCommandPrefix_RecognizesFormatBoundaries()
    {
        var result = ZplInspector.Inspect("^CC!!XA!XZ");

        Assert.True(result.HasFormatStart);
        Assert.True(result.HasFormatEnd);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Inspect_ControlPrefixXa_DoesNotCountAsFormatStart()
    {
        var result = ZplInspector.Inspect("^CT# #XA^XZ");

        Assert.False(result.HasFormatStart);
        Assert.True(result.HasFormatEnd);
        Assert.Contains("Missing ^XA format start.", result.Warnings);
    }

    [Fact]
    public void Inspect_InvalidIntroducer_IncludesPositionDiagnostic()
    {
        var result = ZplInspector.Inspect("^XA^?^XZ");

        Assert.Contains(result.Warnings, warning => warning.Contains("line 1, column 4"));
    }
}
