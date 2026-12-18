using KeyMixer.Core.Clipboard;
using KeyMixer.Core.Detection;
using KeyMixer.Core.Diary;
using KeyMixer.Core.Interfaces;
using KeyMixer.Core.Models;

namespace KeyMixer.Core.Engine;

public sealed class KeyMixerEngine : IDisposable
{
    public KeyMixerEngine(
        AppConfig config,
        IKeyboardHook keyboardHook,
        IInputSimulator inputSimulator,
        IWindowContextProvider windowContextProvider,
        IClipboardService clipboardService,
        ISoundService soundService,
        LayoutDetector? layoutDetector = null,
        AutoReplaceEngine? autoReplaceEngine = null,
        TypoFixer? typoFixer = null,
        ClipboardHistoryManager? clipboardHistory = null,
        DiaryService? diaryService = null)
    {
    }

    public AppConfig Config => throw new NotImplementedException();
    public bool IsPaused { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
    public ClipboardHistoryManager ClipboardHistory => throw new NotImplementedException();
    public DiaryService Diary => throw new NotImplementedException();

    public event EventHandler<KeyboardLayout>? LayoutChanged;
    public event EventHandler<bool>? PausedChanged;
    public event EventHandler? OpenClipboardHistoryRequested;
    public event EventHandler? OpenDiaryRequested;
    public event EventHandler<SwitchRule>? ExceptionLearned;

    public void Start() => throw new NotImplementedException();
    public void Stop() => throw new NotImplementedException();
    public void HandleKeyPress(KeyPressEvent keyEvent) => throw new NotImplementedException();
    public void HandleMouseClick() => throw new NotImplementedException();
    public void ExecuteAction(HotkeyAction action) => throw new NotImplementedException();
    public void UndoLastAutoSwitch() => throw new NotImplementedException();
    public void Dispose() => throw new NotImplementedException();
}
