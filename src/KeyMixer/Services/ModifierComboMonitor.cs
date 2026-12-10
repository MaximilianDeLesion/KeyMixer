using System.Runtime.InteropServices;
using KeyMixer.Native;

namespace KeyMixer.Services;

/// <summary>
/// Детектор горячих клавиш, состоящих только из модификаторов (например «Ctrl+Shift»).
/// RegisterHotKey такие сочетания не умеет, поэтому они отслеживаются
/// собственным низкоуровневым клавиатурным хуком: когда все модификаторы
/// сочетания нажаты одновременно — срабатывает событие.
/// </summary>
public class ModifierComboMonitor : IDisposable
{
    private readonly NativeMethods.LowLevelKeyboardProc _proc;
    private IntPtr _hookId;

    // Зарегистрированные сочетания: маска модификаторов -> id горячей клавиши.
    private readonly Dictionary<uint, int> _combos = new();

    // Сейчас нажатые модификаторы (виртуальные коды).
    private readonly HashSet<int> _pressed = new();

    // Сочетание уже сработало — не повторяем, пока модификаторы не будут отпущены.
    private bool _blocked;

    /// <summary>Виртуальный код модификатора -> маска MOD_*.</summary>
    private static readonly Dictionary<int, uint> ModifierBits = new()
    {
        [0x11] = NativeMethods.MOD_CONTROL, // Ctrl
        [0x12] = NativeMethods.MOD_ALT,     // Alt
        [0xA0] = NativeMethods.MOD_SHIFT,   // Shift (левый)
        [0xA1] = NativeMethods.MOD_SHIFT,   // Shift (правый)
        [0xA2] = NativeMethods.MOD_CONTROL, // Ctrl (левый)
        [0xA3] = NativeMethods.MOD_CONTROL, // Ctrl (правый)
        [0x5B] = NativeMethods.MOD_WIN,     // Win (левый)
        [0x5C] = NativeMethods.MOD_WIN,     // Win (правый)
    };

    public event Action<int>? ComboPressed;

    public ModifierComboMonitor()
    {
        _proc = HookCallback;
    }

    public bool IsRunning => _hookId != IntPtr.Zero;

    public void Start()
    {
        if (_hookId != IntPtr.Zero) return;
        _hookId = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL, _proc,
            NativeMethods.GetModuleHandle(null), 0);

        if (_hookId == IntPtr.Zero)
        {
            var err = new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            DebugLog.Write($"combo-monitor: ОШИБКА установки хука: {err.Message}");
            throw new InvalidOperationException($"Не удалось установить хук модификаторов: {err.Message}");
        }
        DebugLog.Write($"combo-monitor: хук установлен id={_hookId}");
    }

    public void Stop()
    {
        if (_hookId != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }
        _combos.Clear();
        _pressed.Clear();
    }

    /// <summary>Регистрирует сочетание из модификаторов с указанным id.</summary>
    public void SetCombo(int id, uint modifiers)
    {
        // одно и то же сочетание не может висеть на двух id
        foreach (var key in _combos.Keys.ToList())
            if (_combos[key] == id) _combos.Remove(key);
        _combos[modifiers] = id;
    }

    public void RemoveCombo(int id)
    {
        foreach (var key in _combos.Keys.ToList())
            if (_combos[key] == id) _combos.Remove(key);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode == NativeMethods.HC_ACTION)
        {
            int msg = (int)wParam;
            if (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN)
            {
                try { HandleKeyDown(lParam); }
                catch { /* хук никогда не должен ломать цепочку ввода */ }
            }
            else if (msg == NativeMethods.WM_KEYUP || msg == NativeMethods.WM_SYSKEYUP)
            {
                try { HandleKeyUp(lParam); }
                catch { }
            }
        }
        return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    private void HandleKeyDown(IntPtr lParam)
    {
        if (LayoutManager.IsInjecting) return; // игнорируем собственный эмулированный ввод

        int vk = (int)Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam).vkCode;

        if (ModifierBits.ContainsKey(vk))
        {
            _pressed.Add(vk);
            DebugLog.Write($"combo-monitor: down vk=0x{vk:X2} pressed=[{string.Join(",", _pressed)}] blocked={_blocked} combos={_combos.Count}");
            if (_blocked || _combos.Count == 0) return;

            uint held = 0;
            foreach (int p in _pressed) held |= ModifierBits[p];

            foreach (var (mods, id) in _combos)
            {
                if (held == mods)
                {
                    _blocked = true;
                    DebugLog.Write($"combo-monitor: СРАБОТАЛО сочетание id={id} mods=0x{mods:X}");
                    ComboPressed?.Invoke(id);
                    break;
                }
            }
        }
        else
        {
            // Любая обычная клавиша «тратит» текущее состояние модификаторов:
            // сочетание не должно сработать повторно, пока модификаторы не отпущены.
            _blocked = true;
        }
    }

    private void HandleKeyUp(IntPtr lParam)
    {
        int vk = (int)Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam).vkCode;
        if (!ModifierBits.ContainsKey(vk)) return;

        _pressed.Remove(vk);
        _blocked = false; // модификаторы отпущены — можно срабатывать заново
    }

    public void Dispose() => Stop();
}