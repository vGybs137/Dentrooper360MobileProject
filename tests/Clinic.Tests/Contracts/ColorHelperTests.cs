using Clinic.Sync.Common.Helpers;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class ColorHelperTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData(42, "#00002A")]
    [InlineData(0xFF0000, "#FF0000")]
    [InlineData(-65536, "#FF0000")]
    public void ToHex_ConvertsStoredColor(int? color, string? expected)
    {
        Assert.Equal(expected, ColorHelper.ToHex(color));
    }

    [Fact]
    public void ToHex_ConvertsSemiTransparentArgb()
    {
        Assert.Equal("#80FF0000", ColorHelper.ToHex(unchecked((int)0x80FF0000)));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("#FF0000", 0xFF0000)]
    [InlineData("FF0000", 0xFF0000)]
    [InlineData("#F00", 0xFF0000)]
    [InlineData("#00002A", 42)]
    [InlineData("#80FF0000", unchecked((int)0x80FF0000))]
    public void FromHex_ConvertsWireColor(string? hex, int? expected)
    {
        Assert.Equal(expected, ColorHelper.FromHex(hex));
    }

    [Fact]
    public void ToAndFromHex_RoundTrip()
    {
        int? original = 0x336699;
        string? hex = ColorHelper.ToHex(original);

        Assert.Equal("#336699", hex);
        Assert.Equal(original, ColorHelper.FromHex(hex));
    }

    [Fact]
    public void ToAndFromHex_RoundTrip_OpaqueArgb()
    {
        int? original = unchecked((int)0xFFFF0000);
        string? hex = ColorHelper.ToHex(original);

        Assert.Equal("#FF0000", hex);
        Assert.Equal(0xFF0000, ColorHelper.FromHex(hex));
    }
}
