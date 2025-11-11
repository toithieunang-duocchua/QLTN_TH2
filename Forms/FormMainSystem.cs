using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using QLTN.Controls;
using QLTN.Services;

namespace QLTN.Forms
{
    public partial class FormMainSystem : ThemedForm
    {
        private static new readonly Size DefaultMinimumSize = new Size(1024, 576);
        private readonly ContractMonitorService contractMonitor = new ContractMonitorService();
        private readonly string logoPath = Path.Combine(Application.StartupPath, "Assets", "logo.png");

        private Panel sidebar;
        private FlowLayoutPanel sidebarContent;
        private Panel mainPanel;
        private HouseContextHeader header;
        private bool isFullScreen = false;
        private FormWindowState previousWindowState;
        private Rectangle previousBounds;

        public FormMainSystem()
        {
            InitializeComponent();
            ConfigureLayout();
            contractMonitor.Start();

            KeyPreview = true;
            KeyDown += FormMainSystem_KeyDown;
        }

        private void FormMainSystem_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F11)
            {
                ToggleFullScreen();
                e.Handled = true;
            }
        }

        private void ToggleFullScreen()
        {
            if (!isFullScreen)
            {
                previousWindowState = WindowState;
                previousBounds = Bounds;

                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                Bounds = Screen.FromControl(this).Bounds;
                TopMost = true;
                isFullScreen = true;
            }
            else
            {
                TopMost = false;
                FormBorderStyle = FormBorderStyle.Sizable;
                WindowState = previousWindowState;
                if (previousWindowState == FormWindowState.Normal)
                {
                    Bounds = previousBounds;
                }
                isFullScreen = false;
            }
        }

        private void ConfigureLayout()
        {
            Text = "QLTN System - Home";
            this.MinimumSize = DefaultMinimumSize;
            this.Size = DefaultMinimumSize; // Default to 1024x576
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            // WindowState = FormWindowState.Normal; // Do not maximize by default

            sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 220,
                BackColor = Color.White,
                MinimumSize = new Size(180, 0)
            };

            sidebarContent = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.White,
                Padding = new Padding(16, 24, 16, 24)
            };
            sidebarContent.SizeChanged += (_, __) => UpdateSidebarItemWidths();
            sidebar.Controls.Add(sidebarContent);

            if (File.Exists(logoPath))
            {
                Panel logoContainer = new Panel
                {
                    BackColor = Color.White,
                    Height = 120,
                    Width = GetSidebarItemWidth(),
                    Margin = new Padding(0, 0, 0, 20),
                    Tag = "LogoContainer"
                };
                PictureBox logo = new PictureBox
                {
                    Image = Image.FromFile(logoPath),
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Dock = DockStyle.Fill,
                    BackColor = Color.White
                };
                logoContainer.Controls.Add(logo);
                sidebarContent.Controls.Add(logoContainer);
            }

            mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(244, 246, 250),
                AutoScroll = false,
                Padding = new Padding(16, 0, 16, 16)
            };

            header = new HouseContextHeader
            {
                Dock = DockStyle.Top,
                AllowAllOption = true,
                ShowRoomStatistics = true,
                Height = 60
            };

            Controls.Add(mainPanel);
            Controls.Add(header);
            Controls.Add(sidebar);
            UpdateSidebarItemWidths();

            AuthNavigationManager.Initialize(mainPanel);

            LoadDefaultContent();

            AddSidebarButton("Trang chủ", (s, e) => AuthNavigationManager.LoadWinForm<MainDashboardForm>());
            AddSidebarButton("Nhà Và Phòng", (s, e) => AuthNavigationManager.LoadWinForm<FormHouseManagement>());
            AddSidebarButton("Khách Thuêª", (s, e) => LoadFormTenant());
            AddSidebarButton("Vân tay", (s, e) => AuthNavigationManager.LoadWinForm<FormFingerprint>());
            AddSidebarButton("Hợp đồng", (s, e) => AuthNavigationManager.LoadWinForm<FormContract>());
            AddSidebarButton("Phương tiện", (s, e) => AuthNavigationManager.LoadWinForm<MainVehiclesForm>());
            AddSidebarButton("Tài chính", (s, e) => AuthNavigationManager.LoadWinForm<MainFinanceForm>());
            AddSidebarButton("Thanh toán", (s, e) => AuthNavigationManager.LoadWinForm<FormPayment>());
            AddSidebarButton("Báo cáo thống kêª", (s, e) => AuthNavigationManager.LoadWinForm<MainReportsForm>());
            AddSidebarButton("Quản lí sự cố»‘", (s, e) => AuthNavigationManager.LoadWinForm<MainIssueManagementForm>());
            AddSidebarButton("Tài khoản", (s, e) => AuthNavigationManager.LoadWinForm<MainAccountForm>());
            AddSidebarButton("Đăng xuất", (s, e) => ApplicationManager.Logout());

            Resize += FormMainSystem_Resize;
        }

        private void FormMainSystem_Resize(object sender, EventArgs e)
        {
            if (Width < 1200)
            {
                sidebar.Width = 180;
            }
            else if (Width < 1600)
            {
                sidebar.Width = 200;
            }
            else
            {
                sidebar.Width = 220;
            }

            UpdateSidebarItemWidths();
        }

        private Panel AddSidebarButton(string text, EventHandler onClick)
        {
            Panel container = new Panel
            {
                Width = GetSidebarItemWidth(),
                Height = 48,
                BackColor = Color.White,
                Cursor = Cursors.Hand,
                Margin = new Padding(0),
                Padding = new Padding(12, 0, 12, 0)
            };
            container.Margin = new Padding(0, 0, 0, 10);

            Label lblText = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(30, 41, 59),
                BackColor = Color.White,
                Padding = new Padding(4, 0, 0, 0),
                AutoEllipsis = true
            };

            container.MouseEnter += (_, __) =>
            {
                container.BackColor = Color.FromArgb(240, 247, 255);
                lblText.ForeColor = Color.FromArgb(37, 99, 235);
            };

            container.MouseLeave += (_, __) =>
            {
                container.BackColor = Color.White;
                lblText.ForeColor = Color.FromArgb(30, 41, 59);
            };

            void HandleMouseInteraction(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left)
                {
                    return;
                }

                onClick(sender, EventArgs.Empty);
            }

            container.MouseUp += HandleMouseInteraction;
            lblText.MouseUp += HandleMouseInteraction;

            container.Controls.Add(lblText);
            sidebarContent.Controls.Add(container);
            UpdateSidebarItemWidths();

            return container;
        }

        private void ShowFeatureInDevelopmentMessage(string featureName)
        {
            if (string.IsNullOrWhiteSpace(featureName))
            {
                featureName = "Ch?c n?ng n�y";
            }

            MessageBox.Show(
                $"{featureName} đang được phát triển, vui lòng quay lại sau.",
                "QLTN",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void LoadDefaultContent()

        {

            AuthNavigationManager.LoadWinForm<MainDashboardForm>();

        }



        private void ShowMessage(string message)
        {
            if (mainPanel == null || mainPanel.IsDisposed)
            {
                return;
            }

            mainPanel.Controls.Clear();
            Label lbl = new Label
            {
                Dock = DockStyle.Fill,
                Text = message,
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(244, 246, 250)
            };
            mainPanel.Controls.Add(lbl);
        }

        private void LoadFormTenant()
        {
            if (mainPanel == null || mainPanel.IsDisposed)
            {
                return;
            }

            FormTenant form = new FormTenant
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };

            mainPanel.Controls.Clear();
            mainPanel.Controls.Add(form);
            form.Show();
        }

        public void LoadFormIntoMainPanel(Form form)
        {
            if (form == null)
            {
                return;
            }

            mainPanel.Controls.Clear();
            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            form.Dock = DockStyle.Fill;
            mainPanel.Controls.Add(form);
            form.Show();
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(6F, 13F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1024, 576);
            Name = "FormMainSystem";
            Text = "QLTN System";
            ResumeLayout(false);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            contractMonitor.Dispose();
            HouseSelectionManager.Reset();
        }

        private int GetSidebarItemWidth()
        {
            if (sidebarContent == null)
            {
                return sidebar?.Width ?? 200;
            }

            return Math.Max(180, sidebarContent.ClientSize.Width - sidebarContent.Padding.Horizontal);
        }

        private void UpdateSidebarItemWidths()
        {
            if (sidebarContent == null)
            {
                return;
            }

            int targetWidth = GetSidebarItemWidth();

            foreach (Control control in sidebarContent.Controls)
            {
                if (control is Panel panel)
                {
                    panel.Width = targetWidth;
                }
            }
        }
    }
}


