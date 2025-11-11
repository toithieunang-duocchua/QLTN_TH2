using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using QLTN.Controls;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Forms
{
    public partial class LoginContentForm : ThemedForm, IAuthView
    {
        private static readonly Color ContentGradientTop = Color.FromArgb(26, 32, 74);
        private static readonly Color ContentGradientBottom = Color.FromArgb(17, 21, 54);
        private static readonly Color AccentGlowPrimary = Color.FromArgb(140, 72, 118, 255);
        private static readonly Color AccentGlowSecondary = Color.FromArgb(95, 56, 189, 248);
        private static readonly Color PanelFillTop = Color.FromArgb(210, 30, 41, 92);
        private static readonly Color PanelFillBottom = Color.FromArgb(190, 18, 24, 61);
        private static readonly Color PanelBorderColor = Color.FromArgb(140, 180, 198, 255);

        /// <summary>
        /// Event được gọi khi login thành công
        /// </summary>
        public static event Action<User> OnLoginSuccess;
        private const int ContentWidth = 320;
        private static readonly Size TargetFormSize = new Size(1024, 720);
        private readonly UserService userService = new UserService();

        private Panel _mainPanel;
        private Label _titleLabel;
        private Label _phoneLabel;
        private StyledTextBox _phoneTextBox;
        private Label _passwordLabel;
        private Panel _passwordInputPanel;
        private StyledTextBox _passwordTextBox;
        private PasswordToggleButton _passwordToggleButton;
        private Button _loginButton;
        private LinkLabel _forgotPasswordLink;
        private LinkLabel _registerLink;
        private Label _phoneErrorLabel;
        private Label _passwordErrorLabel;
        private Label _globalAlertLabel;
        private string _globalErrorMessage = string.Empty;
        private string _globalWarningMessage = string.Empty;

        public LoginContentForm()
        {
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

        protected override Color BackgroundGradientTopColor => ContentGradientTop;
        protected override Color BackgroundGradientBottomColor => ContentGradientBottom;

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Khi design mode, không vẽ nền đen từ ThemedForm
            if (DesignMode)
            {
                e.Graphics.Clear(BackColor);
                return;
            }
            
            base.OnPaintBackground(e);
            DrawAccentGlows(e.Graphics);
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

            Text = "Đăng nhập - Hệ thống QLTN";
            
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
            _mainPanel = CreateFrostedPanel(new Size(420, 500), 20);
            _mainPanel.Anchor = AnchorStyles.None;
            _mainPanel.MinimumSize = new Size(420, 0);
            _mainPanel.MaximumSize = new Size(420, int.MaxValue);
            Controls.Add(_mainPanel);
            AttachCentering(_mainPanel);

            _titleLabel = new Label
            {
                Text = "Đăng Nhập",
                Font = new Font("Segoe UI", 26, FontStyle.Bold),
                ForeColor = Color.FromArgb(240, 244, 255),
                Size = new Size(_mainPanel.Width, 50),
                TextAlign = ContentAlignment.MiddleCenter
            };
            _mainPanel.Controls.Add(_titleLabel);

            _phoneLabel = CreateCenteredLabel("Số điện thoại", _mainPanel.Width, 0);
            _mainPanel.Controls.Add(_phoneLabel);

            _phoneTextBox = new StyledTextBox
            {
                Name = "txtPhone",
                Size = new Size(ContentWidth, 36),
                Font = new Font("Segoe UI", 12),
                MaxLength = 11
            };
            StyleInputTextBox(_phoneTextBox);
            ApplyLightInputPalette(_phoneTextBox);
            _phoneTextBox.TextChanged += PhoneTextBox_TextChanged;
            _mainPanel.Controls.Add(_phoneTextBox);

            _phoneErrorLabel = CreateFieldErrorLabel(ContentWidth, ContentAlignment.MiddleLeft);
            _phoneErrorLabel.ForeColor = Color.FromArgb(255, 107, 107);
            _mainPanel.Controls.Add(_phoneErrorLabel);

            _passwordLabel = CreateCenteredLabel("Mật khẩu", _mainPanel.Width, 0);
            _mainPanel.Controls.Add(_passwordLabel);

            _passwordTextBox = new StyledTextBox
            {
                Name = "txtPassword",
                Font = new Font("Segoe UI", 12),
                UseSystemPasswordChar = true,
                MaxLength = 50
            };
            StyleInputTextBox(_passwordTextBox);
            ApplyLightInputPalette(_passwordTextBox);
            _passwordTextBox.TextChanged += (s, e) =>
            {
                SetValidationState(_passwordTextBox, ValidationState.Neutral);
                if (_passwordErrorLabel != null)
                {
                    _passwordErrorLabel.Visible = false;
                    _passwordErrorLabel.Text = string.Empty;
                    _passwordErrorLabel.Height = 0;
                    ReflowLayout();
                }
            };
            _passwordTextBox.KeyDown += PasswordTextBox_KeyDown;
            _passwordTextBox.KeyUp += PasswordTextBox_KeyUp;
            _passwordInputPanel = CreatePasswordInputContainer(_passwordTextBox, ContentWidth, out _passwordToggleButton);
            _passwordToggleButton.PasswordVisibilityChanged += PasswordToggleButton_PasswordVisibilityChanged;
            _mainPanel.Controls.Add(_passwordInputPanel);

            _passwordErrorLabel = CreateFieldErrorLabel(ContentWidth, ContentAlignment.MiddleLeft);
            _passwordErrorLabel.ForeColor = Color.FromArgb(255, 107, 107);
            _mainPanel.Controls.Add(_passwordErrorLabel);

            _globalAlertLabel = CreateFieldErrorLabel(ContentWidth, ContentAlignment.MiddleCenter);
            _globalAlertLabel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            _globalAlertLabel.ForeColor = Color.FromArgb(255, 107, 107);
            _mainPanel.Controls.Add(_globalAlertLabel);

            _loginButton = new Button
            {
                Name = "btnLogin",
                Text = "Đăng Nhập",
                Size = new Size(ContentWidth, 44),
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                Padding = new Padding(0, 2, 0, 2)
            };
            StylePrimaryButton(_loginButton);
            _loginButton.Click += BtnLogin_Click;
            _mainPanel.Controls.Add(_loginButton);
            AcceptButton = _loginButton;

            _forgotPasswordLink = CreateLinkLabel("Quên mật khẩu?", 0, _mainPanel.Width);
            _forgotPasswordLink.Click += (s, e) => ShowNextForm<FormForgotPassword>();
            _mainPanel.Controls.Add(_forgotPasswordLink);

            _registerLink = CreateLinkLabel("Chưa có tài khoản? Đăng ký ngay", 0, _mainPanel.Width);
            _registerLink.Click += (s, e) => ShowNextForm<FormRegister>();
            _mainPanel.Controls.Add(_registerLink);

            ReflowLayout();
            UpdateCapsLockWarning();

            ActiveControl = _phoneTextBox;
        }

        private Label CreateCenteredLabel(string text, int parentWidth, int y)
        {
            int width = Math.Min(ContentWidth, parentWidth);
            int left = CenterContentX(parentWidth, width);
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.White,
                Size = new Size(width, 20),
                Location = new Point(left, y),
                TextAlign = ContentAlignment.MiddleLeft
            };
        }

        private LinkLabel CreateLinkLabel(string text, int y, int parentWidth)
        {
            int width = Math.Min(ContentWidth, parentWidth);
            LinkLabel link = new LinkLabel
            {
                Text = text,
                Font = new Font("Segoe UI", 10),
                AutoSize = false,
                Size = new Size(width, 20),
                Location = new Point(CenterContentX(parentWidth, width), y),
                TextAlign = ContentAlignment.MiddleCenter
            };
            StyleMutedLink(link);
            link.ForeColor = Color.FromArgb(240, 244, 255); // Màu sáng giống text label
            link.LinkColor = Color.FromArgb(240, 244, 255); // Màu sáng giống text label
            link.VisitedLinkColor = Color.FromArgb(240, 244, 255);
            link.ActiveLinkColor = Color.FromArgb(255, 255, 255); // Trắng khi hover
            return link;
        }

        private void PhoneTextBox_TextChanged(object sender, EventArgs e)
        {
            if (_phoneTextBox == null)
            {
                return;
            }

            string digitsOnly = Regex.Replace(_phoneTextBox.Text, @"[^\d]", string.Empty);
            if (digitsOnly != _phoneTextBox.Text)
            {
                int caret = _phoneTextBox.SelectionStart - (_phoneTextBox.Text.Length - digitsOnly.Length);
                _phoneTextBox.Text = digitsOnly;
                _phoneTextBox.SelectionStart = Math.Max(caret, 0);
            }

            SetValidationState(_phoneTextBox, ValidationState.Neutral);
            if (_phoneErrorLabel != null)
            {
                _phoneErrorLabel.Visible = false;
                _phoneErrorLabel.Text = string.Empty;
                _phoneErrorLabel.Height = 0;
                ReflowLayout();
            }

            ClearGlobalError();
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            if (_phoneTextBox == null || _passwordTextBox == null)
            {
                return;
            }

            string phone = _phoneTextBox.Text?.Trim() ?? string.Empty;
            string password = _passwordTextBox.Text ?? string.Empty;

            ClearErrorDisplay();
            ResetValidationStates(_phoneTextBox, _passwordTextBox);

            if (string.IsNullOrWhiteSpace(phone))
            {
                ShowError("Vui lòng nhập số điện thoại", _phoneTextBox, _phoneErrorLabel);
                _phoneTextBox.Focus();
                return;
            }

            if (!phone.StartsWith("0"))
            {
                ShowError("Số điện thoại phải bắt đầu bằng số 0", _phoneTextBox, _phoneErrorLabel);
                _phoneTextBox.Focus();
                return;
            }

            if (phone.Length != 10 && phone.Length != 11)
            {
                ShowError("Số điện thoại phải có 10 hoặc 11 chữ số", _phoneTextBox, _phoneErrorLabel);
                _phoneTextBox.Focus();
                return;
            }

            if (!Regex.IsMatch(phone, @"^0\d{9,10}$"))
            {
                ShowError("Số điện thoại không hợp lệ", _phoneTextBox, _phoneErrorLabel);
                _phoneTextBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ShowError("Vui lòng nhập mật khẩu", _passwordTextBox, _passwordErrorLabel);
                _passwordTextBox.Focus();
                return;
            }

            try
            {
                LoginRequest request = new LoginRequest
                {
                    Phone = phone,
                    Password = password
                };

                if (userService.Authenticate(request))
                {
                    // Lấy thông tin user từ database
                    User user = userService.GetUserByPhone(phone);
                    if (user != null)
                    {
                        MessageBox.Show("Đăng nhập thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        SetValidationState(_passwordTextBox, ValidationState.Success);
                        
                        // Gọi event để thông báo login thành công
                        OnLoginSuccess?.Invoke(user);
                    }
                    else
                    {
                        SetValidationState(_phoneTextBox, ValidationState.Error);
                        SetValidationState(_passwordTextBox, ValidationState.Error);
                        ShowGlobalError("Không thể lấy thông tin người dùng");
                    }
                }
                else
                {
                    SetValidationState(_phoneTextBox, ValidationState.Error);
                    SetValidationState(_passwordTextBox, ValidationState.Error);
                    ShowGlobalError("Số điện thoại hoặc mật khẩu không chính xác");
                }
            }
            catch (Exception ex)
            {
                SetValidationState(_phoneTextBox, ValidationState.Error);
                SetValidationState(_passwordTextBox, ValidationState.Error);
                ShowGlobalError($"Lỗi xác thực: {ex.Message}");
            }
        }

        private void ShowError(string message, TextBox input, Label errorLabel)
        {
            if (errorLabel != null)
            {
                string wrappedMessage = WrapErrorMessage(message);
                errorLabel.Text = wrappedMessage;
                errorLabel.Visible = true;
                errorLabel.Height = MeasureLabelHeight(errorLabel, wrappedMessage);
                ReflowLayout();
            }

            if (input != null)
            {
                SetValidationState(input, ValidationState.Error);
            }
        }

        private void ShowGlobalError(string message)
        {
            _globalErrorMessage = message ?? string.Empty;
            UpdateGlobalAlertLabel();
        }

        private void ClearGlobalError()
        {
            if (string.IsNullOrEmpty(_globalErrorMessage))
            {
                return;
            }

            _globalErrorMessage = string.Empty;
            UpdateGlobalAlertLabel();
        }

        private void SetGlobalWarning(string message)
        {
            string normalized = message ?? string.Empty;
            if (string.Equals(_globalWarningMessage, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _globalWarningMessage = normalized;
            UpdateGlobalAlertLabel();
        }

        private void UpdateGlobalAlertLabel()
        {
            if (_globalAlertLabel == null)
            {
                return;
            }

            string messageToShow = !string.IsNullOrWhiteSpace(_globalErrorMessage)
                ? _globalErrorMessage
                : _globalWarningMessage;

            if (string.IsNullOrWhiteSpace(messageToShow))
            {
                if (_globalAlertLabel.Visible)
                {
                    _globalAlertLabel.Visible = false;
                    _globalAlertLabel.Text = string.Empty;
                    _globalAlertLabel.Height = 0;
                    ReflowLayout();
                }

                return;
            }

            string wrapped = WrapErrorMessage(messageToShow);
            _globalAlertLabel.Text = wrapped;
            _globalAlertLabel.ForeColor = !string.IsNullOrWhiteSpace(_globalErrorMessage)
                ? Color.FromArgb(255, 107, 107)
                : Color.FromArgb(255, 167, 38);
            _globalAlertLabel.Visible = true;
            _globalAlertLabel.Height = MeasureLabelHeight(_globalAlertLabel, wrapped);
            ReflowLayout();
        }

        private string WrapErrorMessage(string message)
        {
            if (string.IsNullOrEmpty(message))
                return message;

            // Nếu message quá dài, tách thành 2 dòng
            if (message.Length > 40)
            {
                // Tìm vị trí tốt nhất để tách (khoảng giữa, ưu tiên dấu cách hoặc dấu phẩy)
                int splitPos = message.Length / 2;
                int bestPos = splitPos;

                // Tìm dấu cách hoặc dấu phẩy gần vị trí giữa nhất
                for (int i = splitPos - 5; i <= splitPos + 5 && i < message.Length; i++)
                {
                    if (i > 0 && (message[i] == ' ' || message[i] == ',' || message[i] == ':'))
                    {
                        bestPos = i + 1;
                        break;
                    }
                }

                return message.Substring(0, bestPos).Trim() + "\n" + message.Substring(bestPos).Trim();
            }

            return message;
        }

        private void ClearErrorDisplay()
        {
            if (_phoneErrorLabel != null)
            {
                _phoneErrorLabel.Visible = false;
                _phoneErrorLabel.Text = string.Empty;
                _phoneErrorLabel.Height = 0;
            }

            if (_passwordErrorLabel != null)
            {
                _passwordErrorLabel.Visible = false;
                _passwordErrorLabel.Text = string.Empty;
                _passwordErrorLabel.Height = 0;
            }

            ClearGlobalError();
            ReflowLayout();
        }

        private void ReflowLayout()
        {
            if (_mainPanel == null)
            {
                return;
            }

            int panelTopPadding = _mainPanel.Padding.Top;
            const int titleSpacing = 36;
            const int labelToInputSpacing = 6;
            const int buttonSpacing = 16;
            const int linkSpacing = 10;
            int bottomPadding = _mainPanel.Padding.Bottom;

            int currentY = panelTopPadding;
            int availableWidth = Math.Max(_mainPanel.Width - _mainPanel.Padding.Horizontal, ContentWidth);
            int centerX = _mainPanel.Padding.Left + CenterContentX(availableWidth, ContentWidth);

            if (_titleLabel != null)
            {
                _titleLabel.Left = _mainPanel.Padding.Left;
                _titleLabel.Width = _mainPanel.Width - _mainPanel.Padding.Horizontal;
                _titleLabel.Top = currentY;
                currentY += _titleLabel.Height + titleSpacing;
            }

            if (_phoneLabel != null)
            {
                _phoneLabel.Left = centerX;
                _phoneLabel.Width = ContentWidth;
                _phoneLabel.Top = currentY;
                currentY = _phoneLabel.Bottom + labelToInputSpacing;
            }

            if (_phoneTextBox != null)
            {
                _phoneTextBox.Left = centerX;
                _phoneTextBox.Top = currentY;
                currentY = _phoneTextBox.Bottom + 4;
            }

            if (_phoneErrorLabel != null)
            {
                _phoneErrorLabel.Left = centerX;
                _phoneErrorLabel.Width = ContentWidth;
                _phoneErrorLabel.Top = currentY;
                if (_phoneErrorLabel.Visible && _phoneErrorLabel.Height > 0)
                {
                    currentY = _phoneErrorLabel.Bottom + 8;
                }
                else
                {
                    currentY += 4;
                }
            }

            if (_passwordLabel != null)
            {
                _passwordLabel.Left = centerX;
                _passwordLabel.Width = ContentWidth;
                _passwordLabel.Top = currentY;
                currentY = _passwordLabel.Bottom + labelToInputSpacing;
            }

            if (_passwordInputPanel != null)
            {
                _passwordInputPanel.Left = centerX;
                _passwordInputPanel.Top = currentY;
                _passwordInputPanel.Width = ContentWidth;
                currentY = _passwordInputPanel.Bottom + 4;
            }

            if (_passwordErrorLabel != null)
            {
                _passwordErrorLabel.Left = centerX;
                _passwordErrorLabel.Width = ContentWidth;
                _passwordErrorLabel.Top = currentY;
                if (_passwordErrorLabel.Visible && _passwordErrorLabel.Height > 0)
                {
                    currentY = _passwordErrorLabel.Bottom + 8;
                }
                else
                {
                    currentY += 4;
                }
            }

            if (_globalAlertLabel != null)
            {
                _globalAlertLabel.Left = _mainPanel.Padding.Left + CenterContentX(availableWidth, ContentWidth);
                _globalAlertLabel.Width = ContentWidth;
                _globalAlertLabel.Top = currentY;

                if (_globalAlertLabel.Visible && _globalAlertLabel.Height > 0)
                {
                    currentY = _globalAlertLabel.Bottom + 12;
                }
                else
                {
                    currentY += 4;
                }
            }
            else
            {
                currentY += 4;
            }
            
            currentY += buttonSpacing;

            if (_loginButton != null)
            {
                _loginButton.Left = centerX;
                _loginButton.Top = currentY;
                currentY = _loginButton.Bottom + linkSpacing;
            }

            if (_forgotPasswordLink != null)
            {
                _forgotPasswordLink.Left = _mainPanel.Padding.Left + CenterContentX(availableWidth, _forgotPasswordLink.Width);
                _forgotPasswordLink.Top = currentY;
                currentY = _forgotPasswordLink.Bottom + linkSpacing;
            }

            if (_registerLink != null)
            {
                _registerLink.Left = _mainPanel.Padding.Left + CenterContentX(availableWidth, _registerLink.Width);
                _registerLink.Top = currentY;
                currentY = _registerLink.Bottom + linkSpacing;
            }

            currentY += bottomPadding;

            _mainPanel.Height = Math.Max(currentY, _mainPanel.MinimumSize.Height);
            CenterControl(_mainPanel);
        }

        private static int MeasureLabelHeight(Label label, string message)
        {
            if (label == null || string.IsNullOrEmpty(message))
            {
                return 0;
            }

            Size proposedSize = new Size(ContentWidth, int.MaxValue);
            Size measuredSize = TextRenderer.MeasureText(
                message,
                label.Font,
                proposedSize,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

            return Math.Max(measuredSize.Height, label.Font.Height);
        }

        private void ShowNextForm<TForm>() where TForm : Form, new()
        {
            AuthNavigationManager.Navigate<TForm>(this);
        }

        private void ShowNextForm(Form form)
        {
            if (form == null)
            {
                return;
            }

            if (form is FormMainSystem)
            {
                // Navigate the main system into the current host panel so there is no separate top-level window
                AuthNavigationManager.Navigate<FormMainSystem>(this);
                return;
            }

            AuthNavigationManager.Navigate(form, this);
        }

        private void PasswordToggleButton_PasswordVisibilityChanged(object sender, bool visible)
        {
            if (_passwordTextBox == null)
            {
                return;
            }

            bool wasFocused = _passwordTextBox.Focused;
            _passwordTextBox.UseSystemPasswordChar = !visible;

            if (wasFocused)
            {
                _passwordTextBox.SelectionStart = _passwordTextBox.TextLength;
            }
        }

        private void PasswordTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            UpdateCapsLockWarning();
        }

        private void PasswordTextBox_KeyUp(object sender, KeyEventArgs e)
        {
            UpdateCapsLockWarning();
        }

        private void UpdateCapsLockWarning()
        {
            bool capsLockOn = Control.IsKeyLocked(Keys.CapsLock);
            SetGlobalWarning(capsLockOn ? "Cảnh báo: Caps Lock đang bật" : string.Empty);
        }

        void IAuthView.PrepareForDisplay()
        {
            ClearErrorDisplay();

            if (_phoneTextBox != null)
            {
                _phoneTextBox.Text = string.Empty;
            }

            if (_passwordTextBox != null)
            {
                _passwordTextBox.Text = string.Empty;
                _passwordTextBox.UseSystemPasswordChar = true;
            }

            _passwordToggleButton?.SetPasswordVisible(false);

            ResetValidationStates(_phoneTextBox, _passwordTextBox);

            if (_loginButton != null)
            {
                AcceptButton = _loginButton;
            }

            if (_phoneTextBox != null)
            {
                ActiveControl = _phoneTextBox;
                _phoneTextBox.Focus();
            }

            UpdateCapsLockWarning();
            ReflowLayout();
        }

        private bool _isSetup = false;

        private void LoginContentForm_Load(object sender, System.EventArgs e)
        {
            // Không cần gọi SetupForm ở đây vì đã gọi trong constructor
        }

        private Panel CreateFrostedPanel(Size size, int cornerRadius)
        {
            Panel panel = new Panel
            {
                Size = size,
                BackColor = Color.Transparent,
                Padding = new Padding(36, 32, 36, 32)
            };

            panel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
                if (rect.Width <= 0 || rect.Height <= 0)
                {
                    return;
                }

                using (GraphicsPath path = BuildRoundedRectangle(rect, cornerRadius))
                {
                    using (LinearGradientBrush brush = new LinearGradientBrush(
                               rect,
                               PanelFillTop,
                               PanelFillBottom,
                               LinearGradientMode.Vertical))
                    {
                        e.Graphics.FillPath(brush, path);
                    }

                    using (Pen border = new Pen(PanelBorderColor, 1.4f))
                    {
                        e.Graphics.DrawPath(border, path);
                    }

                    // Inner highlight for glass effect
                    Rectangle inner = new Rectangle(rect.X + 6, rect.Y + 6, rect.Width - 12, rect.Height - 12);
                    using (GraphicsPath innerPath = BuildRoundedRectangle(inner, Math.Max(8, cornerRadius - 6)))
                    using (LinearGradientBrush innerBrush = new LinearGradientBrush(
                               inner,
                               Color.FromArgb(80, Color.White),
                               Color.FromArgb(15, Color.White),
                               LinearGradientMode.Vertical))
                    {
                        e.Graphics.FillPath(innerBrush, innerPath);
                    }
                }
            };

            panel.Resize += (_, __) => panel.Invalidate();
            return panel;
        }

        private static GraphicsPath BuildRoundedRectangle(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            Size size = new Size(diameter, diameter);
            Rectangle arc = new Rectangle(rect.Location, size);

            path.AddArc(arc, 180, 90);
            arc.X = rect.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = rect.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = rect.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void DrawAccentGlows(Graphics graphics)
        {
            if (graphics == null)
            {
                return;
            }

            int width = ClientSize.Width;
            int height = ClientSize.Height;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            SmoothingMode original = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF topGlow = new RectangleF(
                -0.25f * width,
                -0.35f * height,
                width * 0.8f,
                height * 1.0f);

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(topGlow);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = AccentGlowPrimary;
                    brush.SurroundColors = new[] { Color.FromArgb(0, AccentGlowPrimary) };
                    graphics.FillPath(brush, path);
                }
            }

            RectangleF bottomGlow = new RectangleF(
                width * 0.35f,
                height * 0.35f,
                width * 0.9f,
                height * 0.95f);

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(bottomGlow);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = AccentGlowSecondary;
                    brush.SurroundColors = new[] { Color.FromArgb(0, AccentGlowSecondary) };
                    graphics.FillPath(brush, path);
                }
            }

            graphics.SmoothingMode = original;
        }
    }
}
