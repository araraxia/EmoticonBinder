using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using EmoticonBinder.App.Settings;
using EmoticonBinder.Core.Import;
using EmoticonBinder.Core.Models;
using EmoticonBinder.Core.Storage;
using Hardcodet.Wpf.TaskbarNotification;
using NHotkey;
using NHotkey.Wpf;

namespace EmoticonBinder.App;

public partial class App : Application
{
    private const string ToggleHotkeyName = "EmoticonBinder.TogglePicker";

    private readonly SettingsService _settingsService = new();

    // Held for the process lifetime to keep a second launch from opening its own
    // JsonEmoticonRepository over the same file (duplicate tray icons, and two
    // in-memory copies that can clobber each other's writes on save).
    private Mutex? _instanceMutex;

    private TaskbarIcon? _trayIcon;
    private IEmoticonRepository? _repository;
    private PickerWindow? _pickerWindow;
    private AppSettings _settings = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceMutex = new Mutex(initiallyOwned: true, "EmoticonBinder.SingleInstance", out var createdNew);
        if (!createdNew)
        {
            System.Windows.MessageBox.Show(
                "EmoticonBinder is already running. Check the system tray icon.",
                "EmoticonBinder",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
            return;
        }

        _settings = LoadOrInitializeSettings();
        _repository = new JsonEmoticonRepository(_settings.DataDirectory);

        if (e.Args.Contains("--manage"))
        {
            // Launched as a standalone management entry point (script/shortcut),
            // as opposed to the "Manage Emoticons" tray/picker menu item.
            ShutdownMode = ShutdownMode.OnLastWindowClose;
            new ManagerWindow(_repository).Show();
            return;
        }

        AutostartManager.SetEnabled(_settings.LaunchOnStartup);
        CheckForNewSeedEmoticons();

        _pickerWindow = new PickerWindow(_repository);
        SetupTrayIcon();

        if (!RegisterGlobalHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey))
        {
            System.Windows.MessageBox.Show(
                $"The hotkey {FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey)} is already in use by " +
                "another application. EmoticonBinder will run without a global hotkey — pick a different one from " +
                "the tray icon's Settings.",
                "EmoticonBinder",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private AppSettings LoadOrInitializeSettings()
    {
        var settings = _settingsService.Load();
        if (string.IsNullOrWhiteSpace(settings.DataDirectory))
        {
            settings.DataDirectory = ResolveDefaultDataDirectory();
            _settingsService.Save(settings);
        }

        return settings;
    }

    // Every install/update drops the version's curated set next to the exe (see
    // packaging/EmoticonBinder.iss) separately from the one-time %AppData% seed used
    // only for brand-new installs. On each app-version change, diff it against the
    // user's actual library by Text and offer to bring in anything new — but only
    // once per version, so declining doesn't nag on every subsequent launch.
    private void CheckForNewSeedEmoticons()
    {
        var seedPath = Path.Combine(AppContext.BaseDirectory, "seed-emoticons.json");
        if (!File.Exists(seedPath))
        {
            return;
        }

        var currentVersion = GetAppVersion();
        if (string.Equals(_settings.LastSeedPromptVersion, currentVersion, StringComparison.Ordinal))
        {
            return;
        }

        List<Emoticon>? seedEmoticons;
        try
        {
            seedEmoticons = JsonSerializer.Deserialize<List<Emoticon>>(File.ReadAllText(seedPath));
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            return;
        }

        if (seedEmoticons is null || seedEmoticons.Count == 0)
        {
            return;
        }

        var newEmoticons = EmoticonImporter.FindNew(_repository!, seedEmoticons);

        _settings.LastSeedPromptVersion = currentVersion;
        _settingsService.Save(_settings);

        if (newEmoticons.Count == 0)
        {
            return;
        }

        var result = System.Windows.MessageBox.Show(
            $"This update adds {newEmoticons.Count} new emoticon(s). Import them into your library?",
            "EmoticonBinder",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        var imported = EmoticonImporter.Merge(_repository!, newEmoticons);
        System.Windows.MessageBox.Show(
            $"Imported {imported.Added} new emoticon(s).",
            "EmoticonBinder",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private static string GetAppVersion() =>
        Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.0.0.0";

    private void SetupTrayIcon()
    {
        _trayIcon = (TaskbarIcon)FindResource("TrayIcon");
        _trayIcon.Icon = LoadTrayIcon();

        var contextMenu = new System.Windows.Controls.ContextMenu();

        var showItem = new System.Windows.Controls.MenuItem { Header = "Show Picker" };
        showItem.Click += (_, _) => ShowPicker();
        contextMenu.Items.Add(showItem);

        var manageItem = new System.Windows.Controls.MenuItem { Header = "Manage Emoticons..." };
        manageItem.Click += (_, _) => OpenManager();
        contextMenu.Items.Add(manageItem);

        var settingsItem = new System.Windows.Controls.MenuItem { Header = "Settings..." };
        settingsItem.Click += (_, _) => OpenSettings();
        contextMenu.Items.Add(settingsItem);

        contextMenu.Items.Add(new System.Windows.Controls.Separator());

        var exitItem = new System.Windows.Controls.MenuItem { Header = "Exit" };
        exitItem.Click += (_, _) => Shutdown();
        contextMenu.Items.Add(exitItem);

        _trayIcon.ContextMenu = contextMenu;
        _trayIcon.TrayLeftMouseUp += (_, _) => ShowPicker();
    }

    private static Icon LoadTrayIcon()
    {
        var streamInfo = GetResourceStream(new Uri("pack://application:,,,/Resources/tray.ico"));
        return new Icon(streamInfo!.Stream);
    }

    private bool RegisterGlobalHotkey(ModifierKeys modifiers, Key key)
    {
        try
        {
            HotkeyManager.Current.AddOrReplace(ToggleHotkeyName, key, modifiers, OnToggleHotkeyPressed);
            return true;
        }
        catch (HotkeyAlreadyRegisteredException)
        {
            return false;
        }
    }

    private static string FormatHotkey(ModifierKeys modifiers, Key key)
    {
        var parts = new List<string>();
        if (modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        parts.Add(key.ToString());
        return string.Join("+", parts);
    }

    private void OnToggleHotkeyPressed(object? sender, HotkeyEventArgs e)
    {
        ShowPicker();
        e.Handled = true;
    }

    private void ShowPicker()
    {
        _pickerWindow ??= new PickerWindow(_repository!);
        _pickerWindow.ShowCentered();
    }

    private void OpenManager()
    {
        new ManagerWindow(_repository!).Show();
    }

    private void OpenSettings()
    {
        var window = new SettingsWindow(_settings);
        if (window.ShowDialog() != true || window.Result is null)
        {
            return;
        }

        var previousSettings = _settings;
        var newSettings = window.Result;

        if (string.IsNullOrWhiteSpace(newSettings.DataDirectory))
        {
            newSettings.DataDirectory = previousSettings.DataDirectory;
        }

        _settings = newSettings;

        AutostartManager.SetEnabled(_settings.LaunchOnStartup);

        if (!RegisterGlobalHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey))
        {
            System.Windows.MessageBox.Show(
                $"The hotkey {FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey)} is already in use by " +
                $"another application. Keeping the previous hotkey " +
                $"({FormatHotkey(previousSettings.HotkeyModifiers, previousSettings.HotkeyKey)}).",
                "EmoticonBinder",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            _settings.HotkeyModifiers = previousSettings.HotkeyModifiers;
            _settings.HotkeyKey = previousSettings.HotkeyKey;
            RegisterGlobalHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey);
        }

        _settingsService.Save(_settings);

        if (!string.Equals(previousSettings.DataDirectory, _settings.DataDirectory, StringComparison.OrdinalIgnoreCase))
        {
            System.Windows.MessageBox.Show(
                "The emoticon data directory has changed. Restart EmoticonBinder for this to take effect.",
                "EmoticonBinder",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    private static string ResolveDefaultDataDirectory()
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
