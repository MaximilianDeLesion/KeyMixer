namespace KeyMixer.Services;

/// <summary>Пара «автозамена»: что печатаем → на что менять.</summary>
public class Replacement
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";

    public Replacement() { }

    public Replacement(string from, string to)
    {
        From = from;
        To = to;
    }
}

/// <summary>
/// Автоматическая замена набранных слов по пользовательским правилам
/// (например, «фыва» → «abc»).
/// </summary>
public class AutoReplacer
{
    private List<Replacement> _items = new();

    public void SetItems(IEnumerable<Replacement> items)
    {
        _items = items.Where(r => !string.IsNullOrWhiteSpace(r.From)).ToList();
    }

    public bool TryGetReplacement(string word, out string replacement)
    {
        foreach (var r in _items)
        {
            if (string.Equals(word, r.From, StringComparison.OrdinalIgnoreCase))
            {
                replacement = r.To;
                return true;
            }
        }
        replacement = "";
        return false;
    }
}
