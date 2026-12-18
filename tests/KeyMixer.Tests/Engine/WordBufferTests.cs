using KeyMixer.Core.Engine;
using KeyMixer.Core.Models;
using Xunit;

namespace KeyMixer.Tests.Engine;

public sealed class WordBufferTests
{
    [Fact]
    public void AppendAndBackspace_UpdatesCurrentWord()
    {
        var buf = new WordBuffer();
        var ev = new KeyPressEvent(0x41, 'a', KeyModifiers.None, true, false, false, DateTime.UtcNow);

        buf.Append('п', ev);
        buf.Append('р', ev);
        buf.Append('и', ev);
        Assert.Equal("при", buf.CurrentWord);
        Assert.Equal(3, buf.Length);

        buf.Backspace();
        Assert.Equal("пр", buf.CurrentWord);
        Assert.Equal(2, buf.Length);

        buf.Reset();
        Assert.Equal(string.Empty, buf.CurrentWord);
        Assert.Equal(0, buf.Length);
    }

    [Fact]
    public void IsDelimiterAndNavigationKeys_BehaveCorrectly()
    {
        Assert.True(WordBuffer.IsDelimiter(' '));
        Assert.True(WordBuffer.IsDelimiter(','));
        Assert.False(WordBuffer.IsDelimiter('а'));

        Assert.True(WordBuffer.IsNavigationOrResetKey(0x25, KeyModifiers.None)); // Left
        Assert.True(WordBuffer.IsNavigationOrResetKey(0x1B, KeyModifiers.None)); // Esc
        Assert.True(WordBuffer.IsNavigationOrResetKey(0x43, KeyModifiers.Control)); // Ctrl+C
        Assert.False(WordBuffer.IsNavigationOrResetKey(0x41, KeyModifiers.None)); // 'A'
    }
}
