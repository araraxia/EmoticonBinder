namespace EmoticonBinder.App;

/// <summary>
/// Saves whatever's on the clipboard, sets it to a given string, and restores
/// the original contents afterward. Clipboard access can transiently fail if
/// another process holds it open, so failures here are swallowed — losing the
/// user's previous clipboard contents is a minor annoyance, not worth crashing over.
/// </summary>
internal static class ClipboardGuard
{
    public static IDisposable SetTextTemporarily(string text)
    {
        System.Windows.IDataObject? previous = null;
        try
        {
            previous = System.Windows.Clipboard.GetDataObject();
            System.Windows.Clipboard.SetText(text);
        }
        catch
        {
            // ignored — see class remarks
        }

        return new Restorer(previous);
    }

    private sealed class Restorer(System.Windows.IDataObject? previous) : IDisposable
    {
        public void Dispose()
        {
            try
            {
                if (previous is not null)
                {
                    System.Windows.Clipboard.SetDataObject(previous, true);
                }
                else
                {
                    System.Windows.Clipboard.Clear();
                }
            }
            catch
            {
                // ignored — see class remarks
            }
        }
    }
}
