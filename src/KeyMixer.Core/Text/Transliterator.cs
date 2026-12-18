using System.Text;
using KeyMixer.Core.Models;

namespace KeyMixer.Core.Text;

/// <summary>
/// Транслитерация RU &lt;-&gt; EN с сохранением регистра и автоопределением направления.
/// </summary>
public static class Transliterator
{
    // ru -> en. Диграфы: Щ->Shch, Ё->Yo, Ж->Zh, Х->Kh, Ц->Ts, Ч->Ch, Ш->Sh, Ю->Yu, Я->Ya, Й->Y.
    private static readonly Dictionary<char, string> RuToEnMap = new()
    {
        ['щ'] = "shch", ['ё'] = "yo", ['ж'] = "zh", ['х'] = "kh", ['ц'] = "ts",
        ['ч'] = "ch", ['ш'] = "sh", ['ю'] = "yu", ['я'] = "ya", ['й'] = "y",
        ['а'] = "a", ['б'] = "b", ['в'] = "v", ['г'] = "g", ['д'] = "d", ['е'] = "e",
        ['з'] = "z", ['и'] = "i", ['к'] = "k", ['л'] = "l", ['м'] = "m", ['н'] = "n",
        ['о'] = "o", ['п'] = "p", ['р'] = "r", ['с'] = "s", ['т'] = "t", ['у'] = "u",
        ['ф'] = "f", ['ы'] = "y", ['ъ'] = "", ['ь'] = "", ['э'] = "e",
    };

    // en -> ru: инверсия ru->en, отсортированная по убыванию длины ключа,
    // чтобы диграфы (shch, ts, kh, ch, sh, zh, yo, yu, ya) матчились раньше одиночных букв.
    private static readonly (string En, string Ru)[] EnToRuPairs = BuildEnToRuPairs();

    private static (string En, string Ru)[] BuildEnToRuPairs()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<(string En, string Ru)>();

        foreach (var (en, ru) in RuToEnMap
                     .Where(p => p.Value.Length > 0)
                     .OrderByDescending(p => p.Value.Length)
                     .Select(p => (En: p.Value, Ru: p.Key.ToString())))
        {
            if (seen.Add(en))
                result.Add((en, ru));
        }

        return result.ToArray();
    }

    public static string Transliterate(string text, TranslitDirection direction = TranslitDirection.Auto)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        if (direction == TranslitDirection.Auto)
            direction = ContainsCyrillic(text) ? TranslitDirection.RuToEn : TranslitDirection.EnToRu;

        var sb = new StringBuilder(text.Length);

        if (direction == TranslitDirection.RuToEn)
        {
            foreach (var ch in text)
            {
                if (RuToEnMap.TryGetValue(char.ToLowerInvariant(ch), out var en))
                {
                    if (en.Length > 0 && char.IsUpper(ch))
                        en = char.ToUpperInvariant(en[0]) + en[1..];
                    sb.Append(en);
                }
                else
                {
                    sb.Append(ch);
                }
            }
        }
        else
        {
            var i = 0;
            while (i < text.Length)
            {
                var matched = false;
                foreach (var (en, ru) in EnToRuPairs)
                {
                    if (i + en.Length <= text.Length &&
                        string.Compare(text, i, en, 0, en.Length, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        var piece = ru;
                        if (char.IsUpper(text[i]))
                            piece = char.ToUpperInvariant(piece[0]) + piece[1..];
                        sb.Append(piece);
                        i += en.Length;
                        matched = true;
                        break;
                    }
                }

                if (!matched)
                {
                    sb.Append(text[i]);
                    i++;
                }
            }
        }

        return sb.ToString();
    }

    private static bool ContainsCyrillic(string text)
    {
        foreach (var ch in text)
        {
            if (ch is >= '\u0400' and <= '\u04FF')
                return true;
        }
        return false;
    }
}