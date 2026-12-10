using System.Text;

namespace KeyMixer.Services;

/// <summary>
/// Покночное преобразование текста между раскладками ЙЦУКЕН и QWERTY.
/// </summary>
public static class LayoutConverter
{
    private const string RuLower = "йцукенгшщзхъфывапролджэячсмитьбю";
    private const string EnLower = "qwertyuiop[]asdfghjkl;'zxcvbnm,.";

    private static readonly Dictionary<char, char> RuToEnMap = BuildMap();
    private static readonly Dictionary<char, char> EnToRuMap = BuildReverseMap();

    private static Dictionary<char, char> BuildMap()
    {
        var map = new Dictionary<char, char>();
        for (int i = 0; i < RuLower.Length; i++)
            map[RuLower[i]] = EnLower[i];
        map['ё'] = '`';
        return map;
    }

    private static Dictionary<char, char> BuildReverseMap()
    {
        var map = new Dictionary<char, char>();
        foreach (var (ru, en) in RuToEnMap)
            map[en] = ru;
        return map;
    }

    /// <summary>Преобразует слово из одной раскладки в другую (строчные буквы).</summary>
    public static string Convert(string word, bool toEn)
    {
        var map = toEn ? RuToEnMap : EnToRuMap;
        var sb = new StringBuilder(word.Length);
        foreach (char c in word)
        {
            if (map.TryGetValue(char.ToLowerInvariant(c), out var m))
                sb.Append(char.IsUpper(c) ? char.ToUpperInvariant(m) : m);
            else
                sb.Append(c);
        }
        return sb.ToString();
    }
}
