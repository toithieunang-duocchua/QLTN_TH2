using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using QLTN.Forms;
using QLTN.Models;

namespace QLTN.Services
{
    /// <summary>
    /// Quản lý vòng đời ứng dụng: từ màn hình đăng nhập đến giao diện chính.
    /// </summary>
    public static class ApplicationManager
    {
        private static LoginForm loginForm;
        private static FormMainSystem mainSystemForm;
        private static User currentUser;
        private static IdleTimeoutManager idleTimeoutManager;

        // Bật khi cần tự động đăng xuất sau một khoảng không thao tác.
        private const bool IdleTimeoutEnabled = false;

        /// <summary>
        /// Khởi chạy ứng dụng ở cửa sổ phù hợp (login hoặc main).
        /// </summary>
        public static void StartApplication()
        {
            try
            {
                loginForm = new LoginForm();
                loginForm.FormClosed += OnLoginFormClosed;
                LoginContentForm.OnLoginSuccess += OnLoginSuccess;

                Application.Run(loginForm);
            }
            catch (Exception ex)
            {
                try
                {
                    string logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
                    Directory.CreateDirectory(logDirectory);
                    string logPath = Path.Combine(logDirectory, "startup_error.log");
                    File.AppendAllText(logPath, $"[{DateTime.Now:O}] {ex}\r\n\r\n");
                }
                catch
                {
                    // Ignore logging failures; the original exception is what matters.
                }

                MessageBox.Show(
                    $"Lỗi khởi động ứng dụng: {ex.Message}",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Được gọi khi người dùng đăng nhập thành công.
        /// </summary>
        private static void OnLoginSuccess(User user)
        {
            try
            {
                InitializeMainSystem(user);

                if (loginForm != null && !loginForm.IsDisposed)
                {
                    loginForm.FormClosed -= OnLoginFormClosed;
                    loginForm.Hide();
                }

                mainSystemForm.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể chuyển sang giao diện chính: {ex.Message}",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                Application.Exit();
            }
        }

        /// <summary>
        /// Đảm bảo ứng dụng thoát nếu đóng form đăng nhập trước khi mở main.
        /// </summary>
        private static void OnLoginFormClosed(object sender, FormClosedEventArgs e)
        {
            if (mainSystemForm == null || mainSystemForm.IsDisposed)
            {
                Application.Exit();
            }
        }

        /// <summary>
        /// Khi người dùng đóng giao diện chính.
        /// </summary>
        private static void OnMainSystemFormClosed(object sender, FormClosedEventArgs e)
        {
            if (idleTimeoutManager != null)
            {
                idleTimeoutManager.IdleTimeout -= OnIdleTimeout;
                idleTimeoutManager.Dispose();
                idleTimeoutManager = null;
            }

            if (loginForm != null && !loginForm.IsDisposed)
            {
                loginForm.FormClosed -= OnLoginFormClosed;
                loginForm.Close();
            }

            Application.Exit();
        }

        /// <summary>
        /// Trả về người dùng hiện tại sau khi đăng nhập.
        /// </summary>
        public static User GetCurrentUser()
        {
            return currentUser;
        }

        /// <summary>
        /// Đăng xuất và quay lại màn hình đăng nhập.
        /// </summary>
        public static void Logout()
        {
            try
            {
                string phone = currentUser?.Phone;
                if (!string.IsNullOrWhiteSpace(phone))
                {
                    AuditLogger.LogLogout(phone);
                }

                if (idleTimeoutManager != null)
                {
                    idleTimeoutManager.Stop();
                    idleTimeoutManager.IdleTimeout -= OnIdleTimeout;
                    idleTimeoutManager.Dispose();
                    idleTimeoutManager = null;
                }

                if (mainSystemForm != null && !mainSystemForm.IsDisposed)
                {
                    mainSystemForm.FormClosed -= OnMainSystemFormClosed;
                    mainSystemForm.Close();
                }

                currentUser = null;
                mainSystemForm = null;

                loginForm = new LoginForm();
                loginForm.FormClosed += OnLoginFormClosed;
                loginForm.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Lỗi đăng xuất: {ex.Message}",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                Application.Exit();
            }
        }

        /// <summary>
        /// Xử lý khi người dùng không thao tác quá thời gian quy định.
        /// </summary>
        private static void OnIdleTimeout(object sender, EventArgs e)
        {
            try
            {
                if (mainSystemForm == null || mainSystemForm.IsDisposed)
                {
                    return;
                }

                mainSystemForm.Invoke(new Action(() =>
                {
                    using (IdleTimeoutPrompt prompt = new IdleTimeoutPrompt())
                    {
                        DialogResult result = prompt.ShowDialog(mainSystemForm);
                        if (result == DialogResult.OK)
                        {
                            if (idleTimeoutManager != null)
                            {
                                idleTimeoutManager.ResetIdleTimer();
                                idleTimeoutManager.Start();
                            }
                        }
                        else
                        {
                            Logout();
                        }
                    }
                }));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error in OnIdleTimeout: {ex.Message}");
            }
        }

        private static void InitializeMainSystem(User user)
        {
            currentUser = user;

            mainSystemForm = new FormMainSystem();
            mainSystemForm.FormClosed += OnMainSystemFormClosed;

            if (!IdleTimeoutEnabled)
            {
                return;
            }

            idleTimeoutManager = new IdleTimeoutManager(mainSystemForm, timeoutMinutes: 1);
            idleTimeoutManager.IdleTimeout += OnIdleTimeout;
            idleTimeoutManager.Start();
        }
    }
}
