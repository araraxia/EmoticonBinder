using System.Runtime.InteropServices;

namespace EmoticonBinder.App;

/// <summary>Simulates keystrokes via SendInput, for pasting/typing into whatever window has focus.</summary>
internal static class KeyboardSimulator
{
    public static void SendPaste()
    {
        var inputs = new[]
        {
            KeyDown(NativeMethods.VkControl),
            KeyDown(NativeMethods.VkV),
            KeyUp(NativeMethods.VkV),
            KeyUp(NativeMethods.VkControl),
        };
        Send(inputs);
    }

    public static void TypeText(string text)
    {
        var inputs = new List<NativeMethods.INPUT>(text.Length * 2);
        foreach (var ch in text)
        {
            inputs.Add(UnicodeKey(ch, keyUp: false));
            inputs.Add(UnicodeKey(ch, keyUp: true));
        }

        Send(inputs.ToArray());
    }

    private static void Send(NativeMethods.INPUT[] inputs) =>
        NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.INPUT>());

    private static NativeMethods.INPUT KeyDown(ushort vk) => new()
    {
        type = NativeMethods.InputKeyboard,
        U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = vk } },
    };

    private static NativeMethods.INPUT KeyUp(ushort vk) => new()
    {
        type = NativeMethods.InputKeyboard,
        U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = vk, dwFlags = NativeMethods.KeyEventFKeyUp } },
    };

    private static NativeMethods.INPUT UnicodeKey(char ch, bool keyUp) => new()
    {
        type = NativeMethods.InputKeyboard,
        U = new NativeMethods.InputUnion
        {
            ki = new NativeMethods.KEYBDINPUT
            {
                wScan = ch,
                dwFlags = NativeMethods.KeyEventFUnicode | (keyUp ? NativeMethods.KeyEventFKeyUp : 0),
            },
        },
    };
}
