using System.Text;
using KeyMixer.Core.Models;

namespace KeyMixer.Core.Engine;

public sealed class WordBuffer
{
    private readonly StringBuilder _word = new();
    private readonly List<KeyPressEvent> _events = [];

    public string CurrentWord => _word.ToString();
    public int Length => _word.Length;
    public IReadOnlyList<KeyPressEvent> Events => _events;

    public void Append(char ch, KeyPressEvent keyEvent)
    {
        _word.Append(ch);
        _events.Add(keyEvent);
    }

    public void Backspace()
    {
        if (_word.Length > 0)
        {
            _word.Length--;
        }

        if (_events.Count > 0)
        {
            _events.RemoveAt(_events.Count - 1);
        }
    }

    public void Reset()
    {
        _word.Clear();
        _events.Clear();
    }

    public static bool IsDelimiter(char ch) =>
        char.IsWhiteSpace(ch) || char.IsPunctuation(ch) || char.IsSymbol(ch);

    public static bool IsNavigationOrResetKey(int virtualKeyCode, KeyModifiers modifiers)
    {
        // Любая клавиша с Ctrl/Alt/Win.
        if ((modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Win)) != KeyModifiers.None)
        {
            return true;
        }

        return virtualKeyCode switch
        {
            // Стрелки Left/Up/Right/Down
            >= 0x25 and <= 0x28 => true,
            // Home
            0x24 => true,
            // End
            0x23 => true,
            // PageUp
            0x21 => true,
            // PageDown
            0x22 => true,
            // Esc
            0x1B => true,
            // Insert
            0x2D => true,
            // Delete
            0x2E => true,
            // Tab
            0x09 => true,
            // Enter
            0x0D => true,
            _ => false,
        };
    }
}
