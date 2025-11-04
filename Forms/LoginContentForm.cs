using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using QLTN.Controls;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Forms
{
    public partial class LoginContentForm : ThemedForm, IAuthView
    {
        /// <summary>
        /// Event được gọi khi login thành công
        /// </summary>
        public static event Action<User> OnLoginSuccess;
        private const int ContentWidth = 320;
        private static readonly Size TargetFormSize = new Size(1024, 576);
        private readonly UserService userService = new UserService();

        // Windows API để set margins cho TextBox
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);
        private const int EM_SETMARGINS = 0xd3;
        private const int EC_RIGHTMARGIN = 2;
        private Panel _mainPanel;
        private Label _titleLabel;
        private Label _phoneLabel;
        private StyledTextBox _phoneTextBox;
        private Label _passwordLabel;
        private Panel _passwordPanel;
        private StyledTextBox _passwordTextBox;
        private TransparentPictureBox _togglePasswordIcon;
        private bool _isPasswordVisible = false;
        private Button _loginButton;
        private LinkLabel _forgotPasswordLink;
        private LinkLabel _registerLink;
        private Label _errorLabel;
        private Label _capsLockWarning;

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

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Khi design mode, không vẽ nền đen từ ThemedForm
            if (DesignMode)
            {
                e.Graphics.Clear(BackColor);
                return;
            }
            
            base.OnPaintBackground(e);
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
            _mainPanel = CreateSurfacePanel(new Size(400, 480));
            _mainPanel.Anchor = AnchorStyles.None;
            _mainPanel.MinimumSize = new Size(400, 0);
            _mainPanel.MaximumSize = new Size(400, int.MaxValue);
            Controls.Add(_mainPanel);
            AttachCentering(_mainPanel);

            _titleLabel = new Label
            {
                Text = "Đăng Nhập",
                Font = new Font("Segoe UI", 26, FontStyle.Bold),
                ForeColor = Color.White,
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
                MaxLength = 10
            };
            StyleInputTextBox(_phoneTextBox);
            _phoneTextBox.TextChanged += PhoneTextBox_TextChanged;
            _mainPanel.Controls.Add(_phoneTextBox);

            _passwordLabel = CreateCenteredLabel("Mật khẩu", _mainPanel.Width, 0);
            _mainPanel.Controls.Add(_passwordLabel);

            // Create password panel to hold textbox and toggle icon
            _passwordPanel = new Panel
            {
                Size = new Size(ContentWidth, 36),
                BackColor = Color.Transparent
            };
            _mainPanel.Controls.Add(_passwordPanel);

            _passwordTextBox = new StyledTextBox
            {
                Name = "txtPassword",
                Size = new Size(ContentWidth, 36),
                Font = new Font("Segoe UI", 12),
                UseSystemPasswordChar = true,
                MaxLength = 50, // Giới hạn password 50 ký tự
                Location = new Point(0, 0)
            };
            StyleInputTextBox(_passwordTextBox);
            _passwordTextBox.TextChanged += (s, e) =>
            {
                SetValidationState(_passwordTextBox, ValidationState.Neutral);
                ClearErrorDisplay();
            };
            _passwordTextBox.KeyDown += PasswordTextBox_KeyDown;
            _passwordTextBox.KeyUp += PasswordTextBox_KeyUp;
            _passwordPanel.Controls.Add(_passwordTextBox);

            // Toggle password icon - THÊM SAU textbox để nằm trên
            _togglePasswordIcon = new TransparentPictureBox
            {
                Size = new Size(24, 24),
                Location = new Point(ContentWidth - 30, 2), // Đẩy lên Y=2
                Cursor = Cursors.Hand,
                SizeMode = PictureBoxSizeMode.CenterImage,
                TabStop = false
            };
            UpdatePasswordIcon();
            _togglePasswordIcon.Click += TogglePasswordIcon_Click;
            _passwordPanel.Controls.Add(_togglePasswordIcon);
            _togglePasswordIcon.BringToFront(); // Đưa lên trên cùng
            
            // Set right margin để text không bị che bởi icon
            SendMessage(_passwordTextBox.Handle, EM_SETMARGINS, (IntPtr)EC_RIGHTMARGIN, (IntPtr)(40 << 16));

            // Caps Lock warning
            _capsLockWarning = new Label
            {
                Text = "⚠ Caps Lock đang bật",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 167, 38),
                BackColor = Color.Transparent,
                Size = new Size(ContentWidth, 20),
                TextAlign = ContentAlignment.MiddleLeft,
                Visible = false
            };
            _mainPanel.Controls.Add(_capsLockWarning);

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

            _errorLabel = new Label
            {
                Name = "lblError",
                Size = new Size(ContentWidth, 0),
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.FromArgb(255, 107, 107),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
            _mainPanel.Controls.Add(_errorLabel);

            ReflowLayout();

            ActiveControl = _phoneTextBox;
        }

        private Label CreateCenteredLabel(string text, int parentWidth, int y)
        {
            int width = Math.Min(ContentWidth, parentWidth);
            int left = CenterContentX(parentWidth, width);
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 10),
                ForeColor = SecondaryTextColor,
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
            ClearErrorDisplay();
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
                ShowError("Vui lòng nhập số điện thoại", _phoneTextBox);
                _phoneTextBox.Focus();
                return;
            }

            if (phone.Length != 10)
            {
                ShowError("Số điện thoại phải có 10 chữ số", _phoneTextBox);
                _phoneTextBox.Focus();
                return;
            }

            if (!Regex.IsMatch(phone, @"^\d{10}$"))
            {
                ShowError("Số điện thoại chỉ bao gồm chữ số", _phoneTextBox);
                _phoneTextBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ShowError("Vui lòng nhập mật khẩu", _passwordTextBox);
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
                        ShowError("Không thể lấy thông tin người dùng", _phoneTextBox, _passwordTextBox);
                    }
                }
                else
                {
                    ShowError("Số điện thoại hoặc mật khẩu không chính xác", _phoneTextBox, _passwordTextBox);
                }
            }
            catch (Exception ex)
            {
                ShowError($"Lỗi xác thực: {ex.Message}", _phoneTextBox, _passwordTextBox);
            }
        }

        private void ShowError(string message, params TextBox[] inputs)
        {
            if (_errorLabel != null)
            {
                _errorLabel.Text = message;
                _errorLabel.Visible = true;
                _errorLabel.Height = MeasureLabelHeight(_errorLabel, message);
                ReflowLayout();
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
            _errorLabel.Height = 0;
            ReflowLayout();
        }

        private void ReflowLayout()
        {
            if (_mainPanel == null)
            {
                return;
            }

            const int panelTopPadding = 30;
            const int titleSpacing = 40;
            const int labelToInputSpacing = 8;
            const int sectionSpacing = 20;
            const int buttonSpacing = 20;
            const int linkSpacing = 12;
            const int errorSpacingVisible = 16;
            const int errorSpacingHidden = 10;
            const int bottomPadding = 25;

            int currentY = panelTopPadding;
            int centerX = CenterContentX(_mainPanel.Width, ContentWidth);

            if (_titleLabel != null)
            {
                _titleLabel.Left = 0;
                _titleLabel.Width = _mainPanel.Width;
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
                currentY = _phoneTextBox.Bottom + sectionSpacing;
            }

            if (_passwordLabel != null)
            {
                _passwordLabel.Left = centerX;
                _passwordLabel.Width = ContentWidth;
                _passwordLabel.Top = currentY;
                currentY = _passwordLabel.Bottom + labelToInputSpacing;
            }

            if (_passwordPanel != null)
            {
                _passwordPanel.Left = centerX;
                _passwordPanel.Top = currentY;
                currentY = _passwordPanel.Bottom + 4;
            }

            if (_capsLockWarning != null && _capsLockWarning.Visible)
            {
                _capsLockWarning.Left = centerX;
                _capsLockWarning.Top = currentY;
                currentY = _capsLockWarning.Bottom + 8;
            }
            
            currentY += buttonSpacing - 4;

            if (_loginButton != null)
            {
                _loginButton.Left = centerX;
                _loginButton.Top = currentY;
                currentY = _loginButton.Bottom + linkSpacing;
            }

            if (_forgotPasswordLink != null)
            {
                _forgotPasswordLink.Left = CenterContentX(_mainPanel.Width, _forgotPasswordLink.Width);
                _forgotPasswordLink.Top = currentY;
                currentY = _forgotPasswordLink.Bottom + linkSpacing;
            }

            if (_registerLink != null)
            {
                _registerLink.Left = CenterContentX(_mainPanel.Width, _registerLink.Width);
                _registerLink.Top = currentY;
                currentY = _registerLink.Bottom + linkSpacing;
            }

            if (_errorLabel != null)
            {
                _errorLabel.Left = centerX;
                _errorLabel.Width = ContentWidth;
                _errorLabel.Top = currentY;
                if (_errorLabel.Visible && _errorLabel.Height > 0)
                {
                    currentY = _errorLabel.Bottom + errorSpacingVisible;
                }
                else
                {
                    currentY += errorSpacingHidden;
                }
            }

            currentY += bottomPadding;

            _mainPanel.Height = currentY;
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

        private void TogglePasswordIcon_Click(object sender, EventArgs e)
        {
            _isPasswordVisible = !_isPasswordVisible;
            _passwordTextBox.UseSystemPasswordChar = !_isPasswordVisible;
            UpdatePasswordIcon();
        }

        private void UpdatePasswordIcon()
        {
            if (_togglePasswordIcon == null) return;

            _togglePasswordIcon.Image?.Dispose();
            
            // Draw eye icon - đơn giản, nét 2px
            Bitmap icon = new Bitmap(24, 24);
            using (Graphics g = Graphics.FromImage(icon))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent); // Trong suốt - không có nền
                
                Color iconColor = Color.FromArgb(180, 180, 180); // Xám sáng
                
                if (_isPasswordVisible)
                {
                    // Eye open - hiển thị password
                    using (Pen pen = new Pen(iconColor, 2f)) // Nét 2px
                    {
                        // Vẽ hình mắt
                        g.DrawEllipse(pen, 3, 8, 18, 10);
                        // Vẽ đồng tử
                        g.FillEllipse(new SolidBrush(iconColor), 9, 10, 6, 6);
                    }
                }
                else
                {
                    // Eye closed - ẩn password
                    using (Pen pen = new Pen(iconColor, 2f)) // Nét 2px
                    {
                        // Vẽ hình mắt
                        g.DrawEllipse(pen, 3, 8, 18, 10);
                        // Vẽ đường gạch chéo
                        g.DrawLine(pen, 4, 18, 20, 6);
                    }
                }
            }
            
            _togglePasswordIcon.Image = icon;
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
            if (_capsLockWarning != null)
            {
                bool capsLockOn = Control.IsKeyLocked(Keys.CapsLock);
                if (_capsLockWarning.Visible != capsLockOn)
                {
                    _capsLockWarning.Visible = capsLockOn;
                    ReflowLayout();
                }
            }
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
            }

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

            ReflowLayout();
        }

        private bool _isSetup = false;

        private void LoginContentForm_Load(object sender, System.EventArgs e)
        {
            // Không cần gọi SetupForm ở đây vì đã gọi trong constructor
        }
    }
}
