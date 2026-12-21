using System.IO;
using System.Windows;
using System.Windows.Threading;
using KeyMixer.App.Tray;
using KeyMixer.App.UI;
using KeyMixer.Core.Config;
using KeyMixer.Core.Diary;
using KeyMixer.Core.Engine;
using KeyMixer.Core.Models;
using KeyMixer.Windows.Clipboard;
using KeyMixer.Windows.Context;
using KeyMixer.Windows.Hooks;
using KeyMixer.Windows.Services;

namespace KeyMixer.App;

public partial class App : System.Windows.Application
{
    private const string SingleInstanceMutexName = "KeyMixer_SingleInstance_Mutex";

    private Mutex? _singleInstanceMutex;
    private bool _ownsMutex;
    private JsonConfigStore? _configStore;
    private AppConfig? _config;
    private Win32KeyboardHook? _keyboardHook;
    private Win32InputSimulator? _inputSimulator;
    private Win32WindowContextProvider? _windowContextProvider;
    private Win32ClipboardService? _clipboardService;
    private SoundService? _soundService;
    private AutostartService? _autostartService;
    private PerWindowLayoutTracker? _layoutTracker;
    private DiaryService? _diaryService;
    private KeyMixerEngine? _engine;
    private TrayIconService? _trayIconService;
    private FloatingIndicatorWindow? _floatingIndicatorWindow;
    private SettingsWindow? _settingsWindow;
    private ClipboardHistoryWindow? _clipboardHistoryWindow;
    private DiaryWindow? _diaryWindow;
    private DispatcherTimer? _indicatorTimer;

    private KeyboardLayout _currentLayout = KeyboardLayout.Unknown;
    private nint _lastWindowHandle;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out _ownsMutex);
        if (!_ownsMutex)
        {
            Shutdown();
            return;
        }

        _configStore = new JsonConfigStore();
        _config = _configStore.Load();

        _keyboardHook = new Win32KeyboardHook();
        _inputSimulator = new Win32InputSimulator();
        _windowContextProvider = new Win32WindowContextProvider();
        _clipboardService = new Win32ClipboardService();
        _soundService = new SoundService(_config);
        _autostartService = new AutostartService();
        if (_config.AutostartEnabled && !_autostartService.IsEnabled())
        {
            _autostartService.SetEnabled(true);
        }

        _layoutTracker = new PerWindowLayoutTracker();

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var diaryPath = Path.Combine(appData, "KeyMixer", "diary.dat");
        _diaryService = new DiaryService(diaryPath);

        _engine = new KeyMixerEngine(
            _config,
            _keyboardHook,
            _inputSimulator,
            _windowContextProvider,
            _clipboardService,
            _soundService,
            diaryService: _diaryService,
            hotkeyActionDispatcher: action => _ = Task.Run(() => { try { action(); } catch { } }),
            clipboardCopyTimeoutMs: 300,
            clipboardPasteDelayMs: 120);

        _trayIconService = new TrayIconService();
        _floatingIndicatorWindow = new FloatingIndicatorWindow();

        SubscribeEvents();

        _engine.Start();
        RefreshIndicatorAndTray();

        _indicatorTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        _indicatorTimer.Tick += (_, _) => RefreshIndicatorAndTray();
        _indicatorTimer.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_indicatorTimer is not null)
        {
            _indicatorTimer.Stop();
            _indicatorTimer = null;
        }

        if (_engine is not null)
        {
            _engine.LayoutChanged -= OnEngineLayoutChanged;
            _engine.PausedChanged -= OnEnginePausedChanged;
            _engine.OpenClipboardHistoryRequested -= OnOpenClipboardHistoryRequested;
            _engine.OpenDiaryRequested -= OnOpenDiaryRequested;
            _engine.ExceptionLearned -= OnExceptionLearned;
            _engine.Dispose();
            _engine = null;
        }

        if (_trayIconService is not null)
        {
            _trayIconService.TogglePauseRequested -= OnTogglePauseRequested;
            _trayIconService.OpenClipboardHistoryRequested -= OnOpenClipboardHistoryRequested;
            _trayIconService.OpenDiaryRequested -= OnOpenDiaryRequested;
            _trayIconService.OpenSettingsRequested -= OnOpenSettingsRequested;
            _trayIconService.ExitRequested -= OnExitRequested;
            _trayIconService.Dispose();
            _trayIconService = null;
        }

        _settingsWindow?.Close();
        _settingsWindow = null;

        _clipboardHistoryWindow?.Close();
        _clipboardHistoryWindow = null;

        _diaryWindow?.Close();
        _diaryWindow = null;

        _floatingIndicatorWindow?.Close();
        _floatingIndicatorWindow = null;

        _clipboardService?.Dispose();
        _clipboardService = null;

        _keyboardHook?.Dispose();
        _keyboardHook = null;

        if (_singleInstanceMutex is not null)
        {
            if (_ownsMutex)
            {
                _singleInstanceMutex.ReleaseMutex();
            }

            _singleInstanceMutex.Dispose();
            _singleInstanceMutex = null;
        }

        base.OnExit(e);
    }

    protected virtual void OpenSettingsWindow()
    {
        if (_config is null || _configStore is null || _autostartService is null)
        {
            return;
        }

        if (_settingsWindow is not null)
        {
            if (_settingsWindow.WindowState == WindowState.Minimized)
            {
                _settingsWindow.WindowState = WindowState.Normal;
            }
            _settingsWindow.Show();
            _settingsWindow.Activate();
            return;
        }

        _settingsWindow = new SettingsWindow(
            _config,
            _configStore,
            _autostartService,
            onSaved: RefreshIndicatorAndTray);
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    protected virtual void OpenClipboardHistoryWindow()
    {
        if (_engine is null)
        {
            return;
        }

        if (_clipboardHistoryWindow is not null)
        {
            _clipboardHistoryWindow.RefreshList();
            if (_clipboardHistoryWindow.WindowState == WindowState.Minimized)
            {
                _clipboardHistoryWindow.WindowState = WindowState.Normal;
            }
            _clipboardHistoryWindow.Show();
            _clipboardHistoryWindow.Activate();
            return;
        }

        _clipboardHistoryWindow = new ClipboardHistoryWindow(
            _engine.ClipboardHistory,
            PasteTextFromHistory);
        _clipboardHistoryWindow.Closed += (_, _) => _clipboardHistoryWindow = null;
        _clipboardHistoryWindow.Show();
        _clipboardHistoryWindow.Activate();
    }

    protected virtual void OpenDiaryWindow()
    {
        if (_diaryService is null)
        {
            return;
        }

        if (_diaryWindow is not null)
        {
            if (_diaryWindow.WindowState == WindowState.Minimized)
            {
                _diaryWindow.WindowState = WindowState.Normal;
            }
            _diaryWindow.Show();
            _diaryWindow.Activate();
            return;
        }

        _diaryWindow = new DiaryWindow(_diaryService);
        _diaryWindow.Closed += (_, _) => _diaryWindow = null;
        _diaryWindow.Show();
        _diaryWindow.Activate();
    }

    private void PasteTextFromHistory(string text)
    {
        if (_engine is null || _clipboardService is null || _inputSimulator is null)
        {
            return;
        }

        const int VirtualKeyV = 0x56;
        _engine.ClipboardHistory.BeginInternalOperation();
        try
        {
            _clipboardService.SetText(text);
            _inputSimulator.SendKey(VirtualKeyV, KeyModifiers.Control);
        }
        finally
        {
            _engine.ClipboardHistory.EndInternalOperation();
        }
    }

    private void SubscribeEvents()
    {
        if (_trayIconService is not null)
        {
            _trayIconService.TogglePauseRequested += OnTogglePauseRequested;
            _trayIconService.OpenClipboardHistoryRequested += OnOpenClipboardHistoryRequested;
            _trayIconService.OpenDiaryRequested += OnOpenDiaryRequested;
            _trayIconService.OpenSettingsRequested += OnOpenSettingsRequested;
            _trayIconService.ExitRequested += OnExitRequested;
        }

        if (_engine is not null)
        {
            _engine.LayoutChanged += OnEngineLayoutChanged;
            _engine.PausedChanged += OnEnginePausedChanged;
            _engine.OpenClipboardHistoryRequested += OnOpenClipboardHistoryRequested;
            _engine.OpenDiaryRequested += OnOpenDiaryRequested;
            _engine.ExceptionLearned += OnExceptionLearned;
        }
    }

    private void RefreshIndicatorAndTray()
    {
        if (_windowContextProvider is null || _engine is null || _config is null)
        {
            return;
        }

        var ctx = _windowContextProvider.GetActiveWindowContext();
        if (_config.PerWindowLayoutEnabled && _layoutTracker is not null && ctx.WindowHandle != 0)
        {
            if (ctx.WindowHandle != _lastWindowHandle)
            {
                _lastWindowHandle = ctx.WindowHandle;
                var remembered = _layoutTracker.GetRememberedLayout(ctx.WindowHandle, ctx.ProcessName);
                if (remembered.HasValue && remembered.Value != KeyboardLayout.Unknown && remembered.Value != ctx.CurrentLayout)
                {
                    _inputSimulator?.SwitchLayout(ctx.WindowHandle, remembered.Value);
                }
            }
            else if (ctx.CurrentLayout != KeyboardLayout.Unknown)
            {
                _layoutTracker.RecordLayout(ctx.WindowHandle, ctx.ProcessName, ctx.CurrentLayout);
            }
        }

        _currentLayout = ctx.CurrentLayout;
        _trayIconService?.UpdateState(_currentLayout, _engine.IsPaused);

        if (_floatingIndicatorWindow is not null)
        {
            if (_config.FloatingIndicatorEnabled)
            {
                var pos = _windowContextProvider.GetCaretOrCursorScreenPosition();
                _floatingIndicatorWindow.UpdateIndicator(_currentLayout, _engine.IsPaused, pos);
                if (!_floatingIndicatorWindow.IsVisible)
                {
                    _floatingIndicatorWindow.Show();
                }
            }
            else if (_floatingIndicatorWindow.IsVisible)
            {
                _floatingIndicatorWindow.Hide();
            }
        }
    }

    private void OnEngineLayoutChanged(object? sender, KeyboardLayout layout)
    {
        Dispatcher.BeginInvoke(() =>
        {
            _currentLayout = layout;
            if (_engine is not null)
            {
                _trayIconService?.UpdateState(_currentLayout, _engine.IsPaused);
                if (_config?.FloatingIndicatorEnabled == true && _floatingIndicatorWindow is not null)
                {
                    var pos = _windowContextProvider?.GetCaretOrCursorScreenPosition();
                    _floatingIndicatorWindow.UpdateIndicator(_currentLayout, _engine.IsPaused, pos);
                }
            }
        });
    }

    private void OnEnginePausedChanged(object? sender, bool isPaused)
    {
        Dispatcher.BeginInvoke(() =>
        {
            _trayIconService?.UpdateState(_currentLayout, isPaused);
            if (_config?.FloatingIndicatorEnabled == true && _floatingIndicatorWindow is not null)
            {
                var pos = _windowContextProvider?.GetCaretOrCursorScreenPosition();
                _floatingIndicatorWindow.UpdateIndicator(_currentLayout, isPaused, pos);
            }
        });
    }

    private void OnExceptionLearned(object? sender, SwitchRule rule)
    {
        if (_configStore is not null && _config is not null)
        {
            _configStore.Save(_config);
        }
    }

    private void OnTogglePauseRequested(object? sender, EventArgs e)
    {
        if (_engine is not null)
        {
            _engine.IsPaused = !_engine.IsPaused;
        }
    }

    private void OnOpenClipboardHistoryRequested(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(OpenClipboardHistoryWindow);

    private void OnOpenDiaryRequested(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(OpenDiaryWindow);

    private void OnOpenSettingsRequested(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(OpenSettingsWindow);

    private void OnExitRequested(object? sender, EventArgs e) => Shutdown();
}
