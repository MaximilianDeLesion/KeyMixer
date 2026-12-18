namespace KeyMixer.Core.Clipboard;

public sealed record ClipboardHistoryItem(string Text, DateTime CopiedAt);

public sealed class ClipboardHistoryManager
{
    public ClipboardHistoryManager(int maxItems = 30)
    {
    }

    public int MaxItems => throw new NotImplementedException();
    public bool IsSuppressingInternalOperation => throw new NotImplementedException();

    public void BeginInternalOperation() => throw new NotImplementedException();
    public void EndInternalOperation() => throw new NotImplementedException();
    public bool OnClipboardChanged(string? text, DateTime? timestamp = null) => throw new NotImplementedException();
    public IReadOnlyList<ClipboardHistoryItem> GetItems() => throw new NotImplementedException();
    public void Clear() => throw new NotImplementedException();
}
