using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Forms
{
    public partial class FormContract : Form, IHouseAware
    {
        private readonly ContractService contractService = new ContractService();
        private readonly BindingSource contractBindingSource = new BindingSource();
        private readonly List<ContractListItem> contracts = new List<ContractListItem>();
        private readonly List<ContractListItem> filteredContracts = new List<ContractListItem>();

        private House selectedHouse;
        private bool suppressFilterEvents;

        private Label summaryTotalValue;
        private Label summaryTotalHint;
        private Label summaryActiveValue;
        private Label summaryActiveHint;
        private Label summaryEndingSoonValue;
        private Label summaryEndingSoonHint;

        public FormContract()
        {
            InitializeComponent();
            ConfigureGrid();
            InitializeSummaryCards();
            InitializeFilters();

            dataGridViewContracts.DataSource = contractBindingSource;
            HouseSelectionManager.Register(this, this);

            Load += (_, __) => LoadContractData();
        }

        private void LoadContractData()
        {
            try
            {
                contracts.Clear();
                contracts.AddRange(contractService.GetContracts());
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tải danh sách hợp đồng.\nChi tiết: {ex.Message}",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ConfigureGrid()
        {
            dataGridViewContracts.AutoGenerateColumns = false;
            dataGridViewContracts.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dataGridViewContracts.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dataGridViewContracts.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            dataGridViewContracts.DefaultCellStyle.SelectionBackColor = Color.FromArgb(226, 232, 240);
            dataGridViewContracts.CellFormatting += DataGridViewContracts_CellFormatting;
        }

        private void InitializeSummaryCards()
        {
            summaryPanel.Controls.Clear();
            summaryPanel.Controls.Add(CreateSummaryCard("Tổng hợp đồng", out summaryTotalValue, out summaryTotalHint, Color.FromArgb(14, 165, 233)));
            summaryPanel.Controls.Add(CreateSummaryCard("Đang hiệu lực", out summaryActiveValue, out summaryActiveHint, Color.FromArgb(16, 185, 129)));
            summaryPanel.Controls.Add(CreateSummaryCard("Sắp hết hạn", out summaryEndingSoonValue, out summaryEndingSoonHint, Color.FromArgb(249, 115, 22)));
        }

        private void InitializeFilters()
        {
            suppressFilterEvents = true;
            cboStatusFilter.Items.Clear();
            cboStatusFilter.Items.Add(new ComboItem<string>("Tất cả trạng thái", string.Empty));
            cboStatusFilter.Items.Add(new ComboItem<string>("Đang hiệu lực", "Dang hieu luc"));
            cboStatusFilter.Items.Add(new ComboItem<string>("Sắp hết hạn (30 ngày)", "soon"));
            cboStatusFilter.Items.Add(new ComboItem<string>("Đã kết thúc", "Da ket thuc"));
            cboStatusFilter.Items.Add(new ComboItem<string>("Đã hủy", "Da huy"));
            cboStatusFilter.SelectedIndex = 0;
            suppressFilterEvents = false;

            txtSearch.TextChanged += (_, __) => ApplyFilter();
            cboStatusFilter.SelectedIndexChanged += (_, __) => ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (suppressFilterEvents)
            {
                return;
            }

            string keyword = txtSearch.Text?.Trim().ToLowerInvariant() ?? string.Empty;
            string statusKey = (cboStatusFilter.SelectedItem as ComboItem<string>)?.Value ?? string.Empty;

            IEnumerable<ContractListItem> query = contracts;

            if (selectedHouse != null)
            {
                query = query.Where(c => c.HouseId == selectedHouse.Id);
            }

            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(c =>
                    (!string.IsNullOrEmpty(c.Code) && c.Code.ToLowerInvariant().Contains(keyword)) ||
                    (!string.IsNullOrEmpty(c.CustomerName) && c.CustomerName.ToLowerInvariant().Contains(keyword)) ||
                    (!string.IsNullOrEmpty(c.RoomCode) && c.RoomCode.ToLowerInvariant().Contains(keyword)));
            }

            if (!string.IsNullOrEmpty(statusKey))
            {
                query = query.Where(c => MatchesStatusFilter(c, statusKey));
            }

            filteredContracts.Clear();
            filteredContracts.AddRange(query);
            contractBindingSource.DataSource = filteredContracts.ToList();

            bool hasData = filteredContracts.Count > 0;
            dataGridViewContracts.Visible = hasData;
            lblEmptyState.Visible = !hasData;

            UpdateSummaryCards(filteredContracts);
        }

        private static bool MatchesStatusFilter(ContractListItem contract, string statusKey)
        {
            DateTime today = DateTime.Today;
            string normalized = NormalizeStatus(contract.Status);

            DateTime? endDate = ToNullableDate(contract.EndDate);

            switch (statusKey)
            {
                case "Dang hieu luc":
                    return normalized == "dang hieu luc" ||
                           normalized == "đang hiệu lực" ||
                           normalized == "active";
                case "soon":
                    return endDate.HasValue &&
                           endDate.Value.Date >= today &&
                           endDate.Value.Date <= today.AddDays(30) &&
                           normalized != "da ket thuc" &&
                           normalized != "đã kết thúc" &&
                           normalized != "ended" &&
                           normalized != "da huy" &&
                           normalized != "đã hủy";
                case "Da ket thuc":
                    return normalized == "da ket thuc" ||
                           normalized == "đã kết thúc" ||
                           normalized == "ended" ||
                           (endDate.HasValue && endDate.Value.Date < today);
                case "Da huy":
                    return normalized == "da huy" ||
                           normalized == "đã hủy" ||
                           normalized == "cancelled";
                default:
                    return true;
            }
        }

        private void UpdateSummaryCards(IReadOnlyCollection<ContractListItem> rows)
        {
            int total = rows.Count;
            int active = rows.Count(r => MatchesStatusFilter(r, "Dang hieu luc"));
            int endingSoon = rows.Count(r => MatchesStatusFilter(r, "soon"));

            summaryTotalValue.Text = total.ToString("N0");
            summaryTotalHint.Text = $"{total} hợp đồng theo bộ lọc hiện tại.";

            summaryActiveValue.Text = active.ToString("N0");
            summaryActiveHint.Text = active > 0 ? "Đang có hiệu lực" : "Chưa có hợp đồng hoạt động";

            summaryEndingSoonValue.Text = endingSoon.ToString("N0");
            summaryEndingSoonHint.Text = endingSoon > 0 ? "Cần theo dõi gia hạn" : "Không có hợp đồng sắp hết hạn";
        }

        private void TxtSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyFilter();
        }

        private void BtnExportContracts_Click(object sender, EventArgs e)
        {
            if (filteredContracts.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Xuất danh sách hợp đồng",
                Filter = "CSV file (*.csv)|*.csv",
                FileName = $"HopDong_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                List<string> lines = new List<string>
                {
                    "MaHD,KhachThue,Phong,NgayBatDau,NgayKetThuc,TrangThai"
                };

                foreach (ContractListItem contract in filteredContracts)
                {
                    lines.Add(string.Join(",",
                        EscapeCsv(contract.Code),
                        EscapeCsv(contract.CustomerName),
                        EscapeCsv(contract.RoomCode),
                        EscapeCsv(contract.StartDate.ToString("yyyy-MM-dd")),
                        EscapeCsv(ToNullableDate(contract.EndDate)?.ToString("yyyy-MM-dd") ?? string.Empty),
                        EscapeCsv(contract.Status)));
                }

                File.WriteAllLines(dialog.FileName, lines, Encoding.UTF8);
                MessageBox.Show("Đã xuất danh sách hợp đồng.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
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

        private void BtnAddContract_Click(object sender, EventArgs e)
        {
            FormMainSystem mainForm = Application.OpenForms.OfType<FormMainSystem>().FirstOrDefault();
            if (mainForm == null)
            {
                return;
            }

            FormAddContract formAddContract = new FormAddContract
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };

            mainForm.LoadFormIntoMainPanel(formAddContract);
        }

        private void DataGridViewContracts_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || !(contractBindingSource[e.RowIndex] is ContractListItem contract))
            {
                return;
            }

            if (dataGridViewContracts.Columns[e.ColumnIndex] == EditColumn)
            {
                EditContract(contract);
            }
            else if (dataGridViewContracts.Columns[e.ColumnIndex] == DeleteColumn)
            {
                DeleteContract(contract);
            }
        }

        private void EditContract(ContractListItem contract)
        {
            if (contract == null)
            {
                return;
            }

            FormMainSystem mainForm = Application.OpenForms.OfType<FormMainSystem>().FirstOrDefault();
            if (mainForm == null)
            {
                return;
            }

            FormEditContract formEditContract = new FormEditContract(contract.Id)
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };

            mainForm.LoadFormIntoMainPanel(formEditContract);
        }

        private void DeleteContract(ContractListItem contract)
        {
            if (contract == null)
            {
                return;
            }

            DialogResult result = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa hợp đồng '{contract.Code}'?\nKhách thuê: {contract.CustomerName}\nPhòng: {contract.RoomCode}",
                "Xác nhận xóa",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes)
            {
                return;
            }

            try
            {
                bool deleted = contractService.DeleteContract(contract.Id);
                if (deleted)
                {
                    MessageBox.Show("Đã xóa hợp đồng.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadContractData();
                }
                else
                {
                    MessageBox.Show("Không thể xóa hợp đồng.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể xóa hợp đồng.\nChi tiết: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DataGridViewContracts_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex == StartDateColumn.Index || e.ColumnIndex == EndDateColumn.Index)
            {
                if (e.Value is DateTime date && date > DateTime.MinValue)
                {
                    e.Value = date.ToString("dd/MM/yyyy");
                    e.FormattingApplied = true;
                }
            }

            if (e.ColumnIndex == StatusColumn.Index)
            {
                string normalized = NormalizeStatus(e.Value?.ToString() ?? string.Empty);
                Color backColor;
                Color foreColor;
                string display;

                switch (normalized)
                {
                    case "dang hieu luc":
                    case "đang hiệu lực":
                    case "active":
                        display = "Đang hiệu lực";
                        backColor = Color.FromArgb(220, 237, 200);
                        foreColor = Color.FromArgb(76, 128, 50);
                        break;
                    case "da ket thuc":
                    case "đã kết thúc":
                    case "ended":
                        display = "Đã kết thúc";
                        backColor = Color.FromArgb(245, 245, 245);
                        foreColor = Color.FromArgb(140, 140, 140);
                        break;
                    case "da huy":
                    case "đã hủy":
                    case "cancelled":
                        display = "Đã hủy";
                        backColor = Color.FromArgb(255, 235, 238);
                        foreColor = Color.FromArgb(200, 50, 50);
                        break;
                    default:
                        display = string.IsNullOrWhiteSpace(normalized)
                            ? "--"
                            : CultureInfo.CurrentCulture.TextInfo.ToTitleCase(normalized);
                        backColor = Color.FromArgb(250, 250, 250);
                        foreColor = Color.FromArgb(100, 100, 100);
                        break;
                }

                e.Value = display;
                e.CellStyle.BackColor = backColor;
                e.CellStyle.ForeColor = foreColor;
                e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                e.FormattingApplied = true;
            }
        }

        private static string NormalizeStatus(string status)
        {
            return (status ?? string.Empty).Trim().ToLowerInvariant();
        }

        private static DateTime? ToNullableDate(DateTime value)
        {
            return value == DateTime.MinValue ? (DateTime?)null : value;
        }

        private Control CreateSummaryCard(string title, out Label valueLabel, out Label hintLabel, Color accent)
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
                ForeColor = accent,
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

        public bool WantsHouseListNotifications => true;

        public void OnHouseChanged(House selectedHouse)
        {
            this.selectedHouse = selectedHouse;
            ApplyFilter();
        }

        public void OnHouseListChanged()
        {
            LoadContractData();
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
    }
}
