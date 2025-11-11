using System;
using System.Configuration;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using QLTN.Controls;
using QLTN.Services;

namespace QLTN.Forms
{
    public partial class FormVerification : ThemedForm
    {
        private const int ContentWidth = 320;
        private static readonly Size TargetFormSize = new Size(1024, 720);
        private static readonly Color GradientTopColor = Color.FromArgb(26, 32, 74);
        private static readonly Color GradientBottomColor = Color.FromArgb(17, 21, 54);
        private static readonly Color AccentGlowPrimary = Color.FromArgb(140, 72, 118, 255);
        private static readonly Color AccentGlowSecondary = Color.FromArgb(95, 56, 189, 248);
        private static readonly Color PanelFillTop = Color.FromArgb(210, 30, 41, 92);
        private static readonly Color PanelFillBottom = Color.FromArgb(190, 18, 24, 61);
        private static readonly Color PanelBorderColor = Color.FromArgb(140, 180, 198, 255);

        private readonly string userEmail;
        private readonly EmailVerificationService verificationService = new EmailVerificationService();
        private Panel mainPanel;
        private FlowLayoutPanel contentFlow;
        private Label _titleLabel;
        private Label _instructionLabel;
        private Label _noteLabel;
        private Label _countdownLabel;
        private Timer _countdownTimer;
        private DateTime _expirationTime;
        private int _remainingSeconds = 300; // 5 phút
        private Label _codeLabel;
        private StyledTextBox _codeTextBox;
        private Button _verifyButton;
        private LinkLabel _resendLink;
        private Label _rateLimitLabel;
        private int _resendAttempts = 0;
        private DateTime _rateLimitResetTime = DateTime.MinValue;
        private LinkLabel _backLink;
        private Label _errorLabel;

        public FormVerification(string email)
        {
            userEmail = email;
            InitializeComponent();
            
            // Override BackColor khi design mode để Designer hiển thị đúng
            if (DesignMode)
            {
                this.BackColor = Color.FromArgb(240, 242, 245);
            }
            else
            {
                // Runtime: gọi SetupForm ngay lập tức
                SetupForm();
            }
        }

        protected override Color BackgroundGradientTopColor => GradientTopColor;
        protected override Color BackgroundGradientBottomColor => GradientBottomColor;

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Khi design mode, không vẽ nền
            if (DesignMode)
            {
                e.Graphics.Clear(BackColor);
                return;
            }

            base.OnPaintBackground(e);
            int width = ClientSize.Width;
            int height = ClientSize.Height;
            DrawAccentGlow(e.Graphics, new RectangleF(-0.28f * width, -0.38f * height, width * 0.88f, height * 1.05f), AccentGlowPrimary);
            DrawAccentGlow(e.Graphics, new RectangleF(width * 0.33f, height * 0.30f, width * 0.92f, height * 1.0f), AccentGlowSecondary);
        }

        private bool _isSetup = false;

        private void FormVerification_Load(object sender, System.EventArgs e)
        {
            // Không cần gọi SetupForm ở đây vì đã gọi trong constructor
        }

        private void SetupForm()
        {
            // Chỉ chạy khi runtime, không phải design time
            if (DesignMode) return;
            
            // Chỉ setup 1 lần
            if (_isSetup) return;
            _isSetup = true;

            // Thay thế placeholder panel khi runtime
            if (panelDesignerPlaceholder != null && Controls.Contains(panelDesignerPlaceholder))
            {
                Controls.Remove(panelDesignerPlaceholder);
                panelDesignerPlaceholder.Dispose();
            }

            Text = "Đăng nhập - Xác minh";
            
            // Chỉ set Size/StartPosition khi form là top-level (không bị nhúng vào panel)
            // Khi được nhúng vào LoginForm qua AuthNavigationManager, form sẽ được set Dock.Fill
            if (TopLevel)
            {
                Size = TargetFormSize;
                MinimumSize = TargetFormSize;
                StartPosition = FormStartPosition.CenterScreen;
                FormBorderStyle = FormBorderStyle.Sizable;
                MaximizeBox = true;
            }

            SetupControls();
        }

        private void SetupControls()
        {
            mainPanel = CreateAuthFrostedPanel(new Size(420, 520), 20, PanelFillTop, PanelFillBottom, PanelBorderColor);
            mainPanel.Anchor = AnchorStyles.None;
            mainPanel.MinimumSize = new Size(420, 0);
            mainPanel.MaximumSize = new Size(420, int.MaxValue);
            Controls.Add(mainPanel);
            AttachCentering(mainPanel);

            contentFlow = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Dock = DockStyle.Top,
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };
            mainPanel.Controls.Add(contentFlow);

            void UpdateContentPadding()
            {
                if (contentFlow == null || mainPanel == null)
                {
                    return;
                }

                int horizontalPadding = Math.Max((mainPanel.ClientSize.Width - ContentWidth) / 2, 0);
                contentFlow.Padding = new Padding(horizontalPadding, 28, horizontalPadding, 24);
            }

            mainPanel.SizeChanged += (_, __) => UpdateContentPadding();
            UpdateContentPadding();

            SuspendLayout();
            mainPanel.SuspendLayout();
            contentFlow.SuspendLayout();

            try
            {
                _titleLabel = new Label
                {
                    Text = "Xác minh",
                    Font = new Font("Segoe UI", 24, FontStyle.Bold),
                    ForeColor = Color.FromArgb(240, 244, 255),
                    Size = new Size(ContentWidth, 42),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Margin = new Padding(0, 0, 0, 12)
                };
                contentFlow.Controls.Add(_titleLabel);

                _instructionLabel = new Label
                {
                    Text = $"Chúng tôi đã gửi mã xác minh\nđến email của bạn.\n({userEmail})",
                    Font = new Font("Segoe UI", 11),
                    ForeColor = Color.White,
                    AutoSize = true,
                    MaximumSize = new Size(ContentWidth, 0),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Margin = new Padding(0, 0, 0, 10)
                };
                contentFlow.Controls.Add(_instructionLabel);

                _noteLabel = new Label
                {
                    Text = "Lưu ý: Mã chỉ có hiệu lực trong vòng 5 phút.",
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    ForeColor = Color.FromArgb(255, 107, 107),
                    Size = new Size(ContentWidth, 20),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Margin = new Padding(0, 0, 0, 14)
                };
                contentFlow.Controls.Add(_noteLabel);

                _countdownLabel = new Label
                {
                    Text = "5:00",
                    Font = new Font("Segoe UI", 32, FontStyle.Bold),
                    ForeColor = Color.FromArgb(37, 99, 235),
                    Size = new Size(ContentWidth, 50),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Margin = new Padding(0, 0, 0, 18)
                };
                contentFlow.Controls.Add(_countdownLabel);

                _expirationTime = DateTime.Now.AddMinutes(5);
                _countdownTimer = new Timer { Interval = 1000 };
                _countdownTimer.Tick += CountdownTimer_Tick;
                _countdownTimer.Start();

                _codeLabel = new Label
                {
                    Text = "Mã xác minh",
                    Font = new Font("Segoe UI", 10),
                    ForeColor = Color.White,
                    Size = new Size(ContentWidth, 20),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Margin = new Padding(0, 0, 0, 8)
                };
                contentFlow.Controls.Add(_codeLabel);

                _codeTextBox = new StyledTextBox
                {
                    Name = "txtCode",
                    Size = new Size(ContentWidth, 36),
                    Font = new Font("Segoe UI", 14, FontStyle.Bold),
                    MaxLength = 6,
                    TextAlign = HorizontalAlignment.Center,
                    Margin = new Padding(0, 0, 0, 18)
                };
                StyleInputTextBox(_codeTextBox);
                ApplyLightInputPalette(_codeTextBox);
                _codeTextBox.TextChanged += CodeTextBox_TextChanged;
                contentFlow.Controls.Add(_codeTextBox);

                _verifyButton = new Button
                {
                    Name = "btnVerify",
                    Text = "Xác minh",
                    Size = new Size(ContentWidth, 42),
                    Font = new Font("Segoe UI", 12, FontStyle.Bold),
                    Padding = new Padding(0, 2, 0, 2),
                    Margin = new Padding(0, 0, 0, 10)
                };
                StylePrimaryButton(_verifyButton);
                _verifyButton.Click += BtnVerify_Click;
                contentFlow.Controls.Add(_verifyButton);
                AcceptButton = _verifyButton;

                _rateLimitLabel = new Label
                {
                    Text = string.Empty,
                    Font = new Font("Segoe UI", 9),
                    ForeColor = Color.FromArgb(220, 232, 255),
                    AutoSize = false,
                    Size = new Size(ContentWidth, 20),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Visible = false,
                    Margin = new Padding(0, 0, 0, 8)
                };
                contentFlow.Controls.Add(_rateLimitLabel);

                _resendLink = new LinkLabel
                {
                    Text = "Gửi lại mã xác minh",
                    Font = new Font("Segoe UI", 10),
                    AutoSize = false,
                    Size = new Size(ContentWidth, 20),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Margin = new Padding(0, 0, 0, 10)
                };
                StyleMutedLink(_resendLink);
                _resendLink.ForeColor = Color.FromArgb(240, 244, 255); // Màu sáng giống text label
                _resendLink.LinkColor = Color.FromArgb(240, 244, 255); // Màu sáng giống text label
                _resendLink.ActiveLinkColor = Color.FromArgb(255, 255, 255); // Trắng khi hover
                _resendLink.VisitedLinkColor = Color.FromArgb(240, 244, 255);
                _resendLink.Click += ResendLink_Click;
                contentFlow.Controls.Add(_resendLink);

                _backLink = new LinkLabel
                {
                    Text = "Quay về đăng nhập",
                    Font = new Font("Segoe UI", 10),
                    AutoSize = false,
                    Size = new Size(ContentWidth, 20),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Margin = new Padding(0, 0, 0, 0)
                };
                StyleMutedLink(_backLink);
                _backLink.ForeColor = Color.FromArgb(240, 244, 255); // Màu sáng giống text label
                _backLink.LinkColor = Color.FromArgb(240, 244, 255); // Màu sáng giống text label
                _backLink.ActiveLinkColor = Color.FromArgb(255, 255, 255); // Trắng khi hover
                _backLink.VisitedLinkColor = Color.FromArgb(240, 244, 255);
                _backLink.Click += (s, e) => ShowNextForm<LoginContentForm>();
                contentFlow.Controls.Add(_backLink);

                _errorLabel = new Label
                {
                    Name = "lblError",
                    AutoSize = true,
                    MaximumSize = new Size(ContentWidth, 0),
                    Font = new Font("Segoe UI", 10),
                    ForeColor = Color.FromArgb(255, 107, 107),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Visible = false,
                    Margin = new Padding(0)
                };
                contentFlow.Controls.Add(_errorLabel);

                ActiveControl = _codeTextBox;
            }
            finally
            {
                contentFlow.ResumeLayout(true);
                mainPanel.ResumeLayout(true);
                ResumeLayout(true);
            }

            _resendAttempts = 0;
            _rateLimitResetTime = DateTime.Now.AddMinutes(30);
            UpdateRateLimitDisplay();
        }


        private void CodeTextBox_TextChanged(object sender, EventArgs e)
        {
            if (_codeTextBox == null)
            {
                return;
            }

            string digitsOnly = Regex.Replace(_codeTextBox.Text, @"[^\d]", string.Empty);
            if (digitsOnly != _codeTextBox.Text)
            {
                int caret = _codeTextBox.SelectionStart - (_codeTextBox.Text.Length - digitsOnly.Length);
                _codeTextBox.Text = digitsOnly;
                _codeTextBox.SelectionStart = Math.Max(caret, 0);
            }

            SetValidationState(_codeTextBox, ValidationState.Neutral);
            ClearErrorDisplay();
        }

        private async void BtnVerify_Click(object sender, EventArgs e)
        {
            if (_codeTextBox == null)
            {
                return;
            }

            string code = _codeTextBox.Text?.Trim() ?? string.Empty;

            ClearErrorDisplay();
            ResetValidationStates(_codeTextBox);

            if (string.IsNullOrEmpty(code))
            {
                ShowError("Vui lòng nhập mã xác minh", _codeTextBox);
                _codeTextBox.Focus();
                return;
            }

            if (code.Length != 6)
            {
                ShowError("Mã xác minh phải có 6 chữ số", _codeTextBox);
                _codeTextBox.Focus();
                return;
            }

            Cursor previousCursor = Cursor;

            try
            {
                if (_verifyButton != null)
                {
                    _verifyButton.Enabled = false;
                }

                Cursor = Cursors.WaitCursor;

                EmailVerificationService.VerificationStatus status =
                    await verificationService.VerifyCodeAsync(userEmail, code);

                switch (status)
                {
                    case EmailVerificationService.VerificationStatus.Success:
                        SetValidationState(_codeTextBox, ValidationState.Success);
                        MessageBox.Show("Xác minh thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        ShowNextForm(new FormResetPassword(userEmail));
                        break;
                    case EmailVerificationService.VerificationStatus.NotRequested:
                        ShowError("Không tìm thấy yêu cầu xác thực. Vui lòng gửi lại mã.", _codeTextBox);
                        _codeTextBox.Focus();
                        break;
                    case EmailVerificationService.VerificationStatus.Expired:
                        ShowError("Mã xác minh đã hết hạn. Vui lòng gửi lại mã.", _codeTextBox);
                        _codeTextBox.Focus();
                        break;
                    default:
                        ShowError("Mã xác minh không chính xác", _codeTextBox);
                        _codeTextBox.Focus();
                        break;
                }
            }
            catch (InvalidOperationException ex)
            {
                ShowError(ex.Message, _codeTextBox);
                _codeTextBox.Focus();
            }
            catch (Exception ex)
            {
                ShowError($"Không thể xác minh mã: {ex.Message}", _codeTextBox);
                _codeTextBox.Focus();
            }
            finally
            {
                Cursor = previousCursor;
                if (_verifyButton != null)
                {
                    _verifyButton.Enabled = true;
                }
            }
        }

        private async void ResendLink_Click(object sender, EventArgs e)
        {
            // Check rate limiting (3 attempts per 30 minutes)
            if (DateTime.Now < _rateLimitResetTime && _resendAttempts >= 3)
            {
                TimeSpan remaining = _rateLimitResetTime - DateTime.Now;
                int minutesLeft = (int)Math.Ceiling(remaining.TotalMinutes);
                ShowError($"Bạn đã vượt quá giới hạn gửi lại mã.\nVui lòng thử lại sau {minutesLeft} phút.", _codeTextBox);
                
                if (_rateLimitLabel != null)
                {
                    _rateLimitLabel.Text = $"Cảnh báo: hãy thử lại sau {minutesLeft} phút.";
                    _rateLimitLabel.Visible = true;
                    _rateLimitLabel.ForeColor = Color.FromArgb(255, 107, 107);  // Đỏ
                }
                return;
            }

            // Reset rate limit if window expired
            if (DateTime.Now >= _rateLimitResetTime)
            {
                _resendAttempts = 0;
                _rateLimitResetTime = DateTime.Now.AddMinutes(30);
            }

            if (_codeTextBox != null)
            {
                _codeTextBox.Text = string.Empty;
                ResetValidationStates(_codeTextBox);
            }

            ClearErrorDisplay();

            Cursor previousCursor = Cursor;

            try
            {
                if (_resendLink != null)
                {
                    _resendLink.Enabled = false;
                }
                Cursor = Cursors.WaitCursor;

                await verificationService.ResendCodeAsync(userEmail);

                _resendAttempts++;
                int attemptsLeft = 3 - _resendAttempts;

                // Reset countdown
                _expirationTime = DateTime.Now.AddMinutes(5);
                _remainingSeconds = 300;
                UpdateCountdownDisplay();

                // Cập nhật số lần gửi
                int timesSent = _resendAttempts + 1;  // +1 vì lần đầu cũng tính
                _rateLimitLabel.Text = $"Lần gửi: {timesSent}/3";
                _rateLimitLabel.Visible = true;
                
                string message = $"Mã xác minh mới đã được gửi!\n\nSố lần gửi: {timesSent}/3";
                MessageBox.Show(message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

                if (attemptsLeft <= 0)
                {
                    _rateLimitLabel.Text = "Cảnh báo: không thể gửi tiếp. Hãy thử lại sau 30 phút.";
                    _rateLimitLabel.ForeColor = Color.FromArgb(255, 107, 107);  // Đổi màu đỏ
                }
            }
            catch (ConfigurationErrorsException ex)
            {
                ShowError($"Cấu hình email chưa đầy đủ:\n{ex.Message}", _codeTextBox);
            }
            catch (InvalidOperationException ex)
            {
                ShowError(ex.Message, _codeTextBox);
            }
            catch (Exception ex)
            {
                ShowError($"Không thể gửi mã xác thực:\n{ex.Message}", _codeTextBox);
            }
            finally
            {
                Cursor = previousCursor;
                if (_resendLink != null)
                {
                    _resendLink.Enabled = true;
                }
            }
        }

        private void CountdownTimer_Tick(object sender, EventArgs e)
        {
            TimeSpan remaining = _expirationTime - DateTime.Now;
            
            if (remaining.TotalSeconds <= 0)
            {
                _countdownTimer?.Stop();
                _countdownLabel.Text = "0:00";
                _countdownLabel.ForeColor = Color.FromArgb(220, 38, 38);
                _noteLabel.Text = "Mã xác minh đã hết thời gian!\nVui lòng gửi lại mã mới.";
                _noteLabel.ForeColor = Color.FromArgb(220, 38, 38);
                ShowError("Mã xác minh đã hết hạn.\nVui lòng gửi lại mã mới.", _codeTextBox);
                if (_verifyButton != null)
                {
                    _verifyButton.Enabled = false;
                }
                return;
            }

            _remainingSeconds = (int)remaining.TotalSeconds;
            UpdateCountdownDisplay();
        }

        private void UpdateCountdownDisplay()
        {
            if (_countdownLabel == null) return;

            int minutes = _remainingSeconds / 60;
            int seconds = _remainingSeconds % 60;
            _countdownLabel.Text = $"{minutes}:{seconds:D2}";

            // Change color based on time remaining
            if (_remainingSeconds <= 60)
            {
                _countdownLabel.ForeColor = Color.FromArgb(220, 38, 38); // Red
            }
            else if (_remainingSeconds <= 120)
            {
                _countdownLabel.ForeColor = Color.FromArgb(255, 167, 38); // Orange
            }
            else
            {
                _countdownLabel.ForeColor = Color.FromArgb(37, 99, 235); // Blue
            }
        }

        private void UpdateRateLimitDisplay()
        {
            if (_rateLimitLabel == null)
            {
                return;
            }

            _rateLimitLabel.ForeColor = Color.FromArgb(210, 219, 255);
            int attemptsLeft = Math.Max(3 - _resendAttempts, 0);
            _rateLimitLabel.Text = $"Lần gửi còn lại: {attemptsLeft}/3";
            _rateLimitLabel.Visible = true;
        }

        private void ShowError(string message, params TextBox[] inputs)
        {
            if (_errorLabel != null)
            {
                _errorLabel.Text = message;
                _errorLabel.Visible = true;
            }

            if (inputs == null)
            {
                return;
            }

            foreach (TextBox input in inputs)
            {
                SetValidationState(input, ValidationState.Error);
            }
        }

        private void ClearErrorDisplay()
        {
            if (_errorLabel == null)
            {
                return;
            }

            if (!_errorLabel.Visible && string.IsNullOrEmpty(_errorLabel.Text))
            {
                return;
            }

            _errorLabel.Visible = false;
            _errorLabel.Text = string.Empty;
        }


        private void ShowNextForm<TForm>() where TForm : Form, new()
        {
            AuthNavigationManager.Navigate<TForm>(this);
        }

        private void ShowNextForm(Form form)
        {
            AuthNavigationManager.Navigate(form, this);
        }

    }
}
