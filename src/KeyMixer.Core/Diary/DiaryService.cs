namespace KeyMixer.Core.Diary;

public sealed record DiaryEntry(
    DateTime Timestamp,
    string ProcessName,
    string WindowTitle,
    string Text);

public sealed class DiaryService
{
    public DiaryService(string? filePath = null)
    {
    }

    public bool IsLocked => throw new NotImplementedException();
    public bool HasPassword => throw new NotImplementedException();

    public void Append(DiaryEntry entry) => throw new NotImplementedException();
    public IReadOnlyList<DiaryEntry> Search(string? query = null, DateOnly? date = null, string? processName = null) =>
        throw new NotImplementedException();
    public string ExportAsText() => throw new NotImplementedException();
    public void Clear() => throw new NotImplementedException();
    public void SetPassword(string? newPassword) => throw new NotImplementedException();
    public bool Unlock(string password) => throw new NotImplementedException();
    public void Lock() => throw new NotImplementedException();
}
