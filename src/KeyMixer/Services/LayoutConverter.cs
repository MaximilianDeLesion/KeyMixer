using System.Text;

namespace KeyMixer.Services;

/// <summary>
/// Покночное преобразование текста между раскладками ЙЦУКЕН и QWERTY.
/// </summary>
public static class LayoutConverter
{
    private const string RuChars = "йцукенгшщзхъфывапролджэячсмитьбюёЙЦУКЕНГШЩЗХЪФЫВАПРОЛДЖЭЯЧСМИТЬБЮЁ";
    private const string EnChars = "qwertyuiop[]asdfghjkl;'zxcvbnm,.`QWERTYUIOP{}ASDFGHJKL:\"ZXCVBNM<>~";

    private static readonly Dictionary<char, char> RuToEnMap = BuildRuToEnMap();
    private static readonly Dictionary<char, char> EnToRuMap = BuildEnToRuMap();

    private static Dictionary<char, char> BuildRuToEnMap()
    {
        var map = new Dictionary<char, char>();
        for (int i = 0; i < RuChars.Length; i++)
            map[RuChars[i]] = EnChars[i];
        return map;
    }

    private static Dictionary<char, char> BuildEnToRuMap()
    {
        var map = new Dictionary<char, char>();
        for (int i = 0; i < EnChars.Length; i++)
            map[EnChars[i]] = RuChars[i];
        return map;
    }

    /// <summary>Преобразует текст из одной раскладки в другую с сохранением регистра.</summary>
    public static string Convert(string text, bool toEn)
    {
        var map = toEn ? RuToEnMap : EnToRuMap;
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
            sb.Append(map.TryGetValue(c, out var m) ? m : c);
        return sb.ToString();
    }

    /// <summary>
    /// Автоматически определяет направление конвертации по преобладающему алфавиту
    /// (кириллица ↔ латиница) и преобразует текст.
    /// </summary>
    public static (string converted, bool toEn) ConvertAuto(string text, string fallbackLang)
    {
        int ruCount = 0;
        int enCount = 0;
        foreach (char c in text)
        {
            if (c is >= 'а' and <= 'я' or >= 'А' and <= 'Я' or 'ё' or 'Ё')
                ruCount++;
            else if (c is >= 'a' and <= 'z' or >= 'A' and <= 'Z')
                enCount++;
        }

        bool toEn = ruCount != enCount
            ? ruCount > enCount
            : fallbackLang == "ru";

        return (Convert(text, toEn), toEn);
    }

    /// <summary>Проверяет, является ли символ клавишей, которая в русской раскладке даёт букву.</summary>
    public static bool IsEnKeyForRuLetter(char c) =>
        c is ',' or '.' or ';' or '\'' or '[' or ']' or '<' or '>' or ':' or '"' or '{' or '}' or '`' or '~';
}
