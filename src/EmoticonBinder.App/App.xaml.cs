using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Input;
using EmoticonBinder.Core.Storage;
using Hardcodet.Wpf.TaskbarNotification;
using NHotkey;
using NHotkey.Wpf;

namespace EmoticonBinder.App;

public partial class App : Application
{
    private const string ToggleHotkeyName = "EmoticonBinder.TogglePicker";

    private TaskbarIcon? _trayIcon;
    private IEmoticonRepository? _repository;
    private PickerWindow? _pickerWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _repository = new JsonEmoticonRepository(GetDataDirectory());

        if (e.Args.Contains("--manage"))
        {
            // Launched as a standalone management entry point (script/shortcut),
            // as opposed to the "Manage Emoticons" tray/picker menu item.
            ShutdownMode = ShutdownMode.OnLastWindowClose;
            new ManagerWindow(_repository).Show();
            return;
        }

        _pickerWindow = new PickerWindow(_repository);
        SetupTrayIcon();
        RegisterGlobalHotkey();
    }

    private void SetupTrayIcon()
    {
        _trayIcon = (TaskbarIcon)FindResource("TrayIcon");
        _trayIcon.Icon = SystemIcons.Application;

        var contextMenu = new System.Windows.Controls.ContextMenu();

        var showItem = new System.Windows.Controls.MenuItem { Header = "Show Picker" };
        showItem.Click += (_, _) => ShowPicker();
        contextMenu.Items.Add(showItem);

        var manageItem = new System.Windows.Controls.MenuItem { Header = "Manage Emoticons..." };
        manageItem.Click += (_, _) => OpenManager();
        contextMenu.Items.Add(manageItem);

        contextMenu.Items.Add(new System.Windows.Controls.Separator());

        var exitItem = new System.Windows.Controls.MenuItem { Header = "Exit" };
        exitItem.Click += (_, _) => Shutdown();
        contextMenu.Items.Add(exitItem);

        _trayIcon.ContextMenu = contextMenu;
        _trayIcon.TrayLeftMouseUp += (_, _) => ShowPicker();
    }

    private void RegisterGlobalHotkey()
    {
        // Ctrl+Alt+E by default; Windows reserves Win+. for the built-in emoji
        // picker, so we avoid colliding with that. Make this configurable later.
        HotkeyManager.Current.AddOrReplace(
            ToggleHotkeyName,
            Key.E,
            ModifierKeys.Control | ModifierKeys.Alt,
            OnToggleHotkeyPressed);
    }

    private void OnToggleHotkeyPressed(object? sender, HotkeyEventArgs e)
    {
        ShowPicker();
        e.Handled = true;
    }

    private void ShowPicker()
    {
        _pickerWindow ??= new PickerWindow(_repository!);
        _pickerWindow.ShowAtCursor();
    }

    private void OpenManager()
    {
        new ManagerWindow(_repository!).Show();
    }

    private static string GetDataDirectory()
    {
        var configured = Environment.GetEnvironmentVariable("EMOTICONBINDER_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        // Emoticon data lives in <repo>/data so it travels with the project during
        // development. Fall back to %AppData% for a standalone/published build that
        // isn't running from inside the repo.
        var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
        if (repoRoot is not null)
        {
            return Path.Combine(repoRoot, "data", "emoticons");
        }

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "EmoticonBinder");
    }

    private static string? FindRepoRoot(string startDirectory)
    {
        for (var dir = new DirectoryInfo(startDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "EmoticonBinder.slnx")))
            {
                return dir.FullName;
            }
        }

        return null;
    }
}
