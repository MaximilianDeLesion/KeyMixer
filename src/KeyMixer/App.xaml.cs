using System.Threading;
using System.Windows;
using System.Windows.Threading;
using KeyMixer.Native;
using KeyMixer.Services;

namespace KeyMixer;

public partial class App : Application
{
    private static Mutex? _mutex;
    private const string MutexName = "KeyMixer_SingleInstance";

    private NativeMessageWindow? _nativeWindow;
    private KeyboardHook? _keyboardHook;
    private readonly LayoutManager _layoutManager = new();
    private readonly WordAnalyzer _wordAnalyzer = new();
    private readonly AutoReplacer _autoReplacer = new();
    private readonly ClipboardHistory _clipboardHistory = new();
    private HotkeyManager? _hotkeyManager;
    private TrayIconManager? _trayIcon;
    private FocusTracker? _focusTracker;
    private ClipboardWindow? _clipboardWindow;
    private MainWindow? _mainWindow;
    private IntPtr _prevForeground = IntPtr.Zero;
    private volatile bool _suppressClipboardHistory;
    private int _isConvertingSelection;

    public AppSettings Settings { get; private set; } = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Единственный экземпляр приложения.
        _mutex = new Mutex(true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show("KeyMixer уже запущен — проверьте трей.",
                "KeyMixer", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        Settings = SettingsService.Load();

        // Сервисы.
        _autoReplacer.SetItems(Settings.AutoReplacements);
        _wordAnalyzer.SetLearnedWords(Settings.LearnedWords);
        _clipboardHistory.SetMaxSize(Settings.ClipboardHistorySize);
        _clipboardHistory.Load(SettingsService.LoadHistory());
        _clipboardHistory.Changed += () => SettingsService.SaveHistory(_clipboardHistory.Entries);

        _nativeWindow = new NativeMessageWindow();
        _nativeWindow.ClipboardUpdated += OnClipboardUpdated;

        _keyboardHook = new KeyboardHook(_layoutManager, _wordAnalyzer, _autoReplacer, () => Settings);
        _keyboardHook.Start();

        _hotkeyManager = new HotkeyManager(_nativeWindow);
        _hotkeyManager.Pressed += OnHotkeyPressed;
        RegisterHotkeys();

        _trayIcon = new TrayIconManager(_nativeWindow);
        _trayIcon.MenuCommand += OnTrayMenuCommand;
        _trayIcon.LeftClick += () =>
        {
            _layoutManager.ToggleLayout();
            _keyboardHook?.ResetBuffer();
        };
        _trayIcon.DoubleClick += ShowSettings;
        UpdateTrayTip();

        _focusTracker = new FocusTracker(_layoutManager, () => _keyboardHook?.ResetBuffer());
        _focusTracker.Enabled = Settings.RememberLayoutPerApp;

        NativeMethods.AddClipboardFormatListener(_nativeWindow.Handle);

        // Окно настроек показывается по умолчанию и явно через --settings;
        // --minimized — запуск сразу в трей (в том числе при первом запуске).
        bool showSettings = e.Args.Contains("--settings") || !e.Args.Contains("--minimized");
        if (showSettings)
            ShowSettings();
    }

    // ---------- горячие клавиши ----------

    private void RegisterHotkeys()
    {
        var errors = new List<string>();

        if (!string.IsNullOrWhiteSpace(Settings.ManualSwitchHotkey) &&
            !_hotkeyManager!.Register(HotkeyManager.IdToggleLayout, Settings.ManualSwitchHotkey, out var err1))
            errors.Add($"«{Settings.ManualSwitchHotkey}»: {err1}");

        if (!string.IsNullOrWhiteSpace(Settings.ClipboardHotkey) &&
            !_hotkeyManager!.Register(HotkeyManager.IdClipboard, Settings.ClipboardHotkey, out var err2))
            errors.Add($"«{Settings.ClipboardHotkey}»: {err2}");

        if (!string.IsNullOrWhiteSpace(Settings.ConvertSelectionHotkey) &&
            !_hotkeyManager!.Register(HotkeyManager.IdConvertSelection, Settings.ConvertSelectionHotkey, out var err3))
            errors.Add($"«{Settings.ConvertSelectionHotkey}»: {err3}");

        if (errors.Count > 0)
            _trayIcon?.UpdateTip("KeyMixer — ошибка регистрации горячих клавиш: " + string.Join("; ", errors));
    }

    /// <summary>Временно снимает глобальные горячие клавиши (на время назначения новых).</summary>
    public void SuspendHotkeys() => _hotkeyManager?.UnregisterAll();

    /// <summary>Возвращает глобальные горячие клавиши после назначения.</summary>
    public void ResumeHotkeys() => RegisterHotkeys();

    private void OnHotkeyPressed(int id)
    {
        DebugLog.Write($"App: горячая клавиша нажата id={id}");
        switch (id)
        {
            case HotkeyManager.IdToggleLayout:
                _layoutManager.ToggleLayout();
                _keyboardHook?.ResetBuffer();
                break;

            case HotkeyManager.IdClipboard:
                ShowClipboardHistory();
                break;

            case HotkeyManager.IdConvertSelection:
                _ = ConvertSelectedTextAsync();
                break;
        }
    }

    // ---------- трей ----------

    private void OnTrayMenuCommand(int command)
    {
        switch (command)
        {
            case TrayIconManager.CmdSettings:
                ShowSettings();
                break;

            case TrayIconManager.CmdClipboard:
                ShowClipboardHistory();
                break;

            case TrayIconManager.CmdToggleAuto:
                Settings.AutoSwitchEnabled = !Settings.AutoSwitchEnabled;
                SettingsService.Save(Settings);
                UpdateTrayTip();
                break;

            case TrayIconManager.CmdExit:
                SaveAll();
                Shutdown();
                break;
        }
    }

    private void UpdateTrayTip()
    {
        string status = Settings.AutoSwitchEnabled ? "автопереключение вкл." : "автопереключение выкл.";
        _trayIcon?.UpdateTip($"KeyMixer — {status}");
    }

    // ---------- окна ----------

    private void ShowSettings()
    {
        if (_mainWindow == null)
        {
            _mainWindow = new MainWindow(this);
            _mainWindow.Closed += (_, _) => _mainWindow = null;
        }
        _mainWindow.Show();
        _mainWindow.Activate();
    }

    private void ShowClipboardHistory()
    {
        if (_clipboardHistory.Entries.Count == 0) return;
        if (_clipboardWindow != null)
        {
            _clipboardWindow.Activate();
            return;
        }

        _prevForeground = NativeMethods.GetForegroundWindow();

        _clipboardWindow = new ClipboardWindow(_clipboardHistory.Entries);
        _clipboardWindow.Closed += (_, _) => _clipboardWindow = null;
        _clipboardWindow.ItemChosen += text =>
        {
            SetClipboardText(text);
            if (_prevForeground != IntPtr.Zero)
            {
                NativeMethods.SetForegroundWindow(_prevForeground);
                Thread.Sleep(150); // даём окну получить фокус
                _layoutManager.SendPaste();
            }
        };
        _clipboardWindow.Show();
        _clipboardWindow.Activate();
    }

    private static void SetClipboardText(string text)
    {
        for (int i = 0; i < 10; i++)
        {
            try
            {
                Clipboard.SetDataObject(text, true);
                return;
            }
            catch
            {
                Thread.Sleep(50); // буфер занят другим приложением
            }
        }
    }

    private static string? GetClipboardTextSafe()
    {
        for (int i = 0; i < 6; i++)
        {
            try
            {
                return Clipboard.ContainsText() ? Clipboard.GetText() : null;
            }
            catch
            {
                Thread.Sleep(25);
            }
        }
        return null;
    }

    private async Task ConvertSelectedTextAsync()
    {
        if (Interlocked.Exchange(ref _isConvertingSelection, 1) != 0) return;
        _suppressClipboardHistory = true;
        try
        {
            string? previousText = GetClipboardTextSafe();
            try { Clipboard.Clear(); } catch { }

            _layoutManager.ReleaseModifiers();
            await Task.Delay(50);

            _layoutManager.SendCopy();

            // Ждём до 350 мс, пока целевое приложение запишет выделение в буфер обмена.
            string? selected = null;
            for (int i = 0; i < 14; i++)
            {
                await Task.Delay(25);
                selected = GetClipboardTextSafe();
                if (!string.IsNullOrEmpty(selected)) break;
            }

            DebugLog.Write($"convert-selection: copiedLen={selected?.Length ?? 0}");
            if (!string.IsNullOrEmpty(selected))
            {
                string currentLang = LayoutManager.GetLanguageFromLayout(_layoutManager.GetForegroundKeyboardLayout());
                var (converted, toEn) = LayoutConverter.ConvertAuto(selected, currentLang);

                SetClipboardText(converted);
                _layoutManager.SendPaste();
                _layoutManager.SwitchToLanguage(toEn ? "en" : "ru");
                _keyboardHook?.ResetBuffer();

                await Task.Delay(220);
            }

            if (previousText != null)
                SetClipboardText(previousText);
        }
        finally
        {
            await Task.Delay(50);
            _suppressClipboardHistory = false;
            Interlocked.Exchange(ref _isConvertingSelection, 0);
        }
    }

    // ---------- буфер обмена ----------

    private void OnClipboardUpdated()
    {
        // Чтение буфера откладывается в очередь диспетчера: синхронное чтение
        // прямо внутри оконной процедуры срабатывает слишком рано и может
        // наткнуться на ещё не зафиксированные/занятые данные буфера.
        Dispatcher.BeginInvoke(new Action(ReadClipboardNow), DispatcherPriority.Background);
    }

    private void ReadClipboardNow()
    {
        if (!Settings.ClipboardHistoryEnabled || _suppressClipboardHistory) return;
        try
        {
            if (Clipboard.ContainsText())
            {
                string text = Clipboard.GetText();
                if (!string.IsNullOrWhiteSpace(text) && text.Length <= 50000)
                    _clipboardHistory.Add(text);
            }
        }
        catch
        {
            // буфер обмена может быть занят — пропускаем
        }
    }

    // ---------- применение настроек ----------

    public void ApplySettings(AppSettings newSettings)
    {
        Settings = newSettings;

        _autoReplacer.SetItems(newSettings.AutoReplacements);
        _wordAnalyzer.SetLearnedWords(newSettings.LearnedWords);
        _clipboardHistory.SetMaxSize(newSettings.ClipboardHistorySize);
        _focusTracker!.Enabled = newSettings.RememberLayoutPerApp;
        StartupManager.SetEnabled(newSettings.RunAtStartup);

        _hotkeyManager?.UnregisterAll();
        RegisterHotkeys();

        SettingsService.Save(newSettings);
        UpdateTrayTip();
    }

    public void ClearClipboardHistory()
    {
        _clipboardHistory.Clear();
        SettingsService.SaveHistory(_clipboardHistory.Entries);
    }

    private void SaveAll()
    {
        Settings.LearnedWords = _wordAnalyzer.LearnedWords.ToList();
        SettingsService.Save(Settings);
        SettingsService.SaveHistory(_clipboardHistory.Entries);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { SaveAll(); } catch { }

        _focusTracker?.Dispose();
        _keyboardHook?.Dispose();
        _hotkeyManager?.Dispose();
        _trayIcon?.Dispose();

        if (_nativeWindow != null)
        {
            NativeMethods.RemoveClipboardFormatListener(_nativeWindow.Handle);
            _nativeWindow.Dispose();
        }

        _mutex?.Dispose();
        base.OnExit(e);
    }
}
