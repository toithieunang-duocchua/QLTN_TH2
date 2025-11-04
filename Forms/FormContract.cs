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
        private House selectedHouse;
        private readonly BindingSource contractBindingSource = new BindingSource();
        private List<ContractListItem> contracts = new List<ContractListItem>();

        public FormContract()
        {
            InitializeComponent();
            ConfigureGrid();
            HouseSelectionManager.Register(this, this);
            dataGridViewContracts.DataSource = contractBindingSource;
            Load += FormContract_Load;
        }

        private void FormContract_Load(object sender, EventArgs e)
        {
            LoadContractData();
        }

        private void ConfigureGrid()
        {
            dataGridViewContracts.AutoGenerateColumns = false;

            dataGridViewContracts.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dataGridViewContracts.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            dataGridViewContracts.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dataGridViewContracts.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;

            dataGridViewContracts.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            dataGridViewContracts.DefaultCellStyle.ForeColor = Color.Black;
            dataGridViewContracts.DefaultCellStyle.BackColor = Color.White;
            dataGridViewContracts.DefaultCellStyle.SelectionBackColor = Color.FromArgb(240, 240, 240);
            dataGridViewContracts.DefaultCellStyle.SelectionForeColor = Color.Black;

            dataGridViewContracts.AlternatingRowsDefaultCellStyle.BackColor = Color.White;
            dataGridViewContracts.RowTemplate.DefaultCellStyle.BackColor = Color.White;
            dataGridViewContracts.RowTemplate.DefaultCellStyle.SelectionBackColor = Color.FromArgb(240, 240, 240);

            ContractCodeColumn.DataPropertyName = nameof(ContractListItem.Code);
            CustomerNameColumn.DataPropertyName = nameof(ContractListItem.CustomerName);
            RoomCodeColumn.DataPropertyName = nameof(ContractListItem.RoomCode);
            StartDateColumn.DataPropertyName = nameof(ContractListItem.StartDate);
            EndDateColumn.DataPropertyName = nameof(ContractListItem.EndDate);
            StatusColumn.DataPropertyName = nameof(ContractListItem.Status);

            if (EditColumn != null)
            {
                EditColumn.TrackVisitedState = false;
                EditColumn.LinkColor = Color.FromArgb(94, 148, 255);
                EditColumn.VisitedLinkColor = Color.FromArgb(94, 148, 255);
                EditColumn.ActiveLinkColor = Color.FromArgb(94, 148, 255);
            }

            if (DeleteColumn != null)
            {
                DeleteColumn.TrackVisitedState = false;
                DeleteColumn.LinkColor = Color.FromArgb(255, 77, 79);
                DeleteColumn.VisitedLinkColor = Color.FromArgb(255, 77, 79);
                DeleteColumn.ActiveLinkColor = Color.FromArgb(255, 77, 79);
            }
        }

        private void LoadContractData()
        {
            try
            {
                contracts = contractService.GetContracts().ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể tải danh sách hợp đồng.\nChi tiết: " + ex.Message,
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            ApplyFilter();
        }

        private void ApplyFilter()
        {
            string keyword = txtSearch.Text.Trim().ToLowerInvariant();

            IEnumerable<ContractListItem> filtered = contracts;
            if (selectedHouse != null)
            {
                filtered = filtered.Where(c => c.HouseId == selectedHouse.Id);
            }

            if (!string.IsNullOrEmpty(keyword))
            {
                filtered = filtered.Where(c =>
                    (!string.IsNullOrEmpty(c.Code) && c.Code.ToLowerInvariant().Contains(keyword)) ||
                    (!string.IsNullOrEmpty(c.CustomerName) && c.CustomerName.ToLowerInvariant().Contains(keyword)) ||
                    (!string.IsNullOrEmpty(c.RoomCode) && c.RoomCode.ToLowerInvariant().Contains(keyword)));
            }

            contractBindingSource.DataSource = filtered.ToList();
            contractBindingSource.ResetBindings(false);
        }

        private void TxtSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyFilter();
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
            if (e.RowIndex < 0)
            {
                return;
            }

            if (!(contractBindingSource[e.RowIndex] is ContractListItem contract))
            {
                return;
            }

            // Handle Edit button
            if (e.ColumnIndex == EditColumn.Index)
            {
                EditContract(contract);
            }
            // Handle Delete button
            else if (e.ColumnIndex == DeleteColumn.Index)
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

            FormEditContract formEditContract = new FormEditContract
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
                $"Bạn có chắc chắn muốn xóa hợp đồng '{contract.Code}'?\n\nKhách hàng: {contract.CustomerName}\nPhòng: {contract.RoomCode}",
                "Xác nhận xóa",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                try
                {
                    bool deleted = contractService.DeleteContract(contract.Id);
                    if (deleted)
                    {
                        MessageBox.Show(
                            $"Đã xóa hợp đồng '{contract.Code}' thành công.",
                            "Xóa thành công",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);

                        // Reload data
                        LoadContractData();
                    }
                    else
                    {
                        MessageBox.Show(
                            "Không thể xóa hợp đồng.",
                            "Lỗi",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Không thể xóa hợp đồng.\nChi tiết: {ex.Message}",
                        "Lỗi",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void DataGridViewContracts_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex == StartDateColumn.Index || e.ColumnIndex == EndDateColumn.Index)
            {
                if (e.Value is DateTime date)
                {
                    e.Value = date.ToString("dd/MM/yyyy");
                    e.FormattingApplied = true;
                }
            }

            if (e.ColumnIndex == StatusColumn.Index)
            {
                string status = e.Value?.ToString() ?? string.Empty;

                // Format text và màu nền
                switch (status.ToLowerInvariant())
                {
                    case "đang hiệu lực":
                    case "dang hieu luc":
                    case "active":
                        e.Value = "Đang hiệu lực";
                        e.CellStyle.BackColor = Color.FromArgb(220, 237, 200);
                        e.CellStyle.ForeColor = Color.FromArgb(76, 128, 50);
                        break;
                    case "đã kết thúc":
                    case "da ket thuc":
                    case "completed":
                    case "ended":
                        e.Value = "Đã kết thúc";
                        e.CellStyle.BackColor = Color.FromArgb(245, 245, 245);
                        e.CellStyle.ForeColor = Color.FromArgb(140, 140, 140);
                        break;
                    case "hết hạn":
                    case "het han":
                    case "expired":
                        e.Value = "Hết hạn";
                        e.CellStyle.BackColor = Color.FromArgb(255, 243, 205);
                        e.CellStyle.ForeColor = Color.FromArgb(170, 120, 0);
                        break;
                    case "sắp hết hạn":
                    case "sap het han":
                    case "expiring":
                        e.Value = "Sắp hết hạn";
                        e.CellStyle.BackColor = Color.FromArgb(255, 235, 238);
                        e.CellStyle.ForeColor = Color.FromArgb(200, 50, 50);
                        break;
                    default:
                        e.CellStyle.BackColor = Color.FromArgb(250, 250, 250);
                        e.CellStyle.ForeColor = Color.FromArgb(100, 100, 100);
                        break;
                }

                // Center align cho cột status
                e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
        }

        public bool WantsHouseListNotifications => false;

        public void OnHouseChanged(House selectedHouse)
        {
            this.selectedHouse = selectedHouse;
            ApplyFilter();
        }

        public void OnHouseListChanged()
        {
            // Contracts reload automatically when switching house
        }
    }
}
