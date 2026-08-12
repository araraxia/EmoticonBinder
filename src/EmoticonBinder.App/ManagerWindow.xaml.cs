using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EmoticonBinder.Core.Import;
using EmoticonBinder.Core.Models;
using EmoticonBinder.Core.Storage;

namespace EmoticonBinder.App;

public partial class ManagerWindow : Window
{
    private static readonly JsonSerializerOptions ExportSerializerOptions = new() { WriteIndented = true };

    private readonly IEmoticonRepository _repository;
    private readonly ObservableCollection<EmoticonRow> _rows;

    public ManagerWindow(IEmoticonRepository repository)
    {
        _repository = repository;
        InitializeComponent();

        _rows = new ObservableCollection<EmoticonRow>(_repository.GetAll().Select(EmoticonRow.FromEmoticon));
        Grid.ItemsSource = _rows;
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var emoticon = new Emoticon { Text = "New emoticon", SortOrder = _rows.Count };
        _repository.Add(emoticon);
        _rows.Add(EmoticonRow.FromEmoticon(emoticon));
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e) => DeleteSelectedRow();

    private void Grid_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // DataGrid's own CanUserDeleteRows is turned off in XAML specifically so the
        // Delete key can't silently remove a row (no confirmation, no repository call —
        // it'd vanish from the grid but never actually leave the JSON file). Route it
        // through the same confirmed path as the button instead. Bail out while a cell's
        // TextBox is actually being edited so deleting a character still works normally.
        if (e.Key != Key.Delete || e.OriginalSource is TextBox)
        {
            return;
        }

        DeleteSelectedRow();
        e.Handled = true;
    }

    private void DeleteSelectedRow()
    {
        if (Grid.SelectedItem is not EmoticonRow row)
        {
            return;
        }

        var confirmed = System.Windows.MessageBox.Show(
            $"Delete \"{row.Text}\"? This can't be undone.",
            "EmoticonBinder",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);

        if (confirmed != MessageBoxResult.Yes)
        {
            return;
        }

        _repository.Delete(row.Id);
        _rows.Remove(row);
    }

    private void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new BulkImportWindow { Owner = this };
        if (window.ShowDialog() != true || window.Result is null || window.Result.Count == 0)
        {
            return;
        }

        var nextSortOrder = _rows.Count == 0 ? 0 : _rows.Max(r => r.SortOrder) + 1;
        foreach (var text in window.Result)
        {
            var emoticon = new Emoticon { Text = text, SortOrder = nextSortOrder++ };
            _repository.Add(emoticon);
            _rows.Add(EmoticonRow.FromEmoticon(emoticon));
        }
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
            FileName = "emoticons-export.json",
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var emoticons = _rows.Select(r => r.ToEmoticon()).OrderBy(e => e.SortOrder).ToList();
        var json = JsonSerializer.Serialize(emoticons, ExportSerializerOptions);
        File.WriteAllText(dialog.FileName, json);

        StatusText.Text = $"Exported {emoticons.Count} emoticon(s) to {Path.GetFileName(dialog.FileName)}.";
    }

    private void ImportFileButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        List<Emoticon>? imported;
        try
        {
            var json = File.ReadAllText(dialog.FileName);
            imported = JsonSerializer.Deserialize<List<Emoticon>>(json);
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            System.Windows.MessageBox.Show(
                $"Couldn't read that file as emoticon data: {ex.Message}",
                "EmoticonBinder",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        if (imported is null || imported.Count == 0)
        {
            StatusText.Text = "No emoticons found in that file.";
            return;
        }

        var result = EmoticonImporter.Merge(_repository, imported);

        // The repository now has the merged set, but the grid's own collection needs
        // to catch up — cheapest correct way is to just re-read it from the repository.
        _rows.Clear();
        foreach (var row in _repository.GetAll().Select(EmoticonRow.FromEmoticon))
        {
            _rows.Add(row);
        }

        StatusText.Text = $"Imported {result.Added} new emoticon(s), skipped {result.Skipped} already in your library.";
    }

    private void MoveUpButton_Click(object sender, RoutedEventArgs e) => MoveSelected(-1);

    private void MoveDownButton_Click(object sender, RoutedEventArgs e) => MoveSelected(1);

    private void MoveSelected(int direction)
    {
        if (Grid.SelectedItem is not EmoticonRow row)
        {
            return;
        }

        var index = _rows.IndexOf(row);
        var targetIndex = index + direction;
        if (targetIndex < 0 || targetIndex >= _rows.Count)
        {
            return;
        }

        var neighbor = _rows[targetIndex];
        (row.SortOrder, neighbor.SortOrder) = (neighbor.SortOrder, row.SortOrder);
        _repository.Update(row.ToEmoticon());
        _repository.Update(neighbor.ToEmoticon());

        _rows.Move(index, targetIndex);
        Grid.SelectedItem = row;

        // EmoticonRow doesn't raise property-change notifications, so the swapped
        // SortOrder values won't repaint on their own without this.
        Grid.Items.Refresh();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        // Row edits already auto-save on RowEditEnding, but that only fires once
        // you leave the row — commit whatever's still mid-edit first so Save
        // always flushes the grid's current state, not just what's already left.
        Grid.CommitEdit(DataGridEditingUnit.Cell, true);
        Grid.CommitEdit(DataGridEditingUnit.Row, true);

        foreach (var row in _rows)
        {
            _repository.Update(row.ToEmoticon());
        }

        StatusText.Text = $"Saved {_rows.Count} emoticon(s).";
    }

    private void Grid_RowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
    {
        if (e.Row.Item is not EmoticonRow row)
        {
            return;
        }

        // Edited bindings commit to the row object after this handler returns,
        // so persist on the next dispatcher pass rather than reading stale values here.
        Dispatcher.BeginInvoke(() => _repository.Update(row.ToEmoticon()));
    }
}
