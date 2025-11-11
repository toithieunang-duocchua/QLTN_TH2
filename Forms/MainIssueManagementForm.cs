using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using QLTN.Database;
using QLTN.Utilities;
using QLTN.Services;

namespace QLTN.Forms
{
    /// <summary>
    /// Trang Quản lý sự cố / bảo trì với template thống nhất (header + thẻ thống kê + bộ lọc + bảng).
    /// </summary>
    public sealed class MainIssueManagementForm : Form
    {
        private readonly BindingSource requestBindingSource = new BindingSource();
        private readonly List<MaintenanceRequestRow> requestStore = new List<MaintenanceRequestRow>();

        private FlowLayoutPanel summaryPanel;
        private FlowLayoutPanel filterPanel;
        private Guna2TextBox txtSearch;
        private Guna2ComboBox cboStatus;
        private Guna2ComboBox cboPriority;
        private Guna2Button btnExport;
        private DataGridView dgvRequests;
        private Label lblEmptyState;

        private Label lblTotalValue;
        private Label lblTotalHint;
        private Label lblPendingValue;
        private Label lblPendingHint;
        private Label lblInProgressValue;
        private Label lblInProgressHint;
        private Label lblOverdueValue;
        private Label lblOverdueHint;

        private IReadOnlyList<MaintenanceRequestRow> filteredRows = Array.Empty<MaintenanceRequestRow>();
        private bool isLayoutInitialized;
        private readonly Dictionary<string, int> requestColumnMaxWidths = new Dictionary<string, int>();

        public MainIssueManagementForm()
        {
            InitializeComponent();
            BuildLayout();
            LoadMaintenanceRequests();
            ApplyFiltersAndBind();
        }

        private void BuildLayout()
        {
            BackColor = Color.FromArgb(238, 242, 255);
            MinimumSize = new Size(1024, 576);

            Guna2Panel root = new Guna2Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(28, 20, 28, 28),
                FillColor = BackColor
            };
            Controls.Add(root);

            root.Controls.Add(BuildHeaderPanel());

            summaryPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = new Padding(0, 14, 0, 12)
            };
            root.Controls.Add(summaryPanel);
            summaryPanel.BringToFront();

            summaryPanel.Controls.Add(CreateSummaryCard("Tổng yêu cầu", out lblTotalValue, out lblTotalHint, Color.FromArgb(14, 165, 233)));
            summaryPanel.Controls.Add(CreateSummaryCard("Chưa xử lý", out lblPendingValue, out lblPendingHint, Color.FromArgb(249, 115, 22)));
            summaryPanel.Controls.Add(CreateSummaryCard("Đang xử lý", out lblInProgressValue, out lblInProgressHint, Color.FromArgb(59, 130, 246)));
            summaryPanel.Controls.Add(CreateSummaryCard("Quá hạn", out lblOverdueValue, out lblOverdueHint, Color.FromArgb(239, 68, 68)));

            ResponsiveLayoutHelper.AttachFlowLayoutResizer(
                summaryPanel,
                () => Math.Max(360, ClientSize.Width - 76));

            filterPanel = BuildFilterPanel();
            root.Controls.Add(filterPanel);
            filterPanel.BringToFront();

            Guna2Panel contentPanel = BuildContentPanel();
            root.Controls.Add(contentPanel);

            isLayoutInitialized = true;
        }

        private Guna2Panel BuildHeaderPanel()
        {
            Guna2Panel panel = new Guna2Panel
            {
                BorderRadius = 22,
                FillColor = Color.White,
                BorderThickness = 0,
                Dock = DockStyle.Top,
                Height = 140,
                Padding = new Padding(28, 20, 28, 20)
            };
            panel.ShadowDecoration.Enabled = true;
            panel.ShadowDecoration.Depth = 8;

            Label lblTitle = new Label
            {
                Text = "Quản lý sự cố & bảo trì",
                Font = new Font("Segoe UI Semibold", 24F, FontStyle.Bold),
                ForeColor = Color.FromArgb(27, 36, 48),
                AutoSize = true
            };
            panel.Controls.Add(lblTitle);

            Label lblSubtitle = new Label
            {
                Text = "Theo dõi yêu cầu bảo trì, mức độ ưu tiên và lịch sử xử lý.",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(4, 70),
                AutoSize = true
            };
            panel.Controls.Add(lblSubtitle);

            FlowLayoutPanel actions = new FlowLayoutPanel
            {
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                Location = new Point(panel.Width - 360, 24)
            };
            panel.Resize += (_, __) =>
            {
                actions.Location = new Point(panel.Width - actions.Width - 16, 24);
            };
            panel.Controls.Add(actions);

            Guna2Button btnCreateRequest = CreatePrimaryButton("T?o y?u c?u m?i");

            btnCreateRequest.Click += (_, __) => OpenCreateRequestDialog();

            actions.Controls.Add(btnCreateRequest);



            Guna2Button btnOpenHistory = CreateSecondaryButton("Nh?t k? x? l?");

            btnOpenHistory.Click += (_, __) => MessageBox.Show("Trang nh?t k? x? l? ?ang ???c x?y d?ng.", "Th?ng b?o",

                MessageBoxButtons.OK, MessageBoxIcon.Information);

            actions.Controls.Add(btnOpenHistory);



            return panel;
        }

        private FlowLayoutPanel BuildFilterPanel()
        {
            FlowLayoutPanel panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = new Padding(0, 6, 0, 12),
                Padding = new Padding(0, 12, 0, 12)
            };

            txtSearch = new Guna2TextBox
            {
                PlaceholderText = "Tìm theo phòng, người yêu cầu, mô tả...",
                BorderRadius = 10,
                Size = new Size(280, 44),
                Margin = new Padding(0, 0, 16, 12)
            };
            txtSearch.TextChanged += (_, __) => ApplyFiltersAndBind();
            panel.Controls.Add(txtSearch);

            cboStatus = new Guna2ComboBox
            {
                BorderRadius = 10,
                DrawMode = DrawMode.OwnerDrawFixed,
                DropDownStyle = ComboBoxStyle.DropDownList,
                ItemHeight = 36,
                Size = new Size(200, 44),
                Margin = new Padding(0, 0, 16, 12),
                Font = new Font("Segoe UI", 10F)
            };
            cboStatus.SelectedIndexChanged += (_, __) => ApplyFiltersAndBind();
            panel.Controls.Add(cboStatus);

            cboPriority = new Guna2ComboBox
            {
                BorderRadius = 10,
                DrawMode = DrawMode.OwnerDrawFixed,
                DropDownStyle = ComboBoxStyle.DropDownList,
                ItemHeight = 36,
                Size = new Size(200, 44),
                Margin = new Padding(0, 0, 16, 12),
                Font = new Font("Segoe UI", 10F)
            };
            cboPriority.SelectedIndexChanged += (_, __) => ApplyFiltersAndBind();
            panel.Controls.Add(cboPriority);

            btnExport = new Guna2Button
            {
                Text = "Xuất CSV",
                BorderRadius = 12,
                FillColor = Color.FromArgb(16, 185, 129),
                Font = new Font("Segoe UI Semibold", 10F),
                ForeColor = Color.White,
                Size = new Size(140, 44),
                Margin = new Padding(0, 0, 0, 12)
            };
            btnExport.Click += (_, __) => ExportRequests();
            panel.Controls.Add(btnExport);

            PopulateFilterValues();
            return panel;
        }

        private void PopulateFilterValues()
        {
            cboStatus.Items.Clear();
            cboStatus.Items.Add(new ComboItem<string>("Tất cả trạng thái", string.Empty));
            cboStatus.Items.Add(new ComboItem<string>("Chưa xử lý", "Chưa xử lý"));
            cboStatus.Items.Add(new ComboItem<string>("Đang xử lý", "Đang xử lý"));
            cboStatus.Items.Add(new ComboItem<string>("Hoàn tất", "Hoàn tất"));
            cboStatus.Items.Add(new ComboItem<string>("Đã hủy", "Đã hủy"));
            cboStatus.SelectedIndex = 0;

            cboPriority.Items.Clear();
            cboPriority.Items.Add(new ComboItem<string>("Tất cả mức ưu tiên", string.Empty));
            cboPriority.Items.Add(new ComboItem<string>("Khẩn cấp", "Khẩn cấp"));
            cboPriority.Items.Add(new ComboItem<string>("Cao", "Cao"));
            cboPriority.Items.Add(new ComboItem<string>("Trung bình", "Trung bình"));
            cboPriority.Items.Add(new ComboItem<string>("Thấp", "Thấp"));
            cboPriority.SelectedIndex = 0;
        }

        private Guna2Panel BuildContentPanel()
        {
            Guna2Panel panel = new Guna2Panel
            {
                BorderRadius = 18,
                FillColor = Color.White,
                BorderThickness = 0,
                Dock = DockStyle.Fill,
                Padding = new Padding(0)
            };
            panel.ShadowDecoration.Enabled = true;
            panel.ShadowDecoration.Depth = 12;

            dgvRequests = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersHeight = 44,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                DataSource = requestBindingSource
            };
            dgvRequests.CellContentClick += DgvRequests_CellContentClick;
            ConfigureGridColumns();
            dgvRequests.ColumnWidthChanged += DgvRequests_ColumnWidthChanged;

            Panel host = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24, 58, 24, 24)
            };
            host.Controls.Add(dgvRequests);
            panel.Controls.Add(host);

            lblEmptyState = new Label
            {
                Text = "Chưa có yêu cầu nào.",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(107, 114, 128),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
            host.Controls.Add(lblEmptyState);

            return panel;
        }

        private void ConfigureGridColumns()
        {
            dgvRequests.Columns.Clear();
            requestColumnMaxWidths.Clear();
            dgvRequests.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            dgvRequests.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            dgvRequests.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            dgvRequests.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvRequests.EnableHeadersVisualStyles = false;
            dgvRequests.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            dgvRequests.DefaultCellStyle.ForeColor = Color.FromArgb(31, 41, 55);
            dgvRequests.DefaultCellStyle.SelectionBackColor = Color.FromArgb(226, 232, 240);
            dgvRequests.DefaultCellStyle.SelectionForeColor = Color.FromArgb(31, 41, 55);
            dgvRequests.DefaultCellStyle.Padding = new Padding(8, 10, 8, 10);
            dgvRequests.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvRequests.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            dgvRequests.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            dgvRequests.AllowUserToResizeColumns = false;

            var colId = CreateTextColumn("colId", "Mã", nameof(MaintenanceRequestRow.Id), 80, maxWidth: 100);
            colId.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            var colRoom = CreateTextColumn("colRoom", "Phòng", nameof(MaintenanceRequestRow.RoomCode), 100, maxWidth: 130);
            colRoom.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            var colRequester = CreateTextColumn("colRequester", "Người yêu cầu", nameof(MaintenanceRequestRow.Requester), 180, true, 200, 320);
            var colCategory = CreateTextColumn("colCategory", "Loại yêu cầu", nameof(MaintenanceRequestRow.Category), 180, true, 180, 320);
            var colPriority = CreateTextColumn("colPriority", "Ưu tiên", nameof(MaintenanceRequestRow.PriorityDisplay), 120, maxWidth: 140);
            var colStatus = CreateTextColumn("colStatus", "Trạng thái", nameof(MaintenanceRequestRow.StatusDisplay), 150, maxWidth: 180);
            var colCreated = CreateTextColumn("colCreated", "Ngày yêu cầu", nameof(MaintenanceRequestRow.RequestDateDisplay), 160, maxWidth: 200);
            var colCompleted = CreateTextColumn("colCompleted", "Ngày hoàn tất", nameof(MaintenanceRequestRow.CompletedDateDisplay), 160, maxWidth: 200);
            var colCost = CreateTextColumn("colCost", "Chi phí", nameof(MaintenanceRequestRow.CostDisplay), 130, maxWidth: 160);
            colCost.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            DataGridViewButtonColumn actionColumn = new DataGridViewButtonColumn
            {
                Name = "colDetails",
                HeaderText = "Hành động",
                Text = "Chi tiết",
                UseColumnTextForButtonValue = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 120,
                MinimumWidth = 120,
                Resizable = DataGridViewTriState.False
            };

            dgvRequests.Columns.AddRange(
                colId,
                colRoom,
                colRequester,
                colCategory,
                colPriority,
                colStatus,
                colCreated,
                colCompleted,
                colCost,
                actionColumn);
        }

        private void LoadMaintenanceRequests()
        {
            requestStore.Clear();

            const string query = @"
SELECT y.id,
       y.idPhong,
       p.maPhong,
       y.nguoiYeuCau,
       y.loaiYeuCau,
       y.moTa,
       y.mucDoUuTien,
       y.trangThai,
       y.ngayYeuCau,
       y.ngayHoanThanh,
       y.chiPhi,
       y.ghiChu
FROM yeucaubaotri AS y
LEFT JOIN phong AS p ON p.id = y.idPhong
ORDER BY y.ngayTao DESC";

            DataTable table = DatabaseConnection.Instance.ExecuteQuery(query);
            foreach (DataRow row in table.Rows)
            {
                requestStore.Add(new MaintenanceRequestRow
                {
                    Id = row.Field<int>("id"),
                    RoomCode = row.Field<string>("maPhong") ?? "N/A",
                    Requester = row.Field<string>("nguoiYeuCau") ?? string.Empty,
                    Category = row.Field<string>("loaiYeuCau") ?? string.Empty,
                    Description = row.Field<string>("moTa") ?? string.Empty,
                    Priority = row.Field<string>("mucDoUuTien") ?? "Trung bình",
                    Status = row.Field<string>("trangThai") ?? "Chưa xử lý",
                    RequestDate = row.Field<DateTime>("ngayYeuCau"),
                    CompletedDate = row.Field<DateTime?>("ngayHoanThanh"),
                    Cost = row.Field<decimal?>("chiPhi") ?? 0,
                    Notes = row.Field<string>("ghiChu") ?? string.Empty
                });
            }
        }

        private void ApplyFiltersAndBind()
        {
            if (!isLayoutInitialized || dgvRequests == null)
            {
                return;
            }

            IEnumerable<MaintenanceRequestRow> query = requestStore;

            string keyword = txtSearch.Text?.Trim().ToLowerInvariant() ?? string.Empty;
            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(r =>
                    r.RoomCode.ToLowerInvariant().Contains(keyword) ||
                    r.Requester.ToLowerInvariant().Contains(keyword) ||
                    r.Category.ToLowerInvariant().Contains(keyword) ||
                    r.Description.ToLowerInvariant().Contains(keyword));
            }

            if (cboStatus.SelectedItem is ComboItem<string> statusItem && !string.IsNullOrEmpty(statusItem.Value))
            {
                query = query.Where(r => string.Equals(r.Status, statusItem.Value, StringComparison.OrdinalIgnoreCase));
            }

            if (cboPriority.SelectedItem is ComboItem<string> priorityItem && !string.IsNullOrEmpty(priorityItem.Value))
            {
                query = query.Where(r => string.Equals(r.Priority, priorityItem.Value, StringComparison.OrdinalIgnoreCase));
            }

            filteredRows = query.ToList();
            requestBindingSource.DataSource = filteredRows;

            bool hasData = filteredRows.Count > 0;
            dgvRequests.Enabled = hasData;
            if (hasData && dgvRequests.Rows.Count > 0)
            {
                dgvRequests.ClearSelection();
            }

            lblEmptyState.Visible = !hasData;
            if (!hasData)
            {
                lblEmptyState.BringToFront();
            }
            else
            {
                lblEmptyState.SendToBack();
            }

            UpdateSummaryCards(filteredRows);
        }

        private void UpdateSummaryCards(IReadOnlyCollection<MaintenanceRequestRow> rows)
        {
            int total = rows.Count;
            int pending = rows.Count(r => string.Equals(r.Status, "Chưa xử lý", StringComparison.OrdinalIgnoreCase));
            int inProgress = rows.Count(r => string.Equals(r.Status, "Đang xử lý", StringComparison.OrdinalIgnoreCase));
            int overdue = rows.Count(r => r.IsOverdue);

            lblTotalValue.Text = total.ToString("N0");
            lblTotalHint.Text = "Tổng số yêu cầu trong bộ lọc hiện tại.";

            lblPendingValue.Text = pending.ToString("N0");
            lblPendingHint.Text = pending > 0 ? $"{pending} yêu cầu đợi xử lý" : "Không có yêu cầu mới";

            lblInProgressValue.Text = inProgress.ToString("N0");
            lblInProgressHint.Text = inProgress > 0 ? "Đang có đội xử lý" : "Không có yêu cầu đang làm";

            lblOverdueValue.Text = overdue.ToString("N0");
            lblOverdueHint.Text = overdue > 0 ? "Cần ưu tiên xử lý ngay" : "Không có yêu cầu quá hạn";
        }

        private Control CreateSummaryCard(string title, out Label valueLabel, out Label hintLabel, Color accentColor)
        {
            Guna2Panel card = new Guna2Panel
            {
                BorderRadius = 18,
                FillColor = Color.White,
                BorderThickness = 0,
                Size = new Size(230, 120),
                Margin = new Padding(0, 0, 16, 12),
                Padding = new Padding(18, 16, 18, 14)
            };
            card.ShadowDecoration.Enabled = true;
            card.ShadowDecoration.Depth = 6;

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
                Text = "0",
                Font = new Font("Segoe UI Semibold", 28F, FontStyle.Bold),
                ForeColor = accentColor,
                Location = new Point(0, 32),
                AutoSize = true
            };
            card.Controls.Add(valueLabel);

            hintLabel = new Label
            {
                Text = string.Empty,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(0, 72),
                MaximumSize = new Size(card.Width - 32, 0),
                AutoSize = true
            };
            card.Controls.Add(hintLabel);

            return card;
        }

        private void DgvRequests_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            if (dgvRequests.Columns[e.ColumnIndex].Name == "colDetails" &&
                requestBindingSource[e.RowIndex] is MaintenanceRequestRow row)
            {
                ShowRequestDetails(row);
            }
        }

        private void ShowRequestDetails(MaintenanceRequestRow row)
        {
            string message = $"Mã yêu cầu: {row.Id}\n" +
                             $"Phòng: {row.RoomCode}\n" +
                             $"Người yêu cầu: {row.Requester}\n" +
                             $"Loại yêu cầu: {row.Category}\n" +
                             $"Mức ưu tiên: {row.Priority}\n" +
                             $"Trạng thái: {row.Status}\n" +
                             $"Ngày yêu cầu: {row.RequestDate:dd/MM/yyyy}\n" +
                             $"Ngày hoàn tất: {(row.CompletedDate.HasValue ? row.CompletedDate.Value.ToString("dd/MM/yyyy") : "Chưa có")}\n" +
                             $"Chi phí: {row.Cost:#,##0} ₫\n\n" +
                             $"Mô tả:\n{row.Description}\n\n" +
                             (string.IsNullOrWhiteSpace(row.Notes) ? string.Empty : $"Ghi chú:\n{row.Notes}");

            MessageBox.Show(message, "Chi tiết yêu cầu", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ExportRequests()
        {
            if (filteredRows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Xuất danh sách sự cố",
                Filter = "CSV file (*.csv)|*.csv",
                FileName = $"SuCo_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                List<string> lines = new List<string>
                {
                    "Id,Phong,NguoiYeuCau,LoaiYeuCau,UuTien,TrangThai,NgayYeuCau,NgayHoanThanh,ChiPhi,MoTa"
                };

                foreach (MaintenanceRequestRow row in filteredRows)
                {
                    lines.Add(string.Join(",",
                        row.Id,
                        EscapeCsv(row.RoomCode),
                        EscapeCsv(row.Requester),
                        EscapeCsv(row.Category),
                        EscapeCsv(row.Priority),
                        EscapeCsv(row.Status),
                        row.RequestDate.ToString("yyyy-MM-dd"),
                        row.CompletedDate?.ToString("yyyy-MM-dd") ?? string.Empty,
                        row.Cost,
                        EscapeCsv(row.Description)));
                }

                File.WriteAllLines(dialog.FileName, lines, Encoding.UTF8);
                MessageBox.Show("Đã xuất danh sách sự cố.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể xuất file.\nChi tiết: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RegisterRequestColumnMax(DataGridViewTextBoxColumn column, int? maxWidth)
        {
            if (column == null)
            {
                return;
            }

            if (maxWidth.HasValue && maxWidth.Value > 0)
            {
                requestColumnMaxWidths[column.Name] = maxWidth.Value;
            }
        }

        private void DgvRequests_ColumnWidthChanged(object sender, DataGridViewColumnEventArgs e)
        {
            if (e?.Column == null)
            {
                return;
            }

            if (requestColumnMaxWidths.TryGetValue(e.Column.Name, out int maxWidth) && e.Column.Width > maxWidth)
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
            string dataProperty,
            int width,
            bool flexible = false,
            int fillWeight = 150,
            int? maxWidth = null)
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
                column.Resizable = DataGridViewTriState.True;
                if (maxWidth.HasValue && maxWidth.Value < width)
                {
                    column.MinimumWidth = maxWidth.Value;
                }
                RegisterRequestColumnMax(column, maxWidth);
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
                RegisterRequestColumnMax(column, maxWidth);
            }

            return column;
        }

        private static Guna2Button CreatePrimaryButton(string text)
        {
            return new Guna2Button
            {
                Text = text,
                BorderRadius = 12,
                FillColor = Color.FromArgb(59, 130, 246),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                Size = new Size(200, 44),
                Margin = new Padding(0, 0, 12, 0)
            };
        }

        private static Guna2Button CreateSecondaryButton(string text)
        {
            return new Guna2Button
            {
                Text = text,
                BorderRadius = 12,
                FillColor = Color.White,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Size = new Size(180, 44),
                Margin = new Padding(0, 0, 12, 0)
            };
        }

        private static string EscapeCsv(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return "\"\"";
            }

            string sanitized = input.Replace("\"", "\"\"");
            return $"\"{sanitized}\"";
        }

        private void OpenCreateRequestDialog()
        {
            using (FormCreateMaintenanceRequest form = new FormCreateMaintenanceRequest())
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    LoadMaintenanceRequests();
                    ApplyFiltersAndBind();
                }
            }
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1100, 720);
            Name = "MainIssueManagementForm";
            Text = "Quản lý sự cố";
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

        private sealed class MaintenanceRequestRow
        {
            public int Id { get; set; }
            public string RoomCode { get; set; } = string.Empty;
            public string Requester { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public string Priority { get; set; } = "Trung bình";
            public string Status { get; set; } = "Chưa xử lý";
            public DateTime RequestDate { get; set; }
            public DateTime? CompletedDate { get; set; }
            public decimal Cost { get; set; }
            public string Notes { get; set; } = string.Empty;

            public string PriorityDisplay => Priority;
            public string StatusDisplay => Status;
            public string RequestDateDisplay => RequestDate.ToString("dd/MM/yyyy");
            public string CompletedDateDisplay => CompletedDate?.ToString("dd/MM/yyyy") ?? "--";
            public string CostDisplay => Cost > 0 ? $"{Cost:#,##0} ₫" : "--";
            public bool IsOverdue => !string.Equals(Status, "Hoàn tất", StringComparison.OrdinalIgnoreCase) &&
                                     RequestDate.Date <= DateTime.Today.AddDays(-3);
        }
    }
}
