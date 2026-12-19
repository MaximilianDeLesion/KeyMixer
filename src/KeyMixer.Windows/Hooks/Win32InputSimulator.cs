using System.Runtime.InteropServices;
using KeyMixer.Core.Interfaces;
using KeyMixer.Core.Models;
using KeyMixer.Windows.Native;

namespace KeyMixer.Windows.Hooks;

public sealed class Win32InputSimulator : IInputSimulator
{
    private const int VkReturn = 0x0D;
    private const int EnLangId = 0x0409;
    private const int RuLangId = 0x0419;
    private const byte CapsLockScanCode = 0x45;

    public void SendBackspaces(int count)
    {
        if (count <= 0)
        {
            return;
        }

        var inputs = new List<User32.INPUT>(count * 2);
        for (int i = 0; i < count; i++)
        {
            inputs.Add(CreateVirtualKeyInput(Win32Constants.VK_BACK, isKeyUp: false));
            inputs.Add(CreateVirtualKeyInput(Win32Constants.VK_BACK, isKeyUp: true));
        }

        SendInputs(inputs);
    }

    public void SendText(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var inputs = new List<User32.INPUT>(text.Length * 2);
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (ch == '\r')
            {
                if (i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }

                inputs.Add(CreateVirtualKeyInput(VkReturn, isKeyUp: false));
                inputs.Add(CreateVirtualKeyInput(VkReturn, isKeyUp: true));
                continue;
            }

            if (ch == '\n')
            {
                inputs.Add(CreateVirtualKeyInput(VkReturn, isKeyUp: false));
                inputs.Add(CreateVirtualKeyInput(VkReturn, isKeyUp: true));
                continue;
            }

            inputs.Add(CreateUnicodeInput(ch, isKeyUp: false));
            inputs.Add(CreateUnicodeInput(ch, isKeyUp: true));
        }

        SendInputs(inputs);
    }

    public void SendKey(int virtualKeyCode, KeyModifiers modifiers = KeyModifiers.None)
    {
        var inputs = new List<User32.INPUT>(18);
        var pressedModifiers = new List<int>(4);

        AddReleaseIfPhysicallyDown(inputs, modifiers, KeyModifiers.Shift,
            Win32Constants.VK_LSHIFT, Win32Constants.VK_RSHIFT, Win32Constants.VK_SHIFT);
        AddReleaseIfPhysicallyDown(inputs, modifiers, KeyModifiers.Alt,
            Win32Constants.VK_LMENU, Win32Constants.VK_RMENU, Win32Constants.VK_MENU);
        AddReleaseIfPhysicallyDown(inputs, modifiers, KeyModifiers.Win,
            Win32Constants.VK_LWIN, Win32Constants.VK_RWIN);
        AddReleaseIfPhysicallyDown(inputs, modifiers, KeyModifiers.Control,
            Win32Constants.VK_LCONTROL, Win32Constants.VK_RCONTROL, Win32Constants.VK_CONTROL);

        if ((modifiers & KeyModifiers.Control) != 0)
        {
            pressedModifiers.Add(Win32Constants.VK_CONTROL);
        }

        if ((modifiers & KeyModifiers.Alt) != 0)
        {
            pressedModifiers.Add(Win32Constants.VK_MENU);
        }

        if ((modifiers & KeyModifiers.Shift) != 0)
        {
            pressedModifiers.Add(Win32Constants.VK_SHIFT);
        }

        if ((modifiers & KeyModifiers.Win) != 0)
        {
            pressedModifiers.Add(Win32Constants.VK_LWIN);
        }

        foreach (int mod in pressedModifiers)
        {
            inputs.Add(CreateVirtualKeyInput(mod, isKeyUp: false));
        }

        inputs.Add(CreateVirtualKeyInput(virtualKeyCode, isKeyUp: false));
        inputs.Add(CreateVirtualKeyInput(virtualKeyCode, isKeyUp: true));

        for (int i = pressedModifiers.Count - 1; i >= 0; i--)
        {
            inputs.Add(CreateVirtualKeyInput(pressedModifiers[i], isKeyUp: true));
        }

        SendInputs(inputs);
    }

    private static void AddReleaseIfPhysicallyDown(
        List<User32.INPUT> inputs,
        KeyModifiers requestedModifiers,
        KeyModifiers flagToCheck,
        params int[] virtualKeys)
    {
        if ((requestedModifiers & flagToCheck) != 0)
        {
            return;
        }

        foreach (int vk in virtualKeys)
        {
            if ((User32.GetAsyncKeyState(vk) & 0x8000) != 0)
            {
                inputs.Add(CreateVirtualKeyInput(vk, isKeyUp: true));
            }
        }
    }

    public void SendLeftArrows(int count)
    {
        if (count <= 0)
        {
            return;
        }

        var inputs = new List<User32.INPUT>(count * 2);
        for (int i = 0; i < count; i++)
        {
            inputs.Add(CreateVirtualKeyInput(Win32Constants.VK_LEFT, isKeyUp: false));
            inputs.Add(CreateVirtualKeyInput(Win32Constants.VK_LEFT, isKeyUp: true));
        }

        SendInputs(inputs);
    }

    public void SwitchLayout(nint windowHandle, KeyboardLayout targetLayout)
    {
        int targetLangId = targetLayout switch
        {
            KeyboardLayout.En => EnLangId,
            KeyboardLayout.Ru => RuLangId,
            _ => 0
        };

        if (targetLangId == 0)
        {
            return;
        }

        nint hwnd = windowHandle != 0 ? windowHandle : User32.GetForegroundWindow();
        if (hwnd == 0)
        {
            return;
        }

        string klid = targetLayout == KeyboardLayout.Ru ? "00000419" : "00000409";
        nint hkl = User32.LoadKeyboardLayout(klid, 0);
        if (hkl == 0 || ((int)((long)hkl & 0xFFFF) != targetLangId))
        {
            hkl = targetLangId;
        }

        User32.PostMessage(hwnd, Win32Constants.WM_INPUTLANGCHANGEREQUEST, 0, hkl);
    }

    public void SetCapsLock(bool enabled)
    {
        bool current = (User32.GetKeyState(Win32Constants.VK_CAPITAL) & 1) != 0;
        if (current == enabled)
        {
            return;
        }

        User32.keybd_event(
            Win32Constants.VK_CAPITAL,
            CapsLockScanCode,
            0,
            Win32KeyboardHook.SelfExtraInfoTag);

        User32.keybd_event(
            Win32Constants.VK_CAPITAL,
            CapsLockScanCode,
            Win32Constants.KEYEVENTF_KEYUP,
            Win32KeyboardHook.SelfExtraInfoTag);
    }

    private static User32.INPUT CreateVirtualKeyInput(int virtualKeyCode, bool isKeyUp)
    {
        uint scanCode = User32.MapVirtualKey((uint)virtualKeyCode, 0);
        return new User32.INPUT
        {
            type = Win32Constants.INPUT_KEYBOARD,
            u = new User32.INPUTUNION
            {
                ki = new User32.KEYBDINPUT
                {
                    wVk = (ushort)virtualKeyCode,
                    wScan = (ushort)scanCode,
                    dwFlags = isKeyUp ? Win32Constants.KEYEVENTF_KEYUP : 0,
                    time = 0,
                    dwExtraInfo = Win32KeyboardHook.SelfExtraInfoTag
                }
            }
        };
    }

    private static User32.INPUT CreateUnicodeInput(char ch, bool isKeyUp)
    {
        uint flags = Win32Constants.KEYEVENTF_UNICODE;
        if (isKeyUp)
        {
            flags |= Win32Constants.KEYEVENTF_KEYUP;
        }

        return new User32.INPUT
        {
            type = Win32Constants.INPUT_KEYBOARD,
            u = new User32.INPUTUNION
            {
                ki = new User32.KEYBDINPUT
                {
                    wVk = 0,
                    wScan = ch,
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = Win32KeyboardHook.SelfExtraInfoTag
                }
            }
        };
    }

    private static void SendInputs(List<User32.INPUT> inputs)
    {
        if (inputs.Count == 0)
        {
            return;
        }

        User32.INPUT[] array = inputs.ToArray();
        User32.SendInput((uint)array.Length, array, Marshal.SizeOf<User32.INPUT>());
    }
}
