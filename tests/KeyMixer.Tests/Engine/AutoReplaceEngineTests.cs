using KeyMixer.Core.Engine;
using KeyMixer.Core.Models;
using Xunit;

namespace KeyMixer.Tests.Engine;

public sealed class AutoReplaceEngineTests
{
    private readonly List<AutoReplaceRule> _rules =
    [
        new() { Trigger = "дт", Replacement = "{date}", CaseSensitive = false, Instant = false },
        new() { Trigger = "пп", Replacement = "Привет!\nКак дела?", CaseSensitive = false, Instant = false },
        new() { Trigger = "tag", Replacement = "<b>{cursor}</b>", CaseSensitive = true, Instant = true },
        new() { Trigger = "buf", Replacement = "Буфер: {clipboard}", CaseSensitive = false, Instant = false }
    ];

    [Fact]
    public void Match_ExpandsDateMacroOnDelimiter()
    {
        var fixedTime = new DateTime(2026, 12, 18, 14, 30, 0);
        var engine = new AutoReplaceEngine(() => fixedTime, () => "clip");

        var result = engine.Match("ДТ", _rules, isDelimiterTriggered: true);

        Assert.NotNull(result);
        Assert.Equal("18.12.2026", result!.ExpandedText);
        Assert.Equal(0, result.CursorOffsetFromEnd);
    }

    [Fact]
    public void Match_ExpandsCursorMarkerAndMultilineText()
    {
        var engine = new AutoReplaceEngine(() => DateTime.Now, () => "abc");

        var instant = engine.Match("tag", _rules, isDelimiterTriggered: false);
        Assert.NotNull(instant);
        Assert.Equal("<b></b>", instant!.ExpandedText);
        Assert.Equal(4, instant.CursorOffsetFromEnd);

        var multiline = engine.Match("пп", _rules, isDelimiterTriggered: true);
        Assert.NotNull(multiline);
        Assert.Contains("\n", multiline!.ExpandedText);
    }

    [Fact]
    public void Match_RespectsInstantAndClipboardMacro()
    {
        var engine = new AutoReplaceEngine(() => DateTime.Now, () => "my-text");

        Assert.Null(engine.Match("buf", _rules, isDelimiterTriggered: false));
        var res = engine.Match("buf", _rules, isDelimiterTriggered: true);
        Assert.NotNull(res);
        Assert.Equal("Буфер: my-text", res!.ExpandedText);
    }
}
