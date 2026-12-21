using KeyMixer.Core.Clipboard;
using KeyMixer.Core.Detection;
using KeyMixer.Core.Diary;
using KeyMixer.Core.Interfaces;
using KeyMixer.Core.Models;
using KeyMixer.Core.Text;

namespace KeyMixer.Core.Engine;

public sealed class KeyMixerEngine : IDisposable
{
    private const int VirtualKeyBackspace = 0x08;
    private const int VirtualKeyC = 0x43;
    private const int VirtualKeyV = 0x56;

    private readonly IKeyboardHook _keyboardHook;
    private readonly IInputSimulator _inputSimulator;
    private readonly IWindowContextProvider _windowContextProvider;
    private readonly IClipboardService _clipboardService;
    private readonly ISoundService _soundService;
    private readonly LayoutDetector _layoutDetector;
    private readonly AutoReplaceEngine _autoReplaceEngine;
    private readonly TypoFixer _typoFixer;
    private readonly ClipboardHistoryManager _clipboardHistory;
    private readonly DiaryService _diaryService;
    private readonly Action<Action> _hotkeyActionDispatcher;
    private readonly int _clipboardCopyTimeoutMs;
    private readonly int _clipboardPasteDelayMs;
    private readonly WordBuffer _wordBuffer = new();
    private readonly Dictionary<string, int> _undoCounts = new(StringComparer.OrdinalIgnoreCase);

    private LastAutoSwitchState? _lastAutoSwitch;
    private string? _lastWord;
    private char? _lastDelimiter;
    private KeyboardLayout _lastWordLayout = KeyboardLayout.Unknown;
    private CaseMode? _lastCaseMode;
    private bool _isPaused;
    private bool _isStarted;
    private bool _disposed;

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
        DiaryService? diaryService = null,
        Action<Action>? hotkeyActionDispatcher = null,
        int clipboardCopyTimeoutMs = 0,
        int clipboardPasteDelayMs = 0)
    {
        Config = config ?? throw new ArgumentNullException(nameof(config));
        _keyboardHook = keyboardHook ?? throw new ArgumentNullException(nameof(keyboardHook));
        _inputSimulator = inputSimulator ?? throw new ArgumentNullException(nameof(inputSimulator));
        _windowContextProvider = windowContextProvider ?? throw new ArgumentNullException(nameof(windowContextProvider));
        _clipboardService = clipboardService ?? throw new ArgumentNullException(nameof(clipboardService));
        _soundService = soundService ?? throw new ArgumentNullException(nameof(soundService));
        _layoutDetector = layoutDetector ?? new LayoutDetector();
        _autoReplaceEngine = autoReplaceEngine ?? new AutoReplaceEngine(clipboardTextProvider: () => _clipboardService.GetText());
        _typoFixer = typoFixer ?? new TypoFixer();
        _clipboardHistory = clipboardHistory ?? new ClipboardHistoryManager(Math.Max(1, config.ClipboardHistoryLimit));
        _diaryService = diaryService ?? new DiaryService();
        _hotkeyActionDispatcher = hotkeyActionDispatcher ?? (action => action());
        _clipboardCopyTimeoutMs = Math.Max(0, clipboardCopyTimeoutMs);
        _clipboardPasteDelayMs = Math.Max(0, clipboardPasteDelayMs);
    }

    public AppConfig Config { get; }

    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (_isPaused == value)
            {
                return;
            }

            _isPaused = value;
            PausedChanged?.Invoke(this, _isPaused);
        }
    }

    public ClipboardHistoryManager ClipboardHistory => _clipboardHistory;
    public DiaryService Diary => _diaryService;

    public event EventHandler<KeyboardLayout>? LayoutChanged;
    public event EventHandler<bool>? PausedChanged;
    public event EventHandler? OpenClipboardHistoryRequested;
    public event EventHandler? OpenDiaryRequested;
    public event EventHandler<SwitchRule>? ExceptionLearned;

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_isStarted)
        {
            return;
        }

        _keyboardHook.KeyPressed += OnKeyPressed;
        _keyboardHook.MouseClicked += OnMouseClicked;
        _clipboardService.ClipboardTextChanged += OnClipboardTextChanged;

        _keyboardHook.Start();
        if (Config.ClipboardMonitorEnabled)
        {
            _clipboardService.StartMonitoring();
        }

        _isStarted = true;
    }

    public void Stop()
    {
        if (!_isStarted)
        {
            return;
        }

        _keyboardHook.KeyPressed -= OnKeyPressed;
        _keyboardHook.MouseClicked -= OnMouseClicked;
        _clipboardService.ClipboardTextChanged -= OnClipboardTextChanged;

        _keyboardHook.Stop();
        _clipboardService.StopMonitoring();

        _isStarted = false;
    }

    public void HandleKeyPress(KeyPressEvent keyEvent)
    {
        if (_disposed || keyEvent.IsInjected || !keyEvent.IsKeyDown)
        {
            return;
        }

        var ctx = _windowContextProvider.GetActiveWindowContext();
        var exclusion = FindMatchingExclusion(ctx);
        var excludedAutoSwitch = exclusion?.DisableAutoSwitch ?? false;
        var excludedHotkeys = exclusion?.DisableHotkeys ?? false;
        var excludedDiary = exclusion?.DisableDiary ?? false;

        var matchedAction = MatchHotkey(keyEvent);
        if (matchedAction is { } action)
        {
            var isGlobalAction = action is HotkeyAction.ToggleAutoSwitch
                or HotkeyAction.OpenClipboardHistory
                or HotkeyAction.OpenDiary
                or HotkeyAction.ManualSwitchLayout;

            if (isGlobalAction || !excludedHotkeys)
            {
                _keyboardHook.SuppressCurrentKey = true;
                _hotkeyActionDispatcher(() => ExecuteAction(action));
                return;
            }
        }

        if (keyEvent.VirtualKeyCode == VirtualKeyBackspace)
        {
            _wordBuffer.Backspace();
            return;
        }

        if (WordBuffer.IsNavigationOrResetKey(keyEvent.VirtualKeyCode, keyEvent.Modifiers))
        {
            _wordBuffer.Reset();
            return;
        }

        if (keyEvent.UnicodeChar is not char ch)
        {
            return;
        }

        if (WordBuffer.IsDelimiter(ch))
        {
            HandleDelimiter(ch, keyEvent, ctx, excludedAutoSwitch, excludedDiary);
            return;
        }

        _wordBuffer.Append(ch, keyEvent);

        if (!IsPaused && !excludedAutoSwitch && !ctx.IsPasswordField)
        {
            var instant = _autoReplaceEngine.Match(_wordBuffer.CurrentWord, Config.AutoReplaceRules, isDelimiterTriggered: false);
            if (instant is not null)
            {
                _keyboardHook.SuppressCurrentKey = true;
                _inputSimulator.SendBackspaces(_wordBuffer.Length);
                _inputSimulator.SendText(instant.ExpandedText);
                if (instant.CursorOffsetFromEnd > 0)
                {
                    _inputSimulator.SendLeftArrows(instant.CursorOffsetFromEnd);
                }

                _wordBuffer.Reset();
                PlaySound(SoundEventType.TypoFix);
                return;
            }
        }

        TryLogDiary(keyEvent, ctx, excludedDiary, ch.ToString());
    }

    public void HandleMouseClick()
    {
        _wordBuffer.Reset();
        _lastCaseMode = null;
    }

    public void ExecuteAction(HotkeyAction action)
    {
        if (_disposed)
        {
            return;
        }

        var ctx = _windowContextProvider.GetActiveWindowContext();
        var exclusion = FindMatchingExclusion(ctx);
        var excludedHotkeys = exclusion?.DisableHotkeys ?? false;

        switch (action)
        {
            case HotkeyAction.ToggleAutoSwitch:
                IsPaused = !IsPaused;
                return;
            case HotkeyAction.OpenClipboardHistory:
                OpenClipboardHistoryRequested?.Invoke(this, EventArgs.Empty);
                return;
            case HotkeyAction.OpenDiary:
                OpenDiaryRequested?.Invoke(this, EventArgs.Empty);
                return;
            case HotkeyAction.ManualSwitchLayout:
                var nextLayout = GetOppositeLayout(ctx.CurrentLayout);
                _inputSimulator.SwitchLayout(ctx.WindowHandle, nextLayout);
                LayoutChanged?.Invoke(this, nextLayout);
                PlaySound(SoundEventType.LayoutChanged);
                return;
        }

        if (excludedHotkeys)
        {
            return;
        }

        switch (action)
        {
            case HotkeyAction.ConvertLastWordOrUndo:
                ExecuteConvertLastWordOrUndo(ctx);
                break;

            case HotkeyAction.ConvertSelection:
                TransformSelection(selected =>
                {
                    var target = InferOppositeLayout(selected, ctx.CurrentLayout);
                    var converted = LayoutMapper.Convert(selected, target);
                    _inputSimulator.SwitchLayout(ctx.WindowHandle, target);
                    LayoutChanged?.Invoke(this, target);
                    PlaySound(SoundEventType.ManualConvert);
                    return converted;
                });
                break;

            case HotkeyAction.SwitchCase:
                if (_wordBuffer.Length > 0)
                {
                    var original = _wordBuffer.CurrentWord;
                    var (cased, mode) = CaseConverter.NextCase(original, _lastCaseMode);
                    _lastCaseMode = mode;
                    _inputSimulator.SendBackspaces(original.Length);
                    _inputSimulator.SendText(cased);
                    PlaySound(SoundEventType.ManualConvert);
                }
                else
                {
                    TransformSelection(selected =>
                    {
                        var (cased, mode) = CaseConverter.NextCase(selected, _lastCaseMode);
                        _lastCaseMode = mode;
                        PlaySound(SoundEventType.ManualConvert);
                        return cased;
                    });
                }
                break;

            case HotkeyAction.Transliterate:
                if (_wordBuffer.Length > 0)
                {
                    var original = _wordBuffer.CurrentWord;
                    var result = Transliterator.Transliterate(original, TranslitDirection.Auto);
                    _inputSimulator.SendBackspaces(original.Length);
                    _inputSimulator.SendText(result);
                    PlaySound(SoundEventType.ManualConvert);
                }
                else
                {
                    TransformSelection(selected =>
                    {
                        var result = Transliterator.Transliterate(selected, TranslitDirection.Auto);
                        PlaySound(SoundEventType.ManualConvert);
                        return result;
                    });
                }
                break;

            case HotkeyAction.PastePlainText:
                var clipText = _clipboardService.GetText();
                if (!string.IsNullOrEmpty(clipText))
                {
                    _inputSimulator.SendText(clipText);
                }
                break;

            case HotkeyAction.NumberToWords:
                if (_wordBuffer.Length > 0)
                {
                    var original = _wordBuffer.CurrentWord;
                    if (NumberToWordsConverter.TryConvert(original, out var words))
                    {
                        _inputSimulator.SendBackspaces(original.Length);
                        _inputSimulator.SendText(words);
                        _wordBuffer.Reset();
                        PlaySound(SoundEventType.ManualConvert);
                    }
                }
                else
                {
                    TransformSelection(selected =>
                    {
                        if (NumberToWordsConverter.TryConvert(selected, out var words))
                        {
                            PlaySound(SoundEventType.ManualConvert);
                            return words;
                        }

                        return selected;
                    });
                }
                break;
        }
    }

    public void UndoLastAutoSwitch()
    {
        if (_disposed || _lastAutoSwitch is not { } last)
        {
            return;
        }

        _lastAutoSwitch = null;

        var removeCount = last.ConvertedWord.Length + (last.Delimiter.HasValue ? 1 : 0);
        _inputSimulator.SendBackspaces(removeCount);
        _inputSimulator.SwitchLayout(last.WindowHandle, last.OriginalLayout);
        _inputSimulator.SendText(last.Delimiter.HasValue
            ? $"{last.OriginalWord}{last.Delimiter.Value}"
            : last.OriginalWord);

        LayoutChanged?.Invoke(this, last.OriginalLayout);
        PlaySound(SoundEventType.ManualConvert);

        _undoCounts.TryGetValue(last.OriginalWord, out var count);
        count++;
        _undoCounts[last.OriginalWord] = count;

        if (Config.AutoLearnUndoThreshold > 0 && count >= Config.AutoLearnUndoThreshold)
        {
            var alreadyExists = Config.SwitchRules.Any(r =>
                r.MatchType == RuleMatchType.Exact &&
                r.Mode == SwitchRuleMode.NeverSwitch &&
                r.Pattern.Equals(last.OriginalWord, StringComparison.OrdinalIgnoreCase));

            if (!alreadyExists)
            {
                var rule = new SwitchRule
                {
                    Pattern = last.OriginalWord,
                    Mode = SwitchRuleMode.NeverSwitch,
                    MatchType = RuleMatchType.Exact,
                    CaseSensitive = false,
                    Enabled = true
                };
                Config.SwitchRules.Add(rule);
                ExceptionLearned?.Invoke(this, rule);
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _disposed = true;
    }

    private void OnKeyPressed(object? sender, KeyPressEvent e) => HandleKeyPress(e);
    private void OnMouseClicked(object? sender, EventArgs e) => HandleMouseClick();
    private void OnClipboardTextChanged(object? sender, string text) => _clipboardHistory.OnClipboardChanged(text);

    private void HandleDelimiter(
        char delimiter,
        KeyPressEvent keyEvent,
        WindowContext ctx,
        bool excludedAutoSwitch,
        bool excludedDiary)
    {
        var word = _wordBuffer.CurrentWord;
        _wordBuffer.Reset();

        if (word.Length > 0 && !IsPaused && !excludedAutoSwitch && !ctx.IsPasswordField)
        {
            var autoReplace = _autoReplaceEngine.Match(word, Config.AutoReplaceRules, isDelimiterTriggered: true);
            if (autoReplace is not null)
            {
                _keyboardHook.SuppressCurrentKey = true;
                _inputSimulator.SendBackspaces(word.Length);
                _inputSimulator.SendText(autoReplace.ExpandedText + delimiter);
                if (autoReplace.CursorOffsetFromEnd > 0)
                {
                    _inputSimulator.SendLeftArrows(autoReplace.CursorOffsetFromEnd + 1);
                }

                _lastAutoSwitch = null;
                PlaySound(SoundEventType.TypoFix);
                TryLogDiary(keyEvent, ctx, excludedDiary, delimiter.ToString());
                return;
            }

            var typoFix = _typoFixer.TryFix(
                word,
                Config.FixDoubleCapitals,
                Config.FixAccidentalCapsLock,
                keyEvent.IsCapsLockOn);
            if (typoFix is not null)
            {
                _keyboardHook.SuppressCurrentKey = true;
                _inputSimulator.SendBackspaces(word.Length);
                _inputSimulator.SendText(typoFix.FixedWord + delimiter);
                if (typoFix.ShouldTurnOffCapsLock && Config.AutoTurnOffCapsLock)
                {
                    _inputSimulator.SetCapsLock(false);
                }

                _lastAutoSwitch = null;
                PlaySound(SoundEventType.TypoFix);
                TryLogDiary(keyEvent, ctx, excludedDiary, delimiter.ToString());
                return;
            }

            if (Config.AutoSwitchEnabled)
            {
                var detection = _layoutDetector.Detect(word, ctx.CurrentLayout, Config.SwitchRules);
                if (detection.ShouldSwitch)
                {
                    var converted = LayoutMapper.Convert(word, detection.TargetLayout);
                    var convertedDelimiter = LayoutMapper.Convert(delimiter.ToString(), detection.TargetLayout)[0];
                    _keyboardHook.SuppressCurrentKey = true;
                    _inputSimulator.SendBackspaces(word.Length);
                    _inputSimulator.SwitchLayout(ctx.WindowHandle, detection.TargetLayout);
                    _inputSimulator.SendText(converted + convertedDelimiter);

                    _lastAutoSwitch = new LastAutoSwitchState(
                        word,
                        converted,
                        delimiter,
                        ctx.CurrentLayout,
                        detection.TargetLayout,
                        ctx.WindowHandle);
                    _lastWord = converted;
                    _lastDelimiter = convertedDelimiter;
                    _lastWordLayout = detection.TargetLayout;

                    LayoutChanged?.Invoke(this, detection.TargetLayout);
                    PlaySound(SoundEventType.AutoSwitch);
                    TryLogDiary(keyEvent, ctx, excludedDiary, delimiter.ToString());
                    return;
                }
            }
        }

        if (word.Length > 0)
        {
            _lastWord = word;
            _lastDelimiter = delimiter;
            _lastWordLayout = ctx.CurrentLayout;
            _lastAutoSwitch = null;
        }

        TryLogDiary(keyEvent, ctx, excludedDiary, delimiter.ToString());
    }

    private void ExecuteConvertLastWordOrUndo(WindowContext ctx)
    {
        if (_lastAutoSwitch is not null)
        {
            UndoLastAutoSwitch();
            return;
        }

        if (_wordBuffer.Length > 0)
        {
            var word = _wordBuffer.CurrentWord;
            var target = InferOppositeLayout(word, ctx.CurrentLayout);
            var converted = LayoutMapper.Convert(word, target);
            _inputSimulator.SendBackspaces(word.Length);
            _inputSimulator.SwitchLayout(ctx.WindowHandle, target);
            _inputSimulator.SendText(converted);
            _wordBuffer.Reset();
            _lastWord = converted;
            _lastDelimiter = null;
            _lastWordLayout = target;
            LayoutChanged?.Invoke(this, target);
            PlaySound(SoundEventType.ManualConvert);
            return;
        }

        if (!string.IsNullOrEmpty(_lastWord))
        {
            var baseLayout = _lastWordLayout != KeyboardLayout.Unknown ? _lastWordLayout : ctx.CurrentLayout;
            var target = InferOppositeLayout(_lastWord, baseLayout);
            var converted = LayoutMapper.Convert(_lastWord, target);
            var convertedDelimiter = _lastDelimiter.HasValue
                ? LayoutMapper.Convert(_lastDelimiter.Value.ToString(), target)[0]
                : (char?)null;
            var removeCount = _lastWord.Length + (_lastDelimiter.HasValue ? 1 : 0);
            _inputSimulator.SendBackspaces(removeCount);
            _inputSimulator.SwitchLayout(ctx.WindowHandle, target);
            _inputSimulator.SendText(convertedDelimiter.HasValue
                ? $"{converted}{convertedDelimiter.Value}"
                : converted);
            _lastWord = converted;
            _lastDelimiter = convertedDelimiter;
            _lastWordLayout = target;
            LayoutChanged?.Invoke(this, target);
            PlaySound(SoundEventType.ManualConvert);
        }
    }

    private void TransformSelection(Func<string, string> transform)
    {
        _clipboardHistory.BeginInternalOperation();
        var backup = _clipboardService.BackupData();
        try
        {
            uint seqBefore = _clipboardService.GetSequenceNumber();
            _inputSimulator.SendKey(VirtualKeyC, KeyModifiers.Control);

            if (_clipboardCopyTimeoutMs > 0)
            {
                long deadline = Environment.TickCount64 + _clipboardCopyTimeoutMs;
                while (_clipboardService.GetSequenceNumber() == seqBefore && Environment.TickCount64 < deadline)
                {
                    Thread.Sleep(15);
                }

                if (seqBefore != 0 && _clipboardService.GetSequenceNumber() == seqBefore)
                {
                    return;
                }
            }

            var selected = _clipboardService.GetText();
            if (string.IsNullOrEmpty(selected))
            {
                return;
            }

            var transformed = transform(selected);
            if (!string.Equals(transformed, selected, StringComparison.Ordinal))
            {
                _clipboardService.SetText(transformed);
                _inputSimulator.SendKey(VirtualKeyV, KeyModifiers.Control);
                if (_clipboardPasteDelayMs > 0)
                {
                    Thread.Sleep(_clipboardPasteDelayMs);
                }
            }
        }
        finally
        {
            _clipboardService.RestoreData(backup);
            if (_clipboardPasteDelayMs > 0)
            {
                Thread.Sleep(30);
            }

            _clipboardHistory.EndInternalOperation();
        }
    }

    private HotkeyAction? MatchHotkey(KeyPressEvent keyEvent)
    {
        foreach (var binding in Config.Hotkeys)
        {
            if (binding.Enabled &&
                binding.VirtualKeyCode == keyEvent.VirtualKeyCode &&
                binding.Modifiers == keyEvent.Modifiers)
            {
                return binding.Action;
            }
        }

        return null;
    }

    private AppExclusionRule? FindMatchingExclusion(WindowContext ctx)
    {
        foreach (var rule in Config.AppExclusions)
        {
            var processMatches = string.IsNullOrEmpty(rule.ProcessName) ||
                ctx.ProcessName.Equals(rule.ProcessName, StringComparison.OrdinalIgnoreCase);

            if (!processMatches)
            {
                continue;
            }

            if (!string.IsNullOrEmpty(rule.WindowTitleContains) &&
                !ctx.WindowTitle.Contains(rule.WindowTitleContains, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return rule;
        }

        return null;
    }

    private void TryLogDiary(KeyPressEvent keyEvent, WindowContext ctx, bool excludedDiary, string text)
    {
        if (!Config.DiaryEnabled || ctx.IsPasswordField || excludedDiary || _diaryService.IsLocked)
        {
            return;
        }

        _diaryService.Append(new DiaryEntry(keyEvent.Timestamp, ctx.ProcessName, ctx.WindowTitle, text));
    }

    private void PlaySound(SoundEventType eventType)
    {
        if (!Config.SoundsEnabled)
        {
            return;
        }

        if (Config.SoundEvents.TryGetValue(eventType, out var enabled) && !enabled)
        {
            return;
        }

        _soundService.Play(eventType);
    }

    private static KeyboardLayout GetOppositeLayout(KeyboardLayout layout) =>
        layout == KeyboardLayout.Ru ? KeyboardLayout.En : KeyboardLayout.Ru;

    private static KeyboardLayout InferOppositeLayout(string text, KeyboardLayout currentLayout)
    {
        int enCount = 0;
        int ruCount = 0;

        foreach (var ch in text)
        {
            if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z'))
            {
                enCount++;
            }
            else if ((ch >= 'а' && ch <= 'я') || (ch >= 'А' && ch <= 'Я') || ch is 'ё' or 'Ё')
            {
                ruCount++;
            }
        }

        if (enCount > ruCount)
        {
            return KeyboardLayout.Ru;
        }

        if (ruCount > enCount)
        {
            return KeyboardLayout.En;
        }

        if (currentLayout is KeyboardLayout.En or KeyboardLayout.Ru)
        {
            return GetOppositeLayout(currentLayout);
        }

        foreach (var ch in text)
        {
            var detected = LayoutMapper.DetectCharLayout(ch);
            if (detected is KeyboardLayout.En or KeyboardLayout.Ru)
            {
                return GetOppositeLayout(detected);
            }
        }

        return KeyboardLayout.Ru;
    }

    private sealed record LastAutoSwitchState(
        string OriginalWord,
        string ConvertedWord,
        char? Delimiter,
        KeyboardLayout OriginalLayout,
        KeyboardLayout TargetLayout,
        nint WindowHandle);
}
