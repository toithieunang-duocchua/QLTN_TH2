using System;
using System.Drawing;
using System.Windows.Forms;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Forms
{
    public partial class FormAddHouse : Form
    {
        private readonly HouseService houseService = new HouseService();

        public FormAddHouse()
        {
            InitializeComponent();
            ConfigureForm();
            HookEvents();
        }

        private void ConfigureForm()
        {
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
        }

        private void HookEvents()
        {
            btnSave.Click += BtnSave_Click;
            btnReset.Click += BtnReset_Click;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (!ValidateInputs(out decimal? area, out int? floors, out int roomCount))
            {
                return;
            }

            House house = new House
            {
                Name = txtHouseName.Text.Trim(),
                Address = txtAddress.Text.Trim(),
                Area = area,
                FloorCount = floors,
                RoomCount = roomCount
            };

            try
            {
                houseService.CreateHouse(house);
                HouseSelectionManager.SetSelectedHouse(house);
                MessageBox.Show("Tạo nhà thành công.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể lưu căn nhà mới.\nChi tiết: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateInputs(out decimal? area, out int? floors, out int roomCount)
        {
            area = null;
            floors = null;
            roomCount = 0;

            if (string.IsNullOrWhiteSpace(txtHouseName.Text))
            {
                MessageBox.Show("Vui lòng nhập tên nhà.", "Thiếu dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHouseName.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtAddress.Text))
            {
                MessageBox.Show("Vui lòng nhập địa chỉ.", "Thiếu dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtAddress.Focus();
                return false;
            }

            if (!string.IsNullOrWhiteSpace(txtArea.Text))
            {
                if (!decimal.TryParse(txtArea.Text, out decimal parsedArea) || parsedArea < 0)
                {
                    MessageBox.Show("Diện tích phải là số không âm.", "Dữ liệu không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtArea.Focus();
                    return false;
                }

                area = parsedArea;
            }

            if (!string.IsNullOrWhiteSpace(txtFloors.Text))
            {
                if (!int.TryParse(txtFloors.Text, out int parsedFloors) || parsedFloors < 0)
                {
                    MessageBox.Show("Số tầng phải là số nguyên không âm.", "Dữ liệu không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtFloors.Focus();
                    return false;
                }

                floors = parsedFloors;
            }

            if (!int.TryParse(txtRooms.Text, out roomCount) || roomCount < 0)
            {
                MessageBox.Show("Số phòng phải là số nguyên không âm.", "Dữ liệu không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtRooms.Focus();
                return false;
            }

            return true;
        }

        private void BtnReset_Click(object sender, EventArgs e)
        {
            txtHouseName.Clear();
            txtArea.Clear();
            txtFloors.Clear();
            txtRooms.Clear();
            txtAddress.Clear();
            txtHouseName.Focus();
        }
    }
}
