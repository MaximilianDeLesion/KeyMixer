using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Input;
using KeyMixer.Core.Diary;
using Microsoft.Win32;

namespace KeyMixer.App.UI;

public partial class DiaryWindow : Window
{
    private readonly DiaryService _diaryService;

    public DiaryWindow(DiaryService diaryService)
    {
        _diaryService = diaryService ?? throw new ArgumentNullException(nameof(diaryService));
        InitializeComponent();
        UpdateUiState();
    }

    private void UpdateUiState()
    {
        var locked = _diaryService.IsLocked;
        LockedPanel.Visibility = locked ? Visibility.Visible : Visibility.Collapsed;
        UnlockedPasswordPanel.Visibility = locked ? Visibility.Collapsed : Visibility.Visible;
        FilterPanel.IsEnabled = !locked;
        EntriesGrid.IsEnabled = !locked;
        ExportButton.IsEnabled = !locked;
        ClearButton.IsEnabled = !locked;

        if (locked)
        {
            EntriesGrid.ItemsSource = null;
            CountTextBlock.Text = "Введите пароль для просмотра записей.";
            UnlockPasswordBox.Focus();
            return;
        }

        PasswordStatusTextBlock.Text = _diaryService.HasPassword
            ? "Пароль установлен (шифрование AES-256-GCM включено)."
            : "Пароль не установлен.";
        LockButton.IsEnabled = _diaryService.HasPassword;
        RefreshEntries();
    }

    private void RefreshEntries()
    {
        if (_diaryService.IsLocked)
        {
            EntriesGrid.ItemsSource = null;
            return;
        }

        var query = string.IsNullOrWhiteSpace(SearchTextBox.Text) ? null : SearchTextBox.Text.Trim();
        DateOnly? date = DateFilterPicker.SelectedDate.HasValue
            ? DateOnly.FromDateTime(DateFilterPicker.SelectedDate.Value)
            : null;
        var processName = string.IsNullOrWhiteSpace(ProcessFilterTextBox.Text) ? null : ProcessFilterTextBox.Text.Trim();

        var items = _diaryService.Search(query, date, processName)
            .OrderByDescending(e => e.Timestamp)
            .ToList();

        EntriesGrid.ItemsSource = items;
        CountTextBlock.Text = $"Записей: {items.Count}";
    }

    private void TryUnlock()
    {
        var password = UnlockPasswordBox.Password;
        if (_diaryService.Unlock(password))
        {
            UnlockPasswordBox.Clear();
            UnlockErrorTextBlock.Text = string.Empty;
            UpdateUiState();
        }
        else
        {
            UnlockErrorTextBlock.Text = "Неверный пароль.";
            UnlockPasswordBox.SelectAll();
            UnlockPasswordBox.Focus();
        }
    }

    private void OnUnlockClick(object sender, RoutedEventArgs e) => TryUnlock();

    private void OnUnlockPasswordKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            TryUnlock();
            e.Handled = true;
        }
    }

    private void OnToggleChangePasswordClick(object sender, RoutedEventArgs e)
    {
        ChangePasswordForm.Visibility = ChangePasswordForm.Visibility == Visibility.Visible
            ? Visibility.Collapsed
            : Visibility.Visible;
        if (ChangePasswordForm.Visibility == Visibility.Visible)
        {
            NewPasswordBox.Focus();
        }
    }

    private void OnApplyPasswordClick(object sender, RoutedEventArgs e)
    {
        var newPass = NewPasswordBox.Password;
        var confirmPass = ConfirmPasswordBox.Password;
        if (newPass != confirmPass)
        {
            System.Windows.MessageBox.Show(
                this,
                "Пароли не совпадают.",
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        _diaryService.SetPassword(string.IsNullOrEmpty(newPass) ? null : newPass);
        NewPasswordBox.Clear();
        ConfirmPasswordBox.Clear();
        ChangePasswordForm.Visibility = Visibility.Collapsed;
        UpdateUiState();
    }

    private void OnCancelPasswordClick(object sender, RoutedEventArgs e)
    {
        NewPasswordBox.Clear();
        ConfirmPasswordBox.Clear();
        ChangePasswordForm.Visibility = Visibility.Collapsed;
    }

    private void OnLockClick(object sender, RoutedEventArgs e)
    {
        _diaryService.Lock();
        ChangePasswordForm.Visibility = Visibility.Collapsed;
        UpdateUiState();
    }

    private void OnFilterChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) => RefreshEntries();

    private void OnDateFilterChanged(object? sender, System.Windows.Controls.SelectionChangedEventArgs e) => RefreshEntries();

    private void OnRefreshClick(object sender, RoutedEventArgs e) => RefreshEntries();

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        if (_diaryService.IsLocked)
        {
            return;
        }

        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Экспорт дневника в TXT",
            Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*",
            FileName = $"keymixer-diary-{DateTime.Now:yyyy-MM-dd}.txt"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var text = _diaryService.ExportAsText();
        File.WriteAllText(dialog.FileName, text, Encoding.UTF8);
        System.Windows.MessageBox.Show(
            this,
            "Дневник экспортирован.",
            "KeyMixer",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        if (_diaryService.IsLocked)
        {
            return;
        }

        var confirm = System.Windows.MessageBox.Show(
            this,
            "Очистить все записи дневника? Это действие необратимо.",
            "Подтверждение",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        _diaryService.Clear();
        RefreshEntries();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
