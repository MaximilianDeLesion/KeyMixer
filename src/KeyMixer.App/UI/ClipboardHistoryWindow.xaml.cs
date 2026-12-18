using System.Windows;
using System.Windows.Input;
using KeyMixer.Core.Clipboard;

namespace KeyMixer.App.UI;

public partial class ClipboardHistoryWindow : Window
{
    private readonly ClipboardHistoryManager _historyManager;
    private readonly Action<string> _onPasteRequested;
    private List<ClipboardItemView> _allItems = [];

    public ClipboardHistoryWindow(ClipboardHistoryManager historyManager, Action<string> onPasteRequested)
    {
        _historyManager = historyManager ?? throw new ArgumentNullException(nameof(historyManager));
        _onPasteRequested = onPasteRequested ?? throw new ArgumentNullException(nameof(onPasteRequested));

        InitializeComponent();
        RefreshList();
        Loaded += (_, _) => SearchTextBox.Focus();
    }

    public void RefreshList()
    {
        _allItems = _historyManager.GetItems()
            .Select(item => new ClipboardItemView(item.Text, item.CopiedAt))
            .ToList();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var query = SearchTextBox.Text?.Trim();
        IEnumerable<ClipboardItemView> filtered = _allItems;
        if (!string.IsNullOrEmpty(query))
        {
            filtered = filtered.Where(i => i.Text.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        var list = filtered.ToList();
        HistoryListView.ItemsSource = list;
        if (list.Count > 0 && HistoryListView.SelectedIndex < 0)
        {
            HistoryListView.SelectedIndex = 0;
        }
    }

    private void PasteSelected()
    {
        if (HistoryListView.SelectedItem is not ClipboardItemView selected)
        {
            return;
        }

        Close();
        _onPasteRequested(selected.Text);
    }

    private void OnSearchTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) => ApplyFilter();

    private void OnHistoryDoubleClick(object sender, MouseButtonEventArgs e) => PasteSelected();

    private void OnWindowPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            PasteSelected();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }

    private void OnPasteClick(object sender, RoutedEventArgs e) => PasteSelected();

    private void OnCopyClick(object sender, RoutedEventArgs e)
    {
        if (HistoryListView.SelectedItem is not ClipboardItemView selected)
        {
            return;
        }

        _historyManager.BeginInternalOperation();
        try
        {
            System.Windows.Clipboard.SetText(selected.Text);
        }
        finally
        {
            _historyManager.EndInternalOperation();
        }
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        var confirm = System.Windows.MessageBox.Show(
            this,
            "Очистить всю историю буфера обмена?",
            "Подтверждение",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        _historyManager.Clear();
        RefreshList();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private sealed class ClipboardItemView
    {
        public ClipboardItemView(string text, DateTime copiedAt)
        {
            Text = text;
            CopiedAt = copiedAt;
            FormattedTime = copiedAt.ToString("dd.MM HH:mm:ss");
            Preview = BuildPreview(text);
        }

        public string Text { get; }
        public DateTime CopiedAt { get; }
        public string FormattedTime { get; }
        public string Preview { get; }

        private static string BuildPreview(string text)
        {
            var singleLine = text.Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ").Trim();
            return singleLine.Length <= 140 ? singleLine : singleLine[..140] + "…";
        }
    }
}
