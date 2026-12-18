using System.Globalization;
using KeyMixer.Core.Models;

namespace KeyMixer.Core.Engine;

public sealed record AutoReplaceResult(string ExpandedText, int CursorOffsetFromEnd);

public sealed class AutoReplaceEngine
{
    private const string CursorMarker = "{cursor}";

    private readonly Func<DateTime> _clock;
    private readonly Func<string?> _clipboardTextProvider;

    public AutoReplaceEngine(
        Func<DateTime>? clock = null,
        Func<string?>? clipboardTextProvider = null)
    {
        _clock = clock ?? (() => DateTime.Now);
        _clipboardTextProvider = clipboardTextProvider ?? (() => null);
    }

    public AutoReplaceResult? Match(
        string word,
        IReadOnlyList<AutoReplaceRule> rules,
        bool isDelimiterTriggered)
    {
        if (string.IsNullOrEmpty(word))
        {
            return null;
        }

        foreach (var rule in rules)
        {
            if (!rule.Enabled)
            {
                continue;
            }

            // Без разделителя (пробел/Enter) срабатывают только Instant-правила.
            if (!isDelimiterTriggered && !rule.Instant)
            {
                continue;
            }

            var comparison = rule.CaseSensitive
                ? StringComparison.Ordinal
                : StringComparison.OrdinalIgnoreCase;

            if (!word.Equals(rule.Trigger, comparison))
            {
                continue;
            }

            var text = rule.Replacement;
            var now = _clock();

            text = text.Replace("{datetime}", now.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture));
            text = text.Replace("{date}", now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));
            text = text.Replace("{time}", now.ToString("HH:mm", CultureInfo.InvariantCulture));
            text = text.Replace("{clipboard}", _clipboardTextProvider() ?? string.Empty);

            var cursorOffsetFromEnd = 0;
            var cursorIndex = text.IndexOf(CursorMarker, StringComparison.Ordinal);
            if (cursorIndex >= 0)
            {
                var textAfterCursor = text[(cursorIndex + CursorMarker.Length)..];
                text = text.Remove(cursorIndex, CursorMarker.Length);
                cursorOffsetFromEnd = textAfterCursor.Length;
            }

            return new AutoReplaceResult(text, cursorOffsetFromEnd);
        }

        return null;
    }
}