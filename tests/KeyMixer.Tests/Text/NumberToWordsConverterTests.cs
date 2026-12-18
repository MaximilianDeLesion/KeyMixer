using KeyMixer.Core.Text;
using Xunit;

namespace KeyMixer.Tests.Text;

public sealed class NumberToWordsConverterTests
{
    [Theory]
    [InlineData("0", "ноль")]
    [InlineData("1", "один")]
    [InlineData("1250", "одна тысяча двести пятьдесят")]
    [InlineData("21000", "двадцать одна тысяча")]
    [InlineData("2000000", "два миллиона")]
    [InlineData("-42", "минус сорок два")]
    public void TryConvert_ConvertsIntegersCorrectly(string input, string expected)
    {
        Assert.True(NumberToWordsConverter.TryConvert(input, out var actual));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void TryConvert_ConvertsDecimalNumbers()
    {
        Assert.True(NumberToWordsConverter.TryConvert("12,5", out var actual));
        Assert.Contains("двенадцать", actual);
        Assert.Contains("пять", actual);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("12abc")]
    public void TryConvert_ReturnsFalseForNonNumericInput(string input)
    {
        Assert.False(NumberToWordsConverter.TryConvert(input, out _));
    }
}
