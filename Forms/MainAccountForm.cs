using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using QLTN.Models;
using QLTN.Services;
using QLTN.Utilities;

namespace QLTN.Forms
{
    public sealed class MainAccountForm : ThemedForm
    {
        private readonly AccountService accountService = new AccountService();
        private readonly UserService userService = new UserService();

        private AccountProfile accountProfile;
        private User currentUser;

        private Panel surfacePanel;
        private FlowLayoutPanel summaryPanel;
        private Label avatarLabel;
        private Label lblFullName;
        private Label lblRole;
        private Label lblStatus;
        private Label lblProfileStatus;
        private Label lblUsername;
        private Label lblPhone;
        private Label lblEmail;
        private Label lblCreatedDate;
        private Label lblLastLogin;
        private Label lblUpdatedDate;
        private Label lblSummaryCreated;
        private Label lblSummaryLastLogin;
        private Label lblSummaryState;
        private Label lblSummaryContracts;
        private Label lblSummaryPending;
        private Panel securityBubble;
        private Label lblSecurityBubbleText;

        private ComboBox cboLanguage;
        private ComboBox cboTheme;
        private CheckBox chkNotifyEmail;
        private CheckBox chkNotifySms;
        private CheckBox chkNotifyApp;
        private CheckBox chkTwoFactor;
        private Button btnSavePreferences;

        private ProgressBar securityProgress;
        private Label lblSecurityScore;
        private Label lblSecurityState;
        private Label lblSecurityAdvice;
        private FlowLayoutPanel securityTipsPanel;

        private TextBox txtLogSearch;
        private ComboBox cboLogRange;
        private DataGridView activityGrid;
        private BindingSource activityBindingSource;
        private Label lblActivityEmpty;
        private Label lblActivityStatus;
        private Button btnRefreshLog;
        private Button btnExportLog;
        private Button btnChangePassword;
        private Button btnRefreshProfile;
        private Button btnLogout;

        private readonly List<AccountActivityLog> activityEntries = new List<AccountActivityLog>();

        public MainAccountForm()
        {
            InitializeComponent();
            BuildLayout();
            Load += (_, __) =>
            {
                RefreshProfile();
                RefreshActivityLog();
            };
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(6F, 13F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1280, 720);
            Name = nameof(MainAccountForm);
            Text = "Tài khoản & bảo mật";
            ResumeLayout(false);
        }

        private void BuildLayout()
        {
            surfacePanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(244, 246, 250)
            };
            Controls.Add(surfacePanel);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(28),
                BackColor = Color.Transparent
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            surfacePanel.Controls.Add(layout);

            layout.Controls.Add(BuildHeaderPanel(), 0, 0);

            summaryPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 18, 0, 18)
            };
            summaryPanel.Controls.Add(CreateSummaryCard("Ngày tạo", out lblSummaryCreated));
            summaryPanel.Controls.Add(CreateSummaryCard("Đăng nhập gần nhất", out lblSummaryLastLogin));
            summaryPanel.Controls.Add(CreateSummaryCard("Trạng thái", out lblSummaryState));
            summaryPanel.Controls.Add(CreateSummaryCard("Hợp đồng đang quản lý", out lblSummaryContracts));
            summaryPanel.Controls.Add(CreateSummaryCard("Thông báo chờ xử lý", out lblSummaryPending));
            layout.Controls.Add(summaryPanel, 0, 1);

            TableLayoutPanel content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                BackColor = Color.Transparent
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            ResponsiveLayoutHelper.AttachFlowLayoutResizer(
                summaryPanel,
                () => Math.Max(360, ClientSize.Width - 56));

            layout.Controls.Add(content, 0, 2);

            TableLayoutPanel leftColumn = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            leftColumn.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            leftColumn.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            leftColumn.Controls.Add(BuildProfilePanel(), 0, 0);
            leftColumn.Controls.Add(BuildPreferencePanel(), 0, 1);
            content.Controls.Add(leftColumn, 0, 0);

            TableLayoutPanel rightColumn = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            rightColumn.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rightColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            rightColumn.Controls.Add(BuildSecurityPanel(), 0, 0);
            rightColumn.Controls.Add(BuildActivityPanel(), 0, 1);
            content.Controls.Add(rightColumn, 1, 0);
        }

        private Control BuildHeaderPanel()
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 120,
                BackColor = Color.Transparent
            };

            avatarLabel = new Label
            {
                Text = "QN",
                Width = 100,
                Height = 100,
                BackColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 32F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                BorderStyle = BorderStyle.None
            };

            Panel avatarWrapper = new Panel
            {
                Width = 110,
                Height = 110,
                Padding = new Padding(5),
                BackColor = Color.White,
                Margin = new Padding(0)
            };
            avatarWrapper.Controls.Add(avatarLabel);
            avatarLabel.Dock = DockStyle.Fill;
            header.Controls.Add(avatarWrapper);

            lblFullName = new Label
            {
                Text = "-",
                Font = new Font("Segoe UI Semibold", 20F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                AutoSize = true,
                Location = new Point(130, 12)
            };
            header.Controls.Add(lblFullName);

            lblRole = new Label
            {
                Text = "Vai trò: -",
                Font = new Font("Segoe UI", 10.5F),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true,
                Location = new Point(132, 55)
            };
            header.Controls.Add(lblRole);

            lblStatus = new Label
            {
                Text = "Chưa xác định",
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                AutoSize = true,
                BackColor = Color.FromArgb(248, 242, 222),
                ForeColor = Color.FromArgb(102, 51, 0),
                Padding = new Padding(10, 4, 10, 4),
                Location = new Point(132, 80)
            };
            header.Controls.Add(lblStatus);

            lblProfileStatus = new Label
            {
                Text = "Đang tải thông tin...",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                Dock = DockStyle.Bottom,
                TextAlign = ContentAlignment.MiddleLeft
            };
            header.Controls.Add(lblProfileStatus);

            securityBubble = new Panel
            {
                AutoSize = true,
                BackColor = Color.FromArgb(59, 130, 246),
                Padding = new Padding(12, 6, 12, 6)
            };
            lblSecurityBubbleText = new Label
            {
                Text = "Đang đánh giá bảo mật...",
                AutoSize = true,
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 9F)
            };
            securityBubble.Controls.Add(lblSecurityBubbleText);
            header.Controls.Add(securityBubble);
            header.Resize += (_, __) =>
            {
                securityBubble.Location = new Point(header.Width - securityBubble.Width - 12, 8);
            };

            return header;
        }

        private Control BuildProfilePanel()
        {
            Panel panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            Panel infoCard = new Panel
            {
                BackColor = Color.White,
                Dock = DockStyle.Fill,
                Padding = new Padding(24),
                Margin = new Padding(0, 0, 18, 0)
            };
            infoCard.Paint += PaintCardBorder;
            panel.Controls.Add(infoCard);

            TableLayoutPanel infoLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 1,
                RowCount = 7,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };

            lblUsername = CreateInfoRow(infoLayout, "Tên đăng nhập", "-");
            lblPhone = CreateInfoRow(infoLayout, "Số điện thoại", "-");
            lblEmail = CreateInfoRow(infoLayout, "Email", "-");
            lblCreatedDate = CreateInfoRow(infoLayout, "Ngày tạo", "-");
            lblLastLogin = CreateInfoRow(infoLayout, "Lần đăng nhập cuối", "-");
            lblUpdatedDate = CreateInfoRow(infoLayout, "Cập nhật gần nhất", "-");

            infoCard.Controls.Add(infoLayout);

            FlowLayoutPanel actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 24, 0, 0)
            };
            infoCard.Controls.Add(actions);

            btnChangePassword = CreatePrimaryButton("Đổi mật khẩu");
            btnChangePassword.Click += (_, __) => ShowChangePasswordDialog();
            actions.Controls.Add(btnChangePassword);

            btnRefreshProfile = CreateSecondaryButton("Làm mới thông tin");
            btnRefreshProfile.Click += (_, __) => RefreshProfile();
            actions.Controls.Add(btnRefreshProfile);

            btnLogout = CreateDangerButton("Đăng xuất");
            btnLogout.Click += (_, __) => ApplicationManager.Logout();
            actions.Controls.Add(btnLogout);

            return panel;
        }

        private Control BuildPreferencePanel()
        {
            Panel card = new Panel
            {
                Dock = DockStyle.Top,
                BackColor = Color.White,
                Padding = new Padding(24),
                Margin = new Padding(0, 18, 0, 0)
            };
            card.Paint += PaintCardBorder;

            Label title = new Label
            {
                Text = "Tùy chọn & thông báo",
                Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                AutoSize = true
            };
            card.Controls.Add(title);

            FlowLayoutPanel layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 32, 0, 12)
            };
            card.Controls.Add(layout);

            cboLanguage = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 220,
                Font = new Font("Segoe UI", 10F)
            };
            cboLanguage.Items.Add(new ComboItem<string>("Tiếng Việt", "vi"));
            cboLanguage.Items.Add(new ComboItem<string>("English", "en"));
            layout.Controls.Add(CreateLabeledControl("Ngôn ngữ ưu tiên", cboLanguage));

            cboTheme = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 220,
                Font = new Font("Segoe UI", 10F)
            };
            cboTheme.Items.Add(new ComboItem<string>("Sáng", "light"));
            cboTheme.Items.Add(new ComboItem<string>("Tối", "dark"));
            cboTheme.Items.Add(new ComboItem<string>("Theo hệ thống", "system"));
            layout.Controls.Add(CreateLabeledControl("Giao diện", cboTheme));

            chkNotifyEmail = new CheckBox { Text = "Nhận thông báo qua email", AutoSize = true, Font = new Font("Segoe UI", 10F) };
            chkNotifySms = new CheckBox { Text = "Nhận thông báo SMS", AutoSize = true, Font = new Font("Segoe UI", 10F) };
            chkNotifyApp = new CheckBox { Text = "Thông báo trong ứng dụng", AutoSize = true, Font = new Font("Segoe UI", 10F) };
            chkTwoFactor = new CheckBox { Text = "Bật xác thực 2 lớp", AutoSize = true, Font = new Font("Segoe UI", 10F) };

            FlowLayoutPanel notifyPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 16, 0)
            };
            notifyPanel.Controls.Add(new Label
            {
                Text = "Kênh thông báo",
                Font = new Font("Segoe UI Semibold", 9F),
                AutoSize = true
            });
            notifyPanel.Controls.Add(chkNotifyEmail);
            notifyPanel.Controls.Add(chkNotifySms);
            notifyPanel.Controls.Add(chkNotifyApp);
            layout.Controls.Add(notifyPanel);

            FlowLayoutPanel securityPrefPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 16, 0)
            };
            securityPrefPanel.Controls.Add(new Label
            {
                Text = "Bảo mật",
                Font = new Font("Segoe UI Semibold", 9F),
                AutoSize = true
            });
            securityPrefPanel.Controls.Add(chkTwoFactor);
            layout.Controls.Add(securityPrefPanel);

            btnSavePreferences = CreatePrimaryButton("Lưu cấu hình");
            btnSavePreferences.Width = 220;
            btnSavePreferences.Click += (_, __) => SavePreferences();
            card.Controls.Add(btnSavePreferences);
            btnSavePreferences.Dock = DockStyle.Bottom;

            return card;
        }

        private Control BuildSecurityPanel()
        {
            Panel card = new Panel
            {
                Dock = DockStyle.Top,
                BackColor = Color.White,
                Padding = new Padding(24),
                Margin = new Padding(0, 0, 0, 18)
            };
            card.Paint += PaintCardBorder;

            Label title = new Label
            {
                Text = "Đánh giá bảo mật",
                Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                AutoSize = true
            };
            card.Controls.Add(title);

            securityProgress = new ProgressBar
            {
                Minimum = 0,
                Maximum = 100,
                Height = 18,
                Width = 240,
                Style = ProgressBarStyle.Continuous,
                Location = new Point(0, 46)
            };
            card.Controls.Add(securityProgress);

            lblSecurityScore = new Label
            {
                Text = "0/100",
                Font = new Font("Segoe UI Semibold", 10F),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(0, 70),
                AutoSize = true
            };
            card.Controls.Add(lblSecurityScore);

            lblSecurityState = new Label
            {
                Text = "Đang đánh giá...",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(0, 92),
                AutoSize = true
            };
            card.Controls.Add(lblSecurityState);

            lblSecurityAdvice = new Label
            {
                Text = string.Empty,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(0, 114),
                AutoSize = true,
                MaximumSize = new Size(520, 0)
            };
            card.Controls.Add(lblSecurityAdvice);

            securityTipsPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Location = new Point(0, 150)
            };
            card.Controls.Add(securityTipsPanel);

            return card;
        }
        private Control BuildActivityPanel()
        {
            Panel panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(24)
            };
            card.Paint += PaintCardBorder;
            panel.Controls.Add(card);

            Label title = new Label
            {
                Text = "Nhật ký hoạt động",
                Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                AutoSize = true
            };
            card.Controls.Add(title);

            FlowLayoutPanel filters = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 40, 0, 12)
            };
            card.Controls.Add(filters);

            cboLogRange = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 180,
                Font = new Font("Segoe UI", 10F)
            };
            cboLogRange.Items.Add(new ComboItem<TimeSpan?>("Tất cả", null));
            cboLogRange.Items.Add(new ComboItem<TimeSpan?>("7 ngày gần nhất", TimeSpan.FromDays(7)));
            cboLogRange.Items.Add(new ComboItem<TimeSpan?>("30 ngày gần nhất", TimeSpan.FromDays(30)));
            cboLogRange.Items.Add(new ComboItem<TimeSpan?>("90 ngày gần nhất", TimeSpan.FromDays(90)));
            cboLogRange.SelectedIndex = 0;
            cboLogRange.SelectedIndexChanged += (_, __) => ApplyActivityFilters();
            filters.Controls.Add(CreateLabeledControl("Phạm vi", cboLogRange));

            txtLogSearch = new TextBox
            {
                Width = 220,
                Font = new Font("Segoe UI", 10F)
            };
            txtLogSearch.TextChanged += (_, __) => ApplyActivityFilters();
            filters.Controls.Add(CreateLabeledControl("Tìm kiếm", txtLogSearch));

            FlowLayoutPanel actionButtons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0)
            };
            filters.Controls.Add(actionButtons);

            btnRefreshLog = CreateSecondaryButton("Làm mới log");
            btnRefreshLog.Width = 160;
            btnRefreshLog.Click += (_, __) => RefreshActivityLog();
            actionButtons.Controls.Add(btnRefreshLog);

            btnExportLog = CreateSecondaryButton("Xuất CSV");
            btnExportLog.Width = 150;
            btnExportLog.Click += (_, __) => ExportActivityLogs();
            actionButtons.Controls.Add(btnExportLog);

            activityBindingSource = new BindingSource();

            activityGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                DataSource = activityBindingSource
            };
            activityGrid.EnableHeadersVisualStyles = false;
            activityGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            activityGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            activityGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            activityGrid.DefaultCellStyle.BackColor = Color.White;
            activityGrid.DefaultCellStyle.ForeColor = Color.FromArgb(31, 41, 55);
            activityGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(239, 246, 255);
            activityGrid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(37, 99, 235);
            activityGrid.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            activityGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 251);

            activityGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(AccountActivityLog.Timestamp),
                HeaderText = "Thời gian",
                Width = 150,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy HH:mm" }
            });

            activityGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(AccountActivityLog.Activity),
                HeaderText = "Hoạt động",
                Width = 220
            });

            activityGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(AccountActivityLog.Module),
                HeaderText = "Bảng tác động",
                Width = 150
            });

            activityGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(AccountActivityLog.Detail),
                HeaderText = "Chi tiết",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            });

            activityGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(AccountActivityLog.IpAddress),
                HeaderText = "IP",
                Width = 120
            });

            card.Controls.Add(activityGrid);

            lblActivityEmpty = new Label
            {
                Text = "Chưa có bản ghi phù hợp",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 10F, FontStyle.Italic),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
            card.Controls.Add(lblActivityEmpty);

            lblActivityStatus = new Label
            {
                Text = string.Empty,
                Dock = DockStyle.Bottom,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true
            };
            card.Controls.Add(lblActivityStatus);

            return panel;
        }
        private Label CreateInfoRow(TableLayoutPanel parent, string label, string defaultValue)
        {
            Label lblTitle = new Label
            {
                Text = label,
                Font = new Font("Segoe UI Semibold", 9F),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true
            };
            parent.Controls.Add(lblTitle);

            Label lblValue = new Label
            {
                Text = defaultValue,
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(15, 23, 42),
                AutoSize = true,
                Margin = new Padding(0, 4, 0, 12)
            };
            parent.Controls.Add(lblValue);
            return lblValue;
        }

        private Control CreateSummaryCard(string title, out Label valueLabel)
        {
            Panel card = new Panel
            {
                Width = 220,
                Height = 110,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 16, 12),
                Padding = new Padding(18, 16, 18, 14)
            };
            card.Paint += PaintCardBorder;

            Label lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true
            };
            card.Controls.Add(lblTitle);

            valueLabel = new Label
            {
                Text = "-",
                Font = new Font("Segoe UI Semibold", 22F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(0, 36),
                AutoSize = true
            };
            card.Controls.Add(valueLabel);

            return card;
        }

        private Control CreateLabeledControl(string label, Control control)
        {
            FlowLayoutPanel panel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 16, 0)
            };

            panel.Controls.Add(new Label
            {
                Text = label,
                Font = new Font("Segoe UI Semibold", 9F),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true
            });
            panel.Controls.Add(control);
            return panel;
        }

        private Button CreatePrimaryButton(string text)
        {
            Button button = new Button
            {
                Text = text,
                Width = 220,
                Height = 36,
                BackColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 10)
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private Button CreateSecondaryButton(string text)
        {
            Button button = new Button
            {
                Text = text,
                Width = 220,
                Height = 36,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(15, 23, 42),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 10)
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            button.FlatAppearance.BorderSize = 1;
            return button;
        }

        private Button CreateDangerButton(string text)
        {
            Button button = CreatePrimaryButton(text);
            button.BackColor = Color.FromArgb(239, 68, 68);
            return button;
        }

        private void PaintCardBorder(object sender, PaintEventArgs e)
        {
            if (sender is Control control)
            {
                using Pen borderPen = new Pen(Color.FromArgb(229, 231, 235));
                Rectangle rect = new Rectangle(0, 0, control.Width - 1, control.Height - 1);
                e.Graphics.DrawRectangle(borderPen, rect);
            }
        }

        private void RefreshProfile()
        {
            try
            {
                User sessionUser = ApplicationManager.GetCurrentUser() ?? SessionManager.CurrentUser;
                if (sessionUser == null)
                {
                    lblProfileStatus.Text = "Không tìm thấy người dùng đang đăng nhập.";
                    return;
                }

                accountProfile = accountService.GetProfile(sessionUser.Id);
                currentUser = accountProfile.User;

                UpdateProfileUi(accountProfile);
                UpdatePreferenceUi(accountProfile.Preference);
                UpdateSecurityUi(accountProfile.Security);

                lblProfileStatus.Text = $"Cập nhật lúc {DateTime.Now:HH:mm dd/MM/yyyy}";
            }
            catch (Exception ex)
            {
                lblProfileStatus.Text = $"Không thể tải thông tin tài khoản: {ex.Message}";
            }
        }

        private void UpdateProfileUi(AccountProfile profile)
        {
            lblFullName.Text = string.IsNullOrWhiteSpace(profile.User.Name) ? "Chưa cập nhật họ tên" : profile.User.Name;
            lblRole.Text = $"Vai trò: {(string.IsNullOrWhiteSpace(profile.User.Role) ? "Quản trị" : profile.User.Role)}";
            lblUsername.Text = string.IsNullOrWhiteSpace(profile.User.Username) ? "-" : profile.User.Username;
            lblPhone.Text = string.IsNullOrWhiteSpace(profile.User.Phone) ? "-" : profile.User.Phone;
            lblEmail.Text = string.IsNullOrWhiteSpace(profile.User.Email) ? "-" : profile.User.Email;
            lblCreatedDate.Text = FormatDate(profile.User.CreatedDate);
            lblLastLogin.Text = profile.User.LastLoginDate.HasValue ? profile.User.LastLoginDate.Value.ToString("dd/MM/yyyy HH:mm") : "Chưa đăng nhập";
            lblUpdatedDate.Text = profile.User.UpdatedDate.HasValue ? profile.User.UpdatedDate.Value.ToString("dd/MM/yyyy HH:mm") : "Chưa cập nhật";

            lblSummaryCreated.Text = lblCreatedDate.Text;
            lblSummaryLastLogin.Text = lblLastLogin.Text;
            lblSummaryState.Text = profile.User.IsActive ? "Đang hoạt động" : "Đã khóa";
            lblSummaryContracts.Text = profile.ManagedContractCount.ToString(CultureInfo.InvariantCulture);
            lblSummaryPending.Text = profile.PendingNotificationCount.ToString(CultureInfo.InvariantCulture);

            ApplyStatusBadge(profile.User.IsActive);
            avatarLabel.Text = BuildInitials(profile.User.Name);
        }

        private void UpdatePreferenceUi(AccountPreference preference)
        {
            SetComboValue(cboLanguage, preference.PreferredLanguage ?? "vi");
            SetComboValue(cboTheme, preference.PreferredTheme ?? "light");
            chkNotifyEmail.Checked = preference.NotifyEmail;
            chkNotifySms.Checked = preference.NotifySms;
            chkNotifyApp.Checked = preference.NotifyApp;
            chkTwoFactor.Checked = preference.TwoFactorEnabled;
        }

        private void UpdateSecurityUi(AccountSecurityStatus status)
        {
            securityProgress.Value = Math.Max(securityProgress.Minimum, Math.Min(securityProgress.Maximum, status.Score));
            lblSecurityScore.Text = $"{status.Score}/100";
            lblSecurityState.Text = $"Mức bảo mật: {status.StateLabel}";
            lblSecurityAdvice.Text = status.HasAllEssentialRequirements
                ? "Tài khoản đáp ứng mọi yêu cầu cơ bản."
                : "Cần cải thiện theo khuyến nghị bên dưới.";

            securityTipsPanel.Controls.Clear();
            foreach (string tip in status.Recommendations)
            {
                securityTipsPanel.Controls.Add(new Label
                {
                    Text = "• " + tip,
                    Font = new Font("Segoe UI", 9.5F),
                    ForeColor = Color.FromArgb(71, 85, 105),
                    AutoSize = true,
                    Margin = new Padding(0, 0, 0, 4)
                });
            }

            lblSecurityBubbleText.Text = status.StateLabel;
            securityBubble.BackColor = status.Score >= 80
                ? Color.FromArgb(34, 197, 94)
                : status.Score >= 50
                    ? Color.FromArgb(250, 204, 21)
                    : Color.FromArgb(239, 68, 68);
        }

        private void ApplyStatusBadge(bool isActive)
        {
            if (isActive)
            {
                lblStatus.Text = "Đang hoạt động";
                lblStatus.BackColor = Color.FromArgb(220, 252, 231);
                lblStatus.ForeColor = Color.FromArgb(22, 101, 52);
                lblSummaryState.ForeColor = Color.FromArgb(22, 101, 52);
            }
            else
            {
                lblStatus.Text = "Đã khóa";
                lblStatus.BackColor = Color.FromArgb(254, 226, 226);
                lblStatus.ForeColor = Color.FromArgb(153, 27, 27);
                lblSummaryState.ForeColor = Color.FromArgb(153, 27, 27);
            }
        }

        private void RefreshActivityLog()
        {
            try
            {
                int? userId = currentUser?.Id;
                activityEntries.Clear();
                activityEntries.AddRange(accountService.GetActivityLogs(userId, null, null, txtLogSearch?.Text, 500));
                ApplyActivityFilters();
                lblActivityStatus.Text = $"Đã lấy {activityEntries.Count} bản ghi • {DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                lblActivityStatus.Text = $"Không thể tải nhật ký: {ex.Message}";
                activityEntries.Clear();
                ApplyActivityFilters();
            }
        }

        private void ApplyActivityFilters()
        {
            IEnumerable<AccountActivityLog> filtered = activityEntries;

            if (cboLogRange.SelectedItem is ComboItem<TimeSpan?> rangeItem && rangeItem.Value.HasValue)
            {
                DateTime threshold = DateTime.Now.Subtract(rangeItem.Value.Value);
                filtered = filtered.Where(entry => entry.Timestamp >= threshold);
            }

            string keyword = txtLogSearch?.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                filtered = filtered.Where(entry =>
                    entry.Activity.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    entry.Module.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    entry.Detail.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            List<AccountActivityLog> finalList = filtered.ToList();
            activityBindingSource.DataSource = finalList;

            bool hasData = finalList.Count > 0;
            activityGrid.Visible = hasData;
            lblActivityEmpty.Visible = !hasData;
        }

        private void ExportActivityLogs()
        {
            List<AccountActivityLog> rows = activityBindingSource.List.Cast<AccountActivityLog>().ToList();
            if (rows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "CSV (Comma delimited)|*.csv",
                FileName = $"ActivityLog_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                StringBuilder builder = new StringBuilder();
                builder.AppendLine("ThoiGian,HoatDong,BangTacDong,ChiTiet,IP");
                foreach (AccountActivityLog entry in rows)
                {
                    builder.AppendLine(string.Join(",",
                        EscapeCsv(entry.Timestamp.ToString("dd/MM/yyyy HH:mm")),
                        EscapeCsv(entry.Activity),
                        EscapeCsv(entry.Module),
                        EscapeCsv(entry.Detail),
                        EscapeCsv(entry.IpAddress)));
                }

                File.WriteAllText(dialog.FileName, builder.ToString(), Encoding.UTF8);
                MessageBox.Show("Đã xuất nhật ký hoạt động.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể xuất file.{Environment.NewLine}{ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void SavePreferences()
        {
            if (currentUser == null)
            {
                MessageBox.Show("Chưa có thông tin tài khoản.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                AccountPreference preference = new AccountPreference
                {
                    PreferredLanguage = (cboLanguage.SelectedItem as ComboItem<string>)?.Value ?? "vi",
                    PreferredTheme = (cboTheme.SelectedItem as ComboItem<string>)?.Value ?? "light",
                    NotifyEmail = chkNotifyEmail.Checked,
                    NotifySms = chkNotifySms.Checked,
                    NotifyApp = chkNotifyApp.Checked,
                    TwoFactorEnabled = chkTwoFactor.Checked
                };

                accountService.UpdatePreferences(currentUser.Id, preference);
                MessageBox.Show("Đã lưu cấu hình.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                RefreshProfile();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể lưu cấu hình.{Environment.NewLine}{ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SetComboValue(ComboBox combo, string value)
        {
            if (combo == null)
            {
                return;
            }

            for (int i = 0; i < combo.Items.Count; i++)
            {
                if (combo.Items[i] is ComboItem<string> item && string.Equals(item.Value, value, StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }

            if (combo.Items.Count > 0)
            {
                combo.SelectedIndex = 0;
            }
        }

        private static string EscapeCsv(string value)
        {
            value ??= string.Empty;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private void ShowChangePasswordDialog()
        {
            if (currentUser == null)
            {
                MessageBox.Show("Chưa có thông tin người dùng.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using ChangePasswordDialog dialog = new ChangePasswordDialog();
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            if (!string.Equals(dialog.NewPassword, dialog.ConfirmPassword, StringComparison.Ordinal))
            {
                MessageBox.Show("Mật khẩu xác nhận không khớp.", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool changed = userService.ChangePassword(currentUser.Id, dialog.CurrentPassword, dialog.NewPassword);
            if (changed)
            {
                MessageBox.Show("Đã đổi mật khẩu thành công.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                RefreshProfile();
            }
            else
            {
                MessageBox.Show("Mật khẩu hiện tại không đúng.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string BuildInitials(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "QN";
            }

            string[] parts = name.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1)
            {
                return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
            }

            char first = parts[0][0];
            char last = parts[parts.Length - 1][0];
            return (first.ToString() + last).ToUpperInvariant();
        }

        private static string FormatDate(DateTime date)
        {
            return date == default ? "-" : date.ToString("dd/MM/yyyy");
        }

        private sealed class ComboItem<T>
        {
            public ComboItem(string text, T value)
            {
                Text = text;
                Value = value;
            }

            public string Text { get; }
            public T Value { get; }

            public override string ToString() => Text;
        }

        private sealed class ChangePasswordDialog : Form
        {
            private readonly TextBox txtCurrent = new TextBox { PasswordChar = '●', Width = 220 };
            private readonly TextBox txtNew = new TextBox { PasswordChar = '●', Width = 220 };
            private readonly TextBox txtConfirm = new TextBox { PasswordChar = '●', Width = 220 };
            private readonly Label lblStrength = new Label
            {
                Text = string.Empty,
                ForeColor = Color.FromArgb(71, 85, 105),
                Font = new Font("Segoe UI", 9F),
                AutoSize = true
            };

            public string CurrentPassword => txtCurrent.Text;
            public string NewPassword => txtNew.Text;
            public string ConfirmPassword => txtConfirm.Text;

            public ChangePasswordDialog()
            {
                Text = "Đổi mật khẩu";
                FormBorderStyle = FormBorderStyle.FixedDialog;
                StartPosition = FormStartPosition.CenterParent;
                MaximizeBox = false;
                MinimizeBox = false;
                ClientSize = new Size(380, 260);

                TableLayoutPanel layout = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 1,
                    RowCount = 5,
                    Padding = new Padding(18)
                };
                Controls.Add(layout);

                layout.Controls.Add(CreateField("Mật khẩu hiện tại", txtCurrent));
                layout.Controls.Add(CreateField("Mật khẩu mới", txtNew));
                layout.Controls.Add(CreateField("Nhập lại mật khẩu", txtConfirm));
                layout.Controls.Add(lblStrength);

                FlowLayoutPanel buttons = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.RightToLeft,
                    Dock = DockStyle.Bottom,
                    AutoSize = true
                };
                layout.Controls.Add(buttons);

                Button btnOk = new Button
                {
                    Text = "Xác nhận",
                    DialogResult = DialogResult.OK,
                    Width = 100
                };
                buttons.Controls.Add(btnOk);

                Button btnCancel = new Button
                {
                    Text = "Hủy",
                    DialogResult = DialogResult.Cancel,
                    Width = 80
                };
                buttons.Controls.Add(btnCancel);

                AcceptButton = btnOk;
                CancelButton = btnCancel;

                txtNew.TextChanged += (_, __) => UpdateStrength();
            }

            private Control CreateField(string label, Control editor)
            {
                FlowLayoutPanel panel = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.TopDown,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Margin = new Padding(0, 0, 0, 10)
                };

                panel.Controls.Add(new Label
                {
                    Text = label,
                    Font = new Font("Segoe UI", 9F),
                    AutoSize = true
                });
                panel.Controls.Add(editor);
                return panel;
            }

            private void UpdateStrength()
            {
                PasswordStrengthInfo info = PasswordStrengthHelper.Evaluate(txtNew.Text);
                if (info.IsEmpty)
                {
                    lblStrength.Text = string.Empty;
                    return;
                }

                lblStrength.Text = info.Message;
                lblStrength.ForeColor = info.Color;
            }
        }
    }
}
