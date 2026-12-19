using System.Runtime.InteropServices;
using System.Windows.Forms;
using KeyMixer.Core.Interfaces;
using KeyMixer.Windows.Native;

namespace KeyMixer.Windows.Clipboard;

public sealed class Win32ClipboardService : IClipboardService
{
    private const int MaxRetries = 5;
    private const int RetryDelayMs = 25;
    private static readonly nint HwndMessage = -3;

    private ClipboardListenerWindow? _listenerWindow;
    private bool _isMonitoring;
    private bool _disposed;

    public event EventHandler<string>? ClipboardTextChanged;

    public void StartMonitoring()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(Win32ClipboardService));
        }

        if (_isMonitoring)
        {
            return;
        }

        _listenerWindow ??= new ClipboardListenerWindow(OnClipboardUpdate);
        if (_listenerWindow.Handle != 0)
        {
            _isMonitoring = User32.AddClipboardFormatListener(_listenerWindow.Handle);
        }
    }

    public void StopMonitoring()
    {
        if (!_isMonitoring || _listenerWindow is null)
        {
            return;
        }

        if (_listenerWindow.Handle != 0)
        {
            User32.RemoveClipboardFormatListener(_listenerWindow.Handle);
        }

        _isMonitoring = false;
    }

    public string? GetText()
    {
        return RunOnSta(() =>
        {
            return WithRetry(() =>
            {
                if (System.Windows.Forms.Clipboard.ContainsText())
                {
                    return System.Windows.Forms.Clipboard.GetText();
                }

                return null;
            });
        });
    }

    public void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        RunOnSta(() =>
        {
            WithRetry(() =>
            {
                System.Windows.Forms.Clipboard.SetText(text);
                return true;
            });
            return true;
        });
    }

    public uint GetSequenceNumber() => User32.GetClipboardSequenceNumber();

    public object? BackupData()
    {
        return RunOnSta<object?>(() =>
        {
            return WithRetry<object?>(() =>
            {
                IDataObject? current = System.Windows.Forms.Clipboard.GetDataObject();
                if (current is null)
                {
                    return null;
                }

                var backup = new DataObject();
                bool hasData = false;

                foreach (string format in current.GetFormats(autoConvert: false))
                {
                    try
                    {
                        object? data = current.GetData(format, autoConvert: false);
                        if (data is not null)
                        {
                            backup.SetData(format, autoConvert: false, data);
                            hasData = true;
                        }
                    }
                    catch
                    {
                        // Skip non-copyable formats.
                    }
                }

                if (hasData)
                {
                    return backup;
                }

                if (System.Windows.Forms.Clipboard.ContainsText())
                {
                    return System.Windows.Forms.Clipboard.GetText();
                }

                return null;
            });
        });
    }

    public void RestoreData(object? backup)
    {
        if (backup is null)
        {
            return;
        }

        RunOnSta(() =>
        {
            WithRetry(() =>
            {
                if (backup is string text)
                {
                    System.Windows.Forms.Clipboard.SetText(text);
                }
                else if (backup is DataObject dataObject)
                {
                    System.Windows.Forms.Clipboard.SetDataObject(dataObject, copy: true, MaxRetries, RetryDelayMs);
                }
                else if (backup is IDataObject iDataObject)
                {
                    System.Windows.Forms.Clipboard.SetDataObject(iDataObject, copy: true, MaxRetries, RetryDelayMs);
                }

                return true;
            });
            return true;
        });
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        StopMonitoring();
        _listenerWindow?.Dispose();
        _listenerWindow = null;
        _disposed = true;
    }

    private void OnClipboardUpdate()
    {
        string? text = GetText();
        if (!string.IsNullOrEmpty(text))
        {
            ClipboardTextChanged?.Invoke(this, text);
        }
    }

    private static T RunOnSta<T>(Func<T> action)
    {
        if (Thread.CurrentThread.GetApartmentState() == ApartmentState.STA)
        {
            return action();
        }

        T? result = default;
        Exception? captured = null;

        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        })
        {
            IsBackground = true
        };

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured is not null)
        {
            throw captured;
        }

        return result!;
    }

    private static T WithRetry<T>(Func<T> action)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return action();
            }
            catch (ExternalException) when (attempt < MaxRetries)
            {
                Thread.Sleep(RetryDelayMs);
            }
        }
    }

    private sealed class ClipboardListenerWindow : NativeWindow, IDisposable
    {
        private readonly Action _onClipboardUpdate;

        public ClipboardListenerWindow(Action onClipboardUpdate)
        {
            _onClipboardUpdate = onClipboardUpdate;
            CreateHandle(new CreateParams
            {
                Parent = HwndMessage
            });
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Win32Constants.WM_CLIPBOARDUPDATE)
            {
                _onClipboardUpdate();
            }

            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != 0)
            {
                DestroyHandle();
            }
        }
    }
}
