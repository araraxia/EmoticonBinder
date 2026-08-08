using System.Windows;
using System.Windows.Input;
using EmoticonBinder.Core.Models;
using EmoticonBinder.Core.Search;
using EmoticonBinder.Core.Storage;

namespace EmoticonBinder.App;

/// <summary>
/// The hotkey/tray-accessible picker. Search-by-text and Escape-to-close are
/// wired up; tag cycling (Tab/Shift+Tab/Space), arrow-key navigation, and
/// paste-into-prior-app/macro-type-on-Enter are not implemented yet — Enter
/// and Shift+Enter currently just copy to the clipboard and close.
/// </summary>
public partial class PickerWindow : Window
{
    private readonly IEmoticonRepository _repository;

    public PickerWindow(IEmoticonRepository repository)
    {
        _repository = repository;
        InitializeComponent();
    }

    public void ShowAtCursor()
    {
        NativeMethods.GetCursorPos(out var cursor);
        Left = cursor.X;
        Top = cursor.Y;

        RefreshResults();
        SearchBox.Clear();
        Show();
        Activate();
        Keyboard.Focus(SearchBox);
    }

    private void RefreshResults()
    {
        IEnumerable<Emoticon> results = _repository.GetAll();
        results = EmoticonSearch.SearchByText(results, SearchBox.Text);
        EmoticonList.ItemsSource = results.ToList();
        if (EmoticonList.Items.Count > 0)
        {
            EmoticonList.SelectedIndex = 0;
        }
    }

    private void SearchBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) =>
        RefreshResults();

    private void Window_Deactivated(object sender, EventArgs e) => Hide();

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                Hide();
                e.Handled = true;
                break;

            case Key.Enter:
                CopySelectedToClipboard();
                Hide();
                e.Handled = true;
                break;

            case Key.C when Keyboard.Modifiers == ModifierKeys.Control:
                CopySelectedToClipboard();
                StatusText.Text = "Copied to clipboard.";
                e.Handled = true;
                break;
        }
    }

    private void CopySelectedToClipboard()
    {
        if (EmoticonList.SelectedItem is Emoticon selected)
        {
            System.Windows.Clipboard.SetText(selected.Text);
        }
    }
}
