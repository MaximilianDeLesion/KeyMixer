using KeyMixer.Core.Detection;
using KeyMixer.Core.Models;
using Xunit;

namespace KeyMixer.Tests.Detection;

public sealed class LayoutDetectorTests
{
    private readonly LayoutDetector _detector = new();

    [Theory]
    [InlineData("ghbdtn", KeyboardLayout.En, KeyboardLayout.Ru)]
    [InlineData("rfr ltkf", KeyboardLayout.En, KeyboardLayout.Ru)]
    [InlineData("руддщ", KeyboardLayout.Ru, KeyboardLayout.En)]
    [InlineData("цщкдв", KeyboardLayout.Ru, KeyboardLayout.En)]
    public void Detect_DetectsWrongLayoutWords(string word, KeyboardLayout current, KeyboardLayout expectedTarget)
    {
        var result = _detector.Detect(word, current, Array.Empty<SwitchRule>());
        Assert.True(result.ShouldSwitch);
        Assert.Equal(expectedTarget, result.TargetLayout);
    }

    [Theory]
    [InlineData("привет", KeyboardLayout.Ru)]
    [InlineData("hello", KeyboardLayout.En)]
    [InlineData("world", KeyboardLayout.En)]
    [InlineData("программа", KeyboardLayout.Ru)]
    public void Detect_DoesNotSwitchValidWords(string word, KeyboardLayout current)
    {
        var result = _detector.Detect(word, current, Array.Empty<SwitchRule>());
        Assert.False(result.ShouldSwitch);
    }

    [Fact]
    public void Detect_RespectsUserSwitchRulesOverHeuristics()
    {
        var rules = new List<SwitchRule>
        {
            new() { Pattern = "ghbdtn", Mode = SwitchRuleMode.NeverSwitch, MatchType = RuleMatchType.Exact },
            new() { Pattern = "custom", Mode = SwitchRuleMode.AlwaysRu, MatchType = RuleMatchType.Exact }
        };

        var never = _detector.Detect("ghbdtn", KeyboardLayout.En, rules);
        Assert.False(never.ShouldSwitch);

        var alwaysRu = _detector.Detect("custom", KeyboardLayout.En, rules);
        Assert.True(alwaysRu.ShouldSwitch);
        Assert.Equal(KeyboardLayout.Ru, alwaysRu.TargetLayout);
    }

    [Theory]
    [InlineData("12345", KeyboardLayout.En)]
    [InlineData("v2.0", KeyboardLayout.En)]
    [InlineData("http://test", KeyboardLayout.En)]
    public void Detect_IgnoresNumbersAndUrls(string word, KeyboardLayout current)
    {
        var result = _detector.Detect(word, current, Array.Empty<SwitchRule>());
        Assert.False(result.ShouldSwitch);
    }
}
