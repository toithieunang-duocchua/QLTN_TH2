using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using QLTN.Controls;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Forms
{
    public partial class FormRegister : ThemedForm, IAuthView
    {
        private const int ContentWidth = 320;
        private static readonly Size TargetFormSize = new Size(1024, 900);
        private static readonly Color GradientTopColor = Color.FromArgb(26, 32, 74);
        private static readonly Color GradientBottomColor = Color.FromArgb(17, 21, 54);
        private static readonly Color AccentGlowPrimary = Color.FromArgb(140, 72, 118, 255);
        private static readonly Color AccentGlowSecondary = Color.FromArgb(95, 56, 189, 248);
        private static readonly Color PanelFillTop = Color.FromArgb(210, 30, 41, 92);
        private static readonly Color PanelFillBottom = Color.FromArgb(190, 18, 24, 61);
        private static readonly Color PanelBorderColor = Color.FromArgb(140, 180, 198, 255);

        private readonly UserService userService = new UserService();

        private ToolTip uiTip;
        private Panel containerPanel;
        private Panel mainPanel;
        private Label titleLabel;
        private Label nameLabel;
        private StyledTextBox nameTextBox;
        private Label phoneLabel;
        private StyledTextBox phoneTextBox;
        private Label emailLabel;
        private StyledTextBox emailTextBox;
        private Label passwordLabel;
        private Panel passwordInputPanel;
        private StyledTextBox passwordTextBox;
        private PasswordToggleButton passwordToggle;
        private Label strengthLabel;
        private Label capsLockWarning;
        private FlowLayoutPanel genderPanel;
        private LargeRadioButton maleRadio;
        private LargeRadioButton femaleRadio;
        private Panel termsPanel;
        private LargeCheckBox termsCheckbox;
        private Button registerButton;
        private LinkLabel backLinkLabel;
        private Label nameErrorLabel;
        private Label phoneErrorLabel;
        private Label emailErrorLabel;
        private Label passwordErrorLabel;
        private Label errorLabel;

        public FormRegister()
        {
            InitializeComponent();

            if (DesignMode)
            {
                BackColor = Color.FromArgb(240, 242, 245);
            }
            else
            {
                SetupForm();
            }
        }

        protected override Color BackgroundGradientTopColor => GradientTopColor;
        protected override Color BackgroundGradientBottomColor => GradientBottomColor;

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (DesignMode)
            {
                e.Graphics.Clear(BackColor);
                return;
            }

            base.OnPaintBackground(e);
            int width = ClientSize.Width;
            int height = ClientSize.Height;
            DrawAccentGlow(e.Graphics, new RectangleF(-0.28f * width, -0.40f * height, width * 0.9f, height * 1.1f), AccentGlowPrimary);
            DrawAccentGlow(e.Graphics, new RectangleF(width * 0.35f, height * 0.30f, width * 0.95f, height * 1.05f), AccentGlowSecondary);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            const Keys modifiers = Keys.Alt | Keys.Control;
            if ((keyData & Keys.KeyCode) == Keys.Enter && (keyData & modifiers) == Keys.None)
            {
                Control active = ActiveControl;
                if (active is CheckBox || active is LinkLabel)
                {
                    return base.ProcessCmdKey(ref msg, keyData);
                }

                HandleEnterKeyPress();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private bool _isSetup = false;

        private void FormRegister_Load(object sender, System.EventArgs e)
        {
            // Already called in constructor
        }

        private void SetupForm()
        {
            if (DesignMode) return;
            if (_isSetup) return;
            _isSetup = true;

            if (panelDesignerPlaceholder != null && Controls.Contains(panelDesignerPlaceholder))
            {
                Controls.Remove(panelDesignerPlaceholder);
                panelDesignerPlaceholder.Dispose();
            }

            Text = "Đăng ký - Hệ thống QLTN";

            if (TopLevel)
            {
                Size = TargetFormSize;
                MinimumSize = new Size(1024, 576);
                StartPosition = FormStartPosition.CenterScreen;
                FormBorderStyle = FormBorderStyle.Sizable;
                MaximizeBox = true;
            }

            SetupControls();
        }

        private void SetupControls()
        {
            // Tạo panel container với Dock = Fill và Padding
            containerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 40, 0, 40),
                AutoScroll = true,
                BackColor = Color.Transparent
            };
            Controls.Add(containerPanel);

            mainPanel = CreateAuthFrostedPanel(new Size(420, 100), 20, PanelFillTop, PanelFillBottom, PanelBorderColor);
            mainPanel.Anchor = AnchorStyles.None;
            mainPanel.AutoSize = false;
            mainPanel.MinimumSize = new Size(420, 100);
            UpdateMainPanelMaxSize();
            containerPanel.Controls.Add(mainPanel);
            
            // Căn giữa panel khi form hoặc container resize
            CenterMainPanel();
            Resize += (s, e) => 
            {
                UpdateMainPanelMaxSize();
                CenterMainPanel();
            };
            containerPanel.Resize += (s, e) =>
            {
                UpdateMainPanelMaxSize();
                CenterMainPanel();
            };

            titleLabel = new Label
            {
                Text = "Đăng Ký Tài Khoản",
                Font = new Font("Segoe UI", 24, FontStyle.Bold),
                ForeColor = Color.FromArgb(240, 244, 255),
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(mainPanel.Width, 50)
            };
            mainPanel.Controls.Add(titleLabel);

            nameLabel = CreateCenteredLabel("Họ và tên", mainPanel.Width, 0);
            mainPanel.Controls.Add(nameLabel);

            nameTextBox = CreateInput("txtName");
            nameTextBox.MaxLength = 100;
            nameTextBox.TextChanged += (s, e) =>
            {
                SetValidationState(nameTextBox, ValidationState.Neutral);
                if (nameErrorLabel != null)
                {
                    nameErrorLabel.Visible = false;
                    nameErrorLabel.Text = string.Empty;
                    nameErrorLabel.Height = 0;
                    ReflowLayout();
                }
            };
            mainPanel.Controls.Add(nameTextBox);

            nameErrorLabel = CreateFieldErrorLabel(ContentWidth, ContentAlignment.MiddleLeft);
            nameErrorLabel.ForeColor = Color.FromArgb(255, 107, 107);
            mainPanel.Controls.Add(nameErrorLabel);

            phoneLabel = CreateCenteredLabel("Số điện thoại", mainPanel.Width, 0);
            mainPanel.Controls.Add(phoneLabel);

            phoneTextBox = CreateInput("txtPhone");
            phoneTextBox.MaxLength = 11;
            phoneTextBox.TextChanged += PhoneTextBox_TextChanged;
            mainPanel.Controls.Add(phoneTextBox);

            phoneErrorLabel = CreateFieldErrorLabel(ContentWidth, ContentAlignment.MiddleLeft);
            phoneErrorLabel.ForeColor = Color.FromArgb(255, 107, 107);
            mainPanel.Controls.Add(phoneErrorLabel);

            emailLabel = CreateCenteredLabel("Địa chỉ Email", mainPanel.Width, 0);
            mainPanel.Controls.Add(emailLabel);

            emailTextBox = CreateInput("txtEmail");
            emailTextBox.MaxLength = 100;
            emailTextBox.TextChanged += (s, e) =>
            {
                SetValidationState(emailTextBox, ValidationState.Neutral);
                if (emailErrorLabel != null)
                {
                    emailErrorLabel.Visible = false;
                    emailErrorLabel.Text = string.Empty;
                    emailErrorLabel.Height = 0;
                    ReflowLayout();
                }
            };
            mainPanel.Controls.Add(emailTextBox);

            emailErrorLabel = CreateFieldErrorLabel(ContentWidth, ContentAlignment.MiddleLeft);
            emailErrorLabel.ForeColor = Color.FromArgb(255, 107, 107);
            mainPanel.Controls.Add(emailErrorLabel);

            passwordLabel = CreateCenteredLabel("Mật khẩu", mainPanel.Width, 0);
            mainPanel.Controls.Add(passwordLabel);

            passwordTextBox = CreateInput("txtPassword");
            passwordTextBox.UseSystemPasswordChar = true;
            passwordTextBox.MaxLength = 50;
            passwordTextBox.TextChanged += PasswordTextBox_TextChanged;
            passwordTextBox.KeyDown += PasswordTextBox_KeyDown;
            passwordTextBox.KeyUp += PasswordTextBox_KeyUp;
            passwordInputPanel = CreatePasswordInputContainer(passwordTextBox, ContentWidth, out passwordToggle);
            passwordToggle.SetPasswordVisible(false);
            passwordToggle.PasswordVisibilityChanged += PasswordToggle_PasswordVisibilityChanged;
            mainPanel.Controls.Add(passwordInputPanel);

            passwordErrorLabel = CreateFieldErrorLabel(ContentWidth, ContentAlignment.MiddleLeft);
            passwordErrorLabel.ForeColor = Color.FromArgb(255, 107, 107);
            mainPanel.Controls.Add(passwordErrorLabel);

            strengthLabel = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(ContentWidth, 0),
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(228, 236, 255),
                BackColor = Color.Transparent,
                Visible = false
            };
            mainPanel.Controls.Add(strengthLabel);

            capsLockWarning = new Label
            {
                Text = "Cảnh báo: Caps Lock đang bật",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 167, 38),
                BackColor = Color.Transparent,
                Size = new Size(ContentWidth, 20),
                TextAlign = ContentAlignment.MiddleLeft,
                Visible = false
            };
            mainPanel.Controls.Add(capsLockWarning);

            genderPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                BackColor = Color.FromArgb(40, 255, 255, 255),
                Padding = new Padding(18, 12, 18, 12)
            };

            maleRadio = new LargeRadioButton
            {
                Name = "rbMale",
                Text = "Nam",
                Font = new Font("Segoe UI", 12),
                GlyphSize = 22,
                Margin = new Padding(0, 0, 28, 0),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Checked = true,
                Size = new Size(120, 36)
            };
            genderPanel.Controls.Add(maleRadio);

            femaleRadio = new LargeRadioButton
            {
                Name = "rbFemale",
                Text = "Nữ",
                Font = new Font("Segoe UI", 12),
                GlyphSize = 22,
                Margin = new Padding(0),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Size = new Size(120, 36)
            };
            genderPanel.Controls.Add(femaleRadio);
            mainPanel.Controls.Add(genderPanel);

            termsPanel = BuildTermsPanel();
            termsCheckbox = termsPanel.Controls.OfType<LargeCheckBox>().FirstOrDefault();
            mainPanel.Controls.Add(termsPanel);

            registerButton = new Button
            {
                Name = "btnRegister",
                Text = "Đăng Ký Ngay",
                Size = new Size(ContentWidth, 44),
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                Padding = new Padding(0, 2, 0, 2),
                Enabled = false
            };
            registerButton.FlatStyle = FlatStyle.Flat;
            registerButton.FlatAppearance.BorderSize = 0;
            registerButton.BackColor = Color.FromArgb(90, 90, 90);
            registerButton.ForeColor = Color.White;
            registerButton.Click += BtnRegister_Click;

            if (termsCheckbox != null)
            {
                termsCheckbox.CheckedChanged += (s, e) =>
                {
                    registerButton.Enabled = termsCheckbox.Checked;
                    registerButton.BackColor = termsCheckbox.Checked
                        ? Color.FromArgb(59, 130, 246)
                        : Color.FromArgb(90, 90, 90);
                    if (!termsCheckbox.Checked && uiTip != null)
                        uiTip.Show("Hãy đồng ý điều khoản để bật nút đăng ký", termsCheckbox, 2000);
                };
            }

            mainPanel.Controls.Add(registerButton);
            AcceptButton = registerButton;

            backLinkLabel = new LinkLabel
            {
                Text = "Đã có tài khoản? Đăng nhập ngay",
                Font = new Font("Segoe UI", 10),
                AutoSize = false,
                Size = new Size(ContentWidth, 20),
                LinkBehavior = LinkBehavior.HoverUnderline,
                TextAlign = ContentAlignment.MiddleCenter
            };
            StyleMutedLink(backLinkLabel);
            backLinkLabel.ForeColor = Color.FromArgb(240, 244, 255); // Màu sáng giống text label
            backLinkLabel.LinkColor = Color.FromArgb(240, 244, 255); // Màu sáng giống text label
            backLinkLabel.ActiveLinkColor = Color.FromArgb(255, 255, 255); // Trắng khi hover
            backLinkLabel.VisitedLinkColor = Color.FromArgb(240, 244, 255);
            backLinkLabel.Click += (s, e) => ShowNextForm<LoginContentForm>();
            mainPanel.Controls.Add(backLinkLabel);

            errorLabel = new Label
            {
                Name = "lblError",
                AutoSize = true,
                MaximumSize = new Size(ContentWidth, 0),
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.FromArgb(255, 107, 107),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
            mainPanel.Controls.Add(errorLabel);

            ReflowLayout();
            ActiveControl = nameTextBox;
        }

        private Label CreateCenteredLabel(string text, int parentWidth, int y)
        {
            int width = Math.Min(ContentWidth, parentWidth);
            int left = CenterContentX(parentWidth, width);
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(214, 222, 255),
                Size = new Size(width, 20),
                Location = new Point(left, y),
                TextAlign = ContentAlignment.MiddleLeft
            };
        }

        private void ReflowLayout()
        {
            if (mainPanel == null) return;

            int centerX = CenterContentX(mainPanel.Width, ContentWidth);
            int currentY = mainPanel.Padding.Top;
            const int spacing = 12;
            const int smallSpacing = 6;

            if (titleLabel != null)
            {
                titleLabel.Left = 0;
                titleLabel.Width = mainPanel.Width;
                titleLabel.Top = currentY;
                currentY = titleLabel.Bottom + 24;
            }

            if (nameLabel != null)
            {
                nameLabel.Left = centerX;
                nameLabel.Top = currentY;
                currentY = nameLabel.Bottom + smallSpacing;
            }

            if (nameTextBox != null)
            {
                nameTextBox.Left = centerX;
                nameTextBox.Top = currentY;
                currentY = nameTextBox.Bottom + 4;
            }

            if (nameErrorLabel != null)
            {
                nameErrorLabel.Left = centerX;
                nameErrorLabel.Width = ContentWidth;
                nameErrorLabel.Top = currentY;
                if (nameErrorLabel.Visible && nameErrorLabel.Height > 0)
                {
                    currentY = nameErrorLabel.Bottom + 8;
                }
                else
                {
                    currentY += 4;
                }
            }

            if (phoneLabel != null)
            {
                phoneLabel.Left = centerX;
                phoneLabel.Top = currentY;
                currentY = phoneLabel.Bottom + smallSpacing;
            }

            if (phoneTextBox != null)
            {
                phoneTextBox.Left = centerX;
                phoneTextBox.Top = currentY;
                currentY = phoneTextBox.Bottom + 4;
            }

            if (phoneErrorLabel != null)
            {
                phoneErrorLabel.Left = centerX;
                phoneErrorLabel.Width = ContentWidth;
                phoneErrorLabel.Top = currentY;
                if (phoneErrorLabel.Visible && phoneErrorLabel.Height > 0)
                {
                    currentY = phoneErrorLabel.Bottom + 8;
                }
                else
                {
                    currentY += 4;
                }
            }

            if (emailLabel != null)
            {
                emailLabel.Left = centerX;
                emailLabel.Top = currentY;
                currentY = emailLabel.Bottom + smallSpacing;
            }

            if (emailTextBox != null)
            {
                emailTextBox.Left = centerX;
                emailTextBox.Top = currentY;
                currentY = emailTextBox.Bottom + 4;
            }

            if (emailErrorLabel != null)
            {
                emailErrorLabel.Left = centerX;
                emailErrorLabel.Width = ContentWidth;
                emailErrorLabel.Top = currentY;
                if (emailErrorLabel.Visible && emailErrorLabel.Height > 0)
                {
                    currentY = emailErrorLabel.Bottom + 8;
                }
                else
                {
                    currentY += 4;
                }
            }

            if (passwordLabel != null)
            {
                passwordLabel.Left = centerX;
                passwordLabel.Top = currentY;
                currentY = passwordLabel.Bottom + smallSpacing;
            }

            if (passwordInputPanel != null)
            {
                passwordInputPanel.Left = centerX;
                passwordInputPanel.Top = currentY;
                currentY = passwordInputPanel.Bottom + 4;
            }

            if (passwordErrorLabel != null)
            {
                passwordErrorLabel.Left = centerX;
                passwordErrorLabel.Width = ContentWidth;
                passwordErrorLabel.Top = currentY;
                if (passwordErrorLabel.Visible && passwordErrorLabel.Height > 0)
                {
                    currentY = passwordErrorLabel.Bottom + 8;
                }
                else
                {
                    currentY += 4;
                }
            }

            if (strengthLabel != null)
            {
                strengthLabel.Left = centerX;
                strengthLabel.MaximumSize = new Size(ContentWidth, 0);
                strengthLabel.Top = currentY;
                if (strengthLabel.Visible && strengthLabel.Height > 0)
                {
                    currentY = strengthLabel.Bottom + smallSpacing;
                }
                else
                {
                    currentY += 4;
                }
            }

            if (capsLockWarning != null)
            {
                capsLockWarning.Left = centerX;
                capsLockWarning.Top = currentY;
                if (capsLockWarning.Visible)
                {
                    currentY = capsLockWarning.Bottom + smallSpacing;
                }
            }

            if (genderPanel != null)
            {
                genderPanel.Left = centerX;
                genderPanel.Top = currentY;
                currentY = genderPanel.Bottom + spacing;
            }

            if (termsPanel != null)
            {
                termsPanel.Left = centerX;
                termsPanel.Top = currentY;
                currentY = termsPanel.Bottom + spacing;
            }

            if (registerButton != null)
            {
                registerButton.Left = centerX;
                registerButton.Top = currentY;
                currentY = registerButton.Bottom + spacing;
            }

            if (backLinkLabel != null)
            {
                backLinkLabel.Left = centerX;
                backLinkLabel.Top = currentY;
                currentY = backLinkLabel.Bottom + smallSpacing;
            }

            if (errorLabel != null)
            {
                errorLabel.Left = centerX;
                errorLabel.MaximumSize = new Size(ContentWidth, 0);
                errorLabel.Top = currentY;
                if (errorLabel.Visible && errorLabel.Height > 0)
                {
                    currentY = errorLabel.Bottom + spacing;
                }
            }

            mainPanel.Height = Math.Max(currentY + mainPanel.Padding.Bottom, mainPanel.Padding.Top);
            CenterMainPanel();
        }

        private void UpdateMainPanelMaxSize()
        {
            if (mainPanel == null || containerPanel == null) return;
            int availableHeight = containerPanel.ClientSize.Height - containerPanel.Padding.Top - containerPanel.Padding.Bottom;
            mainPanel.MaximumSize = new Size(420, (int)(availableHeight * 0.95));
        }

        private void CenterMainPanel()
        {
            if (mainPanel == null || containerPanel == null) return;
            
            int containerWidth = containerPanel.ClientSize.Width;
            int containerHeight = containerPanel.ClientSize.Height;
            int paddingTop = containerPanel.Padding.Top;
            int paddingBottom = containerPanel.Padding.Bottom;
            
            int x = Math.Max((containerWidth - mainPanel.Width) / 2, 0);
            int y = Math.Max((containerHeight - paddingTop - paddingBottom - mainPanel.Height) / 2 + paddingTop, paddingTop);
            mainPanel.Location = new Point(x, y);
        }

        private void HandleEnterKeyPress()
        {
            if (registerButton == null) return;
            BtnRegister_Click(registerButton, EventArgs.Empty);
        }

        private StyledTextBox CreateInput(string name)
        {
            StyledTextBox textBox = new StyledTextBox
            {
                Name = name,
                Font = new Font("Segoe UI", 11),
                Size = new Size(ContentWidth, 36)
            };
            StyleInputTextBox(textBox);
            textBox.ForeColor = Color.Black;
            textBox.BackColor = Color.White;
            textBox.NeutralBorderColor = Color.FromArgb(150, 150, 150);
            textBox.ErrorBorderColor = Color.FromArgb(220, 70, 70);
            textBox.SuccessBorderColor = Color.FromArgb(70, 180, 120);
            textBox.TextChanged += (s, _) => SetValidationState((TextBox)s, ValidationState.Neutral);
            return textBox;
        }

        private void PhoneTextBox_TextChanged(object sender, EventArgs e)
        {
            string digits = Regex.Replace(phoneTextBox.Text, "[^0-9]", string.Empty);
            if (digits != phoneTextBox.Text)
            {
                int caret = phoneTextBox.SelectionStart - (phoneTextBox.Text.Length - digits.Length);
                phoneTextBox.Text = digits;
                phoneTextBox.SelectionStart = Math.Max(caret, 0);
            }

            // Cảnh báo nếu không bắt đầu bằng số 0
            if (phoneErrorLabel != null)
            {
                if (!string.IsNullOrEmpty(digits) && !digits.StartsWith("0"))
                {
                    phoneErrorLabel.Text = "Số điện thoại phải bắt đầu bằng số 0";
                    phoneErrorLabel.Visible = true;
                    phoneErrorLabel.Height = MeasureLabelHeight(phoneErrorLabel, phoneErrorLabel.Text);
                    SetValidationState(phoneTextBox, ValidationState.Error);
                }
                else
                {
                    phoneErrorLabel.Visible = false;
                    phoneErrorLabel.Text = string.Empty;
                    phoneErrorLabel.Height = 0;
                    SetValidationState(phoneTextBox, ValidationState.Neutral);
                }
                ReflowLayout();
            }
        }

        private void PasswordTextBox_TextChanged(object sender, EventArgs e)
        {
            string password = passwordTextBox.Text;
            if (string.IsNullOrWhiteSpace(password))
            {
                strengthLabel.Visible = false;
                strengthLabel.Text = string.Empty;
                if (passwordErrorLabel != null)
                {
                    passwordErrorLabel.Visible = false;
                    passwordErrorLabel.Text = string.Empty;
                    passwordErrorLabel.Height = 0;
                }
                SetValidationState(passwordTextBox, ValidationState.Neutral);
                ReflowLayout();
                return;
            }

            // Kiểm tra mật khẩu không được chứa ký tự có dấu tiếng Việt
            if (ContainsVietnameseAccents(password))
            {
                if (passwordErrorLabel != null)
                {
                    passwordErrorLabel.Text = "Mật khẩu không được chứa ký tự có dấu";
                    passwordErrorLabel.Visible = true;
                    passwordErrorLabel.Height = MeasureLabelHeight(passwordErrorLabel, passwordErrorLabel.Text);
                    SetValidationState(passwordTextBox, ValidationState.Error);
                }
                strengthLabel.Visible = false;
                ReflowLayout();
                return;
            }

            // Xóa cảnh báo ký tự có dấu nếu đã sửa
            if (passwordErrorLabel != null && passwordErrorLabel.Text.Contains("ký tự có dấu"))
            {
                passwordErrorLabel.Visible = false;
                passwordErrorLabel.Text = string.Empty;
                passwordErrorLabel.Height = 0;
            }

            int strength = CalculatePasswordStrength(password);
            if (strength <= 2)
            {
                strengthLabel.Text = "Mật khẩu yếu gồm:\n8 ký tự, chữ hoa, chữ thường, số, ký tự đặc biệt";
                strengthLabel.ForeColor = Color.FromArgb(255, 107, 107);
            }
            else if (strength <= 4)
            {
                strengthLabel.Text = "Mật khẩu trung bình:\ncần thêm độ dài hoặc ký tự đặc biệt";
                strengthLabel.ForeColor = Color.FromArgb(255, 211, 61);
            }
            else
            {
                strengthLabel.Text = "Mật khẩu mạnh gồm:\n8+ ký tự, chữ hoa, chữ thường, số, ký tự đặc biệt";
                strengthLabel.ForeColor = Color.FromArgb(107, 207, 127);
            }

            strengthLabel.Visible = true;
            ReflowLayout();
        }

        private bool ContainsVietnameseAccents(string text)
        {
            // Kiểm tra các ký tự có dấu tiếng Việt
            string vietnameseChars = "àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđĐ";
            foreach (char c in text)
            {
                if (vietnameseChars.Contains(c))
                {
                    return true;
                }
            }
            return false;
        }

        private int CalculatePasswordStrength(string password)
        {
            int strength = 0;
            if (password.Length >= 8) strength++;
            if (password.Length >= 12) strength++;
            if (Regex.IsMatch(password, "[a-z]") && Regex.IsMatch(password, "[A-Z]")) strength++;
            if (Regex.IsMatch(password, "[0-9]")) strength++;
            if (Regex.IsMatch(password, @"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>\/?]")) strength++;
            return strength;
        }

        private void BtnRegister_Click(object sender, EventArgs e)
        {
            errorLabel.Visible = false;
            ResetValidationStates(nameTextBox, phoneTextBox, emailTextBox, passwordTextBox);

            string name = nameTextBox.Text.Trim();
            string phone = phoneTextBox.Text.Trim();
            string email = emailTextBox.Text.Trim();
            string password = passwordTextBox.Text;
            string gender = maleRadio.Checked ? "Nam" : femaleRadio.Checked ? "Nữ" : string.Empty;
            bool acceptedTerms = termsCheckbox?.Checked ?? false;

            if (string.IsNullOrWhiteSpace(name))
            {
                ShowError("Vui lòng nhập họ và tên đầy đủ", nameTextBox, nameErrorLabel);
                nameTextBox.Focus();
                return;
            }

            // Kiểm tra tên phải có dấu cách (họ và tên)
            if (!name.Contains(" "))
            {
                ShowError("Ghi rõ họ tên thôi", nameTextBox, nameErrorLabel);
                nameTextBox.Focus();
                return;
            }

            // Kiểm tra tên không được chỉ có 1 ký tự trước dấu cách
            string[] nameParts = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (nameParts.Length < 2)
            {
                ShowError("Ghi rõ họ tên thôi", nameTextBox, nameErrorLabel);
                nameTextBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(phone))
            {
                ShowError("Vui lòng nhập số điện thoại", phoneTextBox, phoneErrorLabel);
                phoneTextBox.Focus();
                return;
            }

            if (!phone.StartsWith("0"))
            {
                ShowError("Số điện thoại phải bắt đầu bằng số 0", phoneTextBox, phoneErrorLabel);
                phoneTextBox.Focus();
                return;
            }

            if (phone.Length != 10 && phone.Length != 11)
            {
                ShowError("Số điện thoại phải có 10 hoặc 11 chữ số", phoneTextBox, phoneErrorLabel);
                phoneTextBox.Focus();
                return;
            }

            if (!string.IsNullOrEmpty(email) && !Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
            {
                ShowError("Địa chỉ email không hợp lệ", emailTextBox, emailErrorLabel);
                emailTextBox.Focus();
                return;
            }

            // Kiểm tra mật khẩu không được chứa ký tự có dấu
            if (ContainsVietnameseAccents(password))
            {
                ShowError("Mật khẩu không được chứa ký tự có dấu", passwordTextBox, passwordErrorLabel);
                passwordTextBox.Focus();
                return;
            }

            if (CalculatePasswordStrength(password) <= 2)
            {
                ShowError("Mật khẩu phải có ít nhất 8 ký tự, bao gồm chữ hoa, chữ thường, chữ số và ký tự đặc biệt", passwordTextBox, passwordErrorLabel);
                passwordTextBox.Focus();
                return;
            }

            if (!acceptedTerms)
            {
                errorLabel.Text = "Bạn cần đồng ý điều khoản trước khi đăng ký";
                errorLabel.Visible = true;
                errorLabel.Height = MeasureLabelHeight(errorLabel, errorLabel.Text);
                ReflowLayout();
                termsCheckbox?.Focus();
                return;
            }

            try
            {
                if (userService.IsPhoneRegistered(phone))
                {
                    ShowError("Số điện thoại này đã được đăng ký trước đó", phoneTextBox, phoneErrorLabel);
                    phoneTextBox.Focus();
                    return;
                }

                if (!string.IsNullOrEmpty(email) && userService.IsEmailRegistered(email))
                {
                    ShowError("Địa chỉ email này đã được đăng ký trước đó", emailTextBox, emailErrorLabel);
                    emailTextBox.Focus();
                    return;
                }

                RegisterRequest request = new RegisterRequest
                {
                    Name = name,
                    Phone = phone,
                    Email = email,
                    Password = password,
                    Gender = gender,
                    TermsAccepted = acceptedTerms
                };

                userService.RegisterUser(request);

                MessageBox.Show("Đăng ký tài khoản thành công!\nVui lòng đăng nhập để tiếp tục.", "Thành Công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ShowNextForm<LoginContentForm>();
            }
            catch (Exception ex)
            {
                errorLabel.Text = WrapErrorMessage($"Lỗi: {ex.Message}");
                errorLabel.Visible = true;
                errorLabel.Height = MeasureLabelHeight(errorLabel, errorLabel.Text);
                ReflowLayout();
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

        private string WrapErrorMessage(string message)
        {
            if (string.IsNullOrEmpty(message))
                return message;

            // Chỉ tách thành 2 dòng nếu message thực sự quá dài (tăng ngưỡng lên 60)
            if (message.Length > 60)
            {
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

        private int MeasureLabelHeight(Label label, string message)
        {
            if (label == null || string.IsNullOrEmpty(message)) return 0;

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
            AuthNavigationManager.Navigate(form, this);
        }

        void IAuthView.PrepareForDisplay()
        {
            errorLabel.Visible = false;
            errorLabel.Text = string.Empty;

            nameTextBox.Text = string.Empty;
            phoneTextBox.Text = string.Empty;
            emailTextBox.Text = string.Empty;
            passwordTextBox.Text = string.Empty;
            passwordTextBox.UseSystemPasswordChar = true;

            passwordToggle?.SetPasswordVisible(false);

            maleRadio.Checked = true;
            femaleRadio.Checked = false;

            if (termsCheckbox != null)
            {
                termsCheckbox.Checked = false;
            }
            if (registerButton != null)
            {
                registerButton.Enabled = false;
                registerButton.BackColor = Color.FromArgb(90, 90, 90);
            }

            strengthLabel.Visible = false;
            strengthLabel.Text = string.Empty;

            ResetValidationStates(nameTextBox, phoneTextBox, emailTextBox, passwordTextBox);

            ActiveControl = nameTextBox;
        }

        private Panel BuildTermsPanel()
        {
            const int checkboxSize = 40;
            const int horizontalGap = 14;
            const int topPadding = 4;
            const int logoSize = 52;

            Panel panel = new Panel
            {
                Width = ContentWidth,
                Height = checkboxSize + topPadding * 2,
                BackColor = Color.Transparent,
                Padding = Padding.Empty
            };

            LargeCheckBox checkBox = new LargeCheckBox
            {
                Name = "chkTerms",
                Size = new Size(checkboxSize, checkboxSize),
                Location = new Point(0, topPadding),
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                GlyphSize = checkboxSize - 4,
                BorderColor = Color.FromArgb(140, 140, 140),
                CheckedBorderColor = Color.FromArgb(59, 130, 246),
                CheckedFillColor = Color.FromArgb(59, 130, 246),
                CheckmarkColor = Color.White,
                UncheckedFillColor = Color.Transparent
            };
            panel.Controls.Add(checkBox);

            if (uiTip == null)
            {
                uiTip = new ToolTip
                {
                    AutomaticDelay = 200,
                    UseFading = true,
                    UseAnimation = true,
                    ShowAlways = true
                };
            }
            uiTip.SetToolTip(checkBox, "Vui lòng đồng ý điều khoản để tiếp tục");

            string logoPath = Path.Combine(Application.StartupPath, "Assets", "qltn.png");
            bool hasLogo = File.Exists(logoPath);

            int contentWidth = panel.Width - checkBox.Width - horizontalGap;
            contentWidth = Math.Max(contentWidth, 140);

            Panel contentPanel = new Panel
            {
                BackColor = Color.Transparent,
                Location = new Point(checkBox.Right + horizontalGap, topPadding),
                Size = new Size(contentWidth, 1)
            };
            panel.Controls.Add(contentPanel);

            int textWidth = contentWidth;
            PictureBox logoPicture = null;
            if (hasLogo)
            {
                logoPicture = new PictureBox
                {
                    Image = new Bitmap(logoPath),
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(logoSize, logoSize),
                    Location = new Point(contentWidth - logoSize, 0),
                    BackColor = Color.Transparent,
                    Cursor = Cursors.Hand
                };
                logoPicture.Click += (s, e) =>
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = logoPath,
                            UseShellExecute = true
                        });
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Không thể mở logo: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                contentPanel.Controls.Add(logoPicture);
                textWidth = logoPicture.Left - 12;
            }

            textWidth = Math.Max(textWidth, 140);
            string termsText = "Tôi đã đọc và đồng ý với các điều khoản hợp đồng và các điều khoản phần mềm sử dụng.";

            LinkLabel termsLink = new LinkLabel
            {
                AutoSize = true,
                MaximumSize = new Size(textWidth, 0),
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(214, 222, 255),
                LinkColor = Color.FromArgb(120, 200, 255),
                ActiveLinkColor = Color.FromArgb(150, 220, 255),
                VisitedLinkColor = Color.FromArgb(120, 200, 255),
                Text = termsText,
                Location = new Point(0, 0),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };

            termsLink.Links.Clear();
            int contractStart = termsText.IndexOf("điều khoản hợp đồng", StringComparison.Ordinal);
            if (contractStart >= 0)
            {
                termsLink.Links.Add(contractStart, "điều khoản hợp đồng".Length, "contract");
            }

            int softwareStart = termsText.IndexOf("điều khoản phần mềm sử dụng", StringComparison.Ordinal);
            if (softwareStart >= 0)
            {
                termsLink.Links.Add(softwareStart, "điều khoản phần mềm sử dụng".Length, "software");
            }

            termsLink.LinkBehavior = LinkBehavior.HoverUnderline;
            bool linkActivated = false;

            termsLink.LinkClicked += (s, e) =>
            {
                linkActivated = true;
                try
                {
                    if (Equals(e.Link.LinkData, "contract"))
                    {
                        MessageBox.Show(GetContractTermsContent(), "Điều Khoản Hợp Đồng", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else if (Equals(e.Link.LinkData, "software"))
                    {
                        MessageBox.Show(GetSoftwareTermsContent(), "Điều Khoản Phần Mềm", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                finally
                {
                    e.Link.Visited = false;
                }
            };

            termsLink.Click += (s, e) =>
            {
                if (!linkActivated)
                {
                    checkBox.Checked = !checkBox.Checked;
                }
                linkActivated = false;
            };

            contentPanel.Controls.Add(termsLink);

            contentPanel.Height = Math.Max(termsLink.Height, logoPicture?.Height ?? 0);
            if (logoPicture != null)
            {
                logoPicture.Top = Math.Max((contentPanel.Height - logoPicture.Height) / 2, 0);
            }

            termsLink.Top = Math.Max((contentPanel.Height - termsLink.Height) / 2, 0);
            checkBox.Top = topPadding + Math.Max((contentPanel.Height - checkBox.Height) / 2, 0);

            panel.Height = Math.Max(checkBox.Bottom, contentPanel.Bottom) + topPadding;

            checkBox.TabIndex = 500;
            termsLink.TabIndex = 501;

            return panel;
        }

        private string GetContractTermsContent()
        {
            return string.Join(Environment.NewLine,
                "ĐIỀU KHOẢN HỢP ĐỒNG SỬ DỤNG DỊCH VỤ QLTN",
                "",
                "1. Phạm vi áp dụng:",
                "   Áp dụng cho tất cả người dùng đăng ký và sử dụng dịch vụ.",
                "",
                "2. Quyền và nghĩa vụ:",
                "   Người dùng cung cấp thông tin chính xác, bảo mật tài khoản và tuân thủ pháp luật.",
                "",
                "3. Quyền sở hữu:",
                "   Nội dung, thương hiệu thuộc quyền sở hữu của công ty.",
                "",
                "4. Chính sách bảo mật:",
                "   Bảo vệ thông tin cá nhân theo quy định pháp luật.",
                "",
                "5. Thanh toán:",
                "   Thanh toán đầy đủ các khoản phí theo thỏa thuận.",
                "",
                "6. Chấm dứt hợp đồng:",
                "   Thực hiện theo thỏa thuận hoặc quy định pháp luật.",
                "",
                "7. Giải quyết tranh chấp:",
                "   Thương lượng hoặc tuân theo pháp luật Việt Nam.");
        }

        private string GetSoftwareTermsContent()
        {
            return string.Join(Environment.NewLine,
                "ĐIỀU KHOẢN PHẦN MỀM SỬ DỤNG",
                "",
                "1. Giấy phép sử dụng:",
                "   Cấp phép không độc quyền theo điều khoản.",
                "",
                "2. Hạn chế sử dụng:",
                "   Không sao chép, sửa đổi hoặc phân phối khi chưa được phép.",
                "",
                "3. Cập nhật phần mềm:",
                "   Có thể cập nhật, nâng cấp phần mềm mà không cần báo trước.",
                "",
                "4. Trách nhiệm người dùng:",
                "   Chịu trách nhiệm về việc sử dụng và dữ liệu tạo ra.",
                "",
                "5. Bảo mật:",
                "   Không sử dụng phần mềm cho mục đích bất hợp pháp hoặc xâm phạm quyền lợi bên thứ ba.",
                "",
                "6. Hỗ trợ kỹ thuật:",
                "   Hỗ trợ trong giờ hành chính theo quy định.",
                "",
                "7. Miễn trừ trách nhiệm:",
                "   Không chịu trách nhiệm về thiệt hại gián tiếp phát sinh.");
        }

        private void PasswordTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            UpdateCapsLockWarning();
        }

        private void PasswordTextBox_KeyUp(object sender, KeyEventArgs e)
        {
            UpdateCapsLockWarning();
        }

        private void PasswordToggle_PasswordVisibilityChanged(object sender, bool visible)
        {
            if (passwordTextBox == null) return;

            bool wasFocused = passwordTextBox.Focused;
            passwordTextBox.UseSystemPasswordChar = !visible;

            if (wasFocused)
            {
                passwordTextBox.SelectionStart = passwordTextBox.TextLength;
            }
        }

        private void UpdateCapsLockWarning()
        {
            if (capsLockWarning != null)
            {
                bool wasVisible = capsLockWarning.Visible;
                capsLockWarning.Visible = Control.IsKeyLocked(Keys.CapsLock);
                if (wasVisible != capsLockWarning.Visible)
                {
                    ReflowLayout();
                }
            }
        }
    }
}
