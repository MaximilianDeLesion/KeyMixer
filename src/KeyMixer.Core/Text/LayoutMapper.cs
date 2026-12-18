using System.Text;
using KeyMixer.Core.Models;

namespace KeyMixer.Core.Text;

/// <summary>
/// Полная карта раскладок QWERTY &lt;-&gt; ЙЦУКЕН с сохранением регистра.
/// </summary>
public static class LayoutMapper
{
    // ru -> en (строчные). Знаки препинания по спецификации:
    // '.'->'/', ','->'?', 'ё'->'`', 'х'->'[', 'ъ'->']', 'ж'->';', 'э'->'\', 'б'->',', 'ю'->'.'.
    private static readonly Dictionary<char, char> RuToEnLower = new()
    {
        ['й'] = 'q', ['ц'] = 'w', ['у'] = 'e', ['к'] = 'r', ['е'] = 't', ['н'] = 'y',
        ['г'] = 'u', ['ш'] = 'i', ['щ'] = 'o', ['з'] = 'p', ['х'] = '[', ['ъ'] = ']',
        ['ф'] = 'a', ['ы'] = 's', ['в'] = 'd', ['а'] = 'f', ['п'] = 'g', ['р'] = 'h',
        ['о'] = 'j', ['л'] = 'k', ['д'] = 'l', ['ж'] = ';', ['э'] = '\\',
        ['я'] = 'z', ['ч'] = 'x', ['с'] = 'c', ['м'] = 'v', ['и'] = 'b', ['т'] = 'n',
        ['ь'] = 'm', ['б'] = ',', ['ю'] = '.', ['ё'] = '`',
        ['.'] = '/', [','] = '?',
    };

    // en -> ru (строчные): обратный маппинг плюс стандартная клавиша кавычки.
    private static readonly Dictionary<char, char> EnToRuLower = BuildEnToRu();

    private static Dictionary<char, char> BuildEnToRu()
    {
        var map = new Dictionary<char, char>();
        foreach (var (ru, en) in RuToEnLower)
            map[en] = ru;
        map['\''] = 'э';
        return map;
    }

    public static string Convert(string text, KeyboardLayout targetLayout)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        var map = targetLayout == KeyboardLayout.Ru ? EnToRuLower : RuToEnLower;
        var sb = new StringBuilder(text.Length);

        foreach (var ch in text)
        {
            if (map.TryGetValue(ch, out var mapped))
            {
                sb.Append(char.IsUpper(ch) ? char.ToUpperInvariant(mapped) : mapped);
            }
            else if (char.IsUpper(ch) && map.TryGetValue(char.ToLowerInvariant(ch), out var mappedLower))
            {
                sb.Append(char.ToUpperInvariant(mappedLower));
            }
            else
            {
                sb.Append(ch);
            }
        }

        return sb.ToString();
    }

    public static KeyboardLayout DetectCharLayout(char ch)
    {
        var lower = char.ToLowerInvariant(ch);
        if (RuToEnLower.ContainsKey(lower))
            return KeyboardLayout.Ru;
        if (EnToRuLower.ContainsKey(lower))
            return KeyboardLayout.En;
        return KeyboardLayout.Unknown;
    }
}