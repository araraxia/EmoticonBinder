using System.Windows;
using System.Windows.Input;
using EmoticonBinder.App.Settings;

namespace EmoticonBinder.App;

public partial class SettingsWindow : Window
{
    private sealed record ModifierOption(string Label, ModifierKeys Value);

    private sealed record KeyOption(string Label, Key Value);

    private static readonly List<ModifierOption> ModifierOptions =
    [
        new("Ctrl+Alt", ModifierKeys.Control | ModifierKeys.Alt),
        new("Ctrl+Shift", ModifierKeys.Control | ModifierKeys.Shift),
        new("Alt+Shift", ModifierKeys.Alt | ModifierKeys.Shift),
        new("Ctrl+Alt+Shift", ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift),
        new("Win+Alt", ModifierKeys.Windows | ModifierKeys.Alt),
        new("Win+Shift", ModifierKeys.Windows | ModifierKeys.Shift),
        new("Ctrl+Alt+Win", ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows),
    ];

    private static readonly List<KeyOption> KeyOptions = BuildKeyOptions();

    /// <summary>Set to the new settings when Save is clicked; check DialogResult to know if it was.</summary>
    public AppSettings? Result { get; private set; }

    public SettingsWindow(AppSettings current)
    {
        InitializeComponent();

        ModifierCombo.ItemsSource = ModifierOptions;
        ModifierCombo.DisplayMemberPath = nameof(ModifierOption.Label);
        KeyCombo.ItemsSource = KeyOptions;
        KeyCombo.DisplayMemberPath = nameof(KeyOption.Label);

        var modifierIndex = ModifierOptions.FindIndex(o => o.Value == current.HotkeyModifiers);
        ModifierCombo.SelectedIndex = modifierIndex >= 0 ? modifierIndex : 0;

        var keyIndex = KeyOptions.FindIndex(o => o.Value == current.HotkeyKey);
        KeyCombo.SelectedIndex = keyIndex >= 0 ? keyIndex : 0;

        DataDirectoryBox.Text = current.DataDirectory;
        AutostartCheckBox.IsChecked = current.LaunchOnStartup;
    }

    private static List<KeyOption> BuildKeyOptions()
    {
        var options = new List<KeyOption>();
        for (var k = Key.A; k <= Key.Z; k++)
        {
            options.Add(new KeyOption(k.ToString(), k));
        }

        for (var k = Key.D0; k <= Key.D9; k++)
        {
            options.Add(new KeyOption(k.ToString()[1..], k));
        }

        for (var k = Key.F1; k <= Key.F12; k++)
        {
            options.Add(new KeyOption(k.ToString(), k));
        }

        return options;
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            InitialDirectory = DataDirectoryBox.Text,
        };

        if (dialog.ShowDialog(this) == true)
        {
            DataDirectoryBox.Text = dialog.FolderName;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var modifier = (ModifierOption)ModifierCombo.SelectedItem;
        var key = (KeyOption)KeyCombo.SelectedItem;

        Result = new AppSettings
        {
            HotkeyModifiers = modifier.Value,
            HotkeyKey = key.Value,
            DataDirectory = DataDirectoryBox.Text,
            LaunchOnStartup = AutostartCheckBox.IsChecked ?? false,
        };

        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
