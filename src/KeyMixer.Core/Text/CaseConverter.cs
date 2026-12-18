using System.Text;
using KeyMixer.Core.Models;

namespace KeyMixer.Core.Text;

/// <summary>
/// Преобразование регистра: Lower, Upper, Sentence, Title, циклический NextCase и InvertCase.
/// </summary>
public static class CaseConverter
{
    /// <summary>
    /// Применяет следующий режим регистра по кругу: Lower -&gt; Upper -&gt; Sentence -&gt; Title -&gt; Lower.
    /// Без предыдущего режима начинает с Upper.
    /// </summary>
    public static (string Text, CaseMode AppliedMode) NextCase(string text, CaseMode? lastApplied = null)
    {
        var mode = lastApplied is null
            ? CaseMode.Upper
            : (CaseMode)(((int)lastApplied.Value + 1) % 4);
        return (ToCase(text, mode), mode);
    }

    public static string ToCase(string text, CaseMode mode)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        return mode switch
        {
            CaseMode.Lower => text.ToLowerInvariant(),
            CaseMode.Upper => text.ToUpperInvariant(),
            CaseMode.Sentence => ToSentenceCase(text),
            CaseMode.Title => ToTitleCase(text),
            _ => text,
        };
    }

    public static string InvertCase(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (char.IsUpper(ch))
                sb.Append(char.ToLowerInvariant(ch));
            else if (char.IsLower(ch))
                sb.Append(char.ToUpperInvariant(ch));
            else
                sb.Append(ch);
        }
        return sb.ToString();
    }

    // Первая буква предложения (и после . ! ?) заглавная, остальные строчные.
    private static string ToSentenceCase(string text)
    {
        var sb = new StringBuilder(text.Length);
        var capitalizeNext = true;

        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch))
            {
                sb.Append(ch);
            }
            else if (capitalizeNext)
            {
                sb.Append(char.ToUpperInvariant(ch));
                capitalizeNext = false;
            }
            else
            {
                sb.Append(char.ToLowerInvariant(ch));
            }

            if (ch is '.' or '!' or '?')
                capitalizeNext = true;
        }

        return sb.ToString();
    }

    // Первая буква каждого слова заглавная, остальные строчные.
    private static string ToTitleCase(string text)
    {
        var sb = new StringBuilder(text.Length);
        var capitalizeNext = true;

        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch))
            {
                capitalizeNext = true;
                sb.Append(ch);
            }
            else if (capitalizeNext)
            {
                sb.Append(char.ToUpperInvariant(ch));
                capitalizeNext = false;
            }
            else
            {
                sb.Append(char.ToLowerInvariant(ch));
            }
        }

        return sb.ToString();
    }
}