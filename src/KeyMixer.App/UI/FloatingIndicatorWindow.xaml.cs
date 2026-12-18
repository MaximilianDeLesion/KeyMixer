using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using KeyMixer.App.Tray;
using KeyMixer.Core.Models;
using KeyMixer.Windows.Native;

namespace KeyMixer.App.UI;

public partial class FloatingIndicatorWindow : Window
{
    private static readonly SolidColorBrush RuBrush = CreateFrozenBrush(0x1E, 0x6F, 0xD9);
    private static readonly SolidColorBrush EnBrush = CreateFrozenBrush(0xD1, 0x34, 0x38);
    private static readonly SolidColorBrush PausedBrush = CreateFrozenBrush(0x6E, 0x76, 0x81);
    private static readonly SolidColorBrush UnknownBrush = CreateFrozenBrush(0x4B, 0x55, 0x63);

    public FloatingIndicatorWindow()
    {
        InitializeComponent();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == 0)
        {
            return;
        }

        int exStyle = User32.GetWindowLong(hwnd, Win32Constants.GWL_EXSTYLE);
        exStyle |= Win32Constants.WS_EX_NOACTIVATE
                   | Win32Constants.WS_EX_TOPMOST
                   | Win32Constants.WS_EX_TRANSPARENT;
        SetWindowLong(hwnd, Win32Constants.GWL_EXSTYLE, exStyle);
    }

    public void UpdateIndicator(KeyboardLayout layout, bool isPaused, (int X, int Y)? position)
    {
        var state = TrayIndicatorState.From(layout, isPaused);
        BadgeTextBlock.Text = state.BadgeText;
        BadgeBorder.Background = state.IsPaused
            ? PausedBrush
            : state.BadgeText switch
            {
                "RU" => RuBrush,
                "EN" => EnBrush,
                _ => UnknownBrush
            };

        if (position is { } pos)
        {
            double x = pos.X + 12;
            double y = pos.Y + 12;

            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget is { } target)
            {
                var transformed = target.TransformFromDevice.Transform(new System.Windows.Point(x, y));
                x = transformed.X;
                y = transformed.Y;
            }

            Left = x;
            Top = y;
        }
    }

    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern int SetWindowLong(nint hWnd, int nIndex, int dwNewLong);
}
