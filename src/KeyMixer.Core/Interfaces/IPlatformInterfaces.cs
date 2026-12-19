using KeyMixer.Core.Models;

namespace KeyMixer.Core.Interfaces;

public interface IKeyboardHook : IDisposable
{
    event EventHandler<KeyPressEvent>? KeyPressed;
    event EventHandler? MouseClicked;
    bool SuppressCurrentKey { get; set; }
    void Start();
    void Stop();
}

public interface IInputSimulator
{
    void SendBackspaces(int count);
    void SendText(string text);
    void SendKey(int virtualKeyCode, KeyModifiers modifiers = KeyModifiers.None);
    void SendLeftArrows(int count);
    void SwitchLayout(nint windowHandle, KeyboardLayout targetLayout);
    void SetCapsLock(bool enabled);
}

public interface IWindowContextProvider
{
    WindowContext GetActiveWindowContext();
    (int X, int Y)? GetCaretOrCursorScreenPosition();
}

public interface IClipboardService : IDisposable
{
    event EventHandler<string>? ClipboardTextChanged;
    void StartMonitoring();
    void StopMonitoring();
    string? GetText();
    void SetText(string text);
    uint GetSequenceNumber() => 0;
    object? BackupData();
    void RestoreData(object? backup);
}

public interface ISoundService
{
    void Play(SoundEventType eventType);
}

public interface IAutostartService
{
    bool IsEnabled();
    void SetEnabled(bool enabled);
}
