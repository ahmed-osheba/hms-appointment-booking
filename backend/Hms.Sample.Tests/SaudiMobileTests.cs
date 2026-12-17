using Hms.Sample.Common;

namespace Hms.Sample.Tests;

public class SaudiMobileTests
{
    [Theory]
    [InlineData("0551234567", "0551234567")]
    [InlineData("055 123 4567", "0551234567")]
    [InlineData("+966551234567", "0551234567")]
    [InlineData("00966551234567", "0551234567")]
    [InlineData("966-55-123-4567", "0551234567")]
    [InlineData("551234567", "0551234567")]
    [InlineData("٠٥٥١٢٣٤٥٦٧", "0551234567")]
    public void Accepts_common_ways_of_writing_a_saudi_mobile(string input, string expected)
        => Assert.Equal(expected, SaudiMobile.Normalize(input));

    [Theory]
    [InlineData("")]
    [InlineData("0112345678")]   // landline
    [InlineData("055123456")]    // 9 digits
    [InlineData("05512345678")]  // 11 digits
    [InlineData("05512a4567")]
    [InlineData("+20551234567")] // not a Saudi country code
    public void Rejects_anything_else(string input)
        => Assert.Null(SaudiMobile.Normalize(input));
}
