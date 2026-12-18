namespace KeyMixer.Core.Clipboard;

public sealed record ClipboardHistoryItem(string Text, DateTime CopiedAt);

/// <summary>
/// История буфера обмена: не более MaxItems записей, дедупликация с переносом
/// в начало, игнорирование пустых/пробельных строк и подавление записи
/// на время внутренних операций (BeginInternalOperation/EndInternalOperation).
/// </summary>
public sealed class ClipboardHistoryManager
{
    private readonly object _lock = new();
    private readonly List<ClipboardHistoryItem> _items = new();
    private int _suppressionDepth;

    public ClipboardHistoryManager(int maxItems = 30)
    {
        if (maxItems <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxItems), "maxItems должен быть положительным.");
        MaxItems = maxItems;
    }

    public int MaxItems { get; }

    public bool IsSuppressingInternalOperation
    {
        get { lock (_lock) return _suppressionDepth > 0; }
    }

    public void BeginInternalOperation()
    {
        lock (_lock) _suppressionDepth++;
    }

    public void EndInternalOperation()
    {
        lock (_lock)
        {
            if (_suppressionDepth > 0)
                _suppressionDepth--;
        }
    }

    /// <summary>Возвращает true, если запись добавлена в историю.</summary>
    public bool OnClipboardChanged(string? text, DateTime? timestamp = null)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        lock (_lock)
        {
            if (_suppressionDepth > 0)
                return false;

            // Дедупликация: если текст уже есть — удаляем старую копию и переносим в начало.
            _items.RemoveAll(item => item.Text == text);
            _items.Insert(0, new ClipboardHistoryItem(text, timestamp ?? DateTime.Now));
            if (_items.Count > MaxItems)
                _items.RemoveRange(MaxItems, _items.Count - MaxItems);
            return true;
        }
    }

    public IReadOnlyList<ClipboardHistoryItem> GetItems()
    {
        lock (_lock) return _items.ToList();
    }

    public void Clear()
    {
        lock (_lock) _items.Clear();
    }
}