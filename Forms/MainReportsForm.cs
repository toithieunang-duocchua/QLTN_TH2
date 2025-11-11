using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using QLTN.Database;
using QLTN.Models;
using QLTN.Utilities;

namespace QLTN.Forms
{
    /// <summary>
    /// Analytics dashboard that highlights occupancy, overdue payments and maintenance alerts.
    /// </summary>
    public sealed class MainReportsForm : ThemedForm
    {
        private readonly List<HouseSummaryRow> houseSummaries = new List<HouseSummaryRow>();
        private readonly List<OverduePaymentRow> overduePayments = new List<OverduePaymentRow>();
        private readonly List<MaintenanceAlertRow> maintenanceAlerts = new List<MaintenanceAlertRow>();

        private FlowLayoutPanel summaryPanel;
        private ComboBox cboHouseFilter;
        private DataGridView dgvHouseBreakdown;
        private ListView lvOverduePayments;
        private ListView lvMaintenance;
        private Label lblStatus;

        private Label lblHouseValue;
        private Label lblHouseHint;
        private Label lblRoomValue;
        private Label lblRoomHint;
        private Label lblOccupancyValue;
        private Label lblOccupancyHint;
        private Label lblAlertValue;
        private Label lblAlertHint;

        public MainReportsForm()
        {
            InitializeComponent();
            BuildLayout();
            Load += (_, __) => RefreshReports();
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(6F, 13F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1280, 720);
            Name = nameof(MainReportsForm);
            Text = "Báo cáo & thống kê";
            ResumeLayout(false);
        }

        private void BuildLayout()
        {
            Panel surfacePanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(244, 246, 250)
            };
            Controls.Add(surfacePanel);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(28)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            surfacePanel.Controls.Add(layout);

            layout.Controls.Add(BuildHeader(), 0, 0);

            summaryPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 18, 0, 12)
            };
            summaryPanel.Controls.Add(CreateSummaryCard("Nhà quản lý", out lblHouseValue, out lblHouseHint, Color.FromArgb(59, 130, 246)));
            summaryPanel.Controls.Add(CreateSummaryCard("Tổng phòng", out lblRoomValue, out lblRoomHint, Color.FromArgb(16, 185, 129)));
            summaryPanel.Controls.Add(CreateSummaryCard("Tỉ lệ lấp đầy", out lblOccupancyValue, out lblOccupancyHint, Color.FromArgb(249, 115, 22)));
            summaryPanel.Controls.Add(CreateSummaryCard("Cảnh báo", out lblAlertValue, out lblAlertHint, Color.FromArgb(239, 68, 68)));
            layout.Controls.Add(summaryPanel, 0, 1);

            ResponsiveLayoutHelper.AttachFlowLayoutResizer(
                summaryPanel,
                () => Math.Max(360, ClientSize.Width - 56));

            layout.Controls.Add(BuildFilterPanel(), 0, 2);
            layout.Controls.Add(BuildContentPanel(), 0, 3);

            lblStatus = new Label
            {
                Dock = DockStyle.Fill,
                Height = 28,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            layout.Controls.Add(lblStatus, 0, 4);
        }

        private Control BuildHeader()
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };

            Label title = new Label
            {
                Text = "Báo cáo & thống kê",
                Font = new Font("Segoe UI Semibold", 26F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                AutoSize = true
            };
            header.Controls.Add(title);

            Label subtitle = new Label
            {
                Text = "Tổng hợp tình trạng phòng, công nợ quá hạn và yêu cầu bảo trì nổi bật.",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true,
                Location = new Point(0, title.Bottom + 6)
            };
            header.Controls.Add(subtitle);

            return header;
        }

        private Control BuildFilterPanel()
        {
            FlowLayoutPanel filters = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = new Padding(0, 4, 0, 8)
            };

            cboHouseFilter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 240,
                Font = new Font("Segoe UI", 10F),
                Margin = new Padding(0, 0, 16, 0)
            };
            cboHouseFilter.SelectedIndexChanged += (_, __) => ApplyFilters();

            filters.Controls.Add(CreateFilterField("Tòa nhà", cboHouseFilter));

            Button btnRefresh = CreatePrimaryButton("Làm mới");
            btnRefresh.Margin = new Padding(0, 18, 0, 0);
            btnRefresh.Click += (_, __) => RefreshReports();
            filters.Controls.Add(btnRefresh);

            return filters;
        }

        private Control BuildContentPanel()
        {
            TableLayoutPanel panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 8, 0, 0)
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));

            panel.Controls.Add(BuildHouseBreakdownPanel(), 0, 0);
            panel.Controls.Add(BuildAlertPanel(), 1, 0);

            return panel;
        }

        private Control BuildHouseBreakdownPanel()
        {
            Panel container = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0),
                BackColor = Color.White
            };
            container.Paint += (_, e) =>
            {
                using Pen borderPen = new Pen(Color.FromArgb(226, 232, 240));
                e.Graphics.DrawRectangle(borderPen, 0, 0, container.Width - 1, container.Height - 1);
            };

            Label title = new Label
            {
                Text = "Tình trạng từng tòa nhà",
                Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Dock = DockStyle.Top,
                Height = 34,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0)
            };
            container.Controls.Add(title);

            dgvHouseBreakdown = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackgroundColor = Color.White,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            ConfigureHouseGrid();
            container.Controls.Add(dgvHouseBreakdown);

            return container;
        }

        private Control BuildAlertPanel()
        {
            TableLayoutPanel panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(18, 0, 0, 0)
            };
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            panel.Controls.Add(CreateAlertSection("Công nợ quá hạn", out lvOverduePayments, new[] { "Phòng", "Khách thuê", "Hạn", "Số tiền" }), 0, 0);
            panel.Controls.Add(CreateAlertSection("Bảo trì nổi bật", out lvMaintenance, new[] { "Phòng", "Loại", "Ngày" }), 0, 1);

            return panel;
        }

        private Control CreateAlertSection(string title, out ListView listView, string[] columns)
        {
            Panel container = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 0, 12),
                Padding = new Padding(0)
            };
            container.Paint += (_, e) =>
            {
                using Pen borderPen = new Pen(Color.FromArgb(226, 232, 240));
                e.Graphics.DrawRectangle(borderPen, 0, 0, container.Width - 1, container.Height - 1);
            };

            Label lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Dock = DockStyle.Top,
                Height = 32,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0)
            };
            container.Controls.Add(lblTitle);

            listView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = false,
                HeaderStyle = ColumnHeaderStyle.Nonclickable
            };

            foreach (string column in columns)
            {
                listView.Columns.Add(column, column == "Khách thuê" ? 130 : 90);
            }
            listView.Columns[listView.Columns.Count - 1].Width = 150;
            container.Controls.Add(listView);

            return container;
        }

        private Control CreateFilterField(string labelText, Control control)
        {
            Panel panel = new Panel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 16, 0)
            };

            Label label = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true,
                Location = new Point(0, 0)
            };
            panel.Controls.Add(label);

            control.Location = new Point(0, label.Bottom + 4);
            panel.Controls.Add(control);
            return panel;
        }

        private void ConfigureHouseGrid()
        {
            dgvHouseBreakdown.Columns.Clear();
            dgvHouseBreakdown.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Tòa nhà",
                DataPropertyName = nameof(HouseSummaryRow.HouseName),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            });
            dgvHouseBreakdown.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Tổng phòng",
                DataPropertyName = nameof(HouseSummaryRow.TotalRooms),
                Width = 90
            });
            dgvHouseBreakdown.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Đang dùng",
                DataPropertyName = nameof(HouseSummaryRow.OccupiedRooms),
                Width = 90
            });
            dgvHouseBreakdown.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Trống",
                DataPropertyName = nameof(HouseSummaryRow.VacantRooms),
                Width = 80
            });
            dgvHouseBreakdown.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Bảo trì",
                DataPropertyName = nameof(HouseSummaryRow.MaintenanceRooms),
                Width = 80
            });
            dgvHouseBreakdown.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Tỉ lệ lấp đầy",
                DataPropertyName = nameof(HouseSummaryRow.OccupancyDisplay),
                Width = 110
            });
        }

        private void RefreshReports()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                LoadHouseSummaries();
                LoadOverduePayments();
                LoadMaintenanceAlerts();
                PopulateHouseFilter();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tải dữ liệu báo cáo.\nChi tiết: {ex.Message}",
                    "Báo cáo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void LoadHouseSummaries()
        {
            houseSummaries.Clear();

            const string query = @"
SELECT c.id,
       c.tenNha,
       c.maNha,
       COUNT(p.id) AS TotalRooms,
       SUM(CASE WHEN p.trangThai IN (N'Dang thue', N'Đang thuê', N'Da cho thue') THEN 1 ELSE 0 END) AS OccupiedRooms,
       SUM(CASE WHEN p.trangThai IN (N'Dang bao tri', N'Bao tri', N'Dang sua chua', N'UnderRepair') THEN 1 ELSE 0 END) AS MaintenanceRooms
FROM cannha AS c
LEFT JOIN phong AS p ON p.idCanNha = c.id
GROUP BY c.id, c.tenNha, c.maNha
ORDER BY c.tenNha;";

            DataTable table = DatabaseConnection.Instance.ExecuteQuery(query);
            foreach (DataRow row in table.Rows)
            {
                int total = row.Field<int>("TotalRooms");
                int occupied = row.Field<int?>("OccupiedRooms") ?? 0;
                int maintenance = row.Field<int?>("MaintenanceRooms") ?? 0;
                int vacant = Math.Max(0, total - occupied - maintenance);

                houseSummaries.Add(new HouseSummaryRow
                {
                    HouseId = row.Field<int>("id"),
                    HouseName = row.Field<string>("tenNha") ?? "N/A",
                    HouseCode = row.Field<string>("maNha") ?? string.Empty,
                    TotalRooms = total,
                    OccupiedRooms = occupied,
                    MaintenanceRooms = maintenance,
                    VacantRooms = vacant
                });
            }
        }

        private void LoadOverduePayments()
        {
            overduePayments.Clear();
            const string query = @"
SELECT TOP 5 RoomId,
       TenantName,
       DueDate,
       Amount
FROM Payments
WHERE Status <> @Completed AND DueDate < GETDATE()
ORDER BY DueDate ASC;";

            SqlParameter[] parameters = { new SqlParameter("@Completed", (int)PaymentStatus.Completed) };
            DataTable table = DatabaseConnection.Instance.ExecuteQuery(query, parameters);

            foreach (DataRow row in table.Rows)
            {
                overduePayments.Add(new OverduePaymentRow
                {
                    RoomId = row.Field<string>("RoomId") ?? string.Empty,
                    TenantName = row.Field<string>("TenantName") ?? "(Chưa rõ)",
                    DueDate = row.Field<DateTime>("DueDate"),
                    Amount = row.Field<decimal>("Amount")
                });
            }
        }

        private void LoadMaintenanceAlerts()
        {
            maintenanceAlerts.Clear();

            const string query = @"
SELECT TOP 5
       ISNULL(p.maPhong, 'N/A') AS RoomCode,
        y.loaiYeuCau,
        y.trangThai,
        y.ngayYeuCau
FROM yeucaubaotri AS y
LEFT JOIN phong AS p ON p.id = y.idPhong
ORDER BY y.ngayYeuCau DESC;";

            DataTable table = DatabaseConnection.Instance.ExecuteQuery(query);
            foreach (DataRow row in table.Rows)
            {
                maintenanceAlerts.Add(new MaintenanceAlertRow
                {
                    RoomCode = row.Field<string>("RoomCode"),
                    RequestType = row.Field<string>("loaiYeuCau") ?? "Khác",
                    Status = row.Field<string>("trangThai") ?? "Chưa xử lý",
                    RequestDate = row.Field<DateTime>("ngayYeuCau")
                });
            }
        }

        private void PopulateHouseFilter()
        {
            cboHouseFilter.Items.Clear();
            cboHouseFilter.Items.Add(new ComboItem<int?>("Tất cả tòa nhà", null));
            foreach (HouseSummaryRow house in houseSummaries)
            {
                cboHouseFilter.Items.Add(new ComboItem<int?>(house.HouseName, house.HouseId));
            }

            cboHouseFilter.SelectedIndex = 0;
        }

        private void ApplyFilters()
        {
            ComboItem<int?> selectedHouse = cboHouseFilter.SelectedItem as ComboItem<int?>;
            int? houseId = selectedHouse?.Value;

            IEnumerable<HouseSummaryRow> filteredHouses = houseSummaries;
            if (houseId.HasValue)
            {
                filteredHouses = filteredHouses.Where(h => h.HouseId == houseId.Value);
            }

            List<HouseSummaryRow> houseList = filteredHouses.ToList();
            dgvHouseBreakdown.DataSource = houseList;

            PopulateOverdueList(houseId);
            PopulateMaintenanceList(houseId);
            UpdateSummaryCards(houseList);

            lblStatus.Text = houseList.Count == 0
                ? "Không có dữ liệu cho bộ lọc hiện tại."
                : $"Đang hiển thị {houseList.Count} tòa nhà.";
        }

        private void PopulateOverdueList(int? houseId)
        {
            lvOverduePayments.Items.Clear();
            IEnumerable<OverduePaymentRow> rows = overduePayments;
            if (houseId.HasValue)
            {
                string houseCode = houseSummaries.FirstOrDefault(h => h.HouseId == houseId.Value)?.HouseCode ?? string.Empty;
                rows = rows.Where(r => r.HouseCode.Equals(houseCode, StringComparison.OrdinalIgnoreCase));
            }

            CultureInfo vi = CultureInfo.GetCultureInfo("vi-VN");
            foreach (OverduePaymentRow row in rows)
            {
                ListViewItem item = new ListViewItem(new[]
                {
                    row.RoomId,
                    row.TenantName,
                    row.DueDate.ToString("dd/MM"),
                    row.Amount.ToString("N0", vi) + " ₫"
                });
                lvOverduePayments.Items.Add(item);
            }

            if (lvOverduePayments.Items.Count == 0)
            {
                lvOverduePayments.Items.Add(new ListViewItem(new[] { "-", "Không có công nợ", "-", "-" }));
            }
        }

        private void PopulateMaintenanceList(int? houseId)
        {
            lvMaintenance.Items.Clear();
            IEnumerable<MaintenanceAlertRow> rows = maintenanceAlerts;
            if (houseId.HasValue)
            {
                string houseCode = houseSummaries.FirstOrDefault(h => h.HouseId == houseId.Value)?.HouseCode ?? string.Empty;
                rows = rows.Where(r => r.HouseCode.Equals(houseCode, StringComparison.OrdinalIgnoreCase));
            }

            foreach (MaintenanceAlertRow row in rows)
            {
                ListViewItem item = new ListViewItem(new[]
                {
                    row.RoomCode,
                    row.RequestType,
                    row.RequestDate.ToString("dd/MM")
                });
                lvMaintenance.Items.Add(item);
            }

            if (lvMaintenance.Items.Count == 0)
            {
                lvMaintenance.Items.Add(new ListViewItem(new[] { "-", "Không có yêu cầu", "-" }));
            }
        }

        private void UpdateSummaryCards(IReadOnlyList<HouseSummaryRow> rows)
        {
            CultureInfo vi = CultureInfo.GetCultureInfo("vi-VN");
            int totalHouses = rows.Count;
            int totalRooms = rows.Sum(r => r.TotalRooms);
            int occupied = rows.Sum(r => r.OccupiedRooms);
            int alerts = overduePayments.Count + maintenanceAlerts.Count;

            double occupancy = totalRooms == 0 ? 0 : (double)occupied * 100d / totalRooms;

            lblHouseValue.Text = totalHouses.ToString();
            lblHouseHint.Text = "Tòa nhà đang được lọc.";

            lblRoomValue.Text = totalRooms.ToString("N0", vi);
            lblRoomHint.Text = $"{occupied} phòng đang sử dụng.";

            lblOccupancyValue.Text = $"{occupancy:0.#}%";
            lblOccupancyHint.Text = totalRooms == 0 ? "Chưa có phòng nào." : "Trong phạm vi bộ lọc.";

            lblAlertValue.Text = alerts.ToString();
            lblAlertHint.Text = alerts == 0 ? "Không có cảnh báo." : "Kiểm tra danh sách bên phải.";
        }

        private Control CreateSummaryCard(string title, out Label valueLabel, out Label hintLabel, Color accentColor)
        {
            Panel card = new Panel
            {
                Width = 240,
                Height = 120,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 16, 12),
                Padding = new Padding(18, 16, 18, 12)
            };
            card.Paint += (_, e) =>
            {
                using Pen borderPen = new Pen(Color.FromArgb(226, 232, 240));
                e.Graphics.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
            };

            Label lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true
            };
            card.Controls.Add(lblTitle);

            valueLabel = new Label
            {
                Text = "0",
                Font = new Font("Segoe UI Semibold", 26F, FontStyle.Bold),
                ForeColor = accentColor,
                AutoSize = true,
                Location = new Point(0, 34)
            };
            card.Controls.Add(valueLabel);

            hintLabel = new Label
            {
                Text = "--",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true,
                Location = new Point(0, 76)
            };
            card.Controls.Add(hintLabel);

            return card;
        }

        private Button CreatePrimaryButton(string text)
        {
            Button button = new Button
            {
                Text = text,
                Width = 140,
                Height = 42,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10F),
                BackColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        #region Nested types

        private sealed class HouseSummaryRow
        {
            public int HouseId { get; set; }
            public string HouseName { get; set; }
            public string HouseCode { get; set; }
            public int TotalRooms { get; set; }
            public int OccupiedRooms { get; set; }
            public int VacantRooms { get; set; }
            public int MaintenanceRooms { get; set; }
            public string OccupancyDisplay => TotalRooms == 0 ? "0%" : $"{(double)OccupiedRooms * 100d / TotalRooms:0.#}%";
        }

        private sealed class OverduePaymentRow
        {
            public string RoomId { get; set; }
            public string TenantName { get; set; }
            public DateTime DueDate { get; set; }
            public decimal Amount { get; set; }
            public string HouseCode => MainFinanceForm.ExtractHouseCode(RoomId);
        }

        private sealed class MaintenanceAlertRow
        {
            public string RoomCode { get; set; }
            public string RequestType { get; set; }
            public string Status { get; set; }
            public DateTime RequestDate { get; set; }
            public string HouseCode => MainFinanceForm.ExtractHouseCode(RoomCode);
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

        #endregion
    }
}
