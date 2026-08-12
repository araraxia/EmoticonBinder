using System.Windows.Input;

namespace EmoticonBinder.App.Settings;

public sealed class AppSettings
{
    public ModifierKeys HotkeyModifiers { get; set; } = ModifierKeys.Control | ModifierKeys.Alt;
    public Key HotkeyKey { get; set; } = Key.E;

    /// <summary>Empty means "not yet resolved" — App resolves and persists a default on first run.</summary>
    public string DataDirectory { get; set; } = string.Empty;

    public bool LaunchOnStartup { get; set; } = true;

    /// <summary>
    /// App version (from the assembly) that last showed the "this update adds new
    /// emoticons, import them?" prompt. Null/empty means it's never been shown.
    /// </summary>
    public string? LastSeedPromptVersion { get; set; }
}
