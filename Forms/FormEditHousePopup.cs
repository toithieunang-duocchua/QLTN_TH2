using System;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Forms
{
    public partial class FormEditHousePopup : Form
    {
        private readonly HouseService houseService = new HouseService();
        private readonly House house;
        private Guna2TextBox txtHouseCode;
        private Guna2TextBox txtNotes;
        private Label lblAuditInfo;

        public FormEditHousePopup(House house)
        {
            this.house = house ?? throw new ArgumentNullException(nameof(house));
            InitializeComponent();
            ConfigureForm();
            HookEvents();
            LoadHouseData();
        }

        private void ConfigureForm()
        {
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Text = "Chỉnh sửa thông tin nhà";
            Font = new Font("Segoe UI", 9F);
            AcceptButton = btnSave;
            CancelButton = btnClose;

            panelMain.BorderThickness = 0;
            panelMain.ShadowDecoration.Enabled = false;

            panelContent.Controls.Clear();
            panelContent.Padding = new Padding(28, 24, 28, 24);
            panelContent.AutoScroll = true;
            panelContent.BackColor = Color.White;

            lblTitle.Text = "Chỉnh sửa thông tin nhà";
            lblTitle.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            lblTitle.ForeColor = Color.FromArgb(30, 41, 59);
            lblTitle.AutoSize = true;
            lblTitle.Dock = DockStyle.Top;
            lblTitle.Margin = new Padding(0, 0, 0, 4);

            lblInstruction.Text = "Vui lòng cập nhật các thông tin chi tiết cho căn nhà.";
            lblInstruction.Font = new Font("Segoe UI", 10.5F, FontStyle.Regular);
            lblInstruction.ForeColor = Color.FromArgb(100, 116, 139);
            lblInstruction.AutoSize = true;
            lblInstruction.Dock = DockStyle.Top;
            lblInstruction.Margin = new Padding(0, 0, 0, 20);

            TableLayoutPanel formLayout = new TableLayoutPanel
            {
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0),
                BackColor = Color.White
            };
            formLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
            formLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            txtHouseCode = CreateInputBox("Nhập mã nhà (tuỳ chọn)");
            ConfigureFieldLabel(lblHouseName, "Tên nhà:");
            ConfigureFieldLabel(lblArea, "Diện tích (m²):");
            ConfigureFieldLabel(lblFloors, "Số tầng:");
            ConfigureFieldLabel(lblRooms, "Số phòng:");
            ConfigureFieldLabel(lblAddress, "Địa chỉ chi tiết:");

            txtHouseName = ConfigureExistingInput(txtHouseName, "Nhập tên nhà");
            txtArea = ConfigureExistingInput(txtArea, "Ví dụ: 120.5");
            txtFloors = ConfigureExistingInput(txtFloors, "Ví dụ: 5");
            txtRooms = ConfigureExistingInput(txtRooms, "Ví dụ: 12");

            txtAddress = ConfigureExistingInput(txtAddress, "Nhập địa chỉ đầy đủ", multiline: true, height: 90);
            txtNotes = CreateInputBox("Ghi chú nội bộ (tuỳ chọn)", multiline: true, height: 100);

            Label lblCode = CreateFieldLabel("Mã nhà:");
            Label lblNotes = CreateFieldLabel("Ghi chú:");

            lblAuditInfo = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Italic),
                ForeColor = Color.FromArgb(107, 114, 128),
                Margin = new Padding(0, 12, 0, 0),
                Dock = DockStyle.Fill,
                Text = string.Empty
            };

            int row = 0;
            AddField(lblCode, txtHouseCode);
            AddField(lblHouseName, txtHouseName);
            AddField(lblAddress, txtAddress);
            AddField(lblArea, txtArea);
            AddField(lblFloors, txtFloors);
            AddField(lblRooms, txtRooms);
            AddField(lblNotes, txtNotes);

            formLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            formLayout.Controls.Add(lblAuditInfo, 0, row);
            formLayout.SetColumnSpan(lblAuditInfo, 2);

            panelContent.Controls.Add(formLayout);
            panelContent.Controls.Add(lblInstruction);
            panelContent.Controls.Add(lblTitle);

            panelButtons.Controls.Clear();
            panelButtons.Dock = DockStyle.Bottom;
            panelButtons.Padding = new Padding(28, 10, 28, 20);
            panelButtons.BackColor = Color.White;

            FlowLayoutPanel buttonFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            ConfigureActionButton(btnClose, "Đóng", isPrimary: false);
            ConfigureActionButton(btnSave, "Lưu thay đổi", isPrimary: true);

            btnClose.Margin = new Padding(0, 0, 12, 0);
            buttonFlow.Controls.Add(btnClose);
            buttonFlow.Controls.Add(btnSave);
            panelButtons.Controls.Add(buttonFlow);

            #region Local helpers

            void AddField(Label label, Control input)
            {
                label.Margin = new Padding(0, row == 0 ? 0 : 4, 16, 8);
                label.Dock = DockStyle.Fill;
                label.TextAlign = ContentAlignment.MiddleLeft;

                input.Margin = new Padding(0, row == 0 ? 0 : 4, 0, 8);
                input.Dock = DockStyle.Fill;

                formLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                formLayout.Controls.Add(label, 0, row);
                formLayout.Controls.Add(input, 1, row);
                row++;
            }

            Label CreateFieldLabel(string text)
            {
                return new Label
                {
                    Text = text,
                    AutoSize = true,
                    Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(30, 41, 59)
                };
            }

            void ConfigureFieldLabel(Label label, string text)
            {
                label.Text = text;
                label.AutoSize = true;
                label.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
                label.ForeColor = Color.FromArgb(30, 41, 59);
            }

            Guna2TextBox ConfigureExistingInput(Guna2TextBox textBox, string placeholder, bool multiline = false, int height = 44)
            {
                if (textBox == null)
                {
                    return null;
                }

                textBox.PlaceholderText = placeholder;
                textBox.BorderRadius = 8;
                textBox.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
                textBox.ForeColor = Color.FromArgb(17, 24, 39);
                textBox.Margin = new Padding(0);
                textBox.Padding = new Padding(8, 6, 8, 6);
                textBox.Height = height;
                textBox.MinimumSize = new Size(0, height);
                textBox.Multiline = multiline;
                textBox.ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None;
                textBox.WordWrap = true;
                textBox.Dock = DockStyle.Fill;
                return textBox;
            }

            Guna2TextBox CreateInputBox(string placeholder, bool multiline = false, int height = 44)
            {
                Guna2TextBox box = new Guna2TextBox
                {
                    PlaceholderText = placeholder,
                    BorderRadius = 8,
                    Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(17, 24, 39),
                    Margin = new Padding(0),
                    Padding = new Padding(8, 6, 8, 6),
                    Height = height,
                    MinimumSize = new Size(0, height),
                    Multiline = multiline,
                    ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None,
                    WordWrap = true,
                    Dock = DockStyle.Fill
                };
                return box;
            }

            void ConfigureActionButton(Guna2Button button, string text, bool isPrimary)
            {
                button.Text = text;
                button.BorderRadius = 10;
                button.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
                button.Size = new Size(isPrimary ? 150 : 120, 42);
                button.Cursor = Cursors.Hand;
                button.Image = null;
                button.DisabledState.FillColor = Color.FromArgb(226, 232, 240);
                button.DisabledState.ForeColor = Color.FromArgb(148, 163, 184);

                if (isPrimary)
                {
                    button.FillColor = Color.FromArgb(37, 99, 235);
                    button.ForeColor = Color.White;
                    button.BorderThickness = 0;
                }
                else
                {
                    button.FillColor = Color.White;
                    button.ForeColor = Color.FromArgb(30, 64, 175);
                    button.BorderColor = Color.FromArgb(191, 219, 254);
                    button.BorderThickness = 1;
                }
            }

            #endregion
        }

        private void HookEvents()
        {
            btnSave.Click += BtnSave_Click;
            btnClose.Click += (s, _) => Close();
        }

        private void LoadHouseData()
        {
            txtHouseCode.Text = house.Code;
            txtHouseName.Text = house.Name;
            txtAddress.Text = house.Address;
            txtArea.Text = house.Area?.ToString("0.##") ?? string.Empty;
            txtFloors.Text = house.FloorCount?.ToString() ?? string.Empty;
            txtRooms.Text = house.RoomCount.ToString();
            txtNotes.Text = house.Notes;

            string createdAt = house.CreatedAt != default
                ? house.CreatedAt.ToString("dd/MM/yyyy HH:mm")
                : "Không rõ";
            string updatedAt = house.UpdatedAt.HasValue
                ? house.UpdatedAt.Value.ToString("dd/MM/yyyy HH:mm")
                : "Chưa cập nhật";
            lblAuditInfo.Text = $"Tạo: {createdAt} • Cập nhật gần nhất: {updatedAt}";
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (!ValidateInputs(out decimal? area, out int? floors, out int rooms))
            {
                return;
            }

            house.Code = txtHouseCode.Text.Trim();
            house.Name = txtHouseName.Text.Trim();
            house.Address = txtAddress.Text.Trim();
            house.Area = area;
            house.FloorCount = floors;
            house.RoomCount = rooms;
            house.Notes = string.IsNullOrWhiteSpace(txtNotes.Text) ? string.Empty : txtNotes.Text.Trim();

            try
            {
                houseService.UpdateHouse(house);
                MessageBox.Show("Cập nhật thông tin nhà thành công!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể cập nhật nhà.\nChi tiết: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateInputs(out decimal? area, out int? floors, out int rooms)
        {
            area = null;
            floors = null;
            rooms = house.RoomCount;

            if (string.IsNullOrWhiteSpace(txtHouseName.Text))
            {
                MessageBox.Show("Vui lòng nhập tên nhà.", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHouseName.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtAddress.Text))
            {
                MessageBox.Show("Vui lòng nhập địa chỉ.", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtAddress.Focus();
                return false;
            }

            if (!string.IsNullOrWhiteSpace(txtArea.Text))
            {
                if (!decimal.TryParse(txtArea.Text, out decimal parsedArea) || parsedArea < 0)
                {
                    MessageBox.Show("Diện tích phải là số không âm.", "Sai định dạng", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtArea.Focus();
                    return false;
                }

                area = parsedArea;
            }

            if (!string.IsNullOrWhiteSpace(txtFloors.Text))
            {
                if (!int.TryParse(txtFloors.Text, out int parsedFloors) || parsedFloors < 0)
                {
                    MessageBox.Show("Số tầng phải là số nguyên không âm.", "Sai định dạng", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtFloors.Focus();
                    return false;
                }

                floors = parsedFloors;
            }

            if (!int.TryParse(txtRooms.Text, out rooms) || rooms < 0)
            {
                MessageBox.Show("Số phòng phải là số nguyên không âm.", "Sai định dạng", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtRooms.Focus();
                return false;
            }

            return true;
        }
    }
}
