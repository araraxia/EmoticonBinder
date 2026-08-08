using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using EmoticonBinder.Core.Models;
using EmoticonBinder.Core.Storage;

namespace EmoticonBinder.App;

public partial class ManagerWindow : Window
{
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

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not EmoticonRow row)
        {
            return;
        }

        _repository.Delete(row.Id);
        _rows.Remove(row);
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
