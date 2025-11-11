using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using QLTN.Controls;
using QLTN.Database;
using QLTN.Utilities;

namespace QLTN.Forms
{
    public partial class FormResetPassword : ThemedForm, IAuthView
    {
        private const int ContentWidth = 320;
        private static readonly Size TargetFormSize = new Size(1024, 576);
        private readonly string userEmail;
        private Panel _mainPanel;
        private Label _titleLabel;
        private Label _newPasswordLabel;
        private Label _confirmPasswordLabel;
        private StyledTextBox _newPasswordTextBox;
        private StyledTextBox _confirmPasswordTextBox;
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

            FlowLayoutPanel contentFlow = CreateCenteredContentPanel(ContentWidth + 60, out _mainPanel, new Padding(30, 28, 30, 24), heightRatio: 0.9, verticalOffset: 0);

            _titleLabel = new Label
            {
                Name = "lblTitle",
                Text = "Đặt lại mật khẩu",
                Font = new Font("Segoe UI", 26, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Size = new Size(ContentWidth, 48),
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(0, 0, 0, 18)
            };
            contentFlow.Controls.Add(_titleLabel);

            Label instructionLabel = new Label
            {
                Text = $"Nhập mật khẩu mới cho tài khoản\n{userEmail}",
                Font = new Font("Segoe UI", 11),
                ForeColor = SecondaryTextColor,
                AutoSize = true,
                MaximumSize = new Size(ContentWidth, 0),
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(0, 0, 0, 16)
            };
            contentFlow.Controls.Add(instructionLabel);

            _newPasswordLabel = CreateFieldLabel("Mật khẩu mới");
            contentFlow.Controls.Add(_newPasswordLabel);

            _newPasswordTextBox = CreatePasswordTextBox("txtNewPassword");
            _newPasswordTextBox.TextChanged += PasswordTextBox_TextChanged;
            _newPasswordTextBox.TextChanged += PasswordFields_TextChanged;
            contentFlow.Controls.Add(_newPasswordTextBox);

            _strengthLabel = new Label
            {
                Name = "lblStrength",
                AutoSize = true,
                MaximumSize = new Size(ContentWidth, 0),
                Font = new Font("Segoe UI", 9),
                ForeColor = SecondaryTextColor,
                Visible = false,
                Margin = new Padding(0, 6, 0, 12)
            };
            contentFlow.Controls.Add(_strengthLabel);

            _confirmPasswordLabel = CreateFieldLabel("Xác nhận mật khẩu mới");
            contentFlow.Controls.Add(_confirmPasswordLabel);

            _confirmPasswordTextBox = CreatePasswordTextBox("txtConfirmPassword");
            _confirmPasswordTextBox.TextChanged += PasswordFields_TextChanged;
            contentFlow.Controls.Add(_confirmPasswordTextBox);

            _errorLabel = new Label
            {
                Name = "lblError",
                AutoSize = true,
                MaximumSize = new Size(ContentWidth, 0),
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.FromArgb(255, 107, 107),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false,
                Margin = new Padding(0, 12, 0, 0)
            };
            contentFlow.Controls.Add(_errorLabel);

            _completeButton = new Button
            {
                Name = "btnComplete",
                Text = "Hoàn tất",
                Size = new Size(ContentWidth, 44),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Padding = new Padding(0, 2, 0, 2),
                Margin = new Padding(0, 18, 0, 12)
            };
            StylePrimaryButton(_completeButton);
            _completeButton.Click += BtnComplete_Click;
            contentFlow.Controls.Add(_completeButton);
            AcceptButton = _completeButton;

            _backLink = CreateAuthLink("Quay lại đăng nhập");
            _backLink.Click += (s, e) => ShowNextForm<LoginContentForm>();
            contentFlow.Controls.Add(_backLink);

            ActiveControl = _newPasswordTextBox;
        }

        private Label CreateFieldLabel(string text)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = SecondaryTextColor,
                AutoSize = false,
                Size = new Size(ContentWidth, 20),
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 4, 0, 6)
            };
        }

        private LinkLabel CreateAuthLink(string text)
        {
            LinkLabel link = new LinkLabel
            {
                Text = text,
                Font = new Font("Segoe UI", 10),
                AutoSize = false,
                Size = new Size(ContentWidth, 20),
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(0, 6, 0, 0)
            };
            StyleMutedLink(link);
            // Keep default link color for light background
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

    }
}
