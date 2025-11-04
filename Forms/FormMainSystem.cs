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
        private Panel mainPanel;
        private HouseContextHeader header;
        private bool isFullScreen = false;
        private FormWindowState previousWindowState;
        private Rectangle previousBounds;

        public FormMainSystem()
        {
            InitializeComponent();
            ConfigureLayout();
            LoadPlaceholderContent();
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
                Width = 270,
                BackColor = Color.White,
                MinimumSize = new Size(200, 0)
            };

            if (File.Exists(logoPath))
            {
                PictureBox logo = new PictureBox
                {
                    Image = Image.FromFile(logoPath),
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Dock = DockStyle.Top,
                    Height = 110,
                    BackColor = Color.White
                };
                sidebar.Controls.Add(logo);
            }

            mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                AutoScroll = true,
                Padding = new Padding(0, 0, 0, 10)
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

            AuthNavigationManager.Initialize(mainPanel);

            AddSidebarButton("\uf015", "Home", (s, e) => ShowMessage("Home"));
            AddSidebarButton("\uf52b", "Houses & Rooms", (s, e) => AuthNavigationManager.LoadWinForm<FormHouseManagement>());
            AddSidebarButton("\uf0c0", "Tenants", (s, e) => LoadFormTenant());
            AddSidebarButton("\uf15c", "Contracts", (s, e) => AuthNavigationManager.LoadWinForm<FormContract>());
            AddSidebarButton("\uf207", "Vehicles", (s, e) => ShowMessage("Feature coming soon"));
            AddSidebarButton("\uf555", "Finance", (s, e) => AuthNavigationManager.LoadWinForm<MainFinanceForm>());
            AddSidebarButton("\uf53a", "Payments", (s, e) => AuthNavigationManager.LoadWinForm<FormPayment>());
            AddSidebarButton("\uf201", "Reports & Stats", (s, e) => ShowMessage("Reports & statistics"));
            AddSidebarButton("\uf071", "Incident Management", (s, e) => ShowMessage("Incident management"));
            AddSidebarButton("\uf007", "Account", (s, e) => ShowMessage("Account information"));
            AddSidebarButton("\uf2f5", "Sign Out", (s, e) => ApplicationManager.Logout());

            Resize += FormMainSystem_Resize;
        }

        private void FormMainSystem_Resize(object sender, EventArgs e)
        {
            if (Width < 1200)
            {
                sidebar.Width = 200;
            }
            else if (Width < 1600)
            {
                sidebar.Width = 250;
            }
            else
            {
                sidebar.Width = 270;
            }
        }

        private Panel AddSidebarButton(string icon, string text, EventHandler onClick)
        {
            Panel container = new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = Color.White,
                Cursor = Cursors.Hand,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            Label lblIcon = new Label
            {
                Text = icon,
                Font = new Font("Font Awesome 6 Free Solid", 16, FontStyle.Regular),
                Dock = DockStyle.Left,
                Width = 46,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(71, 85, 105),
                BackColor = Color.White
            };

            Label lblText = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(30, 41, 59),
                BackColor = Color.White,
                Padding = new Padding(8, 0, 0, 0)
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

            container.Click += onClick;
            lblIcon.Click += onClick;
            lblText.Click += onClick;

            container.Controls.Add(lblText);
            container.Controls.Add(lblIcon);
            sidebar.Controls.Add(container);
            sidebar.Controls.SetChildIndex(container, 0);

            return container;
        }

        private void LoadPlaceholderContent()
        {
            ShowMessage("Tenants - WPF control will be integrated later");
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
                BackColor = Color.White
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
    }
}
