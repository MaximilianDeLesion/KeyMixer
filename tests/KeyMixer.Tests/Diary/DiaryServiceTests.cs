using KeyMixer.Core.Diary;
using Xunit;

namespace KeyMixer.Tests.Diary;

public sealed class DiaryServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _diaryPath;

    public DiaryServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"KeyMixerDiary_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _diaryPath = Path.Combine(_tempDir, "diary.dat");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void AppendSearchAndExport_WorksWithoutPassword()
    {
        var service = new DiaryService(_diaryPath);
        var dt = new DateTime(2026, 12, 18, 12, 0, 0);

        service.Append(new DiaryEntry(dt, "notepad.exe", "Заметки", "Привет мир"));
        service.Append(new DiaryEntry(dt.AddDays(-1), "code.exe", "VS Code", "hello world"));

        var found = service.Search(query: "Привет");
        Assert.Single(found);
        Assert.Equal("notepad.exe", found[0].ProcessName);

        var byDate = service.Search(date: new DateOnly(2026, 12, 18));
        Assert.Single(byDate);

        var exported = service.ExportAsText();
        Assert.Contains("Привет мир", exported);
        Assert.Contains("hello world", exported);
    }

    [Fact]
    public void PasswordProtection_EncryptsAndUnlocks()
    {
        var service = new DiaryService(_diaryPath);
        service.SetPassword("secret123");
        service.Append(new DiaryEntry(DateTime.Now, "notepad.exe", "Test", "Секретная запись"));
        service.Lock();

        Assert.True(service.IsLocked);
        Assert.False(service.Unlock("wrong"));
        Assert.True(service.IsLocked);

        Assert.True(service.Unlock("secret123"));
        Assert.False(service.IsLocked);

        var entries = service.Search("Секретная");
        Assert.Single(entries);
    }
}
