using WindowsInput;
using WindowsInput.Native;

namespace WindowsAutomationBot.Services;

public static class InputService
{
    private static readonly InputSimulator Simulator = new();

    public static void SendText(string text) => Simulator.Keyboard.TextEntry(text);

    public static void SendCombo(string combo)
    {
        var parts = combo.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
            throw new ArgumentException("Tuş kombinasyonu boş.");

        var key = ParseKey(parts[^1]);
        var modifiers = parts[..^1].Select(ParseModifier).ToArray();

        if (modifiers.Length == 0)
            Simulator.Keyboard.KeyPress(key);
        else
            Simulator.Keyboard.ModifiedKeyStroke(modifiers, key);
    }

    private static VirtualKeyCode ParseModifier(string name) => name.ToLowerInvariant() switch
    {
        "ctrl" or "control" => VirtualKeyCode.CONTROL,
        "shift" => VirtualKeyCode.SHIFT,
        "alt" => VirtualKeyCode.MENU,
        "win" or "windows" => VirtualKeyCode.LWIN,
        _ => throw new ArgumentException($"Bilinmeyen değiştirici tuş: {name}")
    };

    private static VirtualKeyCode ParseKey(string name)
    {
        var n = name.ToLowerInvariant();

        if (n.Length == 1)
        {
            var c = n[0];
            if (c is >= 'a' and <= 'z')
                return (VirtualKeyCode)((int)VirtualKeyCode.A + (c - 'a'));
            if (c is >= '0' and <= '9')
                return (VirtualKeyCode)((int)VirtualKeyCode.VK_0 + (c - '0'));
        }

        if (n.Length > 1 && n[0] == 'f' && int.TryParse(n[1..], out var fn) && fn is >= 1 and <= 24)
            return (VirtualKeyCode)((int)VirtualKeyCode.F1 + (fn - 1));

        return n switch
        {
            "enter" or "return" => VirtualKeyCode.RETURN,
            "tab" => VirtualKeyCode.TAB,
            "esc" or "escape" => VirtualKeyCode.ESCAPE,
            "space" => VirtualKeyCode.SPACE,
            "backspace" or "back" => VirtualKeyCode.BACK,
            "delete" or "del" => VirtualKeyCode.DELETE,
            "insert" or "ins" => VirtualKeyCode.INSERT,
            "up" or "yukari" => VirtualKeyCode.UP,
            "down" or "asagi" => VirtualKeyCode.DOWN,
            "left" or "sol" => VirtualKeyCode.LEFT,
            "right" or "sag" => VirtualKeyCode.RIGHT,
            "home" => VirtualKeyCode.HOME,
            "end" => VirtualKeyCode.END,
            "pageup" or "pgup" => VirtualKeyCode.PRIOR,
            "pagedown" or "pgdn" => VirtualKeyCode.NEXT,
            "win" => VirtualKeyCode.LWIN,
            _ => throw new ArgumentException($"Bilinmeyen tuş: {name}")
        };
    }
}
