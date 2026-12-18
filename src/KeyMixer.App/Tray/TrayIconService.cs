using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KeyMixer.Core.Models;

namespace KeyMixer.App.Tray;

public sealed class TrayIconService : IDisposable
{
    private const int IconSize = 32;

    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _contextMenu;
    private readonly ToolStripMenuItem _pauseMenuItem;
    private Icon? _currentIcon;
    private string? _lastBadgeText;
    private bool _disposed;

    public TrayIconService()
    {
        _pauseMenuItem = new ToolStripMenuItem("Пауза / Возобновить", null, (_, _) => TogglePauseRequested?.Invoke(this, EventArgs.Empty));
        var clipboardItem = new ToolStripMenuItem("История буфера обмена", null, (_, _) => OpenClipboardHistoryRequested?.Invoke(this, EventArgs.Empty));
        var diaryItem = new ToolStripMenuItem("Дневник", null, (_, _) => OpenDiaryRequested?.Invoke(this, EventArgs.Empty));
        var settingsItem = new ToolStripMenuItem("Настройки", null, (_, _) => OpenSettingsRequested?.Invoke(this, EventArgs.Empty));
        var exitItem = new ToolStripMenuItem("Выход", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));

        _contextMenu = new ContextMenuStrip();
        _contextMenu.Items.AddRange(new ToolStripItem[]
        {
            _pauseMenuItem,
            clipboardItem,
            diaryItem,
            settingsItem,
            new ToolStripSeparator(),
            exitItem
        });

        _notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = _contextMenu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => OpenSettingsRequested?.Invoke(this, EventArgs.Empty);

        UpdateState(KeyboardLayout.Unknown, isPaused: false);
    }

    public event EventHandler? TogglePauseRequested;
    public event EventHandler? OpenClipboardHistoryRequested;
    public event EventHandler? OpenDiaryRequested;
    public event EventHandler? OpenSettingsRequested;
    public event EventHandler? ExitRequested;

    public void UpdateState(KeyboardLayout layout, bool isPaused)
    {
        if (_disposed)
        {
            return;
        }

        var state = TrayIndicatorState.From(layout, isPaused);
        _notifyIcon.Text = state.Tooltip;
        _pauseMenuItem.Checked = state.IsPaused;

        if (!string.Equals(_lastBadgeText, state.BadgeText, StringComparison.Ordinal))
        {
            var newIcon = CreateBadgeIcon(state.BadgeText, state.IsPaused);
            var oldIcon = _currentIcon;
            _currentIcon = newIcon;
            _notifyIcon.Icon = newIcon;
            oldIcon?.Dispose();
            _lastBadgeText = state.BadgeText;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _currentIcon?.Dispose();
        _currentIcon = null;
        _contextMenu.Dispose();
    }

    private static Icon CreateBadgeIcon(string badgeText, bool isPaused)
    {
        var bgColor = isPaused
            ? Color.FromArgb(110, 118, 129)
            : badgeText switch
            {
                "RU" => Color.FromArgb(30, 111, 217),
                "EN" => Color.FromArgb(209, 52, 56),
                _ => Color.FromArgb(75, 85, 99)
            };

        using var bitmap = new Bitmap(IconSize, IconSize);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.Transparent);

            using var path = CreateRoundedRectPath(new RectangleF(1, 1, IconSize - 2, IconSize - 2), 6);
            using var bgBrush = new SolidBrush(bgColor);
            g.FillPath(bgBrush, path);

            using var font = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var textBrush = new SolidBrush(Color.White);
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString(badgeText, font, textBrush, new RectangleF(0, 0, IconSize, IconSize), format);
        }

        nint hIcon = bitmap.GetHicon();
        try
        {
            using var tempIcon = Icon.FromHandle(hIcon);
            return (Icon)tempIcon.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    private static GraphicsPath CreateRoundedRectPath(RectangleF bounds, float radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(nint hIcon);
}
