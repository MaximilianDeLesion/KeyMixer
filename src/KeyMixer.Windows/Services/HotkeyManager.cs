using KeyMixer.Core.Models;

namespace KeyMixer.Windows.Services;

public sealed class HotkeyManager
{
    public HotkeyAction? Match(KeyPressEvent keyEvent, IReadOnlyList<HotkeyBinding> bindings) =>
        throw new NotImplementedException();
}
