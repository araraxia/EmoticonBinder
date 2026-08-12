using System.Windows;

namespace EmoticonBinder.App;

public partial class BulkImportWindow : Window
{
    public IReadOnlyList<string>? Result { get; private set; }

    public BulkImportWindow()
    {
        InitializeComponent();
    }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        Result = LinesBox.Text
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .ToList();

        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
