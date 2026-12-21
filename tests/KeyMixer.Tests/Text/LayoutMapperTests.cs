using KeyMixer.Core.Models;
using KeyMixer.Core.Text;
using Xunit;

namespace KeyMixer.Tests.Text;

public sealed class LayoutMapperTests
{
    [Theory]
    [InlineData("ghbdtn", KeyboardLayout.Ru, "привет")]
    [InlineData("Ghbdtn!", KeyboardLayout.Ru, "Привет!")]
    [InlineData("привет", KeyboardLayout.En, "ghbdtn")]
    [InlineData("Привет.", KeyboardLayout.En, "Ghbdtn/")]
    [InlineData("руддщ цщкдв", KeyboardLayout.En, "hello world")]
    [InlineData("ghbdtn&", KeyboardLayout.Ru, "привет?")]
    [InlineData("привет?", KeyboardLayout.En, "ghbdtn&")]
    [InlineData("&", KeyboardLayout.Ru, "?")]
    [InlineData("`~@#$^&{}:\"<>?", KeyboardLayout.Ru, "ёЁ\"№;:?ХЪЖЭБЮ,")]
    [InlineData("ёЁ\"№;:?ХЪЖЭБЮ,", KeyboardLayout.En, "`~@#$^&{}:\"<>?")]
    [InlineData("э", KeyboardLayout.En, "'")]
    [InlineData("'", KeyboardLayout.Ru, "э")]
    public void Convert_ConvertsBetweenRuAndEnPreservingCase(string input, KeyboardLayout target, string expected)
    {
        var actual = LayoutMapper.Convert(input, target);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Convert_PreservesDigitsAndWhitespace()
    {
        Assert.Equal("12345 \t\n", LayoutMapper.Convert("12345 \t\n", KeyboardLayout.Ru));
    }
}
