using System.Windows;
using System.Windows.Input;

namespace KeyMixer;

/// <summary>Окно выбора фрагмента из истории буфера обмена.</summary>
public partial class ClipboardWindow : Window
{
    /// <summary>Срабатывает при выборе текста (двойной клик, Enter или кнопка «Вставить»).</summary>
    public event Action<string>? ItemChosen;

    private readonly IReadOnlyList<string> _entries;

    public ClipboardWindow(IReadOnlyList<string> entries)
    {
        _entries = entries;
        InitializeComponent();
        HistoryList.ItemsSource = entries;
        if (entries.Count > 0)
            HistoryList.SelectedIndex = 0;
    }

    private void HistoryList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        ChooseSelectedItem();
    }

    private void HistoryList_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            ChooseSelectedItem();
    }

    private void Insert_Click(object sender, RoutedEventArgs e)
    {
        ChooseSelectedItem();
    }

    private void ChooseSelectedItem()
    {
        if (HistoryList.SelectedItem is string text)
        {
            ItemChosen?.Invoke(text);
            Close();
        }
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        // Очистка выполняется через App.ClearClipboardHistory, но окно просто закрывается,
        // чтобы не менять поведение списка на лету.
        Close();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
