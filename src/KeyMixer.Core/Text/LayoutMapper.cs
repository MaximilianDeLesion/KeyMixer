using System.Text;
using KeyMixer.Core.Models;

namespace KeyMixer.Core.Text;

/// <summary>
/// Полная карта раскладок QWERTY &lt;-&gt; ЙЦУКЕН с сохранением регистра и знаков препинания (включая Shift-ряд).
/// </summary>
public static class LayoutMapper
{
    // ru -> en (буквы и знаки препинания стандартной раскладки Windows ЙЦУКЕН -> US QWERTY).
    private static readonly Dictionary<char, char> RuToEn = new()
    {
        ['й'] = 'q', ['ц'] = 'w', ['у'] = 'e', ['к'] = 'r', ['е'] = 't', ['н'] = 'y',
        ['г'] = 'u', ['ш'] = 'i', ['щ'] = 'o', ['з'] = 'p', ['х'] = '[', ['ъ'] = ']',
        ['ф'] = 'a', ['ы'] = 's', ['в'] = 'd', ['а'] = 'f', ['п'] = 'g', ['р'] = 'h',
        ['о'] = 'j', ['л'] = 'k', ['д'] = 'l', ['ж'] = ';', ['э'] = '\'',
        ['я'] = 'z', ['ч'] = 'x', ['с'] = 'c', ['м'] = 'v', ['и'] = 'b', ['т'] = 'n',
        ['ь'] = 'm', ['б'] = ',', ['ю'] = '.', ['ё'] = '`',
        ['.'] = '/', [','] = '?',
        ['Х'] = '{', ['Ъ'] = '}', ['Ж'] = ':', ['Э'] = '"', ['Б'] = '<', ['Ю'] = '>', ['Ё'] = '~',
        ['"'] = '@', ['№'] = '#', [';'] = '$', [':'] = '^', ['?'] = '&',
    };

    // en -> ru (буквы и знаки препинания стандартной раскладки Windows US QWERTY -> ЙЦУКЕН).
    // Раздельный словарь нужен из-за коллизий символов (например, '"', ';', ':', '?'),
    // которые присутствуют в обеих раскладках на разных физических клавишах.
    private static readonly Dictionary<char, char> EnToRu = new()
    {
        ['q'] = 'й', ['w'] = 'ц', ['e'] = 'у', ['r'] = 'к', ['t'] = 'е', ['y'] = 'н',
        ['u'] = 'г', ['i'] = 'ш', ['o'] = 'щ', ['p'] = 'з', ['['] = 'х', [']'] = 'ъ',
        ['a'] = 'ф', ['s'] = 'ы', ['d'] = 'в', ['f'] = 'а', ['g'] = 'п', ['h'] = 'р',
        ['j'] = 'о', ['k'] = 'л', ['l'] = 'д', [';'] = 'ж', ['\''] = 'э',
        ['z'] = 'я', ['x'] = 'ч', ['c'] = 'с', ['v'] = 'м', ['b'] = 'и', ['n'] = 'т',
        ['m'] = 'ь', [','] = 'б', ['.'] = 'ю', ['`'] = 'ё',
        ['/'] = '.', ['?'] = ',',
        ['{'] = 'Х', ['}'] = 'Ъ', [':'] = 'Ж', ['"'] = 'Э', ['<'] = 'Б', ['>'] = 'Ю', ['~'] = 'Ё',
        ['@'] = '"', ['#'] = '№', ['$'] = ';', ['^'] = ':', ['&'] = '?',
    };

    public static string Convert(string text, KeyboardLayout targetLayout)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        var map = targetLayout == KeyboardLayout.Ru ? EnToRu : RuToEn;
        var sb = new StringBuilder(text.Length);

        foreach (var ch in text)
        {
            if (map.TryGetValue(ch, out var mapped))
            {
                sb.Append(mapped);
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
        if (RuToEn.ContainsKey(ch) || RuToEn.ContainsKey(lower))
            return KeyboardLayout.Ru;
        if (EnToRu.ContainsKey(ch) || EnToRu.ContainsKey(lower))
            return KeyboardLayout.En;
        return KeyboardLayout.Unknown;
    }
}