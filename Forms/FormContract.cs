using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Forms
{
    public partial class FormContract : Form, IHouseAware
    {
        private readonly ContractService contractService = new ContractService();
        private readonly List<ContractListItem> allContracts = new List<ContractListItem>();
        private readonly Dictionary<int, ContractListItem> rowLookup = new Dictionary<int, ContractListItem>();
        private readonly int itemsPerPage = 10;

        private List<string> statusFilters = new List<string>();
        private List<ContractListItem> filteredContracts = new List<ContractListItem>();

        private House selectedHouse;
        private int currentPage = 1;

        public FormContract()
        {
            InitializeComponent();
            ConfigureGrid();
            ConfigureFilters();
            HookEvents();
            HouseSelectionManager.Register(this, this);
            LoadContracts();
        }

        private void ConfigureGrid()
        {
            dgvContracts.AutoGenerateColumns = false;
            dgvContracts.Rows.Clear();
        }

        private void ConfigureFilters()
        {
            txtSearch.PlaceholderText = "Nhap ma hop dong hoac ten khach hang...";
            statusFilters = new List<string> { "Tat ca" };
            statusFilters.AddRange(contractService.GetAllowedStatusesFromDatabase());

            cmbStatus.Items.Clear();
            cmbStatus.Items.AddRange(statusFilters.ToArray());
            cmbStatus.SelectedIndex = 0;
        }

        private void HookEvents()
        {
            txtSearch.TextChanged += (_, __) => ApplyFilters(resetPage: true);
            cmbStatus.SelectedIndexChanged += (_, __) => ApplyFilters(resetPage: true);
            btnPrevious.Click += (_, __) => ChangePage(-1);
            btnNext.Click += (_, __) => ChangePage(1);
            btnAddContract.Click += BtnAddContract_Click;
            btnExport.Click += BtnExport_Click;
            dgvContracts.CellContentClick += dgvContracts_CellContentClick;
        }

        private void LoadContracts()
        {
            allContracts.Clear();
            allContracts.AddRange(contractService.GetContracts());
            ApplyFilters(resetPage: true);
        }

        private void ApplyFilters(bool resetPage)
        {
            IEnumerable<ContractListItem> query = allContracts;

            if (selectedHouse != null)
            {
                query = query.Where(c => c.HouseId == selectedHouse.Id);
            }

            string keyword = txtSearch.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string normalized = keyword.ToLowerInvariant();
                query = query.Where(c =>
                    (!string.IsNullOrEmpty(c.Code) && c.Code.ToLowerInvariant().Contains(normalized)) ||
                    (!string.IsNullOrEmpty(c.CustomerName) && c.CustomerName.ToLowerInvariant().Contains(normalized)) ||
                    (!string.IsNullOrEmpty(c.RoomCode) && c.RoomCode.ToLowerInvariant().Contains(normalized)));
            }

            string selectedStatus = cmbStatus.SelectedItem?.ToString() ?? statusFilters[0];
            if (!string.Equals(selectedStatus, statusFilters[0], StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(c => string.Equals(c.Status, selectedStatus, StringComparison.OrdinalIgnoreCase));
            }

            filteredContracts = query.ToList();
            if (resetPage)
            {
                currentPage = 1;
            }
            else
            {
                int totalPages = GetTotalPages(filteredContracts.Count);
                if (currentPage > totalPages)
                {
                    currentPage = totalPages;
                }
            }

            RenderCurrentPage();
        }

        private void RenderCurrentPage()
        {
            dgvContracts.Rows.Clear();
            rowLookup.Clear();

            if (filteredContracts.Count == 0)
            {
                lblPageInfo.Text = "Khong co hop dong nao.";
                btnPrevious.Enabled = btnNext.Enabled = false;
                return;
            }

            int totalPages = GetTotalPages(filteredContracts.Count);
            currentPage = Math.Max(1, Math.Min(currentPage, totalPages));

            int skip = (currentPage - 1) * itemsPerPage;
            foreach (ContractListItem contract in filteredContracts.Skip(skip).Take(itemsPerPage))
            {
                int rowIndex = dgvContracts.Rows.Add(
                    contract.Code,
                    contract.CustomerName,
                    contract.StartDate.ToString("dd/MM/yyyy"),
                    contract.EndDate.ToString("dd/MM/yyyy"),
                    contract.RoomCode,
                    contract.Status,
                    "Xem",
                    "Xoa");

                DataGridViewRow row = dgvContracts.Rows[rowIndex];
                row.Tag = contract;
                rowLookup[rowIndex] = contract;

                DataGridViewCell statusCell = row.Cells["colStatus"];
                statusCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                statusCell.Style.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
                statusCell.Style.ForeColor = Color.White;
                statusCell.Style.BackColor = GetStatusColor(contract.Status);
            }

            lblPageInfo.Text = $"Trang {currentPage}/{totalPages} - {filteredContracts.Count} hop dong";
            btnPrevious.Enabled = currentPage > 1;
            btnNext.Enabled = currentPage < totalPages;
        }

        private static Color GetStatusColor(string status)
        {
            string normalized = (status ?? string.Empty).ToLowerInvariant();
            switch (normalized)
            {
                case "dang hieu luc":
                    return Color.FromArgb(34, 197, 94);
                case "da het han":
                    return Color.FromArgb(220, 38, 38);
                case "tam dung":
                    return Color.FromArgb(234, 179, 8);
                default:
                    return Color.FromArgb(148, 163, 184);
            }
        }

        private int GetTotalPages(int totalItems)
        {
            return Math.Max(1, (int)Math.Ceiling(totalItems / (double)itemsPerPage));
        }

        private void ChangePage(int delta)
        {
            currentPage += delta;
            RenderCurrentPage();
        }

        private void BtnAddContract_Click(object sender, EventArgs e)
        {
            using (FormAddContract form = new FormAddContract())
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    LoadContracts();
                    HouseSelectionManager.NotifyHouseListChanged();
                }
            }
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "Chuc nang xuat se duoc bo sung sau.",
                "Thong bao",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void dgvContracts_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }

            if (!rowLookup.TryGetValue(e.RowIndex, out ContractListItem contract))
            {
                return;
            }

            if (dgvContracts.Columns[e.ColumnIndex].Name == "colView")
            {
                ShowContractDetail(contract);
            }
            else if (dgvContracts.Columns[e.ColumnIndex].Name == "colDelete")
            {
                DeleteContract(contract);
            }
        }

        private void ShowContractDetail(ContractListItem contract)
        {
            using (FormEditContract form = new FormEditContract())
            {
                form.LoadContractData(
                    contract.Code,
                    contract.CustomerName,
                    contract.StartDate.ToString("yyyy-MM-dd"),
                    contract.EndDate.ToString("yyyy-MM-dd"),
                    contract.RoomCode,
                    contract.Status);

                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    LoadContracts();
                }
            }
        }

        private void DeleteContract(ContractListItem contract)
        {
            DialogResult confirm = MessageBox.Show(
                $"Ban co chac chan muon xoa hop dong {contract.Code}?",
                "Xac nhan xoa",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            try
            {
                bool success = contractService.DeleteContract(contract.Id);
                if (!success)
                {
                    MessageBox.Show("Khong tim thay hop dong de xoa.", "Thong bao", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Khong the xoa hop dong.\nChi tiet: {ex.Message}", "Loi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            LoadContracts();
        }

        public bool WantsHouseListNotifications => false;

        public void OnHouseChanged(House selectedHouse)
        {
            this.selectedHouse = selectedHouse;
            ApplyFilters(resetPage: true);
        }

        public void OnHouseListChanged()
        {
            // No action required
        }
    }
}
