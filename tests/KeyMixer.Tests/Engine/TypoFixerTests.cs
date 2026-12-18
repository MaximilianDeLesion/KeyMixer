using KeyMixer.Core.Engine;
using Xunit;

namespace KeyMixer.Tests.Engine;

public sealed class TypoFixerTests
{
    private readonly TypoFixer _fixer = new();

    [Theory]
    [InlineData("ПРивет", "Привет")]
    [InlineData("HEllo", "Hello")]
    public void TryFix_FixesDoubleCapitals(string input, string expected)
    {
        var result = _fixer.TryFix(input, fixDoubleCapitals: true, fixAccidentalCapsLock: true, capsLockOn: false);
        Assert.NotNull(result);
        Assert.Equal(expected, result!.FixedWord);
        Assert.False(result.ShouldTurnOffCapsLock);
    }

    [Theory]
    [InlineData("API")]
    [InlineData("URL")]
    [InlineData("США")]
    [InlineData("HTTP")]
    public void TryFix_DoesNotModifyAllCapsAbbreviations(string abbr)
    {
        var result = _fixer.TryFix(abbr, fixDoubleCapitals: true, fixAccidentalCapsLock: true, capsLockOn: false);
        Assert.Null(result);
    }

    [Fact]
    public void TryFix_FixesAccidentalCapsLockAndRequestsTurnOff()
    {
        var result = _fixer.TryFix("пРИВЕТ", fixDoubleCapitals: true, fixAccidentalCapsLock: true, capsLockOn: true);
        Assert.NotNull(result);
        Assert.Equal("Привет", result!.FixedWord);
        Assert.True(result.ShouldTurnOffCapsLock);
    }
}
