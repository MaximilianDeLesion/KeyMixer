using KeyMixer.Core.Models;

namespace KeyMixer.Windows.Services;

/// <summary>
/// Сопоставляет нажатия клавиш с горячими клавишами из конфигурации.
/// </summary>
public sealed class HotkeyManager
{
    /// <summary>
    /// Возвращает действие горячей клавиши при точном совпадении VirtualKeyCode и Modifiers.
    /// Учитываются только нажатия (IsKeyDown == true) и включённые привязки (binding.Enabled == true).
    /// </summary>
    public HotkeyAction? Match(KeyPressEvent keyEvent, IReadOnlyList<HotkeyBinding> bindings)
    {
        if (!keyEvent.IsKeyDown)
        {
            return null;
        }

        foreach (var binding in bindings)
        {
            if (binding.Enabled &&
                binding.VirtualKeyCode == keyEvent.VirtualKeyCode &&
                binding.Modifiers == keyEvent.Modifiers)
            {
                return binding.Action;
            }
        }

        return null;
    }
}