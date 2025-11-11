using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using QLTN.Models;
using QLTN.Services;
using QLTN.Utilities;

namespace QLTN.Forms
{
    public partial class FormTenant : Form, IHouseAware
    {
        private readonly TenantService tenantService = new TenantService();
        private readonly BindingSource tenantBindingSource = new BindingSource();
        private readonly List<Tenant> tenants = new List<Tenant>();
        private readonly List<Tenant> filteredTenants = new List<Tenant>();

        private Label summaryTotalValue;
        private Label summaryTotalHint;
        private Label summaryActiveValue;
        private Label summaryActiveHint;
        private Label summaryEndingSoonValue;
        private Label summaryEndingSoonHint;
        private Label lblFilterSummary;
        private Guna2ComboBox cboSort;
        private Guna2Button btnResetFilters;
        private House selectedHouse;
        private bool suppressFilterEvents;

        public FormTenant()
        {
            InitializeComponent();
            ConfigureHeader();
            ConfigureGrid();
            InitializeSummaryCards();
            InitializeFilters();

            dataGridViewTenants.DataSource = tenantBindingSource;
            HouseSelectionManager.Register(this, this);

            Load += FormTenant_Load;
        }

        private void FormTenant_Load(object sender, EventArgs e)
        {
            LoadTenantData();
        }

        private void LoadTenantData()
        {
            try
            {
                tenants.Clear();
                tenants.AddRange(tenantService.GetTenantSummaries());
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tải danh sách người thuê.\nChi tiết: {ex.Message}",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ConfigureHeader()
        {
            lblTitle.Text = "Quản lý người thuê";
            lblSubtitle.Text = "Theo dõi hợp đồng đang hiệu lực và khách sắp hết hạn.";
            btnAddTenant.Text = "+ Thêm người thuê";
            btnExportTenant.Text = "Xuất CSV";
        }

        private void ConfigureGrid()
        {
            dataGridViewTenants.AutoGenerateColumns = false;
            dataGridViewTenants.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dataGridViewTenants.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dataGridViewTenants.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            dataGridViewTenants.DefaultCellStyle.SelectionBackColor = Color.FromArgb(226, 232, 240);

            dataGridViewTenants.CellFormatting += DataGridViewTenants_CellFormatting;

            TenantNameColumn.DataPropertyName = nameof(Tenant.FullName);
            RoomColumn.DataPropertyName = nameof(Tenant.RoomCode);
            PhoneColumn.DataPropertyName = nameof(Tenant.PhoneNumber);
            StatusColumn.DataPropertyName = nameof(Tenant.ContractStatus);
            TenantNameColumn.HeaderText = "Người thuê";
            RoomColumn.HeaderText = "Phòng";
            PhoneColumn.HeaderText = "Số điện thoại";
            StatusColumn.HeaderText = "Trạng thái hợp đồng";
            EditColumn.HeaderText = "Chi tiết";
            EditColumn.Text = "Xem";
            DeleteColumn.HeaderText = "Xử lý";
            DeleteColumn.Text = "Nhắc";
        }

        private void InitializeSummaryCards()
        {
            summaryPanel.Controls.Clear();
            summaryPanel.Controls.Add(CreateSummaryCard("Tổng người thuê", out summaryTotalValue, out summaryTotalHint, Color.FromArgb(14, 165, 233)));
            summaryPanel.Controls.Add(CreateSummaryCard("Đang hiệu lực", out summaryActiveValue, out summaryActiveHint, Color.FromArgb(16, 185, 129)));
            summaryPanel.Controls.Add(CreateSummaryCard("Sắp hết hạn", out summaryEndingSoonValue, out summaryEndingSoonHint, Color.FromArgb(249, 115, 22)));
        }

        private void InitializeFilters()
        {
            suppressFilterEvents = true;

            lblFilterSummary ??= new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Margin = new Padding(0, 0, 16, 0),
                Text = "Đang tải dữ liệu..."
            };

            txtSearch.PlaceholderText = "Tìm kiếm theo tên, phòng, số điện thoại...";
            txtSearch.Margin = new Padding(0, 0, 16, 0);

            cboStatusFilter.Items.Clear();
            cboStatusFilter.Items.Add(new ComboItem<string>("Tất cả trạng thái", string.Empty));
            cboStatusFilter.Items.Add(new ComboItem<string>("Đang hiệu lực", "active"));
            cboStatusFilter.Items.Add(new ComboItem<string>("Sắp hết hạn (30 ngày)", "soon"));
            cboStatusFilter.Items.Add(new ComboItem<string>("Đã kết thúc", "ended"));
            cboStatusFilter.SelectedIndex = 0;

            if (cboSort == null)
            {
                cboSort = new Guna2ComboBox
                {
                    BorderRadius = 10,
                    DrawMode = DrawMode.OwnerDrawFixed,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    ItemHeight = 36,
                    Font = new Font("Segoe UI", 10F),
                    Size = new Size(210, 42),
                    Margin = new Padding(0, 0, 16, 0)
                };
                cboSort.Items.AddRange(new object[]
                {
                    "Tên A → Z",
                    "Ngày ký mới nhất",
                    "Ngày kết thúc sớm",
                    "Phòng (A → Z)"
                });
                cboSort.SelectedIndex = 0;
                cboSort.SelectedIndexChanged += (_, __) => ApplyFilter();
            }

            if (btnResetFilters == null)
            {
                btnResetFilters = new Guna2Button
                {
                    BorderRadius = 10,
                    Text = "Đặt lại",
                    FillColor = Color.FromArgb(240, 244, 255),
                    Font = new Font("Segoe UI Semibold", 9F),
                    ForeColor = Color.FromArgb(59, 130, 246),
                    Size = new Size(130, 42),
                    Margin = new Padding(0, 0, 16, 0)
                };
                btnResetFilters.Click += (_, __) => ResetFilters();
            }

            btnExportTenant.BorderRadius = 10;
            btnExportTenant.Margin = new Padding(0, 0, 0, 0);

            filterPanel.SuspendLayout();
            filterPanel.Controls.Clear();
            filterPanel.Controls.Add(lblFilterSummary);
            filterPanel.Controls.Add(txtSearch);
            filterPanel.Controls.Add(cboStatusFilter);
            filterPanel.Controls.Add(cboSort);
            filterPanel.Controls.Add(btnResetFilters);
            filterPanel.Controls.Add(btnExportTenant);
            filterPanel.ResumeLayout();

            suppressFilterEvents = false;
            cboStatusFilter.SelectedIndexChanged += (_, __) => ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (suppressFilterEvents)
            {
                return;
            }

            string keyword = NormalizeText(txtSearch.Text);
            string statusKey = (cboStatusFilter.SelectedItem as ComboItem<string>)?.Value ?? string.Empty;

            IEnumerable<Tenant> query = tenants;

            if (selectedHouse != null)
            {
                query = query.Where(t => t.HouseId == selectedHouse.Id);
            }

            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(t =>
                    NormalizeText(t.FullName).Contains(keyword) ||
                    NormalizeText(t.RoomCode).Contains(keyword) ||
                    NormalizeText(t.PhoneNumber).Contains(keyword));
            }

            if (!string.IsNullOrEmpty(statusKey))
            {
                query = query.Where(t => MatchesStatusFilter(t, statusKey));
            }

            List<Tenant> sortedTenants = SortTenants(query.ToList(), cboSort?.SelectedIndex ?? 0);

            filteredTenants.Clear();
            filteredTenants.AddRange(sortedTenants);
            tenantBindingSource.DataSource = sortedTenants;

            bool hasData = filteredTenants.Count > 0;
            dataGridViewTenants.Visible = hasData;
            lblEmptyState.Visible = !hasData;

            UpdateSummaryCards(filteredTenants);
            UpdateFilterSummary();
        }

        private List<Tenant> SortTenants(List<Tenant> source, int sortIndex)
        {
            switch (sortIndex)
            {
                case 1:
                    return source
                        .OrderByDescending(t => t.ContractStart ?? DateTime.MinValue)
                        .ToList();
                case 2:
                    return source
                        .OrderBy(t => t.ContractEnd ?? DateTime.MaxValue)
                        .ToList();
                case 3:
                    return source
                        .OrderBy(t => t.RoomCode)
                        .ToList();
                default:
                    return source
                        .OrderBy(t => t.FullName)
                        .ToList();
            }
        }

        private void ResetFilters()
        {
            suppressFilterEvents = true;
            txtSearch.Clear();
            if (cboStatusFilter != null)
            {
                cboStatusFilter.SelectedIndex = 0;
            }

            if (cboSort != null)
            {
                cboSort.SelectedIndex = 0;
            }

            suppressFilterEvents = false;
            ApplyFilter();
        }

        private static bool MatchesStatusFilter(Tenant tenant, string statusKey)
        {
            DateTime today = DateTime.Today;
            switch (statusKey)
            {
                case "active":
                    return NormalizeStatus(tenant.ContractStatus).Contains("danghieuluc");
                case "soon":
                    return tenant.ContractEnd.HasValue &&
                           tenant.ContractEnd.Value.Date >= today &&
                           tenant.ContractEnd.Value.Date <= today.AddDays(30);
                case "ended":
                    return (tenant.ContractEnd.HasValue && tenant.ContractEnd.Value.Date < today) ||
                           NormalizeStatus(tenant.ContractStatus).Contains("ketthuc");
                default:
                    return true;
            }
        }

        private static string FormatContractStatus(Tenant tenant)
        {
            if (tenant == null)
            {
                return "Chưa cập nhật";
            }

            string normalized = NormalizeStatus(tenant.ContractStatus);
            DateTime today = DateTime.Today;

            if (normalized.Contains("danghieuluc"))
            {
                return "Đang hiệu lực";
            }

            if (tenant.ContractEnd.HasValue && tenant.ContractEnd.Value.Date < today)
            {
                return $"Đã kết thúc ({tenant.ContractEnd.Value:dd/MM/yyyy})";
            }

            if (tenant.ContractEnd.HasValue && tenant.ContractEnd.Value.Date <= today.AddDays(30))
            {
                return $"Sắp hết hạn ({tenant.ContractEnd.Value:dd/MM})";
            }

            if (normalized.Contains("ketthuc"))
            {
                return "Đã kết thúc";
            }

            if (string.IsNullOrWhiteSpace(tenant.ContractStatus))
            {
                return "Chưa cập nhật";
            }

            return tenant.ContractStatus;
        }

        private void UpdateSummaryCards(IReadOnlyCollection<Tenant> source)
        {
            TenantMetrics metrics = BuildTenantMetrics(source);

            summaryTotalValue.Text = metrics.TotalTenants.ToString("N0");
            summaryTotalHint.Text = metrics.TotalTenants > 0
                ? $"{metrics.TotalTenants} người thuê theo bộ lọc hiện tại."
                : "Chưa có người thuê nào.";

            summaryActiveValue.Text = metrics.ActiveContracts.ToString("N0");
            summaryActiveHint.Text = metrics.ActiveContracts > 0
                ? $"{metrics.ActiveContracts} hợp đồng đang hiệu lực."
                : "Chưa có hợp đồng hoạt động.";

            summaryEndingSoonValue.Text = metrics.EndingSoon.ToString("N0");
            summaryEndingSoonHint.Text = metrics.EndingSoon > 0
                ? $"{metrics.EndingSoon} khách cần gia hạn trong 30 ngày tới."
                : "Không có hợp đồng sắp hết hạn.";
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

        private TenantMetrics BuildTenantMetrics(IReadOnlyCollection<Tenant> source)
        {
            TenantMetrics metrics = new TenantMetrics();
            if (source == null)
            {
                return metrics;
            }

            DateTime today = DateTime.Today;
            DateTime soonThreshold = today.AddDays(30);

            foreach (Tenant tenant in source)
            {
                metrics.TotalTenants++;

                if (string.Equals(NormalizeStatus(tenant.ContractStatus), "danghieuluc", StringComparison.OrdinalIgnoreCase))
                {
                    metrics.ActiveContracts++;
                }

                if (tenant.ContractEnd.HasValue &&
                    tenant.ContractEnd.Value.Date >= today &&
                    tenant.ContractEnd.Value.Date <= soonThreshold)
                {
                    metrics.EndingSoon++;
                }
            }

            return metrics;
        }

        private void UpdateFilterSummary()
        {
            if (lblFilterSummary == null)
            {
                return;
            }

            int total = tenants.Count;
            int current = filteredTenants.Count;

            if (total == 0)
            {
                lblFilterSummary.Text = "Chưa có dữ liệu người thuê.";
                return;
            }

            if (selectedHouse != null)
            {
                string houseName = string.IsNullOrWhiteSpace(selectedHouse.Name)
                    ? selectedHouse.Code
                    : selectedHouse.Name;
                lblFilterSummary.Text = $"Nhà {houseName}: {current}/{total} người thuê phù hợp";
            }
            else
            {
                lblFilterSummary.Text = $"Đang hiển thị {current}/{total} người thuê";
            }
        }

        private void BtnAddTenant_Click(object sender, EventArgs e)
        {
            FormMainSystem mainForm = Application.OpenForms.OfType<FormMainSystem>().FirstOrDefault();
            if (mainForm == null)
            {
                return;
            }

            FormAddTenant formAddTenant = new FormAddTenant
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };

            mainForm.LoadFormIntoMainPanel(formAddTenant);
        }

        private void DataGridViewTenants_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            if (!(tenantBindingSource[e.RowIndex] is Tenant tenant))
            {
                return;
            }

            if (dataGridViewTenants.Columns[e.ColumnIndex] == EditColumn)
            {
                EditTenant(tenant);
            }
            else if (dataGridViewTenants.Columns[e.ColumnIndex] == DeleteColumn)
            {
                DeleteTenant(tenant);
            }
        }

        private void DataGridViewTenants_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            if (dataGridViewTenants.Columns[e.ColumnIndex] == StatusColumn &&
                tenantBindingSource[e.RowIndex] is Tenant tenant)
            {
                e.Value = FormatContractStatus(tenant);
                e.FormattingApplied = true;
            }
        }

        private void EditTenant(Tenant tenant)
        {
            using TenantDetailDialog dialog = new TenantDetailDialog(tenant);
            dialog.ShowDialog(this);
        }

        private void DeleteTenant(Tenant tenant)
        {
            SendReminder(tenant);
        }

        private void TxtSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyFilter();
        }

        private void BtnExportTenant_Click(object sender, EventArgs e)
        {
            if (filteredTenants.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Xuất danh sách người thuê",
                Filter = "CSV file (*.csv)|*.csv",
                FileName = $"NguoiThue_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                List<string> lines = new List<string>
                {
                    "Tên,Phòng,Số điện thoại,Trạng thái,Ngày bắt đầu,Ngày kết thúc"
                };

                foreach (Tenant tenant in filteredTenants)
                {
                    lines.Add(string.Join(",",
                        EscapeCsv(tenant.FullName),
                        EscapeCsv(tenant.RoomCode),
                        EscapeCsv(tenant.PhoneNumber),
                        EscapeCsv(FormatContractStatus(tenant)),
                        EscapeCsv(tenant.ContractStart?.ToString("dd/MM/yyyy") ?? string.Empty),
                        EscapeCsv(tenant.ContractEnd?.ToString("dd/MM/yyyy") ?? string.Empty)));
                }

                File.WriteAllLines(dialog.FileName, lines, Encoding.UTF8);
                MessageBox.Show("Đã xuất danh sách người thuê.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể xuất file.\nChi tiết: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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

        private void SendReminder(Tenant tenant)
        {
            string recipient = string.IsNullOrWhiteSpace(tenant.FullName) ? "người thuê" : tenant.FullName;
            string room = string.IsNullOrWhiteSpace(tenant.RoomCode) ? "(chưa rõ phòng)" : tenant.RoomCode;
            string phone = string.IsNullOrWhiteSpace(tenant.PhoneNumber) ? "(không có số điện thoại)" : tenant.PhoneNumber;

            MessageBox.Show(
                $"Đã tạo ghi chú nhắc phí cho {recipient}.\n" +
                $"Phòng: {room}\nSố điện thoại: {phone}\nTrạng thái hợp đồng: {FormatContractStatus(tenant)}\n\n" +
                "Tính năng gửi SMS/Zalo sẽ được tích hợp trong các phiên bản tiếp theo.",
                "Gửi nhắc phí",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private static string NormalizeText(string input)
        {
            return InputSanitizer.RemoveDiacritics(input ?? string.Empty).ToLowerInvariant();
        }

        private static string NormalizeStatus(string status)
        {
            return NormalizeText(status).Replace(" ", string.Empty);
        }

        public void OnHouseChanged(House selectedHouse)
        {
            this.selectedHouse = selectedHouse;
            ApplyFilter();
        }

        public void OnHouseListChanged()
        {
            LoadTenantData();
        }

        public bool WantsHouseListNotifications => true;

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

        private sealed class TenantMetrics
        {
            public int TotalTenants { get; set; }
            public int ActiveContracts { get; set; }
            public int EndingSoon { get; set; }
        }

        private sealed class TenantDetailDialog : Form
        {
            public TenantDetailDialog(Tenant tenant)
            {
                Text = "Thông tin người thuê";
                FormBorderStyle = FormBorderStyle.FixedDialog;
                StartPosition = FormStartPosition.CenterParent;
                MaximizeBox = false;
                MinimizeBox = false;
                ClientSize = new Size(420, 380);

                TableLayoutPanel layout = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 1,
                    RowCount = 2,
                    Padding = new Padding(20)
                };
                Controls.Add(layout);

                TableLayoutPanel info = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 1,
                    RowCount = 1,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink
                };
                layout.Controls.Add(info, 0, 0);

                info.Controls.Add(CreateInfoLabel("Họ tên", tenant?.FullName));
                info.Controls.Add(CreateInfoLabel("Số điện thoại", tenant?.PhoneNumber));
                info.Controls.Add(CreateInfoLabel("Phòng", tenant?.RoomCode));
                info.Controls.Add(CreateInfoLabel("Trạng thái", tenant == null ? "Chưa cập nhật" : FormTenant.FormatContractStatus(tenant)));
                info.Controls.Add(CreateInfoLabel("Ngày bắt đầu", tenant?.ContractStart?.ToString("dd/MM/yyyy")));
                info.Controls.Add(CreateInfoLabel("Ngày kết thúc", tenant?.ContractEnd?.ToString("dd/MM/yyyy")));
                info.Controls.Add(CreateInfoLabel("Ghi chú", tenant?.Notes));

                FlowLayoutPanel buttons = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.RightToLeft,
                    Dock = DockStyle.Fill
                };
                Button btnClose = new Button
                {
                    Text = "Đóng",
                    DialogResult = DialogResult.OK,
                    Width = 90
                };
                buttons.Controls.Add(btnClose);
                layout.Controls.Add(buttons, 0, 1);

                AcceptButton = btnClose;
            }

            private static Control CreateInfoLabel(string title, string value)
            {
                value ??= "—";

                FlowLayoutPanel panel = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.TopDown,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Margin = new Padding(0, 0, 0, 10)
                };

                panel.Controls.Add(new Label
                {
                    Text = title,
                    Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                    AutoSize = true
                });

                panel.Controls.Add(new Label
                {
                    Text = value,
                    Font = new Font("Segoe UI", 10F),
                    AutoSize = true
                });

                return panel;
            }
        }
    }
}
