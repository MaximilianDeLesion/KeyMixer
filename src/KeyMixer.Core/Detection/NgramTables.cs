namespace KeyMixer.Core.Detection;

public static class NgramTables
{
    private static readonly Dictionary<char, char> EnToRuMap = new()
    {
        ['q'] = 'й', ['w'] = 'ц', ['e'] = 'у', ['r'] = 'к', ['t'] = 'е', ['y'] = 'н', ['u'] = 'г', ['i'] = 'ш', ['o'] = 'щ', ['p'] = 'з', ['['] = 'х', [']'] = 'ъ',
        ['a'] = 'ф', ['s'] = 'ы', ['d'] = 'в', ['f'] = 'а', ['g'] = 'п', ['h'] = 'р', ['j'] = 'о', ['k'] = 'л', ['l'] = 'д', [';'] = 'ж', ['\''] = 'э',
        ['z'] = 'я', ['x'] = 'ч', ['c'] = 'с', ['v'] = 'м', ['b'] = 'и', ['n'] = 'т', ['m'] = 'ь', [','] = 'б', ['.'] = 'ю', ['`'] = 'ё',
        ['Q'] = 'Й', ['W'] = 'Ц', ['E'] = 'У', ['R'] = 'К', ['T'] = 'Е', ['Y'] = 'Н', ['U'] = 'Г', ['I'] = 'Ш', ['O'] = 'Щ', ['P'] = 'З', ['{'] = 'Х', ['}'] = 'Ъ',
        ['A'] = 'Ф', ['S'] = 'Ы', ['D'] = 'В', ['F'] = 'А', ['G'] = 'П', ['H'] = 'Р', ['J'] = 'О', ['K'] = 'Л', ['L'] = 'Д', [':'] = 'Ж', ['"'] = 'Э',
        ['Z'] = 'Я', ['X'] = 'Ч', ['C'] = 'С', ['V'] = 'М', ['B'] = 'И', ['N'] = 'Т', ['M'] = 'Ь', ['<'] = 'Б', ['>'] = 'Ю', ['~'] = 'Ё'
    };

    private static readonly Dictionary<char, char> RuToEnMap = BuildReverseMap();

    private static Dictionary<char, char> BuildReverseMap()
    {
        var map = new Dictionary<char, char>(EnToRuMap.Count);
        foreach (var (en, ru) in EnToRuMap)
        {
            map[ru] = en;
        }
        return map;
    }

    public static readonly HashSet<string> CommonEnBigrams = new(StringComparer.Ordinal)
    {
        "th", "he", "in", "er", "an", "re", "on", "at", "en", "nd",
        "ti", "es", "or", "te", "of", "ed", "is", "it", "al", "ar",
        "st", "to", "nt", "ng", "se", "ha", "as", "ou", "io", "le",
        "ve", "co", "me", "de", "hi", "ri", "ro", "ic", "ne", "ea",
        "ra", "ce", "li", "ch", "ll", "be", "ma", "si", "om", "ur",
        "el", "lo", "wo", "rl", "ld", "el", "oo", "ee", "ow", "ay"
    };

    public static readonly HashSet<string> CommonEnTrigrams = new(StringComparer.Ordinal)
    {
        "the", "and", "ing", "her", "hat", "his", "tha", "ere", "for", "ent",
        "ion", "ter", "was", "you", "ith", "ver", "all", "wit", "thi", "tio",
        "ell", "llo", "wor", "orl", "rld", "hel", "com", "pro", "est", "are"
    };

    public static readonly HashSet<string> ImpossibleEnBigrams = new(StringComparer.Ordinal)
    {
        "bd", "dt", "tn", "rf", "tk", "kf", "fj", "jd", "bx", "cx", "dx", "fx",
        "gx", "hx", "jx", "kx", "mx", "px", "qx", "vx", "wx", "zx", "xz", "qz",
        "zq", "qj", "jq", "qk", "kq", "jf", "fq", "qf", "vj", "bj", "cj", "dj",
        "gj", "hj", "kj", "lj", "mj", "nj", "pj", "rj", "sj", "tj", "wj", "xj",
        "yj", "zj", "vk", "kv", "wv", "vw", "zf", "fz", "bg", "gb", "gv", "vg",
        "hb", "bh", "jb", "kb", "pb", "qb", "vb", "wb", "zb", "pf", "fp", "jz",
        "zj", "xh", "xk", "xq", "xv", "xw", "zr", "zn", "zd", "zt", "zk", "zg"
    };

    public static readonly HashSet<string> CommonRuBigrams = new(StringComparer.Ordinal)
    {
        "ст", "но", "ен", "то", "на", "ов", "ни", "ра", "во", "ко",
        "ро", "по", "ал", "ор", "ли", "ре", "ос", "пр", "от", "не",
        "ка", "та", "ел", "ла", "ак", "де", "ри", "ет", "ин", "ве",
        "ив", "ит", "те", "ми", "ам", "ом", "гр", "мм", "ма", "ие",
        "ть", "ся", "бы", "ви", "до", "за", "из", "об", "со", "че",
        "ше", "ло", "ль", "ва", "го", "да", "ед", "ер", "жи", "зи"
    };

    public static readonly HashSet<string> CommonRuTrigrams = new(StringComparer.Ordinal)
    {
        "про", "ста", "ени", "ост", "при", "вет", "иве", "как", "дел", "ела",
        "ого", "его", "ать", "ять", "ить", "ние", "ция", "ств", "ова", "ере",
        "тор", "рам", "амм", "мма", "гра", "оро", "хоро", "спа", "сиб", "пож"
    };

    public static readonly HashSet<string> ImpossibleRuBigrams = new(StringComparer.Ordinal)
    {
        "цщ", "щк", "дщ", "ъа", "ъо", "ъу", "ъы", "ъэ", "ъи", "ьы",
        "ьэ", "ыа", "ыо", "ыу", "ыы", "ыэ", "ыя", "ыё", "ыю", "йы",
        "йь", "йъ", "йй", "ъъ", "ьь", "ьъ", "ъь", "шщ", "щш", "чщ",
        "щч", "жщ", "щж", "шч", "жш", "шж", "хщ", "фщ", "гщ", "пщ",
        "тщ", "вщ", "мщ", "нщ", "лщ", "рщ", "зщ", "бщ", "кд"
    };

    private static readonly HashSet<char> EnVowels = new() { 'a', 'e', 'i', 'o', 'u', 'y' };
    private static readonly HashSet<char> RuVowels = new() { 'а', 'е', 'ё', 'и', 'о', 'у', 'ы', 'э', 'ю', 'я' };

    public static string ConvertEnToRu(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        var chars = new char[input.Length];
        for (int i = 0; i < input.Length; i++)
        {
            chars[i] = EnToRuMap.TryGetValue(input[i], out var mapped) ? mapped : input[i];
        }
        return new string(chars);
    }

    public static string ConvertRuToEn(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        var chars = new char[input.Length];
        for (int i = 0; i < input.Length; i++)
        {
            chars[i] = RuToEnMap.TryGetValue(input[i], out var mapped) ? mapped : input[i];
        }
        return new string(chars);
    }

    public static bool HasEnVowel(string lowerWord)
    {
        foreach (var ch in lowerWord)
        {
            if (EnVowels.Contains(ch))
                return true;
        }
        return false;
    }

    public static bool HasRuVowel(string lowerWord)
    {
        foreach (var ch in lowerWord)
        {
            if (RuVowels.Contains(ch))
                return true;
        }
        return false;
    }

    public static double ScoreEnNgrams(string lowerWord)
    {
        if (lowerWord.Length < 2)
            return 0;

        double score = 0;
        if (!HasEnVowel(lowerWord) && lowerWord.Length >= 3)
            score -= 6.0;

        for (int i = 0; i < lowerWord.Length - 1; i++)
        {
            var bg = lowerWord.Substring(i, 2);
            if (ImpossibleEnBigrams.Contains(bg))
                score -= 4.0;
            else if (CommonEnBigrams.Contains(bg))
                score += 1.5;
        }

        for (int i = 0; i < lowerWord.Length - 2; i++)
        {
            var tg = lowerWord.Substring(i, 3);
            if (CommonEnTrigrams.Contains(tg))
                score += 2.5;
        }

        return score;
    }

    public static double ScoreRuNgrams(string lowerWord)
    {
        if (lowerWord.Length < 2)
            return 0;

        double score = 0;
        if (!HasRuVowel(lowerWord) && lowerWord.Length >= 3)
            score -= 6.0;

        for (int i = 0; i < lowerWord.Length - 1; i++)
        {
            var bg = lowerWord.Substring(i, 2);
            if (ImpossibleRuBigrams.Contains(bg))
                score -= 4.0;
            else if (CommonRuBigrams.Contains(bg))
                score += 1.5;
        }

        for (int i = 0; i < lowerWord.Length - 2; i++)
        {
            var tg = lowerWord.Substring(i, 3);
            if (CommonRuTrigrams.Contains(tg))
                score += 2.5;
        }

        return score;
    }
}
