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

            // Hook vào các events để detect activity
            HookFormEvents();
        }

        public void Start()
        {
            if (_isDisposed)
                throw new ObjectDisposedException(nameof(IdleTimeoutManager));

            _lastActivityTime = DateTime.Now;
            _idleTimer.Start();
        }

        public void Stop()
        {
            _idleTimer?.Stop();
        }

        public void ResetIdleTimer()
        {
            _lastActivityTime = DateTime.Now;
        }

        private void HookFormEvents()
        {
            if (_mainForm == null || _mainForm.IsDisposed)
                return;

            // Hook vào main form
            _mainForm.MouseMove += OnActivity;
            _mainForm.KeyDown += OnActivity;
            _mainForm.Click += OnActivity;

            // Hook vào tất cả controls
            HookControlsRecursive(_mainForm);
        }

        private void HookControlsRecursive(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                control.MouseMove += OnActivity;
                control.KeyDown += OnActivity;
                control.Click += OnActivity;

                if (control.HasChildren)
                {
                    HookControlsRecursive(control);
                }
            }
        }

        private void OnActivity(object sender, EventArgs e)
        {
            ResetIdleTimer();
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

            // Unhook events
            if (_mainForm != null && !_mainForm.IsDisposed)
            {
                _mainForm.MouseMove -= OnActivity;
                _mainForm.KeyDown -= OnActivity;
                _mainForm.Click -= OnActivity;
                UnhookControlsRecursive(_mainForm);
            }

            _mainForm = null;
        }

        private void UnhookControlsRecursive(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                control.MouseMove -= OnActivity;
                control.KeyDown -= OnActivity;
                control.Click -= OnActivity;

                if (control.HasChildren)
                {
                    UnhookControlsRecursive(control);
                }
            }
        }
    }
}

