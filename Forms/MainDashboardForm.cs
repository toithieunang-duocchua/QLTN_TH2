using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using QLTN.Controls;
using QLTN.Database;
using QLTN.Models;
using QLTN.Services;
using QLTN.Utilities;

namespace QLTN.Forms
{
    /// <summary>
    /// Trang chủ dashboard: hiển thị tổng quan nhà/phòng và thanh toán mới nhất.
    /// </summary>
    public sealed class MainDashboardForm : ThemedForm
    {
        private readonly HouseService houseService = new HouseService();
        private readonly RoomService roomService = new RoomService();
        private readonly TenantService tenantService = new TenantService();

        private Panel surfacePanel;
        private FlowLayoutPanel summaryPanel;
        private FlowLayoutPanel alertPanel;
        private FlowLayoutPanel notificationPanel;
        private FlowLayoutPanel housePerformancePanel;
        private DataGridView paymentsGrid;
        private Label emptyPaymentsLabel;
        private Label lastRefreshLabel;
        private ComboBox cboMonthFilter;
        private ComboBox cboStatusFilter;
        private TextBox txtSearch;

        private Label totalHouseValueLabel;
        private Label totalHouseHintLabel;
        private Label totalRoomValueLabel;
        private Label totalRoomHintLabel;
        private Label occupancyValueLabel;
        private Label occupancyHintLabel;
        private Label revenueValueLabel;
        private Label revenueHintLabel;

        private Label notificationEmptyLabel;

        private readonly List<PaymentRow> allPayments = new List<PaymentRow>();
        private TableLayoutPanel contentLayout;
        private Control paymentsPanelHost;
        private Control insightsPanelHost;
        private TableLayoutPanel dashboardLayout;

        public MainDashboardForm()
        {
            InitializeComponent();
            BuildLayout();
            Load += (_, __) => RefreshDashboard();
            Resize += (_, __) => UpdateContentLayout();
        }
        private void BuildLayout()
        {
            Text = "Trang chủ";

            surfacePanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(244, 246, 250),
                AutoScroll = true,
                AutoScrollMargin = new Size(0, 24)
            };
            Controls.Add(surfacePanel);

            dashboardLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(28),
                BackColor = Color.Transparent,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, SystemInformation.VerticalScrollBarWidth, 0)
            };
            dashboardLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            dashboardLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            dashboardLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            dashboardLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            surfacePanel.Controls.Add(dashboardLayout);
            surfacePanel.Resize += (_, __) => UpdateDashboardLayoutWidth();
            UpdateDashboardLayoutWidth();

            Panel header = BuildHeaderPanel();
            dashboardLayout.Controls.Add(header, 0, 0);

            summaryPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 18, 0, 8),
                Padding = new Padding(0),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            dashboardLayout.Controls.Add(summaryPanel, 0, 1);

            summaryPanel.Controls.Add(CreateSummaryCard("Nhà đang quản lý", out totalHouseValueLabel, out totalHouseHintLabel, Color.FromArgb(14, 165, 233)));
            summaryPanel.Controls.Add(CreateSummaryCard("Tổng số phòng", out totalRoomValueLabel, out totalRoomHintLabel, Color.FromArgb(16, 185, 129)));
            summaryPanel.Controls.Add(CreateSummaryCard("Tỉ lệ lấp đầy", out occupancyValueLabel, out occupancyHintLabel, Color.FromArgb(249, 115, 22)));
            summaryPanel.Controls.Add(CreateSummaryCard("Doanh thu tháng", out revenueValueLabel, out revenueHintLabel, Color.FromArgb(236, 72, 153)));
            ResponsiveLayoutHelper.AttachFlowLayoutResizer(
                summaryPanel,
                () => Math.Max(360, surfacePanel.ClientSize.Width - 56));

            Control filterPanel = BuildFilterPanel();
            dashboardLayout.Controls.Add(filterPanel, 0, 2);

            TableLayoutPanel content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 12, 0, 12)
            };
            contentLayout = content;
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66F));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            dashboardLayout.Controls.Add(content, 0, 3);

            paymentsPanelHost = BuildPaymentsPanel();
            insightsPanelHost = BuildInsightPanel();
            content.Controls.Add(paymentsPanelHost, 0, 0);
            content.Controls.Add(insightsPanelHost, 1, 0);


            UpdateContentLayout();
        }

        private Panel BuildHeaderPanel()
        {
            Panel panel = new Panel { Dock = DockStyle.Fill, Height = 78 };

            Label title = new Label
            {
                Text = "Trang chủ",
                Font = new Font("Segoe UI Semibold", 28F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true
            };
            panel.Controls.Add(title);

            lastRefreshLabel = new Label
            {
                Text = "Cập nhật lần cuối: --",
                Font = new Font("Segoe UI", 11F),
                ForeColor = SecondaryTextColor,
                AutoSize = true,
                Location = new Point(0, 48)
            };
            panel.Controls.Add(lastRefreshLabel);

            FlowLayoutPanel actions = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(panel.Width - 380, 12)
            };
            panel.Controls.Add(actions);
            panel.Resize += (_, __) => actions.Location = new Point(panel.Width - actions.Width - 4, 12);

            Button btnAnnouncement = CreatePrimaryButton("Tạo thông báo phí");
            btnAnnouncement.Click += (_, __) => AuthNavigationManager.LoadWinForm<FormPayment>();
            actions.Controls.Add(btnAnnouncement);

            Button btnRefresh = CreateSecondaryButton("Làm mới");
            btnRefresh.Click += (_, __) => RefreshDashboard();
            actions.Controls.Add(btnRefresh);

            return panel;
        }

        private void UpdateContentLayout()
        {
            if (contentLayout == null || paymentsPanelHost == null || insightsPanelHost == null)
            {
                return;
            }

            bool useSingleColumn = ClientSize.Width <= 1180;

            contentLayout.SuspendLayout();
            contentLayout.Controls.Remove(paymentsPanelHost);
            contentLayout.Controls.Remove(insightsPanelHost);
            contentLayout.ColumnStyles.Clear();
            contentLayout.RowStyles.Clear();

            if (useSingleColumn)
            {
                contentLayout.ColumnCount = 1;
                contentLayout.RowCount = 2;
                contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
                contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));

                contentLayout.Controls.Add(paymentsPanelHost, 0, 0);
                contentLayout.Controls.Add(insightsPanelHost, 0, 1);

                paymentsPanelHost.Margin = new Padding(0, 0, 0, 8);
                insightsPanelHost.Margin = new Padding(0, 16, 0, 0);
            }
            else
            {
                contentLayout.ColumnCount = 2;
                contentLayout.RowCount = 1;
                contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66F));
                contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
                contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

                contentLayout.Controls.Add(paymentsPanelHost, 0, 0);
                contentLayout.Controls.Add(insightsPanelHost, 1, 0);

                paymentsPanelHost.Margin = new Padding(0);
                insightsPanelHost.Margin = new Padding(18, 0, 0, 0);
            }

            contentLayout.ResumeLayout();
        }

        private void UpdateDashboardLayoutWidth()
        {
            if (dashboardLayout == null || surfacePanel == null)
            {
                return;
            }

            int scrollbarWidth = surfacePanel.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0;
            int maxWidth = Math.Max(0, surfacePanel.ClientSize.Width - scrollbarWidth);
            int targetWidth = maxWidth > 0 ? maxWidth : 640;
            dashboardLayout.MaximumSize = new Size(targetWidth, 0);
        }

        private Control BuildFilterPanel()
        {
            Panel container = CreateDashboardCard();
            container.Dock = DockStyle.Fill;
            container.Padding = new Padding(20, 14, 20, 10);

            FlowLayoutPanel filters = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            container.Controls.Add(filters);

            cboMonthFilter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 220,
                Font = new Font("Segoe UI", 10F),
                Margin = new Padding(0, 0, 18, 10)
            };
            filters.Controls.Add(CreateLabeledControl("Kỳ dữ liệu", cboMonthFilter));

            cboStatusFilter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 200,
                Font = new Font("Segoe UI", 10F),
                Margin = new Padding(0, 0, 18, 10)
            };
            cboStatusFilter.SelectedIndexChanged += (_, __) => ApplyPaymentFilters();
            filters.Controls.Add(CreateLabeledControl("Trạng thái", cboStatusFilter));

            txtSearch = new TextBox
            {
                Width = 240,
                Font = new Font("Segoe UI", 10F),
                Margin = new Padding(0, 0, 18, 10)
            };
            txtSearch.TextChanged += (_, __) => ApplyPaymentFilters();
            filters.Controls.Add(CreateLabeledControl("Tìm phòng / khách thuê", txtSearch));

            Button btnExport = CreateSecondaryButton("Xuất danh sách");
            btnExport.Margin = new Padding(0, 20, 0, 0);
            btnExport.Click += (_, __) => ExportPayments();
            filters.Controls.Add(btnExport);

            return container;
        }
        private Panel BuildPaymentsPanel()
        {
            Panel panel = CreateDashboardCard();
            panel.Dock = DockStyle.Fill;

            Label heading = new Label
            {
                Text = "Thanh toán gần nhất",
                Font = new Font("Segoe UI Semibold", 16F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                Dock = DockStyle.Top,
                Margin = new Padding(0, 0, 0, 12)
            };
            panel.Controls.Add(heading);

            Panel gridHost = new Panel
            {
                Dock = DockStyle.Fill
            };
            panel.Controls.Add(gridHost);

            paymentsGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                ForeColor = Color.FromArgb(33, 37, 41),
                BorderStyle = BorderStyle.None,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                Location = new Point(0, 48),
                GridColor = Color.FromArgb(231, 235, 240)
            };
            paymentsGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            paymentsGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            paymentsGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            paymentsGrid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            paymentsGrid.EnableHeadersVisualStyles = false;
            paymentsGrid.RowHeadersVisible = false;
            paymentsGrid.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            paymentsGrid.DefaultCellStyle.ForeColor = Color.FromArgb(31, 41, 55);
            paymentsGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(226, 232, 240);
            paymentsGrid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 41, 59);
            paymentsGrid.DefaultCellStyle.Padding = new Padding(8, 10, 8, 10);
            paymentsGrid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            paymentsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            paymentsGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            paymentsGrid.AllowUserToResizeColumns = false;
            paymentsGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            
            // Cột cố định
            paymentsGrid.Columns.Add(CreateTextColumn("colPeriod", "Tháng", nameof(PaymentRow.PeriodDisplay), 100, maxWidth: 120));
            paymentsGrid.Columns.Add(CreateTextColumn("colRoom", "Phòng", nameof(PaymentRow.RoomId), 100, maxWidth: 130));
            paymentsGrid.Columns.Add(CreateTextColumn("colTenant", "Người thuê", nameof(PaymentRow.TenantName), 180, true, 200, 300));
            paymentsGrid.Columns.Add(CreateTextColumn("colAmount", "Số tiền", nameof(PaymentRow.AmountDisplay), 140, maxWidth: 160));
            paymentsGrid.Columns.Add(CreateTextColumn("colDueDate", "Hạn thanh toán", nameof(PaymentRow.DueDateDisplay), 160, maxWidth: 200));
            paymentsGrid.Columns.Add(CreateTextColumn("colStatus", "Trạng thái", nameof(PaymentRow.StatusDisplay), 150, maxWidth: 180));
            gridHost.Controls.Add(paymentsGrid);

            emptyPaymentsLabel = new Label
            {
                Text = "Chưa có giao dịch nào cho kỳ dữ liệu được chọn.",
                ForeColor = SecondaryTextColor,
                Font = new Font("Segoe UI", 11F),
                AutoSize = true,
                Visible = false,
                Location = new Point(0, 74)
            };
            gridHost.Controls.Add(emptyPaymentsLabel);

            return panel;
        }

        private Panel BuildInsightPanel()
        {
            Panel panel = CreateDashboardCard();
            panel.Dock = DockStyle.Fill;
            panel.Padding = new Padding(20, 16, 20, 18);

            TableLayoutPanel stack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 6,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0)
            };
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            panel.Controls.Add(stack);

            Label alertTitle = new Label
            {
                Text = "Cảnh báo nhanh",
                Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true
            };
            stack.Controls.Add(alertTitle, 0, 0);

            alertPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 16, 0, 8)
            };
            stack.Controls.Add(alertPanel, 0, 1);

            Label notificationTitle = new Label
            {
                Text = "Thông báo gần đây",
                Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                Margin = new Padding(0, 12, 0, 0)
            };
            stack.Controls.Add(notificationTitle, 0, 2);

            Panel notificationHost = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 6, 0, 12)
            };
            stack.Controls.Add(notificationHost, 0, 3);

            notificationPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0),
                Padding = new Padding(0, 4, 0, 0)
            };
            notificationHost.Controls.Add(notificationPanel);

            notificationEmptyLabel = new Label
            {
                Text = "Chưa có thông báo nào.",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 9.5F),
                AutoSize = true,
                Margin = new Padding(0, 4, 0, 8)
            };
            notificationHost.Controls.Add(notificationEmptyLabel);
            notificationPanel.BringToFront();

            Label houseTitle = new Label
            {
                Text = "Hiệu suất từng nhà",
                Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                Margin = new Padding(0, 8, 0, 0)
            };
            stack.Controls.Add(houseTitle, 0, 4);

            housePerformancePanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 12, 4, 0)
            };
            housePerformancePanel.SizeChanged += (_, __) => SyncHousePerformanceCardWidths();
            stack.Controls.Add(housePerformancePanel, 0, 5);

            return panel;
        }

        private Control CreateLabeledControl(string labelText, Control input)
        {
            Panel container = new Panel { Width = input.Width, Height = 64, Margin = input.Margin };
            Label label = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI Semibold", 9F),
                ForeColor = SecondaryTextColor,
                AutoSize = true
            };
            container.Controls.Add(label);
            input.Location = new Point(0, label.Bottom + 4);
            container.Controls.Add(input);
            return container;
        }

        private Button CreatePrimaryButton(string text)
        {
            Button button = new Button
            {
                Text = text,
                Width = 190,
                Height = 44,
                Margin = new Padding(0, 0, 12, 0),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                BackColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 99, 235);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(29, 78, 216);
            return button;
        }

        private Button CreateSecondaryButton(string text)
        {
            Button button = new Button
            {
                Text = text,
                Width = 170,
                Height = 44,
                Margin = new Padding(0),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(30, 41, 59),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(248, 250, 252);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(226, 232, 240);
            return button;
        }
        private Panel CreateSummaryCard(string title, out Label valueLabel, out Label hintLabel, Color accentColor)
        {
            Panel card = new Panel
            {
                Width = 260,
                Height = 150,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 16, 16),
                Padding = new Padding(20, 16, 20, 14)
            };
            card.Paint += (_, e) =>
            {
                using Pen borderPen = new Pen(Color.FromArgb(226, 232, 240));
                e.Graphics.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
            };

            Label lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI Semibold", 11F),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                Location = new Point(0, 0),
                BackColor = Color.Transparent
            };
            card.Controls.Add(lblTitle);

            valueLabel = new Label
            {
                Text = "0",
                Font = new Font("Segoe UI Semibold", 30F, FontStyle.Bold),
                ForeColor = accentColor,
                AutoSize = true,
                Location = new Point(0, lblTitle.Bottom + 6),
                BackColor = Color.Transparent
            };
            card.Controls.Add(valueLabel);
            Label capturedValueLabel = valueLabel;

            hintLabel = new Label
            {
                Text = "--",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true,
                Location = new Point(0, valueLabel.Bottom + 4),
                BackColor = Color.Transparent
            };
            card.Controls.Add(hintLabel);
            Label capturedHintLabel = hintLabel;

            void LayoutContent()
            {
                int contentWidth = Math.Max(40, card.Width - card.Padding.Horizontal);
                lblTitle.MaximumSize = new Size(contentWidth, 0);
                capturedValueLabel.MaximumSize = new Size(contentWidth, 0);
                capturedHintLabel.MaximumSize = new Size(contentWidth, 0);

                capturedValueLabel.Location = new Point(0, lblTitle.Bottom + 6);
                capturedHintLabel.Location = new Point(0, capturedValueLabel.Bottom + 4);

                int desiredHeight = Math.Max(150, capturedHintLabel.Bottom + 16);
                if (desiredHeight != card.Height)
                {
                    card.Height = desiredHeight;
                }
            }

            LayoutContent();
            card.Resize += (_, __) => LayoutContent();
            lblTitle.SizeChanged += (_, __) => LayoutContent();
            valueLabel.SizeChanged += (_, __) => LayoutContent();
            hintLabel.SizeChanged += (_, __) => LayoutContent();

            return card;
        }

        private Panel CreateDashboardCard()
        {
            Panel card = new Panel
            {
                BackColor = Color.White,
                Padding = new Padding(24, 20, 24, 24),
                Margin = new Padding(0)
            };
            card.Paint += (_, e) =>
            {
                using Pen borderPen = new Pen(Color.FromArgb(228, 233, 242));
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
            };
            return card;
        }

        private Control CreateAlertBadge(string title, int value, Color accentColor)
        {
            Panel badge = new Panel
            {
                Width = 200,
                Height = 96,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 16, 12),
                Padding = new Padding(16, 12, 16, 12)
            };
            badge.Paint += (_, e) =>
            {
                using Pen borderPen = new Pen(Color.FromArgb(228, 233, 242));
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.DrawRectangle(borderPen, 0, 0, badge.Width - 1, badge.Height - 1);
            };

            Panel accent = new Panel
            {
                BackColor = accentColor,
                Dock = DockStyle.Left,
                Width = 3
            };
            badge.Controls.Add(accent);

            Panel content = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(12, 0, 0, 0)
            };
            badge.Controls.Add(content);

            Label valueLabel = new Label
            {
                Text = value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")),
                Font = new Font("Segoe UI Semibold", 22F, FontStyle.Bold),
                ForeColor = accentColor,
                AutoSize = true,
                Dock = DockStyle.Top
            };
            content.Controls.Add(valueLabel);

            Label titleLabel = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true,
                Dock = DockStyle.Top,
                Padding = new Padding(0, 4, 0, 0)
            };
            content.Controls.Add(titleLabel);

            content.Controls.SetChildIndex(valueLabel, 1);

            return badge;
        }

        private void RefreshDashboard()
        {
            Cursor = Cursors.WaitCursor;

            try
            {
                LoadFiltersIfNeeded();
                LoadDashboardData();
                lastRefreshLabel.Text = $"Cập nhật lần cuối: {DateTime.Now:HH:mm dd/MM/yyyy}";
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Dashboard] Critical error: {ex}");
                lastRefreshLabel.Text = $"Không thể tải dữ liệu: {ex.Message}";
                MessageBox.Show(
                    $"Không thể tải dữ liệu dashboard.{Environment.NewLine}{ex.Message}",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void LoadFiltersIfNeeded()
        {
            if (cboMonthFilter.Items.Count > 0)
            {
                return;
            }

            CultureInfo vi = CultureInfo.GetCultureInfo("vi-VN");
            for (int i = 0; i < 6; i++)
            {
                DateTime month = DateTime.Today.AddMonths(-i);
                string text = vi.TextInfo.ToTitleCase(month.ToString("MMMM yyyy", vi));
                cboMonthFilter.Items.Add(new ComboItem<string>(text, month.ToString("yyyy-MM")));
            }

            if (cboMonthFilter.Items.Count > 0)
            {
                cboMonthFilter.SelectedIndex = 0;
            }

            cboStatusFilter.Items.Add(new ComboItem<PaymentStatus?>("Tất cả trạng thái", null));
            cboStatusFilter.Items.Add(new ComboItem<PaymentStatus?>("Đã thanh toán", PaymentStatus.Completed));
            cboStatusFilter.Items.Add(new ComboItem<PaymentStatus?>("Chờ thanh toán", PaymentStatus.Pending));
            cboStatusFilter.Items.Add(new ComboItem<PaymentStatus?>("Đang xử lý", PaymentStatus.Processing));
            cboStatusFilter.Items.Add(new ComboItem<PaymentStatus?>("Lỗi", PaymentStatus.Failed));
            cboStatusFilter.Items.Add(new ComboItem<PaymentStatus?>("Đã hủy", PaymentStatus.Cancelled));
            cboStatusFilter.Items.Add(new ComboItem<PaymentStatus?>("Hết hạn", PaymentStatus.Expired));
            cboStatusFilter.SelectedIndex = 0;

            cboMonthFilter.SelectedIndexChanged += (_, __) => RefreshDashboard();
        }

        private void LoadDashboardData()
        {
            string period = GetSelectedPeriod();

            IReadOnlyList<House> houses = houseService.GetAllHouses();

            List<Room> rooms = new List<Room>();
            List<HouseSnapshot> snapshots = new List<HouseSnapshot>();
            foreach (House house in houses)
            {
                IReadOnlyList<Room> houseRooms = roomService.GetRoomsByHouse(house.Id);
                rooms.AddRange(houseRooms);
                snapshots.Add(new HouseSnapshot(house, houseRooms));
            }

            IReadOnlyList<Tenant> tenants = tenantService.GetTenantSummaries();
            IReadOnlyList<PaymentRow> payments = FetchPayments(period);
            IReadOnlyList<DashboardNotification> notifications = FetchDashboardNotifications();

            allPayments.Clear();
            allPayments.AddRange(payments);

            DashboardSummary summary = BuildSummary(houses, rooms, tenants, payments);
            UpdateSummaryCards(summary);
            UpdateAlertBadges(summary);
            UpdateNotificationFeed(notifications);
            UpdateHousePerformance(snapshots);
            ApplyPaymentFilters();
        }
        private void ApplyPaymentFilters()
        {
            IEnumerable<PaymentRow> filtered = allPayments;

            if (cboStatusFilter.SelectedItem is ComboItem<PaymentStatus?> statusItem && statusItem.Value.HasValue)
            {
                filtered = filtered.Where(p => p.Status == statusItem.Value.Value);
            }

            string keyword = txtSearch.Text?.Trim();
            if (!string.IsNullOrEmpty(keyword))
            {
                filtered = filtered.Where(p =>
                    (!string.IsNullOrWhiteSpace(p.RoomId) && p.RoomId.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (!string.IsNullOrWhiteSpace(p.TenantName) && p.TenantName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0));
            }

            BindPayments(filtered);
        }

        private void BindPayments(IEnumerable<PaymentRow> rows)
        {
            List<PaymentRow> materialized = rows.ToList();
            if (materialized.Count == 0)
            {
                paymentsGrid.DataSource = null;
                emptyPaymentsLabel.Visible = true;
                return;
            }

            emptyPaymentsLabel.Visible = false;
            paymentsGrid.DataSource = materialized;
            if (paymentsGrid.Rows.Count > 0)
            {
                paymentsGrid.ClearSelection();
            }
        }

        private DashboardSummary BuildSummary(
            IReadOnlyCollection<House> houses,
            IReadOnlyCollection<Room> rooms,
            IReadOnlyCollection<Tenant> tenants,
            IReadOnlyCollection<PaymentRow> payments)
        {
            return new DashboardSummary
            {
                TotalHouses = houses.Count,
                TotalRooms = rooms.Count,
                OccupiedRooms = rooms.Count(r => r.Status == RoomStatus.Occupied),
                VacantRooms = rooms.Count(r => r.Status == RoomStatus.Vacant),
                MonthlyRevenue = payments.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount),
                TenantCount = tenants.Count,
                ActiveContracts = tenants.Count(t => string.Equals(t.ContractStatus, "Dang hieu luc", StringComparison.OrdinalIgnoreCase)),
                ContractsEndingSoon = tenants.Count(t => t.ContractEnd.HasValue && t.ContractEnd.Value.Date >= DateTime.Today && t.ContractEnd.Value.Date <= DateTime.Today.AddDays(30)),
                PendingPayments = payments.Count(p => p.Status == PaymentStatus.Pending || p.Status == PaymentStatus.Processing),
                OverduePayments = payments.Count(p => p.Status != PaymentStatus.Completed && p.DueDate.Date < DateTime.Today)
            };
        }

        private void UpdateSummaryCards(DashboardSummary summary)
        {
            CultureInfo vi = CultureInfo.GetCultureInfo("vi-VN");
            totalHouseValueLabel.Text = summary.TotalHouses.ToString("N0", vi);
            totalHouseHintLabel.Text = $"{summary.ActiveContracts} hợp đồng đang hiệu lực";

            totalRoomValueLabel.Text = summary.TotalRooms.ToString("N0", vi);
            totalRoomHintLabel.Text = $"{summary.VacantRooms} phòng trống - {summary.TenantCount} người thuê";

            double rate = summary.TotalRooms == 0 ? 0 : summary.OccupiedRooms * 100d / summary.TotalRooms;
            occupancyValueLabel.Text = $"{rate:0}%";
            occupancyHintLabel.Text = $"{summary.OccupiedRooms} phòng đã có khách";

            revenueValueLabel.Text = summary.MonthlyRevenue >= 1_000_000m
                ? $"{summary.MonthlyRevenue / 1_000_000m:0.#} triệu"
                : $"{summary.MonthlyRevenue:N0} VNĐ";
            revenueHintLabel.Text = $"Còn {summary.PendingPayments} hóa đơn chờ thanh toán";
        }

        private void UpdateAlertBadges(DashboardSummary summary)
        {
            alertPanel.SuspendLayout();
            alertPanel.Controls.Clear();
            alertPanel.Controls.Add(CreateAlertBadge("Phòng trống", summary.VacantRooms, Color.FromArgb(59, 130, 246)));
            alertPanel.Controls.Add(CreateAlertBadge("Hóa đơn quá hạn", summary.OverduePayments, Color.FromArgb(239, 68, 68)));
            alertPanel.Controls.Add(CreateAlertBadge("Hợp đồng sắp hết hạn", summary.ContractsEndingSoon, Color.FromArgb(250, 204, 21)));
            alertPanel.ResumeLayout();
        }

        private void UpdateNotificationFeed(IReadOnlyList<DashboardNotification> notifications)
        {
            if (notificationPanel == null || notificationEmptyLabel == null)
            {
                return;
            }

            notificationPanel.SuspendLayout();
            notificationPanel.Controls.Clear();

            if (notifications == null || notifications.Count == 0)
            {
                notificationPanel.Visible = false;
                notificationEmptyLabel.Visible = true;
                notificationPanel.ResumeLayout();
                return;
            }

            notificationPanel.Visible = true;
            notificationEmptyLabel.Visible = false;

            foreach (DashboardNotification notification in notifications)
            {
                notificationPanel.Controls.Add(CreateNotificationCard(notification));
            }

            notificationPanel.ResumeLayout();
        }

        private Control CreateNotificationCard(DashboardNotification notification)
        {
            Color accent = GetNotificationAccent(notification.Priority);

            Panel card = new Panel
            {
                Width = 360,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 0, 10),
                Padding = new Padding(16, 10, 16, 12)
            };
            card.Paint += (_, e) =>
            {
                using Pen borderPen = new Pen(Color.FromArgb(229, 231, 235));
                e.Graphics.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
            };

            Panel accentBar = new Panel
            {
                BackColor = accent,
                Width = 4,
                Dock = DockStyle.Left
            };
            card.Controls.Add(accentBar);

            Label lblTitle = new Label
            {
                Text = notification.Title,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                Location = new Point(10, 4)
            };
            card.Controls.Add(lblTitle);

            Label lblMessage = new Label
            {
                Text = notification.Message,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true,
                MaximumSize = new Size(card.Width - 40, 0),
                Location = new Point(10, 26)
            };
            card.Controls.Add(lblMessage);

            Label lblMeta = new Label
            {
                Text = $"{notification.Category} - {(string.IsNullOrWhiteSpace(notification.Status) ? "Chưa gửi" : notification.Status)} - {FormatRelativeTime(notification.CreatedAt)}",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Italic),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                Location = new Point(10, lblMessage.Bottom + 6)
            };
            card.Controls.Add(lblMeta);

            return card;
        }

        private void UpdateHousePerformance(IEnumerable<HouseSnapshot> snapshots)
        {
            if (housePerformancePanel == null)
            {
                return;
            }

            housePerformancePanel.SuspendLayout();
            housePerformancePanel.Controls.Clear();

            foreach (HouseSnapshot snapshot in snapshots.OrderByDescending(s => s.OccupancyRate).Take(6))
            {
                Panel card = new Panel
                {
                    Width = Math.Max(260, housePerformancePanel.ClientSize.Width - housePerformancePanel.Padding.Horizontal),
                    BackColor = Color.White,
                    Margin = new Padding(0, 0, 0, 12),
                    Padding = new Padding(16, 12, 16, 12),
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink
                };
                card.Paint += (_, e) =>
                {
                    using Pen borderPen = new Pen(Color.FromArgb(229, 231, 235));
                    e.Graphics.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
                };

                TableLayoutPanel infoLayout = new TableLayoutPanel
                {
                    ColumnCount = 2,
                    RowCount = 2,
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Margin = new Padding(0)
                };
                infoLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                infoLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                infoLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                infoLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

                Label name = new Label
                {
                    Text = snapshot.HouseName,
                    Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(30, 41, 59),
                    AutoSize = true
                };

                Label stats = new Label
                {
                    Text = $"{snapshot.OccupiedRooms}/{snapshot.TotalRooms} phòng đã thuê",
                    Font = new Font("Segoe UI", 10F),
                    ForeColor = Color.FromArgb(100, 116, 139),
                    AutoSize = true
                };

                Label rateLabel = new Label
                {
                    Text = $"{snapshot.OccupancyRate:0}% đầy",
                    Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(16, 185, 129),
                    AutoSize = true,
                    Anchor = AnchorStyles.Top | AnchorStyles.Right,
                    TextAlign = ContentAlignment.MiddleRight,
                    Margin = new Padding(12, 0, 0, 0)
                };

                infoLayout.Controls.Add(name, 0, 0);
                infoLayout.Controls.Add(stats, 0, 1);
                infoLayout.Controls.Add(rateLabel, 1, 0);
                infoLayout.SetRowSpan(rateLabel, 2);
                card.Controls.Add(infoLayout);

                Panel progressTrack = new Panel
                {
                    Height = 8,
                    Dock = DockStyle.Top,
                    Margin = new Padding(0, 10, 0, 0),
                    BackColor = Color.FromArgb(229, 231, 235),
                    Tag = snapshot.OccupancyRate
                };
                Panel progressFill = new Panel
                {
                    Dock = DockStyle.Left,
                    BackColor = Color.FromArgb(16, 185, 129)
                };
                progressTrack.Controls.Add(progressFill);
                progressTrack.SizeChanged += (_, __) => UpdateHouseProgressTrack(progressTrack);
                card.Controls.Add(progressTrack);
                card.Controls.SetChildIndex(infoLayout, 0);
                card.Controls.SetChildIndex(progressTrack, 1);

                housePerformancePanel.Controls.Add(card);
            }

            housePerformancePanel.ResumeLayout();
            SyncHousePerformanceCardWidths();
        }

        private void SyncHousePerformanceCardWidths()
        {
            if (housePerformancePanel == null || housePerformancePanel.Controls.Count == 0)
            {
                return;
            }

            int width = Math.Max(220, housePerformancePanel.ClientSize.Width - housePerformancePanel.Padding.Horizontal);
            foreach (Control card in housePerformancePanel.Controls)
            {
                if (card is Panel panel)
                {
                    panel.MinimumSize = new Size(width, 0);
                    panel.MaximumSize = new Size(width, 0);
                    panel.Width = width;
                }
            }
        }

        private static void UpdateHouseProgressTrack(Panel track)
        {
            if (track == null || track.Controls.Count == 0)
            {
                return;
            }

            if (track.Tag is not double rate)
            {
                return;
            }

            Control fill = track.Controls[0];
            double safeRate = Math.Max(0d, Math.Min(100d, rate));
            int fillWidth = (int)Math.Round(track.ClientSize.Width * (safeRate / 100d));
            fill.Width = Math.Max(0, fillWidth);
        }

        private void ExportPayments()
        {
            if (allPayments.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Xuất giao dịch thanh toán",
                Filter = "CSV file (*.csv)|*.csv",
                FileName = $"ThanhToan_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                List<string> lines = new List<string>
                {
                    "Thang,Phong,NguoiThue,SoTien,HanThanhToan,TrangThai"
                };

                foreach (PaymentRow row in allPayments)
                {
                    lines.Add($"\"{row.PeriodDisplay}\",\"{row.RoomId}\",\"{row.TenantName}\",\"{row.AmountDisplay}\",\"{row.DueDateDisplay}\",\"{row.StatusDisplay}\"");
                }

                File.WriteAllLines(dialog.FileName, lines);
                MessageBox.Show("Đã xuất danh sách thanh toán.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể xuất file.{Environment.NewLine}Chi tiết: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string GetSelectedPeriod()
        {
            if (cboMonthFilter.SelectedItem is ComboItem<string> item)
            {
                return item.Value;
            }

            return DateTime.Today.ToString("yyyy-MM");
        }

        private List<PaymentRow> FetchPayments(string period)
        {
            const string query = @"
SELECT TOP 50 ContractId, RoomId, TenantName, Period, Amount, DueDate, Status, CreatedAt
FROM Payments
WHERE (@Period IS NULL OR Period = @Period)
ORDER BY CreatedAt DESC";

            SqlParameter[] parameters =
            {
                new SqlParameter("@Period", string.IsNullOrWhiteSpace(period) ? (object)DBNull.Value : period)
            };

            DataTable table = DatabaseConnection.Instance.ExecuteQuery(query, parameters);
            List<PaymentRow> rows = new List<PaymentRow>(table.Rows.Count);

            foreach (DataRow dataRow in table.Rows)
            {
                PaymentRow payment = new PaymentRow
                {
                    ContractId = dataRow.Field<string>("ContractId") ?? string.Empty,
                    RoomId = dataRow.Field<string>("RoomId") ?? string.Empty,
                    TenantName = dataRow.Field<string>("TenantName") ?? string.Empty,
                    Period = dataRow.Field<string>("Period") ?? string.Empty,
                    Amount = dataRow.Field<decimal>("Amount"),
                    DueDate = dataRow.Field<DateTime>("DueDate"),
                    CreatedAt = dataRow.Field<DateTime?>("CreatedAt") ?? DateTime.Now
                };

                int statusValue = dataRow.Field<int>("Status");
                payment.Status = Enum.IsDefined(typeof(PaymentStatus), statusValue)
                    ? (PaymentStatus)statusValue
                    : PaymentStatus.Pending;

                rows.Add(payment);
            }

            return rows;
        }

        private IReadOnlyList<DashboardNotification> FetchDashboardNotifications()
        {
            const string query = @"
SELECT TOP 6 tieuDe, noiDung, loaiThongBao, trangThaiGui, kenhGui, ngayTao, ngayCapNhat
FROM thongbaohethong
ORDER BY ISNULL(ngayCapNhat, ngayTao) DESC";

            DataTable table = DatabaseConnection.Instance.ExecuteQuery(query);
            List<DashboardNotification> notifications = new List<DashboardNotification>(table.Rows.Count);

            foreach (DataRow row in table.Rows)
            {
                DateTime createdAt = row.Field<DateTime?>("ngayCapNhat")
                    ?? row.Field<DateTime?>("ngayTao")
                    ?? DateTime.Now;

                string category = row.Field<string>("loaiThongBao") ?? "Hệ thống";
                string status = row.Field<string>("trangThaiGui") ?? string.Empty;

                notifications.Add(new DashboardNotification
                {
                    Title = string.IsNullOrWhiteSpace(row.Field<string>("tieuDe")) ? category : row.Field<string>("tieuDe"),
                    Message = string.IsNullOrWhiteSpace(row.Field<string>("noiDung"))
                        ? "Không có nội dung chi tiết."
                        : row.Field<string>("noiDung"),
                    Category = category,
                    Channel = row.Field<string>("kenhGui"),
                    Status = status,
                    CreatedAt = createdAt,
                    Priority = ResolveNotificationPriority(category, status)
                });
            }

            return notifications;
        }

        private static NotificationPriority ResolveNotificationPriority(string category, string status)
        {
            if (!string.IsNullOrWhiteSpace(status) &&
                status.IndexOf("lỗi", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return NotificationPriority.Critical;
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                string normalized = category.ToLowerInvariant();
                if (normalized.Contains("cảnh báo") || normalized.Contains("sự cố"))
                {
                    return NotificationPriority.Critical;
                }

                if (normalized.Contains("thanh toán") || normalized.Contains("hợp đồng"))
                {
                    return NotificationPriority.Warning;
                }
            }

            return NotificationPriority.Info;
        }

        private static Color GetNotificationAccent(NotificationPriority priority)
        {
            return priority switch
            {
                NotificationPriority.Critical => Color.FromArgb(239, 68, 68),
                NotificationPriority.Warning => Color.FromArgb(250, 204, 21),
                _ => Color.FromArgb(59, 130, 246)
            };
        }

        private static string FormatRelativeTime(DateTime timestamp)
        {
            TimeSpan diff = DateTime.Now - timestamp;
            if (diff.TotalMinutes < 1)
            {
                return "Vừa xong";
            }

            if (diff.TotalHours < 1)
            {
                int minutes = Math.Max(1, (int)Math.Floor(diff.TotalMinutes));
                return $"{minutes} phút trước";
            }

            if (diff.TotalDays < 1)
            {
                int hours = Math.Max(1, (int)Math.Floor(diff.TotalHours));
                return $"{hours} giờ trước";
            }

            if (diff.TotalDays < 7)
            {
                int days = Math.Max(1, (int)Math.Floor(diff.TotalDays));
                return $"{days} ngày trước";
            }

            return timestamp.ToString("dd/MM/yyyy HH:mm");
        }

        private static DataGridViewTextBoxColumn CreateTextColumn(string name, string header, string dataProperty, int width, bool flexible = false, int fillWeight = 150, int? maxWidth = null)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                DataPropertyName = dataProperty
            };

            if (flexible)
            {
                column.MinimumWidth = width;
                column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                column.FillWeight = fillWeight;
                column.Resizable = DataGridViewTriState.False;
                if (maxWidth.HasValue && maxWidth.Value < width)
                {
                    column.MinimumWidth = maxWidth.Value;
                }
            }
            else
            {
                column.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                int appliedWidth = width;
                if (maxWidth.HasValue && maxWidth.Value < appliedWidth)
                {
                    appliedWidth = maxWidth.Value;
                }
                column.Width = appliedWidth;
                column.MinimumWidth = Math.Min(width, appliedWidth);
                column.FillWeight = width;
                column.Resizable = DataGridViewTriState.False;
            }

            return column;
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1360, 900);
            FormBorderStyle = FormBorderStyle.None;
            Name = "MainDashboardForm";
            Text = "Trang chủ";
            ResumeLayout(false);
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

        private sealed class DashboardSummary
        {
            public int TotalHouses { get; set; }
            public int TotalRooms { get; set; }
            public int OccupiedRooms { get; set; }
            public int VacantRooms { get; set; }
            public decimal MonthlyRevenue { get; set; }
            public int TenantCount { get; set; }
            public int ActiveContracts { get; set; }
            public int ContractsEndingSoon { get; set; }
            public int PendingPayments { get; set; }
            public int OverduePayments { get; set; }
        }

        private sealed class DashboardNotification
        {
            public string Title { get; set; } = string.Empty;
            public string Message { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string Channel { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public DateTime CreatedAt { get; set; }
            public NotificationPriority Priority { get; set; } = NotificationPriority.Info;
        }

        private enum NotificationPriority
        {
            Info,
            Warning,
            Critical
        }

        private sealed class HouseSnapshot
        {
            public HouseSnapshot(House house, IReadOnlyCollection<Room> rooms)
            {
                HouseName = string.IsNullOrWhiteSpace(house.Name) ? "(Chưa đặt tên)" : house.Name;
                TotalRooms = rooms.Count;
                OccupiedRooms = rooms.Count(r => r.Status == RoomStatus.Occupied);
            }

            public string HouseName { get; }
            public int TotalRooms { get; }
            public int OccupiedRooms { get; }
            public double OccupancyRate => TotalRooms == 0 ? 0 : OccupiedRooms * 100d / TotalRooms;
        }

        private sealed class PaymentRow
        {
            public string ContractId { get; set; } = string.Empty;
            public string RoomId { get; set; } = string.Empty;
            public string TenantName { get; set; } = string.Empty;
            public string Period { get; set; } = string.Empty;
            public decimal Amount { get; set; }
            public DateTime DueDate { get; set; }
            public DateTime CreatedAt { get; set; }
            public PaymentStatus Status { get; set; }

            public string PeriodDisplay => DateTime.TryParseExact(Period, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt)
                ? dt.ToString("MM/yyyy")
                : Period;

            public string AmountDisplay => $"{Amount:#,##0} VNĐ";
            public string DueDateDisplay => DueDate.ToString("dd/MM/yyyy");

            public string StatusDisplay => Status switch
            {
                PaymentStatus.Completed => "Đã thanh toán",
                PaymentStatus.Pending => "Chờ thanh toán",
                PaymentStatus.Processing => "Đang xử lý",
                PaymentStatus.Failed => "Lỗi",
                PaymentStatus.Cancelled => "Đã hủy",
                PaymentStatus.Expired => "Hết hạn",
                _ => Status.ToString()
            };
        }
    }
}

