using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace QLTN.Services
{
    /// <summary>
    /// Quản lý auto-logout khi user không hoạt động sau 1 phút
    /// </summary>
    public sealed class IdleTimeoutManager : IDisposable
    {
        private readonly Timer _idleTimer;
        private readonly int _timeoutMinutes;
        private DateTime _lastActivityTime;
        private Form _mainForm;
        private bool _isDisposed;
        private InputActivityMessageFilter _messageFilter;
        private bool _messageFilterRegistered;

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        /// <summary>
        /// Event được gọi khi timeout xảy ra
        /// </summary>
        public event EventHandler IdleTimeout;

        public IdleTimeoutManager(Form mainForm, int timeoutMinutes = 1)
        {
            if (mainForm == null)
                throw new ArgumentNullException(nameof(mainForm));
            
            if (timeoutMinutes <= 0)
                throw new ArgumentException("Timeout phải lớn hơn 0 phút", nameof(timeoutMinutes));

            _mainForm = mainForm;
            _timeoutMinutes = timeoutMinutes;
            _lastActivityTime = DateTime.Now;

            // Timer check idle mỗi 5 giây
            _idleTimer = new Timer();
            _idleTimer.Interval = 5000; // 5 giây
            _idleTimer.Tick += IdleTimer_Tick;

            _messageFilter = new InputActivityMessageFilter(ResetIdleTimer);

            HookFormEvents();
        }

        public void Start()
        {
            if (_isDisposed)
                throw new ObjectDisposedException(nameof(IdleTimeoutManager));

            _lastActivityTime = DateTime.Now;
            RegisterMessageFilter();
            _idleTimer.Start();
        }

        public void Stop()
        {
            _idleTimer?.Stop();
            UnregisterMessageFilter();
        }

        public void ResetIdleTimer()
        {
            _lastActivityTime = DateTime.Now;
        }

        private void HookFormEvents()
        {
            if (_mainForm == null || _mainForm.IsDisposed)
                return;

            _mainForm.FormClosed += (_, __) => Dispose();
            _mainForm.HandleDestroyed += (_, __) => Dispose();
        }

        private void IdleTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                // Kiểm tra idle time từ Windows
                uint idleTimeMs = GetIdleTime();
                TimeSpan idleTimeSpan = TimeSpan.FromMilliseconds(idleTimeMs);

                // Kiểm tra internal idle time
                TimeSpan timeSinceLastActivity = DateTime.Now - _lastActivityTime;

                // Nếu idle quá timeout (1 phút)
                if (idleTimeSpan.TotalMinutes >= _timeoutMinutes || 
                    timeSinceLastActivity.TotalMinutes >= _timeoutMinutes)
                {
                    Stop();
                    OnIdleTimeout();
                }
            }
            catch (Exception ex)
            {
                // Log error nhưng không throw để tránh crash app
                System.Diagnostics.Debug.WriteLine($"IdleTimeoutManager error: {ex.Message}");
            }
        }

        private uint GetIdleTime()
        {
            LASTINPUTINFO lastInputInfo = new LASTINPUTINFO();
            lastInputInfo.cbSize = (uint)Marshal.SizeOf(lastInputInfo);
            
            if (GetLastInputInfo(ref lastInputInfo))
            {
                uint idleTime = (uint)Environment.TickCount - lastInputInfo.dwTime;
                return idleTime;
            }

            return 0;
        }

        private void OnIdleTimeout()
        {
            IdleTimeout?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;

            if (_idleTimer != null)
            {
                _idleTimer.Stop();
                _idleTimer.Dispose();
            }

            UnregisterMessageFilter();
            _mainForm = null;
        }

        private void RegisterMessageFilter()
        {
            if (_messageFilterRegistered || _messageFilter == null)
            {
                return;
            }

            Application.AddMessageFilter(_messageFilter);
            _messageFilterRegistered = true;
        }

        private void UnregisterMessageFilter()
        {
            if (!_messageFilterRegistered || _messageFilter == null)
            {
                return;
            }

            Application.RemoveMessageFilter(_messageFilter);
            _messageFilterRegistered = false;
        }

        private sealed class InputActivityMessageFilter : IMessageFilter
        {
            private readonly Action _onActivity;

            public InputActivityMessageFilter(Action onActivity)
            {
                _onActivity = onActivity ?? throw new ArgumentNullException(nameof(onActivity));
            }

            public bool PreFilterMessage(ref Message m)
            {
                switch (m.Msg)
                {
                    case WM_MOUSEMOVE:
                    case WM_LBUTTONDOWN:
                    case WM_LBUTTONUP:
                    case WM_RBUTTONDOWN:
                    case WM_RBUTTONUP:
                    case WM_MOUSEWHEEL:
                    case WM_MOUSEHWHEEL:
                    case WM_KEYDOWN:
                    case WM_KEYUP:
                    case WM_SYSKEYDOWN:
                    case WM_SYSKEYUP:
                        _onActivity();
                        break;
                }

                return false;
            }
        }

        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_RBUTTONUP = 0x0205;
        private const int WM_MOUSEWHEEL = 0x020A;
        private const int WM_MOUSEHWHEEL = 0x020E;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
    }
}
