using System.IO;
using System.Reflection;
using System.Text;

namespace KeyMixer.Services;

/// <summary>
/// Анализирует набранное слово: решает, нужно ли переключить раскладку,
/// а также «обучается» новым словам, которые пользователь часто печатает.
/// </summary>
public class WordAnalyzer
{
    private const int MaxLearnedWords = 3000;

    private readonly HashSet<string> _ru = new(StringComparer.Ordinal);
    private readonly HashSet<string> _en = new(StringComparer.Ordinal);
    private readonly HashSet<string> _learned = new(StringComparer.Ordinal);
    private readonly List<string> _learnedOrder = new();
    private readonly object _lock = new();

    /// <summary>Срабатывает, когда в обученные слова добавлено новое.</summary>
    public event Action? LearnedWordsChanged;

    public IReadOnlyList<string> LearnedWords
    {
        get { lock (_lock) return _learnedOrder.ToList(); }
    }

    public WordAnalyzer()
    {
        LoadDictionary("ru_words.txt", _ru);
        LoadDictionary("en_words.txt", _en);
    }

    private static void LoadDictionary(string fileName, HashSet<string> target)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream($"KeyMixer.Resources.{fileName}");
        if (stream == null) return;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            line = line.Trim().ToLowerInvariant();
            if (line.Length > 0) target.Add(line);
        }
    }

    /// <summary>
    /// Нужно ли переключить раскладку: слово не является словом текущего языка,
    /// но является словом другого языка после понокнного преобразования.
    /// </summary>
    public bool ShouldSwitch(string word, string currentLang)
    {
        if (currentLang != "ru" && currentLang != "en") return false;
        if (word.Length < 2) return false;

        string lower = word.ToLowerInvariant();
        if (IsKnown(lower, currentLang)) return false;

        string converted = LayoutConverter.Convert(lower, currentLang == "ru");
        if (converted == lower) return false;

        return IsKnown(converted, currentLang == "ru" ? "en" : "ru");
    }

    public bool IsKnown(string lower, string lang)
    {
        lock (_lock)
        {
            if (_learned.Contains(lower)) return true;
        }
        return lang == "ru" ? _ru.Contains(lower) : _en.Contains(lower);
    }

    /// <summary>Запоминает слово, набранное вручную (не найденное в словарях).</summary>
    public void LearnWord(string word, string lang)
    {
        if (lang != "ru" && lang != "en") return;
        string lower = word.ToLowerInvariant();
        if (lower.Length < 2) return;

        lock (_lock)
        {
            if (!_learned.Add(lower)) return;
            _learnedOrder.Add(lower);
            while (_learnedOrder.Count > MaxLearnedWords)
            {
                var oldest = _learnedOrder[0];
                _learnedOrder.RemoveAt(0);
                _learned.Remove(oldest);
            }
        }
        LearnedWordsChanged?.Invoke();
    }

    public void SetLearnedWords(IEnumerable<string> words)
    {
        lock (_lock)
        {
            _learned.Clear();
            _learnedOrder.Clear();
            foreach (var w in words)
            {
                string lower = w.Trim().ToLowerInvariant();
                if (lower.Length > 0 && _learned.Add(lower))
                    _learnedOrder.Add(lower);
            }
        }
    }

    /// <summary>Преобразует слово в другую раскладку с сохранением регистра первой буквы.</summary>
    public string ConvertWord(string word, string currentLang)
    {
        string converted = LayoutConverter.Convert(word.ToLowerInvariant(), currentLang == "ru");
        if (converted.Length > 0 && char.IsUpper(word[0]))
            converted = char.ToUpperInvariant(converted[0]) + converted[1..];
        return converted;
    }
}
