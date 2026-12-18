using KeyMixer.Core.Models;

namespace KeyMixer.Core.Engine;

public sealed record AutoReplaceResult(string ExpandedText, int CursorOffsetFromEnd);

public sealed class AutoReplaceEngine
{
    public AutoReplaceEngine(
        Func<DateTime>? clock = null,
        Func<string?>? clipboardTextProvider = null)
    {
    }

    public AutoReplaceResult? Match(
        string word,
        IReadOnlyList<AutoReplaceRule> rules,
        bool isDelimiterTriggered) =>
        throw new NotImplementedException();
}
