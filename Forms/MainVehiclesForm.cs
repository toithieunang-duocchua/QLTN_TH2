
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using QLTN.Database;
using QLTN.Utilities;

namespace QLTN.Forms
{
    /// <summary>
    /// Quản lý phương tiện gửi bãi với cùng template header + thẻ thống kê + bộ lọc.
    /// </summary>
    public sealed class MainVehiclesForm : Form
    {
        private readonly BindingSource vehicleBindingSource = new BindingSource();
        private readonly List<VehicleRecord> vehicleStore = new List<VehicleRecord>();

        private FlowLayoutPanel summaryCardsPanel;
        private Guna2TextBox txtSearch;
        private Guna2ComboBox cboBuilding;
        private Guna2ComboBox cboStatus;
        private Guna2ComboBox cboSort;
        private Guna2Button btnResetFilters;
        private DataGridView dgvVehicles;
        private Label lblEmptyState;

        private string normalizedKeyword = string.Empty;
        private readonly Dictionary<string, int> vehicleColumnMaxWidths = new Dictionary<string, int>();

        public MainVehiclesForm()
        {
            InitializeComponent();
            BuildLayout();
            LoadVehicleData();
            ApplyFiltersAndRefresh();
        }

        private void BuildLayout()
        {
            Text = "Phương tiện & bãi gửi";
            BackColor = Color.FromArgb(244, 246, 250);
            MinimumSize = new Size(1024, 576);

            Guna2Panel root = new Guna2Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(28, 20, 28, 28),
                FillColor = BackColor
            };
            Controls.Add(root);

            // Header
            Guna2Panel panelHeader = new Guna2Panel
            {
                BorderRadius = 18,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(226, 232, 240),
                FillColor = Color.White,
                Dock = DockStyle.Top,
                Height = 170,
                Padding = new Padding(24)
            };
            panelHeader.ShadowDecoration.Enabled = true;
            panelHeader.ShadowDecoration.Depth = 8;
            root.Controls.Add(panelHeader);

            Label lblTitle = new Label
            {
                Text = "Quản lý phương tiện",
                Font = new Font("Segoe UI Semibold", 26F, FontStyle.Bold),
                ForeColor = Color.FromArgb(27, 36, 48),
                AutoSize = true
            };
            panelHeader.Controls.Add(lblTitle);

            Label lblSubtitle = new Label
            {
                Text = "Theo dõi xe gửi của khách thuê, trạng thái thanh toán và cảnh báo bãi.",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true,
                Location = new Point(0, 54)
            };
            panelHeader.Controls.Add(lblSubtitle);

            FlowLayoutPanel headerActions = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(panelHeader.Width - 360, 24)
            };
            panelHeader.Controls.Add(headerActions);
            panelHeader.Resize += (_, __) =>
            {
                headerActions.Location = new Point(panelHeader.Width - headerActions.Width - 12, 24);
            };

            headerActions.Controls.Add(CreatePrimaryButton("Thêm phương tiện", Color.FromArgb(16, 185, 129), OnAddVehicleClicked));
            headerActions.Controls.Add(CreatePrimaryButton("Xuất danh sách", Color.FromArgb(59, 130, 246), OnExportClicked));

            // Summary cards
            summaryCardsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = new Padding(0, 16, 0, 12)
            };
            root.Controls.Add(summaryCardsPanel);
            summaryCardsPanel.BringToFront();

            summaryCardsPanel.Controls.Add(CreateSummaryCard("Tổng phương tiện", "Số xe đang quản lý"));
            summaryCardsPanel.Controls.Add(CreateSummaryCard("Đang gửi", "Xe đang hoạt động"));
            summaryCardsPanel.Controls.Add(CreateSummaryCard("Ngừng sử dụng", "Xe đã dừng gửi"));
            summaryCardsPanel.Controls.Add(CreateSummaryCard("Tình trạng", "Cảnh báo cần xử lý"));

            ResponsiveLayoutHelper.AttachFlowLayoutResizer(
                summaryCardsPanel,
                () => Math.Max(360, ClientSize.Width - 76));

            // Filter panel
            FlowLayoutPanel filterPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = new Padding(0, 8, 0, 8)
            };
            root.Controls.Add(filterPanel);
            filterPanel.BringToFront();

            txtSearch = new Guna2TextBox
            {
                PlaceholderText = "Tìm theo biển số, người gửi, phòng...",
                BorderRadius = 10,
                Size = new Size(280, 44),
                Margin = new Padding(0, 0, 16, 12)
            };
            txtSearch.TextChanged += (_, __) =>
            {
                normalizedKeyword = NormalizeText(txtSearch.Text);
                ApplyFiltersAndRefresh();
            };
            filterPanel.Controls.Add(txtSearch);

            cboBuilding = CreateFilterCombo(new[] { "Tất cả tòa nhà" });
            cboBuilding.SelectedIndexChanged += (_, __) => ApplyFiltersAndRefresh();
            filterPanel.Controls.Add(cboBuilding);

            cboStatus = CreateFilterCombo(new[] { "Tất cả trạng thái", "Đang gửi", "Ngừng sử dụng", "Tạm khóa", "Chờ thanh toán" });
            cboStatus.SelectedIndexChanged += (_, __) => ApplyFiltersAndRefresh();
            filterPanel.Controls.Add(cboStatus);

            cboSort = CreateFilterCombo(new[] { "Mới cập nhật", "Tên khách A → Z", "Phòng/Bãi" });
            cboSort.SelectedIndexChanged += (_, __) => ApplyFiltersAndRefresh();
            filterPanel.Controls.Add(cboSort);

            btnResetFilters = new Guna2Button
            {
                Text = "Đặt lại bộ lọc",
                BorderRadius = 12,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(203, 213, 225),
                FillColor = Color.White,
                Font = new Font("Segoe UI Semibold", 10F),
                ForeColor = Color.FromArgb(71, 85, 105),
                Size = new Size(150, 44),
                Margin = new Padding(0, 0, 0, 12)
            };
            btnResetFilters.Click += (_, __) => ResetFilters();
            filterPanel.Controls.Add(btnResetFilters);

            // Content
            Guna2Panel panelContent = new Guna2Panel
            {
                Dock = DockStyle.Fill,
                BorderRadius = 16,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(226, 232, 240),
                FillColor = Color.White,
                Padding = new Padding(0),
                Margin = new Padding(0, 12, 0, 0)
            };
            panelContent.ShadowDecoration.Enabled = true;
            panelContent.ShadowDecoration.Depth = 12;
            root.Controls.Add(panelContent);

            dgvVehicles = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                EnableHeadersVisualStyles = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            ConfigureGridColumns();
            dgvVehicles.ColumnWidthChanged += DgvVehicles_ColumnWidthChanged;
            dgvVehicles.DataSource = vehicleBindingSource;
            panelContent.Controls.Add(dgvVehicles);

            lblEmptyState = new Label
            {
                Text = "Chưa có phương tiện nào.",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
            panelContent.Controls.Add(lblEmptyState);
        }

        private void ConfigureGridColumns()
        {
            dgvVehicles.Columns.Clear();
            vehicleColumnMaxWidths.Clear();
            dgvVehicles.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            dgvVehicles.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            dgvVehicles.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            dgvVehicles.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvVehicles.ColumnHeadersHeight = 44;
            dgvVehicles.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            dgvVehicles.DefaultCellStyle.ForeColor = Color.FromArgb(31, 41, 55);
            dgvVehicles.DefaultCellStyle.SelectionBackColor = Color.FromArgb(226, 232, 240);
            dgvVehicles.DefaultCellStyle.SelectionForeColor = Color.FromArgb(31, 41, 55);
            dgvVehicles.DefaultCellStyle.Padding = new Padding(8, 10, 8, 10);
            dgvVehicles.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvVehicles.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            dgvVehicles.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            dgvVehicles.AllowUserToResizeColumns = false;

            var colType = CreateTextColumn("colType", "Loại", nameof(VehicleRecord.Type), 110, maxWidth: 140);
            var colPlate = CreateTextColumn("colPlate", "Biển số / Mã thẻ", nameof(VehicleRecord.Identifier), 150, maxWidth: 180);
            var colTenant = CreateTextColumn("colTenant", "Người gửi", nameof(VehicleRecord.Tenant), 200, true, 220, 360);
            var colBuilding = CreateTextColumn("colBuilding", "Tòa nhà", nameof(VehicleRecord.Building), 140, maxWidth: 170);
            var colRoom = CreateTextColumn("colRoom", "Phòng/Bãi", nameof(VehicleRecord.Slot), 150, maxWidth: 180);
            var colStatus = CreateTextColumn("colStatus", "Trạng thái", nameof(VehicleRecord.Status), 150, maxWidth: 190);
            var colMonthlyFee = CreateTextColumn("colMonthlyFee", "Phí gửi (VND)", nameof(VehicleRecord.MonthlyFeeDisplay), 150, maxWidth: 180);
            var colUpdated = CreateTextColumn("colUpdated", "Cập nhật", nameof(VehicleRecord.UpdatedDisplay), 160, maxWidth: 200);
            colMonthlyFee.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgvVehicles.Columns.AddRange(
                colType,
                colPlate,
                colTenant,
                colBuilding,
                colRoom,
                colStatus,
                colMonthlyFee,
                colUpdated);
        }

        private void RegisterVehicleColumnMax(DataGridViewTextBoxColumn column, int? maxWidth)
        {
            if (column == null)
            {
                return;
            }

            if (maxWidth.HasValue && maxWidth.Value > 0)
            {
                vehicleColumnMaxWidths[column.Name] = maxWidth.Value;
            }
        }

        private void DgvVehicles_ColumnWidthChanged(object sender, DataGridViewColumnEventArgs e)
        {
            if (e?.Column == null)
            {
                return;
            }

            if (vehicleColumnMaxWidths.TryGetValue(e.Column.Name, out int maxWidth) && e.Column.Width > maxWidth)
            {
                int clampedWidth = Math.Max(maxWidth, e.Column.MinimumWidth);
                if (e.Column.Width != clampedWidth)
                {
                    e.Column.Width = clampedWidth;
                }
            }
        }

        private DataGridViewTextBoxColumn CreateTextColumn(
            string name,
            string header,
            string property,
            int width,
            bool flexible = false,
            int fillWeight = 150,
            int? maxWidth = null)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                DataPropertyName = property
            };

            if (flexible)
            {
                column.MinimumWidth = width;
                column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                column.FillWeight = fillWeight;
                column.Resizable = DataGridViewTriState.True;
                if (maxWidth.HasValue && maxWidth.Value < width)
                {
                    column.MinimumWidth = maxWidth.Value;
                }
                RegisterVehicleColumnMax(column, maxWidth);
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
                RegisterVehicleColumnMax(column, maxWidth);
            }

            return column;
        }

        private void LoadVehicleData()
        {
            try
            {
                vehicleStore.Clear();

                const string query = @"
SELECT tx.id,
       tx.loaiXe,
       tx.bienSo,
       tx.tinhTrangSuDung,
       tx.ngayCapNhat,
       tx.ngayTao,
       ISNULL(nt.hoTen, '') AS TenNguoiThue,
       ISNULL(c.tenNha, '') AS TenNha,
       ISNULL(p.maPhong, '') AS MaPhong
FROM thongtinxe AS tx
LEFT JOIN nguoithue AS nt ON nt.id = tx.idNguoiThue
LEFT JOIN hopdong AS hd ON hd.id = tx.idHopDong
LEFT JOIN phong AS p ON p.id = hd.idPhong
LEFT JOIN cannha AS c ON c.id = p.idCanNha
ORDER BY tx.ngayCapNhat DESC";

                DataTable table = DatabaseConnection.Instance.ExecuteQuery(query);

                foreach (DataRow row in table.Rows)
                {
                    string type = string.IsNullOrWhiteSpace(row.Field<string>("loaiXe")) ? "Không rõ" : row.Field<string>("loaiXe");
                    string identifier = row.Field<string>("bienSo") ?? "(chưa cập nhật)";
                    string tenant = string.IsNullOrWhiteSpace(row.Field<string>("TenNguoiThue")) ? "(Chưa gán người gửi)" : row.Field<string>("TenNguoiThue");
                    string building = string.IsNullOrWhiteSpace(row.Field<string>("TenNha")) ? "Chưa gán tòa" : row.Field<string>("TenNha");
                    string slot = string.IsNullOrWhiteSpace(row.Field<string>("MaPhong")) ? "Bãi/Phòng chưa gán" : row.Field<string>("MaPhong");
                    string status = MapUsageStatus(row["tinhTrangSuDung"]);
                    DateTime lastUpdated = row.Field<DateTime?>("ngayCapNhat") ?? row.Field<DateTime?>("ngayTao") ?? DateTime.Now;

                    vehicleStore.Add(new VehicleRecord(type, identifier, tenant, building, slot, 0, status, lastUpdated));
                }

                PopulateBuildingFilter();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Vehicles] Kh�ng th? t?i d? li?u: {ex.Message}");
                MessageBox.Show("Kh�ng th? t?i danh s�ch ph??ng ti?n. Vui l�ng ki?m tra k?t n?i c? s? d? li?u.", "L?i", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PopulateBuildingFilter()
        {
            string[] buildings = vehicleStore
                .Select(v => v.Building)
                .Where(b => !string.IsNullOrWhiteSpace(b) && b != "Chưa gán tòa")
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .OrderBy(b => b)
                .ToArray();

            cboBuilding.Items.Clear();
            cboBuilding.Items.Add("Tất cả tòa nhà");
            foreach (string building in buildings)
            {
                cboBuilding.Items.Add(building);
            }
            cboBuilding.SelectedIndex = 0;
        }

        private void ApplyFiltersAndRefresh()
        {
            IEnumerable<VehicleRecord> filtered = vehicleStore;

            if (!string.IsNullOrEmpty(normalizedKeyword))
            {
                filtered = filtered.Where(RecordMatchesKeyword);
            }

            if (cboBuilding.SelectedIndex > 0)
            {
                string building = cboBuilding.SelectedItem?.ToString();
                filtered = filtered.Where(v => string.Equals(v.Building, building, StringComparison.OrdinalIgnoreCase));
            }

            if (cboStatus.SelectedIndex > 0)
            {
                string status = cboStatus.SelectedItem?.ToString();
                filtered = filtered.Where(v => string.Equals(v.Status, status, StringComparison.OrdinalIgnoreCase));
            }

            filtered = SortRecords(filtered);

            List<VehicleRecord> rows = filtered.ToList();
            vehicleBindingSource.DataSource = new BindingList<VehicleRecord>(rows);

            bool hasData = rows.Count > 0;
            dgvVehicles.Visible = hasData;
            lblEmptyState.Visible = !hasData;

            UpdateSummaryCards(rows);
        }

        private IEnumerable<VehicleRecord> SortRecords(IEnumerable<VehicleRecord> records)
        {
            switch (cboSort.SelectedIndex)
            {
                case 1:
                    return records.OrderBy(r => r.Tenant, StringComparer.CurrentCultureIgnoreCase);
                case 2:
                    return records.OrderBy(r => r.Slot, StringComparer.CurrentCultureIgnoreCase);
                default:
                    return records.OrderByDescending(r => r.LastUpdated);
            }
        }

        private bool RecordMatchesKeyword(VehicleRecord record)
        {
            if (string.IsNullOrEmpty(normalizedKeyword))
            {
                return true;
            }

            return NormalizeText(record.Identifier).Contains(normalizedKeyword)
                || NormalizeText(record.Tenant).Contains(normalizedKeyword)
                || NormalizeText(record.Slot).Contains(normalizedKeyword);
        }

        private void UpdateSummaryCards(IReadOnlyCollection<VehicleRecord> rows)
        {
            flowLayoutSummaryUpdate(rows);

            void flowLayoutSummaryUpdate(IReadOnlyCollection<VehicleRecord> source)
            {
                if (summaryCardsPanel.Controls.Count < 4)
                {
                    return;
                }

                SetCard(summaryCardsPanel.Controls[0], source.Count, "Xe đang được quản lý");
                SetCard(summaryCardsPanel.Controls[1], source.Count(r => r.Status == "Đang gửi"), "Đang gửi tại bãi");
                SetCard(summaryCardsPanel.Controls[2], source.Count(r => r.Status == "Ngừng sử dụng"), "Đã dừng gửi");

                int warnings = source.Count(r => r.Status == "Tạm khóa" || r.Status == "Chờ thanh toán");
                SetCard(summaryCardsPanel.Controls[3], warnings, warnings > 0 ? "Cần xử lý" : "Không có cảnh báo");
            }

            void SetCard(Control control, int value, string subtitle)
            {
                if (control is Panel panel && panel.Controls.OfType<Label>().Count() >= 2)
                {
                    Label valueLabel = panel.Controls[0] as Label;
                    Label subtitleLabel = panel.Controls[1] as Label;
                    if (valueLabel != null)
                    {
                        valueLabel.Text = value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
                    }
                    if (subtitleLabel != null)
                    {
                        subtitleLabel.Text = subtitle;
                    }
                }
            }
        }

        private void ResetFilters()
        {
            txtSearch.Text = string.Empty;
            normalizedKeyword = string.Empty;
            cboBuilding.SelectedIndex = 0;
            cboStatus.SelectedIndex = 0;
            cboSort.SelectedIndex = 0;
            ApplyFiltersAndRefresh();
        }

        private void OnAddVehicleClicked(object sender, EventArgs e)
        {
            MessageBox.Show("Tính năng thêm phương tiện sẽ được triển khai ở bản nâng cấp tiếp theo.",
                "Đang phát triển", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnExportClicked(object sender, EventArgs e)
        {
            using SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = $"DanhSachPhuongTien_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                List<VehicleRecord> records = vehicleBindingSource.List.Cast<VehicleRecord>().ToList();
                using StreamWriter writer = new StreamWriter(dialog.FileName);
                writer.WriteLine("Loai,Bien so,Nguoi gui,Toa nha,Phong/Bai,Trang thai,Phi gui,Vao luc");

                foreach (VehicleRecord record in records)
                {
                    writer.WriteLine($"\"{record.Type}\",\"{record.Identifier}\",\"{record.Tenant}\",\"{record.Building}\",\"{record.Slot}\",\"{record.Status}\",\"{record.MonthlyFee}\",\"{record.LastUpdated:dd/MM/yyyy}\"");
                }

                MessageBox.Show($"Đã xuất {records.Count} dòng dữ liệu.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể xuất file.{Environment.NewLine}Chi tiết: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string NormalizeText(string input)
        {
            return InputSanitizer.RemoveDiacritics(input ?? string.Empty).ToLowerInvariant();
        }

        private static Guna2ComboBox CreateFilterCombo(IEnumerable<string> items)
        {
            Guna2ComboBox combo = new Guna2ComboBox
            {
                BorderRadius = 10,
                DrawMode = DrawMode.OwnerDrawFixed,
                DropDownStyle = ComboBoxStyle.DropDownList,
                ItemHeight = 36,
                Size = new Size(200, 44),
                Margin = new Padding(0, 0, 16, 12),
                Font = new Font("Segoe UI", 10F)
            };
            combo.Items.AddRange(items.ToArray());
            combo.SelectedIndex = 0;
            return combo;
        }

        private static Guna2Button CreatePrimaryButton(string text, Color color, EventHandler handler)
        {
            Guna2Button button = new Guna2Button
            {
                Text = text,
                BorderRadius = 12,
                FillColor = color,
                Font = new Font("Segoe UI Semibold", 10F),
                ForeColor = Color.White,
                Size = new Size(170, 44),
                Margin = new Padding(0, 0, 12, 0)
            };
            button.Click += handler;
            return button;
        }

        private Panel CreateSummaryCard(string title, string subtitle)
        {
            Panel card = new Panel
            {
                Width = 250,
                Height = 130,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 18, 12)
            };

            Label lblValue = new Label
            {
                Text = "0",
                Font = new Font("Segoe UI Semibold", 28F, FontStyle.Bold),
                ForeColor = Color.FromArgb(59, 130, 246),
                AutoSize = true,
                Location = new Point(0, 10)
            };
            card.Controls.Add(lblValue);

            Label lblSubtitle = new Label
            {
                Text = subtitle,
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true,
                Location = new Point(0, 70)
            };
            card.Controls.Add(lblSubtitle);

            return card;
        }

        private static string MapUsageStatus(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return "Đang gửi";
            }

            if (value is bool flag)
            {
                return flag ? "Đang gửi" : "Ngừng sử dụng";
            }

            string normalized = value.ToString()?.Trim();
            return normalized == "0" ? "Ngừng sử dụng" : "Đang gửi";
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1100, 720);
            Name = "MainVehiclesForm";
            Text = "Quản lý phương tiện";
            ResumeLayout(false);
        }

        private sealed class VehicleRecord
        {
            public VehicleRecord(string type, string identifier, string tenant, string building, string slot, decimal monthlyFee, string status, DateTime lastUpdated)
            {
                Type = type;
                Identifier = identifier;
                Tenant = tenant;
                Building = building;
                Slot = slot;
                MonthlyFee = monthlyFee;
                Status = status;
                LastUpdated = lastUpdated;
            }

            public string Type { get; }
            public string Identifier { get; }
            public string Tenant { get; }
            public string Building { get; }
            public string Slot { get; }
            public decimal MonthlyFee { get; }
            public string Status { get; }
            public DateTime LastUpdated { get; }
            public string MonthlyFeeDisplay => MonthlyFee > 0 ? MonthlyFee.ToString("#,##0") : "—";
            public string UpdatedDisplay => LastUpdated.ToString("dd/MM/yyyy");
        }
    }
}
