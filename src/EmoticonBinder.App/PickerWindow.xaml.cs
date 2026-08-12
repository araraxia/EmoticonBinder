using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using EmoticonBinder.Core.Models;
using EmoticonBinder.Core.Search;
using EmoticonBinder.Core.Storage;

namespace EmoticonBinder.App;

/// <summary>
/// The hotkey/tray-accessible picker.
///
/// Tags are mouse-only: clicking a tag toggles it as the active filter.
/// Keyboard input is all about the emoticon list and the search box — Up/Down
/// navigate the emoticon list, typing filters by text, and an active tag
/// filter combines (AND) with search text rather than one replacing the
/// other, so clicking a tag while search text is present narrows further.
/// </summary>
public partial class PickerWindow : Window
{
    private const string DefaultStatusHint =
        "Enter: paste | Shift+Enter: macro paste | Ctrl+C / dbl-click: copy | Click tags to filter | Esc: close";

    /// <summary>Mutable/INotifyPropertyChanged so toggling a tag doesn't require rebuilding the list.</summary>
    private sealed class TagChip(string name) : INotifyPropertyChanged
    {
        public string Name { get; } = name;

        private bool _isActive;
        public bool IsActive
        {
            get => _isActive;
            set
            {
                if (_isActive != value)
                {
                    _isActive = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private readonly IEmoticonRepository _repository;

    private List<Emoticon> _allEmoticons = [];
    private List<TagChip> _tagChips = [];
    private string? _activeTagFilter;
    private nint _previousForegroundWindow;

    public PickerWindow(IEmoticonRepository repository)
    {
        _repository = repository;
        InitializeComponent();
    }

    public void ShowCentered()
    {
        _previousForegroundWindow = NativeMethods.GetForegroundWindow();

        PositionOnCurrentScreen();

        _allEmoticons = _repository.GetAll().ToList();
        _tagChips = EmoticonSearch.DistinctTags(_allEmoticons).Select(tag => new TagChip(tag)).ToList();
        TagList.ItemsSource = _tagChips;
        _activeTagFilter = null;
        StatusText.Text = DefaultStatusHint;

        SearchBox.Clear();
        RefreshResults();

        Show();
        Activate();
        Keyboard.Focus(SearchBox);
    }

    /// <summary>
    /// Centers the window on whichever monitor currently has the cursor
    /// (used only to pick a monitor for multi-monitor setups, not as a
    /// position), converting its physical-pixel work area into WPF's
    /// device-independent units via that monitor's own DPI.
    /// </summary>
    private void PositionOnCurrentScreen()
    {
        NativeMethods.GetCursorPos(out var cursor);
        var (scaleX, scaleY) = NativeMethods.GetDpiScaleForPoint(cursor);
        var workArea = NativeMethods.GetWorkAreaForPoint(cursor);

        double workLeft, workTop, workWidth, workHeight;
        if (workArea is { } rect)
        {
            workLeft = rect.Left / scaleX;
            workTop = rect.Top / scaleY;
            workWidth = (rect.Right - rect.Left) / scaleX;
            workHeight = (rect.Bottom - rect.Top) / scaleY;
        }
        else
        {
            workLeft = SystemParameters.WorkArea.Left;
            workTop = SystemParameters.WorkArea.Top;
            workWidth = SystemParameters.WorkArea.Width;
            workHeight = SystemParameters.WorkArea.Height;
        }

        Left = workLeft + (workWidth - Width) / 2;
        Top = workTop + (workHeight - Height) / 2;
    }

    private void RefreshResults()
    {
        IEnumerable<Emoticon> results = _allEmoticons;

        if (_activeTagFilter is not null)
        {
            results = EmoticonSearch.FilterByTags(results, [_activeTagFilter]);
        }

        var searchText = SearchBox.Text;
        var searchActive = !string.IsNullOrWhiteSpace(searchText);
        if (searchActive)
        {
            results = EmoticonSearch.SearchByText(results, searchText);
        }

        var anyFilterActive = searchActive || _activeTagFilter is not null;
        var list = EmoticonSearch.OrderForPicker(results, anyFilterActive).ToList();

        var previousSelectedId = (EmoticonList.SelectedItem as Emoticon)?.Id;
        EmoticonList.ItemsSource = list;

        var indexToSelect = previousSelectedId is null ? -1 : list.FindIndex(e => e.Id == previousSelectedId);
        EmoticonList.SelectedIndex = indexToSelect >= 0 ? indexToSelect : (list.Count > 0 ? 0 : -1);
    }

    private void ToggleTagFilter(string tag)
    {
        _activeTagFilter = string.Equals(tag, _activeTagFilter, StringComparison.OrdinalIgnoreCase) ? null : tag;

        foreach (var chip in _tagChips)
        {
            chip.IsActive = string.Equals(chip.Name, _activeTagFilter, StringComparison.OrdinalIgnoreCase);
        }

        RefreshResults();
    }

    private void MoveEmoticonSelection(int delta)
    {
        var count = EmoticonList.Items.Count;
        if (count == 0)
        {
            return;
        }

        var current = EmoticonList.SelectedIndex;
        var next = ((current + delta) % count + count) % count;
        EmoticonList.SelectedIndex = next;
        EmoticonList.ScrollIntoView(EmoticonList.SelectedItem);
    }

    private void SearchBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) =>
        RefreshResults();

    private void Window_Deactivated(object sender, EventArgs e) => Hide();

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                Hide();
                e.Handled = true;
                break;

            case Key.Enter when Keyboard.Modifiers == ModifierKeys.Shift:
                e.Handled = true;
                _ = CommitSelectionAsync(typeAsMacro: true);
                break;

            case Key.Enter:
                e.Handled = true;
                _ = CommitSelectionAsync(typeAsMacro: false);
                break;

            case Key.C when Keyboard.Modifiers == ModifierKeys.Control:
                CopySelectedToClipboard();
                e.Handled = true;
                break;

            case Key.Down:
                MoveEmoticonSelection(1);
                e.Handled = true;
                break;

            case Key.Up:
                MoveEmoticonSelection(-1);
                e.Handled = true;
                break;
        }
    }

    private void EmoticonList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        CopySelectedToClipboard();
        Hide();
    }

    private void TagChip_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: TagChip chip })
        {
            return;
        }

        ToggleTagFilter(chip.Name);
        Keyboard.Focus(SearchBox);
        e.Handled = true;
    }

    private void CopySelectedToClipboard()
    {
        if (EmoticonList.SelectedItem is not Emoticon selected)
        {
            return;
        }

        System.Windows.Clipboard.SetText(selected.Text);
        StatusText.Text = "Copied to clipboard.";
    }

    private async Task CommitSelectionAsync(bool typeAsMacro)
    {
        if (EmoticonList.SelectedItem is not Emoticon selected)
        {
            Hide();
            return;
        }

        var text = selected.Text;
        var targetWindow = _previousForegroundWindow;
        Hide();

        using var clipboardGuard = ClipboardGuard.SetTextTemporarily(text);

        if (targetWindow != nint.Zero)
        {
            NativeMethods.SetForegroundWindow(targetWindow);
        }

        await Task.Delay(60);

        if (typeAsMacro)
        {
            KeyboardSimulator.TypeText(text);
        }
        else
        {
            KeyboardSimulator.SendPaste();
        }

        // Give the target app time to read the clipboard/process the
        // keystrokes before we put the user's previous clipboard back.
        await Task.Delay(150);
    }
}
