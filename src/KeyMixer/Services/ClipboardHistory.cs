namespace KeyMixer.Services;

/// <summary>
/// История скопированных в буфер обмена текстовых фрагментов.
/// </summary>
public class ClipboardHistory
{
    private readonly List<string> _entries = new();
    private int _maxSize = 20;

    public event Action? Changed;

    public IReadOnlyList<string> Entries => _entries;

    public void SetMaxSize(int max)
    {
        _maxSize = Math.Max(1, max);
        Trim();
        Changed?.Invoke();
    }

    public void Add(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (_entries.Count > 0 && _entries[0] == text) return; // дубль последнего

        _entries.Insert(0, text);
        Trim();
        Changed?.Invoke();
    }

    /// <summary>Загружает историю из хранилища (порядок сохраняется).</summary>
    public void Load(IEnumerable<string> entries)
    {
        _entries.Clear();
        _entries.AddRange(entries.Take(_maxSize));
        Changed?.Invoke();
    }

    public void Clear()
    {
        _entries.Clear();
        Changed?.Invoke();
    }

    private void Trim()
    {
        if (_entries.Count > _maxSize)
            _entries.RemoveRange(_maxSize, _entries.Count - _maxSize);
    }
}
