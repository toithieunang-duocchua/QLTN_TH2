using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using QLTN.Controls;
using QLTN.Database;
using QLTN.Utilities;

namespace QLTN.Forms
{
    public partial class FormResetPassword : ThemedForm, IAuthView
    {
        private static readonly Color ContentGradientTop = Color.FromArgb(26, 32, 74);
        private static readonly Color ContentGradientBottom = Color.FromArgb(17, 21, 54);
        private static readonly Color AccentGlowPrimary = Color.FromArgb(140, 72, 118, 255);
        private static readonly Color AccentGlowSecondary = Color.FromArgb(95, 56, 189, 248);
        private static readonly Color PanelFillTop = Color.FromArgb(210, 30, 41, 92);
        private static readonly Color PanelFillBottom = Color.FromArgb(190, 18, 24, 61);
        private static readonly Color PanelBorderColor = Color.FromArgb(140, 180, 198, 255);

        private const int ContentWidth = 320;
        private static readonly Size TargetFormSize = new Size(1024, 720);
        private readonly string userEmail;
        private Panel _mainPanel;
        private Label _titleLabel;
        private Label _instructionLabel;
        private Label _newPasswordLabel;
        private Label _confirmPasswordLabel;
        private Panel _newPasswordInputPanel;
        private StyledTextBox _newPasswordTextBox;
        private PasswordToggleButton _newPasswordToggle;
        private Panel _confirmPasswordInputPanel;
        private StyledTextBox _confirmPasswordTextBox;
        private PasswordToggleButton _confirmPasswordToggle;
        private Label _strengthLabel;
        private Label _errorLabel;
        private Button _completeButton;
        private LinkLabel _backLink;

        public FormResetPassword(string email)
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

        private bool _isSetup = false;

        private void FormResetPassword_Load(object sender, System.EventArgs e)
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

            Text = "Đặt lại mật khẩu - Hệ thống QLTN";
            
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

            _mainPanel = CreateAuthFrostedPanel(new Size(420, 500), 20, PanelFillTop, PanelFillBottom, PanelBorderColor);
            _mainPanel.Anchor = AnchorStyles.None;
            _mainPanel.MinimumSize = new Size(420, 0);
            _mainPanel.MaximumSize = new Size(420, int.MaxValue);
            _mainPanel.Padding = new Padding(36, 32, 36, 32);
            Controls.Add(_mainPanel);
            AttachCentering(_mainPanel);

            _titleLabel = new Label
            {
                Name = "lblTitle",
                Text = "Đặt lại mật khẩu",
                Font = new Font("Segoe UI", 26, FontStyle.Bold),
                ForeColor = Color.FromArgb(240, 244, 255),
                Size = new Size(_mainPanel.Width, 50),
                TextAlign = ContentAlignment.MiddleCenter
            };
            _mainPanel.Controls.Add(_titleLabel);

            _instructionLabel = new Label
            {
                Text = $"Nhập mật khẩu mới cho tài khoản\n{userEmail}",
                Font = new Font("Segoe UI", 11),
                ForeColor = Color.White,
                Size = new Size(ContentWidth, 0),
                MaximumSize = new Size(ContentWidth, 0),
                TextAlign = ContentAlignment.MiddleCenter
            };
            _mainPanel.Controls.Add(_instructionLabel);

            _newPasswordLabel = CreateCenteredLabel("Mật khẩu mới", _mainPanel.Width, 0);
            _mainPanel.Controls.Add(_newPasswordLabel);

            _newPasswordTextBox = CreatePasswordTextBox("txtNewPassword");
            _newPasswordTextBox.TextChanged += PasswordTextBox_TextChanged;
            _newPasswordTextBox.TextChanged += PasswordFields_TextChanged;
            _newPasswordInputPanel = CreatePasswordInputContainer(_newPasswordTextBox, ContentWidth, out _newPasswordToggle);
            _newPasswordToggle.SetPasswordVisible(false);
            _newPasswordToggle.PasswordVisibilityChanged += (s, visible) =>
            {
                if (_newPasswordTextBox != null)
                {
                    bool wasFocused = _newPasswordTextBox.Focused;
                    _newPasswordTextBox.UseSystemPasswordChar = !visible;
                    if (wasFocused)
                    {
                        _newPasswordTextBox.SelectionStart = _newPasswordTextBox.TextLength;
                    }
                }
            };
            _mainPanel.Controls.Add(_newPasswordInputPanel);

            _strengthLabel = new Label
            {
                Name = "lblStrength",
                AutoSize = true,
                MaximumSize = new Size(ContentWidth, 0),
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(228, 236, 255),
                Visible = false
            };
            _mainPanel.Controls.Add(_strengthLabel);

            _confirmPasswordLabel = CreateCenteredLabel("Xác nhận mật khẩu mới", _mainPanel.Width, 0);
            _mainPanel.Controls.Add(_confirmPasswordLabel);

            _confirmPasswordTextBox = CreatePasswordTextBox("txtConfirmPassword");
            _confirmPasswordTextBox.TextChanged += PasswordFields_TextChanged;
            _confirmPasswordInputPanel = CreatePasswordInputContainer(_confirmPasswordTextBox, ContentWidth, out _confirmPasswordToggle);
            _confirmPasswordToggle.SetPasswordVisible(false);
            _confirmPasswordToggle.PasswordVisibilityChanged += (s, visible) =>
            {
                if (_confirmPasswordTextBox != null)
                {
                    bool wasFocused = _confirmPasswordTextBox.Focused;
                    _confirmPasswordTextBox.UseSystemPasswordChar = !visible;
                    if (wasFocused)
                    {
                        _confirmPasswordTextBox.SelectionStart = _confirmPasswordTextBox.TextLength;
                    }
                }
            };
            _mainPanel.Controls.Add(_confirmPasswordInputPanel);

            _errorLabel = new Label
            {
                Name = "lblError",
                AutoSize = true,
                MaximumSize = new Size(ContentWidth, 0),
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.FromArgb(255, 107, 107),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
            _mainPanel.Controls.Add(_errorLabel);

            _completeButton = new Button
            {
                Name = "btnComplete",
                Text = "Hoàn tất",
                Size = new Size(ContentWidth, 44),
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                Padding = new Padding(0, 2, 0, 2)
            };
            StylePrimaryButton(_completeButton);
            _completeButton.Click += BtnComplete_Click;
            _mainPanel.Controls.Add(_completeButton);
            AcceptButton = _completeButton;

            _backLink = CreateLinkLabel("Quay lại đăng nhập", 0, _mainPanel.Width);
            _backLink.Click += (s, e) => ShowNextForm<LoginContentForm>();
            _mainPanel.Controls.Add(_backLink);

            ReflowLayout();

            ActiveControl = _newPasswordTextBox;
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
            const int sectionSpacing = 12;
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

            if (_instructionLabel != null)
            {
                _instructionLabel.Left = centerX;
                _instructionLabel.Width = ContentWidth;
                _instructionLabel.Top = currentY;
                _instructionLabel.Height = MeasureLabelHeight(_instructionLabel, _instructionLabel.Text);
                currentY = _instructionLabel.Bottom + sectionSpacing;
            }

            if (_newPasswordLabel != null)
            {
                _newPasswordLabel.Left = centerX;
                _newPasswordLabel.Width = ContentWidth;
                _newPasswordLabel.Top = currentY;
                currentY = _newPasswordLabel.Bottom + labelToInputSpacing;
            }

            if (_newPasswordInputPanel != null)
            {
                _newPasswordInputPanel.Left = centerX;
                _newPasswordInputPanel.Top = currentY;
                _newPasswordInputPanel.Width = ContentWidth;
                currentY = _newPasswordInputPanel.Bottom + 4;
            }

            if (_strengthLabel != null)
            {
                _strengthLabel.Left = centerX;
                _strengthLabel.MaximumSize = new Size(ContentWidth, 0);
                _strengthLabel.Top = currentY;
                if (_strengthLabel.Visible && _strengthLabel.Height > 0)
                {
                    currentY = _strengthLabel.Bottom + 8;
                }
                else
                {
                    currentY += 4;
                }
            }

            if (_confirmPasswordLabel != null)
            {
                _confirmPasswordLabel.Left = centerX;
                _confirmPasswordLabel.Width = ContentWidth;
                _confirmPasswordLabel.Top = currentY;
                currentY = _confirmPasswordLabel.Bottom + labelToInputSpacing;
            }

            if (_confirmPasswordInputPanel != null)
            {
                _confirmPasswordInputPanel.Left = centerX;
                _confirmPasswordInputPanel.Top = currentY;
                _confirmPasswordInputPanel.Width = ContentWidth;
                currentY = _confirmPasswordInputPanel.Bottom + sectionSpacing;
            }

            if (_errorLabel != null)
            {
                _errorLabel.Left = centerX;
                _errorLabel.Width = ContentWidth;
                _errorLabel.Top = currentY;
                if (_errorLabel.Visible && _errorLabel.Height > 0)
                {
                    currentY = _errorLabel.Bottom + sectionSpacing;
                }
                else
                {
                    currentY += 4;
                }
            }

            if (_completeButton != null)
            {
                _completeButton.Left = centerX;
                _completeButton.Top = currentY;
                currentY = _completeButton.Bottom + linkSpacing;
            }

            if (_backLink != null)
            {
                _backLink.Left = centerX;
                _backLink.Top = currentY;
                currentY = _backLink.Bottom + linkSpacing;
            }

            currentY += bottomPadding;

            _mainPanel.Height = Math.Max(currentY, _mainPanel.MinimumSize.Height);
            CenterControl(_mainPanel);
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
            link.ActiveLinkColor = Color.FromArgb(255, 255, 255); // Trắng khi hover
            link.VisitedLinkColor = Color.FromArgb(240, 244, 255);
            return link;
        }

        private StyledTextBox CreatePasswordTextBox(string controlName)
        {
            StyledTextBox textBox = new StyledTextBox
            {
                Name = controlName,
                Size = new Size(ContentWidth, 36),
                Font = new Font("Segoe UI", 12),
                UseSystemPasswordChar = true,
                Margin = new Padding(0, 0, 0, 12)
            };
            StyleInputTextBox(textBox);
            ApplyLightInputPalette(textBox);
            textBox.TextChanged += (s, e) => SetValidationState((TextBox)s, ValidationState.Neutral);
            return textBox;
        }

        private void PasswordFields_TextChanged(object sender, EventArgs e)
        {
            ClearErrorDisplay();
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
            _errorLabel.Height = 0;

            // layout handled by flow panel
        }

        private int MeasureLabelHeight(Label label, string message)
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

        private void PasswordTextBox_TextChanged(object sender, EventArgs e)
        {
            if (_strengthLabel == null)
            {
                return;
            }

            TextBox passwordTextBox = sender as TextBox;
            if (passwordTextBox == null)
            {
                return;
            }

            string password = passwordTextBox.Text;
            PasswordStrengthInfo info = PasswordStrengthHelper.Evaluate(password);

            if (info.IsEmpty)
            {
                _strengthLabel.Text = string.Empty;
                _strengthLabel.ForeColor = Color.FromArgb(180, 180, 180);
                _strengthLabel.Visible = false;
                _strengthLabel.Height = 0;
                // Flow layout handles positioning automatically
                return;
            }

            _strengthLabel.Text = info.Message;
            _strengthLabel.ForeColor = info.Color;
            _strengthLabel.Visible = true;
            _strengthLabel.Height = MeasureLabelHeight(_strengthLabel, _strengthLabel.Text);
            // Flow layout handles positioning automatically
        }

        private bool IsStrongPassword(string password)
        {
            PasswordStrengthInfo info = PasswordStrengthHelper.Evaluate(password);
            return info.HasAllEssentialRequirements;
        }

        private void BtnComplete_Click(object sender, EventArgs e)
        {
            if (_newPasswordTextBox == null || _confirmPasswordTextBox == null)
            {
                return;
            }

            string newPassword = _newPasswordTextBox.Text;
            string confirmPassword = _confirmPasswordTextBox.Text;

            ClearErrorDisplay();
            ResetValidationStates(_newPasswordTextBox, _confirmPasswordTextBox);

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                ShowError("Vui lòng nhập mật khẩu mới", _newPasswordTextBox);
                _newPasswordTextBox.Focus();
                return;
            }

            if (!IsStrongPassword(newPassword))
            {
                ShowError("Mật khẩu mới phải đủ mạnh (>=8 ký tự, có chữ hoa, chữ thường, chữ số và ký tự đặc biệt)", _newPasswordTextBox);
                _newPasswordTextBox.Focus();
                return;
            }
            SetValidationState(_newPasswordTextBox, ValidationState.Success);

            if (string.IsNullOrWhiteSpace(confirmPassword))
            {
                ShowError("Vui lòng xác nhận mật khẩu mới", _confirmPasswordTextBox);
                _confirmPasswordTextBox.Focus();
                return;
            }

            if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
            {
                ShowError("Mật khẩu xác nhận không khớp", _newPasswordTextBox, _confirmPasswordTextBox);
                _confirmPasswordTextBox.Focus();
                return;
            }
            SetValidationState(_confirmPasswordTextBox, ValidationState.Success);

            try
            {
                UpdatePassword(userEmail, newPassword);

                MessageBox.Show("Đặt lại mật khẩu thành công! Vui lòng đăng nhập lại.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

                ShowNextForm<LoginContentForm>();
            }
            catch (Exception ex)
            {
                ShowError($"Lỗi: {ex.Message}", _newPasswordTextBox, _confirmPasswordTextBox);
            }
        }

        private void UpdatePassword(string email, string newPassword)
        {
            const string query = "UPDATE nguoidung SET matKhau = @Password WHERE email = @Email";
            SqlParameter[] parameters =
            {
                new SqlParameter("@Password", newPassword),
                new SqlParameter("@Email", email)
            };

            DatabaseConnection.Instance.ExecuteNonQuery(query, parameters);
        }

        private void ShowError(string message, params TextBox[] inputs)
        {
            if (_errorLabel != null)
            {
                _errorLabel.Text = message;
                _errorLabel.Visible = true;
                _errorLabel.Height = MeasureLabelHeight(_errorLabel, message);
                // layout handled by flow panel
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

        private void ShowNextForm<TForm>() where TForm : Form, new()
        {
            AuthNavigationManager.Navigate<TForm>(this);
        }

        private void ShowNextForm(Form form)
        {
            AuthNavigationManager.Navigate(form, this);
        }

        void IAuthView.PrepareForDisplay()
        {
            ClearErrorDisplay();

            if (_strengthLabel != null)
            {
                _strengthLabel.Text = string.Empty;
                _strengthLabel.ForeColor = Color.FromArgb(180, 180, 180);
                _strengthLabel.Visible = false;
                _strengthLabel.Height = 0;
            }

            if (_newPasswordTextBox != null)
            {
                _newPasswordTextBox.Text = string.Empty;
            }

            if (_confirmPasswordTextBox != null)
            {
                _confirmPasswordTextBox.Text = string.Empty;
            }

            ResetValidationStates(_newPasswordTextBox, _confirmPasswordTextBox);

            if (_completeButton != null)
            {
                AcceptButton = _completeButton;
            }

            if (_newPasswordTextBox != null)
            {
                ActiveControl = _newPasswordTextBox;
                _newPasswordTextBox.Focus();
            }

            // layout handled by flow panel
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
