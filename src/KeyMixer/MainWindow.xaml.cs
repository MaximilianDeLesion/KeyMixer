using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KeyMixer.Services;

namespace KeyMixer;

public partial class MainWindow : Window
{
    private readonly App _app;
    private readonly ObservableCollection<Replacement> _replacements = new();

    // Состояние назначения горячей клавиши.
    private TextBox? _captureBox;
    private Button? _captureButton;
    private string _captureOriginal = "";
    private readonly HashSet<string> _captureHeld = new(); // сейчас нажаты
    private readonly HashSet<string> _captureSeen = new(); // нажаты за всё время назначения

    private const string DefaultHint = "Нажмите «Назначить» и введите нужное сочетание клавиш.";

    public MainWindow(App app)
    {
        _app = app;
        InitializeComponent();
        PreviewKeyDown += OnCapturePreviewKeyDown;
        PreviewKeyUp += OnCapturePreviewKeyUp;
        Deactivated += (_, _) => { if (_captureBox != null) CancelCapture(); };
        LoadFromSettings();
    }

    private void LoadFromSettings()
    {
        var s = _app.Settings;

        AutoSwitchCheck.IsChecked = s.AutoSwitchEnabled;
        RememberLayoutCheck.IsChecked = s.RememberLayoutPerApp;
        LearnWordsCheck.IsChecked = s.LearnWords;
        AutoReplaceCheck.IsChecked = s.AutoReplacementsEnabled;
        RunAtStartupCheck.IsChecked = s.RunAtStartup;

        ManualHotkeyBox.Text = s.ManualSwitchHotkey;
        ClipboardHotkeyBox.Text = s.ClipboardHotkey;
        SelectionHotkeyBox.Text = s.ConvertSelectionHotkey;

        ClipboardHistoryCheck.IsChecked = s.ClipboardHistoryEnabled;
        HistorySizeBox.Text = s.ClipboardHistorySize.ToString();

        _replacements.Clear();
        foreach (var r in s.AutoReplacements)
            _replacements.Add(new Replacement(r.From, r.To));
        ReplacementsGrid.ItemsSource = _replacements;

        LearnedList.ItemsSource = _app.Settings.LearnedWords;
        UpdateLearnedCount();
    }

    private void UpdateLearnedCount()
    {
        LearnedCountText.Text = $"Слов в словаре: {LearnedList.Items.Count}";
    }

    // ---------- назначение горячих клавиш ----------

    private static readonly string[] ModifierOrder = { "Ctrl", "Alt", "Shift", "Win" };

    private static string? ModifierName(Key key) => key switch
    {
        Key.LeftCtrl or Key.RightCtrl => "Ctrl",
        Key.LeftAlt or Key.RightAlt => "Alt",
        Key.LeftShift or Key.RightShift => "Shift",
        Key.LWin or Key.RWin => "Win",
        _ => null,
    };

    /// <summary>Переводит клавишу WPF в канонное имя из словаря парсера.</summary>
    private static bool TryGetKeyName(Key key, out string name)
    {
        switch (key)
        {
            case >= Key.A and <= Key.Z:
                name = key.ToString();
                return true;
            case >= Key.D0 and <= Key.D9:
                name = ((char)('0' + (key - Key.D0))).ToString();
                return true;
            case >= Key.NumPad0 and <= Key.NumPad9:
                name = "Num" + (key - Key.NumPad0);
                return true;
            case >= Key.F1 and <= Key.F24:
                name = "F" + (key - Key.F1 + 1);
                return true;
            case Key.Space: name = "Space"; return true;
            case Key.Return: name = "Enter"; return true;
            case Key.Tab: name = "Tab"; return true;
            case Key.Back: name = "Backspace"; return true;
            case Key.Delete: name = "Delete"; return true;
            case Key.Insert: name = "Insert"; return true;
            case Key.Home: name = "Home"; return true;
            case Key.End: name = "End"; return true;
            case Key.PageUp: name = "PageUp"; return true;
            case Key.PageDown: name = "PageDown"; return true;
            case Key.Up: name = "Up"; return true;
            case Key.Down: name = "Down"; return true;
            case Key.Left: name = "Left"; return true;
            case Key.Right: name = "Right"; return true;
            case Key.Pause: name = "Pause"; return true;
            default:
                name = "";
                return false;
        }
    }

    private static string JoinHotkey(IEnumerable<string> modifiers, string keyName)
    {
        var parts = ModifierOrder.Where(modifiers.Contains).ToList();
        parts.Add(keyName);
        return string.Join("+", parts);
    }

    private static string JoinModifiersOnly(IEnumerable<string> modifiers)
        => string.Join("+", ModifierOrder.Where(modifiers.Contains));

    private void BeginCapture(TextBox box, Button button)
    {
        _captureBox = box;
        _captureButton = button;
        _captureOriginal = box.Text;
        _captureHeld.Clear();
        _captureSeen.Clear();
        box.Text = "";
        button.Content = "Отмена";
        HotkeyHintText.Text = "Ожидание ввода… Нажмите нужное сочетание клавиш. Esc — отмена.";
        _app.SuspendHotkeys(); // на время назначения старые хоткеи не должны срабатывать
    }

    private void EndCapture()
    {
        _captureBox = null;
        _captureButton = null;
        _captureHeld.Clear();
        _captureSeen.Clear();
        HotkeyHintText.Text = DefaultHint;
        _app.ResumeHotkeys();
    }

    private void CancelCapture()
    {
        if (_captureBox == null) return;
        _captureBox.Text = _captureOriginal;
        if (_captureButton != null) _captureButton.Content = "Назначить";
        EndCapture();
    }

    private void FinishCapture(string hotkey)
    {
        if (!HotkeyParser.TryParse(hotkey, out _, out _))
        {
            HotkeyHintText.Text = hotkey.Length == 1
                ? "Одиночная клавиша без модификаторов не может быть горячей клавишей. " +
                  "Добавьте модификатор (Ctrl/Alt/Shift/Win) или используйте F1–F24. Esc — отмена."
                : "Такое сочетание недопустимо. Esc — отмена.";
            return; // остаёмся в режиме назначения
        }

        _captureBox!.Text = hotkey;
        _captureButton!.Content = "Назначить";
        EndCapture();
        HotkeyHintText.Text = $"Горячая клавиша: {hotkey}. Чтобы применить, нажмите «Сохранить».";
    }

    private void OnCapturePreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_captureBox == null) return;
        e.Handled = true; // во время назначения все клавиши принадлежат окну

        if (e.Key == Key.Escape)
        {
            CancelCapture();
            return;
        }

        string? modifier = ModifierName(e.Key);
        if (modifier != null)
        {
            _captureHeld.Add(modifier);
            _captureSeen.Add(modifier);
            _captureBox.Text = JoinModifiersOnly(_captureHeld); // живая индикация нажатого
            return;
        }

        if (TryGetKeyName(e.Key, out string keyName))
        {
            FinishCapture(JoinHotkey(_captureHeld, keyName));
            return;
        }

        HotkeyHintText.Text = "Эта клавиша не поддерживается. Попробуйте другую или Esc — отмена.";
    }

    private void OnCapturePreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (_captureBox == null) return;

        string? modifier = ModifierName(e.Key);
        if (modifier == null) return;
        e.Handled = true;

        _captureHeld.Remove(modifier);

        // Все модификаторы отпущены: если нажато два и более — запоминаем
        // сочетание только из модификаторов (например Ctrl+Shift).
        if (_captureHeld.Count > 0) return;

        if (_captureSeen.Count >= 2)
        {
            FinishCapture(JoinModifiersOnly(_captureSeen));
        }
        else if (_captureSeen.Count == 1)
        {
            HotkeyHintText.Text = "Один модификатор не может быть горячей клавишей — " +
                "нужно минимум два (например Ctrl+Shift). Продолжайте ввод или Esc — отмена.";
        }
    }

    private void ManualHotkeyBind_Click(object sender, RoutedEventArgs e)
    {
        if (_captureButton == ManualHotkeyBindBtn) { CancelCapture(); return; }
        BeginCapture(ManualHotkeyBox, ManualHotkeyBindBtn);
    }

    private void ClipboardHotkeyBind_Click(object sender, RoutedEventArgs e)
    {
        if (_captureButton == ClipboardHotkeyBindBtn) { CancelCapture(); return; }
        BeginCapture(ClipboardHotkeyBox, ClipboardHotkeyBindBtn);
    }

    private void ManualHotkeyReset_Click(object sender, RoutedEventArgs e)
    {
        if (_captureBox == ManualHotkeyBox) CancelCapture();
        ManualHotkeyBox.Text = "";
        HotkeyHintText.Text = "Горячая клавиша переключения раскладки отключена. Нажмите «Назначить», чтобы задать новую.";
    }

    private void ClipboardHotkeyReset_Click(object sender, RoutedEventArgs e)
    {
        if (_captureBox == ClipboardHotkeyBox) CancelCapture();
        ClipboardHotkeyBox.Text = "";
        HotkeyHintText.Text = "Горячая клавиша буфера обмена отключена. Нажмите «Назначить», чтобы задать новую.";
    }

    private void SelectionHotkeyBind_Click(object sender, RoutedEventArgs e)
    {
        if (_captureButton == SelectionHotkeyBindBtn) { CancelCapture(); return; }
        BeginCapture(SelectionHotkeyBox, SelectionHotkeyBindBtn);
    }

    private void SelectionHotkeyReset_Click(object sender, RoutedEventArgs e)
    {
        if (_captureBox == SelectionHotkeyBox) CancelCapture();
        SelectionHotkeyBox.Text = "";
        HotkeyHintText.Text = "Горячая клавиша конвертации выделенного текста отключена. Нажмите «Назначить», чтобы задать новую.";
    }

    // ---------- кнопки ----------

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var s = new AppSettings
        {
            AutoSwitchEnabled = AutoSwitchCheck.IsChecked == true,
            RememberLayoutPerApp = RememberLayoutCheck.IsChecked == true,
            LearnWords = LearnWordsCheck.IsChecked == true,
            AutoReplacementsEnabled = AutoReplaceCheck.IsChecked == true,
            RunAtStartup = RunAtStartupCheck.IsChecked == true,

            ClipboardHistoryEnabled = ClipboardHistoryCheck.IsChecked == true,
            ClipboardHistorySize = ParseHistorySize(),

            ManualSwitchHotkey = ManualHotkeyBox.Text.Trim(),
            ClipboardHotkey = ClipboardHotkeyBox.Text.Trim(),
            ConvertSelectionHotkey = SelectionHotkeyBox.Text.Trim(),

            AutoReplacements = _replacements
                .Where(r => !string.IsNullOrWhiteSpace(r.From))
                .Select(r => new Replacement(r.From.Trim(), r.To))
                .ToList(),

            LearnedWords = LearnedList.Items.Cast<object>().Select(x => x.ToString() ?? "").ToList()
        };

        // Валидация горячих клавиш.
        if (!string.IsNullOrWhiteSpace(s.ManualSwitchHotkey) &&
            !HotkeyParser.TryParse(s.ManualSwitchHotkey, out _, out _))
        {
            MessageBox.Show($"Некорректная горячая клавиша: «{s.ManualSwitchHotkey}».\n" +
                "Примеры: Ctrl+Shift+V, Ctrl+Shift, F9",
                "KeyMixer", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!string.IsNullOrWhiteSpace(s.ClipboardHotkey) &&
            !HotkeyParser.TryParse(s.ClipboardHotkey, out _, out _))
        {
            MessageBox.Show($"Некорректная горячая клавиша: «{s.ClipboardHotkey}».\n" +
                "Примеры: Ctrl+Shift+V, Ctrl+Shift, F9",
                "KeyMixer", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!string.IsNullOrWhiteSpace(s.ConvertSelectionHotkey) &&
            !HotkeyParser.TryParse(s.ConvertSelectionHotkey, out _, out _))
        {
            MessageBox.Show($"Некорректная горячая клавиша: «{s.ConvertSelectionHotkey}».\n" +
                "Примеры: Ctrl+Shift+R, Pause, F9",
                "KeyMixer", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var nonEmptyHotkeys = new[] { s.ManualSwitchHotkey, s.ClipboardHotkey, s.ConvertSelectionHotkey }
            .Where(h => !string.IsNullOrWhiteSpace(h))
            .ToList();
        if (nonEmptyHotkeys.Distinct(StringComparer.OrdinalIgnoreCase).Count() != nonEmptyHotkeys.Count)
        {
            MessageBox.Show("Назначены одинаковые горячие клавиши — выберите разные сочетания.",
                "KeyMixer", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _app.ApplySettings(s);
        MessageBox.Show("Настройки сохранены.", "KeyMixer",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private int ParseHistorySize()
    {
        if (int.TryParse(HistorySizeBox.Text, out int n) && n > 0)
            return Math.Min(n, 100);
        return 20;
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        Hide(); // программа продолжает работать в трее
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }

    // ---------- автозамена ----------

    private void AddReplacement_Click(object sender, RoutedEventArgs e)
    {
        _replacements.Add(new Replacement("", ""));
        ReplacementsGrid.ItemsSource = null;
        ReplacementsGrid.ItemsSource = _replacements;
        ReplacementsGrid.BeginEdit();
    }

    private void RemoveReplacement_Click(object sender, RoutedEventArgs e)
    {
        if (ReplacementsGrid.SelectedItem is Replacement r)
            _replacements.Remove(r);
    }

    // ---------- словарь ----------

    private void RemoveLearned_Click(object sender, RoutedEventArgs e)
    {
        if (LearnedList.SelectedItem is string word)
        {
            LearnedList.Items.Remove(word);
            UpdateLearnedCount();
        }
    }

    private void ClearLearned_Click(object sender, RoutedEventArgs e)
    {
        LearnedList.Items.Clear();
        UpdateLearnedCount();
    }

    // ---------- история буфера ----------

    private void ClearHistory_Click(object sender, RoutedEventArgs e)
    {
        _app.ClearClipboardHistory();
        MessageBox.Show("История буфера обмена очищена.", "KeyMixer",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
