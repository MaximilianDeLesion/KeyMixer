using KeyMixer.Core.Models;

namespace KeyMixer.Core.Engine;

public sealed class WordBuffer
{
    public string CurrentWord => throw new NotImplementedException();
    public int Length => throw new NotImplementedException();
    public IReadOnlyList<KeyPressEvent> Events => throw new NotImplementedException();

    public void Append(char ch, KeyPressEvent keyEvent) => throw new NotImplementedException();
    public void Backspace() => throw new NotImplementedException();
    public void Reset() => throw new NotImplementedException();
    public static bool IsDelimiter(char ch) => throw new NotImplementedException();
    public static bool IsNavigationOrResetKey(int virtualKeyCode, KeyModifiers modifiers) => throw new NotImplementedException();
}
