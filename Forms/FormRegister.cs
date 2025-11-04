using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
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
        private static readonly Size TargetFormSize = new Size(1024, 576);

        private readonly UserService userService = new UserService();

        // Windows API để set margins cho TextBox
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);
        private const int EM_SETMARGINS = 0xd3;
        private const int EC_RIGHTMARGIN = 2;

        private StyledTextBox nameTextBox;
        private StyledTextBox phoneTextBox;
        private StyledTextBox emailTextBox;
        private Panel passwordPanel;
        private StyledTextBox passwordTextBox;
        private TransparentPictureBox togglePasswordIcon;
        private bool isPasswordVisible = false;
        private Label strengthLabel;
        private Label capsLockWarning;
        private LargeRadioButton maleRadio;
        private LargeRadioButton femaleRadio;
        private CheckBox termsCheckbox;
        private Button registerButton;
        private LinkLabel backLinkLabel;
        private Label errorLabel;

        public FormRegister()
        {
            InitializeComponent();
            
            // Override BackColor khi design mode d? Designer hi?n th? d�ng
            if (DesignMode)
            {
                this.BackColor = Color.FromArgb(240, 242, 245);
            }
            else
            {
                // Runtime: g?i SetupForm ngay l?p t?c
                SetupForm();
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Khi design mode, kh�ng v? n?n den t? ThemedForm
            if (DesignMode)
            {
                e.Graphics.Clear(BackColor);
                return;
            }
            
            base.OnPaintBackground(e);
        }

        private bool _isSetup = false;

        private void FormRegister_Load(object sender, System.EventArgs e)
        {
            // Kh�ng c?n g?i SetupForm ? d�y v� d� g?i trong constructor
        }

        private void SetupForm()
        {
            // Ch? ch?y khi runtime, kh�ng ph?i design time
            if (DesignMode) return;
            
            // Ch? setup 1 l?n
            if (_isSetup) return;
            _isSetup = true;

            // Thay th? placeholder panel khi runtime
            if (panelDesignerPlaceholder != null && Controls.Contains(panelDesignerPlaceholder))
            {
                Controls.Remove(panelDesignerPlaceholder);
                panelDesignerPlaceholder.Dispose();
            }

            Text = "�ang k� - H? th?ng QLTN";
            
            // Ch? set Size/StartPosition khi form l� top-level (kh�ng b? nh�ng v�o panel)
            // Khi du?c nh�ng v�o LoginForm qua AuthNavigationManager, form s? du?c set Dock.Fill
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
            FlowLayoutPanel flow = CreateCenteredContentPanel(
                width: 400,
                out Panel surfacePanel,
                padding: new Padding(32, 18, 32, 18),
                heightRatio: 0.96);


            SuspendLayout();
            surfacePanel.SuspendLayout();
            flow.SuspendLayout();

            try
            {
                Label titleLabel = new Label
                {
                    Text = "Đăng Ký Tài Khoản",
                    Font = new Font("Segoe UI", 22, FontStyle.Bold),
                    ForeColor = Color.White,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Size = new Size(ContentWidth, 40),
                    Margin = new Padding(0, 0, 0, 10)
                };
                flow.Controls.Add(titleLabel);

                nameTextBox = CreateInput("txtName");
                nameTextBox.MaxLength = 100; // Giới hạn tên 100 ký tự
                flow.Controls.Add(CreateFieldGroup("Họ và tên", nameTextBox, ContentWidth, bottomMargin: 8));

                phoneTextBox = CreateInput("txtPhone");
                phoneTextBox.MaxLength = 10; // Giới hạn 10 số
                phoneTextBox.TextChanged += PhoneTextBox_TextChanged;
                flow.Controls.Add(CreateFieldGroup("Số điện thoại", phoneTextBox, ContentWidth, bottomMargin: 8));

                emailTextBox = CreateInput("txtEmail");
                emailTextBox.MaxLength = 100; // Giới hạn email 100 ký tự
                flow.Controls.Add(CreateFieldGroup("Địa chỉ Email", emailTextBox, ContentWidth, bottomMargin: 8));

                // Password with toggle visibility
                Label passwordLabel = new Label
                {
                    Text = "Mật khẩu",
                    Font = new Font("Segoe UI", 10),
                    ForeColor = SecondaryTextColor,
                    BackColor = Color.Transparent,
                    Size = new Size(ContentWidth, 20),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Margin = new Padding(0, 0, 0, 4)
                };
                flow.Controls.Add(passwordLabel);

                passwordPanel = new Panel
                {
                    Size = new Size(ContentWidth, 36),
                    BackColor = Color.Transparent,
                    Margin = new Padding(0, 0, 0, 4)
                };

                passwordTextBox = CreateInput("txtPassword");
                passwordTextBox.Size = new Size(ContentWidth, 36);
                passwordTextBox.UseSystemPasswordChar = true;
                passwordTextBox.MaxLength = 50; // Giới hạn password 50 ký tự
                passwordTextBox.Location = new Point(0, 0);
                passwordTextBox.TextChanged += PasswordTextBox_TextChanged;
                passwordTextBox.KeyDown += PasswordTextBox_KeyDown;
                passwordTextBox.KeyUp += PasswordTextBox_KeyUp;
                passwordPanel.Controls.Add(passwordTextBox);

                // Toggle password icon - THÊM SAU textbox để nằm trên
                togglePasswordIcon = new TransparentPictureBox
                {
                    Size = new Size(24, 24),
                    Location = new Point(ContentWidth - 30, 2), // Đẩy lên Y=2
                    Cursor = Cursors.Hand,
                    SizeMode = PictureBoxSizeMode.CenterImage,
                    TabStop = false
                };
                UpdatePasswordIcon();
                togglePasswordIcon.Click += TogglePasswordIcon_Click;
                passwordPanel.Controls.Add(togglePasswordIcon);
                togglePasswordIcon.BringToFront(); // Đưa lên trên cùng
                
                // Set right margin để text không bị che bởi icon
                SendMessage(passwordTextBox.Handle, EM_SETMARGINS, (IntPtr)EC_RIGHTMARGIN, (IntPtr)(40 << 16));

                flow.Controls.Add(passwordPanel);

                strengthLabel = new Label
                {
                    AutoSize = true,
                    MaximumSize = new Size(ContentWidth, 0),
                    Font = new Font("Segoe UI", 9),
                    ForeColor = SecondaryTextColor,
                    BackColor = Color.Transparent,
                    Visible = false,
                    Margin = new Padding(0, 0, 0, 4)
                };
                flow.Controls.Add(strengthLabel);

                capsLockWarning = new Label
                {
                    Text = "⚠ Caps Lock đang bật",
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    ForeColor = Color.FromArgb(255, 167, 38),
                    BackColor = Color.Transparent,
                    Size = new Size(ContentWidth, 20),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Visible = false,
                    Margin = new Padding(0, 0, 0, 8)
                };
                flow.Controls.Add(capsLockWarning);

                FlowLayoutPanel genderPanel = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.LeftToRight,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    WrapContents = false,
                    BackColor = Color.Transparent,
                    Margin = new Padding(0, 0, 0, 8)
                };

                maleRadio = new LargeRadioButton
                {
                    Name = "rbMale",
                    Text = "Nam",
                    Font = new Font("Segoe UI", 12),
                    GlyphSize = 22,
                    Margin = new Padding(0, 0, 30, 0),
                    ForeColor = Color.White,
                    BackColor = Color.Transparent, // Background trong suốt
                    Checked = true
                };
                genderPanel.Controls.Add(maleRadio);

                femaleRadio = new LargeRadioButton
                {
                    Name = "rbFemale",
                    Text = "Nữ",
                    Font = new Font("Segoe UI", 12),
                    GlyphSize = 22,
                    Margin = new Padding(0, 0, 0, 8),
                    ForeColor = Color.White,
                    BackColor = Color.Transparent // Background trong suốt
                };
                genderPanel.Controls.Add(femaleRadio);

                flow.Controls.Add(genderPanel);

                Panel termsPanel = BuildTermsPanel();
                termsPanel.Margin = new Padding(0, 0, 0, 8);
                termsCheckbox = termsPanel.Controls[0] as CheckBox;
                flow.Controls.Add(termsPanel);

                registerButton = new Button
                {
                    Name = "btnRegister",
                    Text = "Đăng Ký Ngay",
                    Size = new Size(ContentWidth, 40),
                    Font = new Font("Segoe UI", 12, FontStyle.Bold),
                    Padding = new Padding(0, 2, 0, 2),
                    Margin = new Padding(0, 0, 0, 8)
                };
                StylePrimaryButton(registerButton);
                registerButton.Click += BtnRegister_Click;
                flow.Controls.Add(registerButton);
                AcceptButton = registerButton;

                backLinkLabel = new LinkLabel
                {
                    Text = "Đã có tài khoản? Đăng nhập ngay",
                    Font = new Font("Segoe UI", 10),
                    AutoSize = false,
                    Size = new Size(ContentWidth, 20),
                    LinkBehavior = LinkBehavior.HoverUnderline,
                    LinkColor = SecondaryTextColor,
                    ActiveLinkColor = Color.White,
                    VisitedLinkColor = SecondaryTextColor,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Margin = new Padding(0, 0, 0, 4)
                };
                backLinkLabel.Click += (s, e) => ShowNextForm<LoginContentForm>();
                flow.Controls.Add(backLinkLabel);

                errorLabel = new Label
                {
                    AutoSize = true,
                    MaximumSize = new Size(ContentWidth, 0),
                    Font = new Font("Segoe UI", 10),
                    ForeColor = Color.FromArgb(255, 107, 107),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Visible = false,
                    Margin = new Padding(0)
                };
                flow.Controls.Add(errorLabel);

                ActiveControl = nameTextBox;
            }
            finally
            {
                flow.ResumeLayout(true);
                surfacePanel.ResumeLayout(true);
                ResumeLayout(true);
                CenterControl(surfacePanel);
            }
        }

        private StyledTextBox CreateInput(string name)
        {
            StyledTextBox textBox = new StyledTextBox
            {
                Name = name,
                Font = new Font("Segoe UI", 11),
                Size = new Size(ContentWidth, 36),
                Margin = new Padding(0)
            };
            StyleInputTextBox(textBox);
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
        }

        private void PasswordTextBox_TextChanged(object sender, EventArgs e)
        {
            string password = passwordTextBox.Text;
            if (string.IsNullOrWhiteSpace(password))
            {
                strengthLabel.Visible = false;
                strengthLabel.Text = string.Empty;
                SetValidationState(passwordTextBox, ValidationState.Neutral);
                return;
            }

            int strength = CalculatePasswordStrength(password);
            if (strength <= 2)
            {
                strengthLabel.Text = "Mật khẩu yếu";
                strengthLabel.ForeColor = Color.FromArgb(255, 107, 107);
            }
            else if (strength <= 4)
            {
                strengthLabel.Text = "Mật khẩu trung bình";
                strengthLabel.ForeColor = Color.FromArgb(255, 211, 61);
            }
            else
            {
                strengthLabel.Text = "Mật khẩu mạnh";
                strengthLabel.ForeColor = Color.FromArgb(107, 207, 127);
            }

            strengthLabel.Visible = true;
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
                ShowError("Vui lòng nhập họ và tên đầy đủ", nameTextBox);
                nameTextBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(phone))
            {
                ShowError("Vui lòng nhập số điện thoại", phoneTextBox);
                phoneTextBox.Focus();
                return;
            }

            if (phone.Length != 10 || !phone.StartsWith("0"))
            {
                ShowError("Số điện thoại phải có 10 chữ số và bắt đầu bằng số 0", phoneTextBox);
                phoneTextBox.Focus();
                return;
            }

            if (!string.IsNullOrEmpty(email) && !Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
            {
                ShowError("Địa chỉ email không hợp lệ", emailTextBox);
                emailTextBox.Focus();
                return;
            }

            if (CalculatePasswordStrength(password) <= 2)
            {
                ShowError("Mật khẩu phải có ít nhất 8 ký tự, bao gồm chữ hoa, chữ thường, chữ số và ký tự đặc biệt", passwordTextBox);
                passwordTextBox.Focus();
                return;
            }

            if (!acceptedTerms)
            {
                ShowError("Vui lòng đồng ý với điều khoản sử dụng");
                return;
            }

            try
            {
                if (userService.IsPhoneRegistered(phone))
                {
                    ShowError("Số điện thoại này đã được đăng ký trước đó", phoneTextBox);
                    phoneTextBox.Focus();
                    return;
                }

                if (!string.IsNullOrEmpty(email) && userService.IsEmailRegistered(email))
                {
                    ShowError("Địa chỉ email này đã được đăng ký trước đó", emailTextBox);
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
                ShowError($"Lỗi: {ex.Message}");
            }
        }

        private void ShowError(string message, params TextBox[] inputs)
        {
            errorLabel.Text = message;
            errorLabel.Visible = true;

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
            errorLabel.Visible = false;
            errorLabel.Text = string.Empty;

            nameTextBox.Text = string.Empty;
            phoneTextBox.Text = string.Empty;
            emailTextBox.Text = string.Empty;
            passwordTextBox.Text = string.Empty;

            maleRadio.Checked = true;
            femaleRadio.Checked = false;
            termsCheckbox.Checked = false;

            strengthLabel.Visible = false;
            strengthLabel.Text = string.Empty;

            ResetValidationStates(nameTextBox, phoneTextBox, emailTextBox, passwordTextBox);

            ActiveControl = nameTextBox;
        }

        private Panel BuildTermsPanel()
        {
            // Main container - full width để chứa checkbox, text VÀ logo
            Panel mainPanel = new Panel
            {
                Width = ContentWidth,
                Height = 60, // Đủ cao cho logo
                BackColor = Color.Transparent
            };

            // Checkbox bên trái
            CheckBox checkBox = new CheckBox
            {
                AutoSize = false,
                Size = new Size(32, 32), // To lên từ 24x24 → 32x32
                Location = new Point(0, 0),
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.System // Style to hơn
            };
            mainPanel.Controls.Add(checkBox);

            // Text điều khoản giữa
            FlowLayoutPanel links = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MaximumSize = new Size(180, 0), // Thu hẹp lại để có chỗ cho logo
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Location = new Point(checkBox.Right + 8, 4),
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };

            links.Controls.Add(CreateTermLabel("Tôi đã đọc và đồng ý với các "));
            LinkLabel contractLink = CreateTermLink("điều khoản hợp đồng");
            contractLink.LinkClicked += (s, _) => MessageBox.Show(GetContractTermsContent(), "Điều Khoản Hợp Đồng", MessageBoxButtons.OK, MessageBoxIcon.Information);
            links.Controls.Add(contractLink);
            links.Controls.Add(CreateTermLabel(" và các "));
            LinkLabel softwareLink = CreateTermLink("điều khoản phần mềm sử dụng");
            softwareLink.LinkClicked += (s, _) => MessageBox.Show(GetSoftwareTermsContent(), "Điều Khoản Phần Mềm", MessageBoxButtons.OK, MessageBoxIcon.Information);
            links.Controls.Add(softwareLink);
            links.Controls.Add(CreateTermLabel("."));

            mainPanel.Controls.Add(links);

            // Logo bên phải - hình vuông
            string logoPath = Path.Combine(Application.StartupPath, "Assets", "logo.png");
            if (File.Exists(logoPath))
            {
                PictureBox logoPicture = new PictureBox
                {
                    Image = Image.FromFile(logoPath),
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(60, 60), // Logo vuông 60x60
                    Location = new Point(ContentWidth - 64, 0), // Bên phải cùng
                    BackColor = Color.Transparent,
                    Cursor = Cursors.Hand
                };
                
                // Click logo để xem thông tin
                logoPicture.Click += (s, e) => MessageBox.Show("QLTN - Hệ Thống Quản Lý Trọ\nVersion 1.0.0", "Thông Tin", MessageBoxButtons.OK, MessageBoxIcon.Information);
                
                mainPanel.Controls.Add(logoPicture);
            }

            return mainPanel;
        }

        private Label CreateTermLabel(string text)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 9),
                ForeColor = SecondaryTextColor,
                AutoSize = true,
                BackColor = Color.Transparent
            };
        }

        private LinkLabel CreateTermLink(string text)
        {
            return new LinkLabel
            {
                Text = text,
                Font = new Font("Segoe UI", 9),
                LinkColor = Color.FromArgb(0, 191, 255),
                ActiveLinkColor = Color.FromArgb(30, 144, 255),
                VisitedLinkColor = Color.FromArgb(0, 191, 255),
                AutoSize = true,
                Cursor = Cursors.Hand
            };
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

        private void TogglePasswordIcon_Click(object sender, EventArgs e)
        {
            isPasswordVisible = !isPasswordVisible;
            passwordTextBox.UseSystemPasswordChar = !isPasswordVisible;
            UpdatePasswordIcon();
        }

        private void UpdatePasswordIcon()
        {
            if (togglePasswordIcon == null) return;

            togglePasswordIcon.Image?.Dispose();
            
            // Draw eye icon - đơn giản, nét 2px
            Bitmap icon = new Bitmap(24, 24);
            using (Graphics g = Graphics.FromImage(icon))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent); // Trong suốt - không có nền
                
                Color iconColor = Color.FromArgb(180, 180, 180); // Xám sáng
                
                if (isPasswordVisible)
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
            
            togglePasswordIcon.Image = icon;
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
            if (capsLockWarning != null)
            {
                capsLockWarning.Visible = Control.IsKeyLocked(Keys.CapsLock);
            }
        }
    }
}

