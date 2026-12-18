using System.Collections.ObjectModel;
using System.Windows;
using KeyMixer.Core.Config;
using KeyMixer.Core.Interfaces;
using KeyMixer.Core.Models;

namespace KeyMixer.App.UI;

public partial class SettingsWindow : Window
{
    private readonly AppConfig _config;
    private readonly JsonConfigStore _configStore;
    private readonly IAutostartService _autostartService;
    private readonly Action? _onSaved;

    private readonly ObservableCollection<HotkeyBinding> _hotkeys;
    private readonly ObservableCollection<AutoReplaceRule> _autoReplaceRules;
    private readonly ObservableCollection<SwitchRule> _switchRules;
    private readonly ObservableCollection<AppExclusionRule> _appExclusions;
    private readonly ObservableCollection<AppDefaultLayoutRule> _appDefaultLayouts;

    public SettingsWindow(
        AppConfig config,
        JsonConfigStore configStore,
        IAutostartService autostartService,
        Action? onSaved = null)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _configStore = configStore ?? throw new ArgumentNullException(nameof(configStore));
        _autostartService = autostartService ?? throw new ArgumentNullException(nameof(autostartService));
        _onSaved = onSaved;

        InitializeComponent();

        HotkeyActionColumn.ItemsSource = Enum.GetValues<HotkeyAction>();
        SwitchRuleModeColumn.ItemsSource = Enum.GetValues<SwitchRuleMode>();
        SwitchRuleMatchTypeColumn.ItemsSource = Enum.GetValues<RuleMatchType>();
        DefaultLayoutColumn.ItemsSource = Enum.GetValues<KeyboardLayout>();

        _hotkeys = new ObservableCollection<HotkeyBinding>(_config.Hotkeys.Select(h => new HotkeyBinding
        {
            Action = h.Action,
            Modifiers = h.Modifiers,
            VirtualKeyCode = h.VirtualKeyCode,
            Enabled = h.Enabled
        }));

        _autoReplaceRules = new ObservableCollection<AutoReplaceRule>(_config.AutoReplaceRules.Select(r => new AutoReplaceRule
        {
            Trigger = r.Trigger,
            Replacement = r.Replacement,
            CaseSensitive = r.CaseSensitive,
            Instant = r.Instant,
            Enabled = r.Enabled
        }));

        _switchRules = new ObservableCollection<SwitchRule>(_config.SwitchRules.Select(r => new SwitchRule
        {
            Pattern = r.Pattern,
            Mode = r.Mode,
            MatchType = r.MatchType,
            CaseSensitive = r.CaseSensitive,
            Enabled = r.Enabled
        }));

        _appExclusions = new ObservableCollection<AppExclusionRule>(_config.AppExclusions.Select(e => new AppExclusionRule
        {
            ProcessName = e.ProcessName,
            WindowTitleContains = e.WindowTitleContains,
            DisableAutoSwitch = e.DisableAutoSwitch,
            DisableHotkeys = e.DisableHotkeys,
            DisableDiary = e.DisableDiary
        }));

        _appDefaultLayouts = new ObservableCollection<AppDefaultLayoutRule>(_config.AppDefaultLayouts.Select(l => new AppDefaultLayoutRule
        {
            ProcessName = l.ProcessName,
            DefaultLayout = l.DefaultLayout
        }));

        HotkeysGrid.ItemsSource = _hotkeys;
        AutoReplaceGrid.ItemsSource = _autoReplaceRules;
        SwitchRulesGrid.ItemsSource = _switchRules;
        AppExclusionsGrid.ItemsSource = _appExclusions;
        AppDefaultLayoutsGrid.ItemsSource = _appDefaultLayouts;

        LoadGeneralAndSounds();
    }

    private void LoadGeneralAndSounds()
    {
        AutoSwitchEnabledCheckBox.IsChecked = _config.AutoSwitchEnabled;
        SwitchOnDelimiterOnlyCheckBox.IsChecked = _config.SwitchOnDelimiterOnly;
        AutoLearnUndoThresholdTextBox.Text = _config.AutoLearnUndoThreshold.ToString();
        FixDoubleCapitalsCheckBox.IsChecked = _config.FixDoubleCapitals;
        FixAccidentalCapsLockCheckBox.IsChecked = _config.FixAccidentalCapsLock;
        AutoTurnOffCapsLockCheckBox.IsChecked = _config.AutoTurnOffCapsLock;
        FloatingIndicatorEnabledCheckBox.IsChecked = _config.FloatingIndicatorEnabled;
        PerWindowLayoutEnabledCheckBox.IsChecked = _config.PerWindowLayoutEnabled;
        AutostartEnabledCheckBox.IsChecked = _config.AutostartEnabled;
        DiaryEnabledCheckBox.IsChecked = _config.DiaryEnabled;
        ClipboardMonitorEnabledCheckBox.IsChecked = _config.ClipboardMonitorEnabled;
        ClipboardHistoryLimitTextBox.Text = _config.ClipboardHistoryLimit.ToString();

        SoundsEnabledCheckBox.IsChecked = _config.SoundsEnabled;
        SoundAutoSwitchCheckBox.IsChecked = GetSoundFlag(SoundEventType.AutoSwitch);
        SoundManualConvertCheckBox.IsChecked = GetSoundFlag(SoundEventType.ManualConvert);
        SoundLayoutChangedCheckBox.IsChecked = GetSoundFlag(SoundEventType.LayoutChanged);
        SoundTypoFixCheckBox.IsChecked = GetSoundFlag(SoundEventType.TypoFix);
        SoundKeyPressCheckBox.IsChecked = GetSoundFlag(SoundEventType.KeyPress);
    }

    private bool GetSoundFlag(SoundEventType eventType) =>
        _config.SoundEvents.TryGetValue(eventType, out var enabled) && enabled;

    private void OnAddAutoReplaceClick(object sender, RoutedEventArgs e)
    {
        var item = new AutoReplaceRule { Enabled = true };
        _autoReplaceRules.Add(item);
        AutoReplaceGrid.SelectedItem = item;
        AutoReplaceGrid.ScrollIntoView(item);
    }

    private void OnRemoveAutoReplaceClick(object sender, RoutedEventArgs e)
    {
        if (AutoReplaceGrid.SelectedItem is AutoReplaceRule item)
        {
            _autoReplaceRules.Remove(item);
        }
    }

    private void OnAddSwitchRuleClick(object sender, RoutedEventArgs e)
    {
        var item = new SwitchRule { Mode = SwitchRuleMode.NeverSwitch, MatchType = RuleMatchType.Exact, Enabled = true };
        _switchRules.Add(item);
        SwitchRulesGrid.SelectedItem = item;
        SwitchRulesGrid.ScrollIntoView(item);
    }

    private void OnRemoveSwitchRuleClick(object sender, RoutedEventArgs e)
    {
        if (SwitchRulesGrid.SelectedItem is SwitchRule item)
        {
            _switchRules.Remove(item);
        }
    }

    private void OnAddExclusionClick(object sender, RoutedEventArgs e)
    {
        var item = new AppExclusionRule { DisableAutoSwitch = true, DisableDiary = true };
        _appExclusions.Add(item);
        AppExclusionsGrid.SelectedItem = item;
        AppExclusionsGrid.ScrollIntoView(item);
    }

    private void OnRemoveExclusionClick(object sender, RoutedEventArgs e)
    {
        if (AppExclusionsGrid.SelectedItem is AppExclusionRule item)
        {
            _appExclusions.Remove(item);
        }
    }

    private void OnAddDefaultLayoutClick(object sender, RoutedEventArgs e)
    {
        var item = new AppDefaultLayoutRule { DefaultLayout = KeyboardLayout.En };
        _appDefaultLayouts.Add(item);
        AppDefaultLayoutsGrid.SelectedItem = item;
        AppDefaultLayoutsGrid.ScrollIntoView(item);
    }

    private void OnRemoveDefaultLayoutClick(object sender, RoutedEventArgs e)
    {
        if (AppDefaultLayoutsGrid.SelectedItem is AppDefaultLayoutRule item)
        {
            _appDefaultLayouts.Remove(item);
        }
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        HotkeysGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true);
        AutoReplaceGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true);
        SwitchRulesGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true);
        AppExclusionsGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true);
        AppDefaultLayoutsGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true);

        if (!int.TryParse(AutoLearnUndoThresholdTextBox.Text.Trim(), out var undoThreshold) || undoThreshold < 1)
        {
            System.Windows.MessageBox.Show(
                this,
                "Порог автообучения должен быть положительным целым числом.",
                "Ошибка ввода",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(ClipboardHistoryLimitTextBox.Text.Trim(), out var historyLimit) || historyLimit < 1)
        {
            System.Windows.MessageBox.Show(
                this,
                "Лимит истории буфера обмена должен быть положительным целым числом.",
                "Ошибка ввода",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        _config.AutoSwitchEnabled = AutoSwitchEnabledCheckBox.IsChecked == true;
        _config.SwitchOnDelimiterOnly = SwitchOnDelimiterOnlyCheckBox.IsChecked == true;
        _config.AutoLearnUndoThreshold = undoThreshold;
        _config.FixDoubleCapitals = FixDoubleCapitalsCheckBox.IsChecked == true;
        _config.FixAccidentalCapsLock = FixAccidentalCapsLockCheckBox.IsChecked == true;
        _config.AutoTurnOffCapsLock = AutoTurnOffCapsLockCheckBox.IsChecked == true;
        _config.FloatingIndicatorEnabled = FloatingIndicatorEnabledCheckBox.IsChecked == true;
        _config.PerWindowLayoutEnabled = PerWindowLayoutEnabledCheckBox.IsChecked == true;
        _config.AutostartEnabled = AutostartEnabledCheckBox.IsChecked == true;
        _config.DiaryEnabled = DiaryEnabledCheckBox.IsChecked == true;
        _config.ClipboardMonitorEnabled = ClipboardMonitorEnabledCheckBox.IsChecked == true;
        _config.ClipboardHistoryLimit = historyLimit;

        _config.SoundsEnabled = SoundsEnabledCheckBox.IsChecked == true;
        _config.SoundEvents[SoundEventType.AutoSwitch] = SoundAutoSwitchCheckBox.IsChecked == true;
        _config.SoundEvents[SoundEventType.ManualConvert] = SoundManualConvertCheckBox.IsChecked == true;
        _config.SoundEvents[SoundEventType.LayoutChanged] = SoundLayoutChangedCheckBox.IsChecked == true;
        _config.SoundEvents[SoundEventType.TypoFix] = SoundTypoFixCheckBox.IsChecked == true;
        _config.SoundEvents[SoundEventType.KeyPress] = SoundKeyPressCheckBox.IsChecked == true;

        _config.Hotkeys = _hotkeys.ToList();
        _config.AutoReplaceRules = _autoReplaceRules.Where(r => !string.IsNullOrWhiteSpace(r.Trigger)).ToList();
        _config.SwitchRules = _switchRules.Where(r => !string.IsNullOrWhiteSpace(r.Pattern)).ToList();
        _config.AppExclusions = _appExclusions.Where(x => !string.IsNullOrWhiteSpace(x.ProcessName)).ToList();
        _config.AppDefaultLayouts = _appDefaultLayouts.Where(x => !string.IsNullOrWhiteSpace(x.ProcessName)).ToList();

        _configStore.Save(_config);
        _autostartService.SetEnabled(_config.AutostartEnabled);
        _onSaved?.Invoke();

        System.Windows.MessageBox.Show(
            this,
            "Настройки сохранены.",
            "KeyMixer",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
