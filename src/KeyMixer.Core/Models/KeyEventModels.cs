namespace KeyMixer.Core.Models;

[Flags]
public enum KeyModifiers
{
    None = 0,
    Shift = 1,
    Control = 2,
    Alt = 4,
    Win = 8
}

public sealed record KeyPressEvent(
    int VirtualKeyCode,
    char? UnicodeChar,
    KeyModifiers Modifiers,
    bool IsKeyDown,
    bool IsCapsLockOn,
    bool IsInjected,
    DateTime Timestamp);

public sealed record WindowContext(
    nint WindowHandle,
    string ProcessName,
    string WindowTitle,
    bool IsPasswordField,
    KeyboardLayout CurrentLayout);
