using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using QLTN.Models;
using QLTN.Services;
using QLTN.Utilities;

namespace QLTN.Forms
{
    public partial class FormInfRoom : Form
    {
        private readonly RoomService roomService = new RoomService();
        private readonly Room room;
        private bool isEditMode;
        private readonly Dictionary<Guna2CheckBox, string> amenityMap = new Dictionary<Guna2CheckBox, string>();

        public FormInfRoom(Room room)
        {
            this.room = room ?? throw new ArgumentNullException(nameof(room));
            InitializeComponent();
            ConfigureResponsiveLayout();
            InitializeAmenities();
            ConfigureForm();
            HookEvents();
            LoadRoomData();
        }

        private void ConfigureResponsiveLayout()
        {
            panelMain.AutoScroll = true;
            panelMain.AutoScrollMargin = new Size(0, 20);

            TableLayoutPanel contentLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0, 16, 0, 16)
            };
            contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            panelMain.SuspendLayout();
            panelMain.Controls.Remove(panelLeft);
            panelMain.Controls.Remove(panelRight);

            panelLeft.Dock = DockStyle.Fill;
            panelRight.Dock = DockStyle.Fill;

            contentLayout.Controls.Add(panelLeft, 0, 0);
            contentLayout.Controls.Add(panelRight, 1, 0);

            panelMain.Controls.Add(contentLayout);

            lblTitle.Dock = DockStyle.Top;
            lblTitle.Margin = new Padding(0, 0, 0, 16);
            lblTitle.TextAlign = ContentAlignment.MiddleLeft;

            panelButtons.Dock = DockStyle.Bottom;
            panelButtons.Padding = new Padding(0, 8, 0, 8);
            panelButtons.BringToFront();
            ConfigureButtonPanelLayout();

            panelMain.ResumeLayout();
        }

        private void ConfigureButtonPanelLayout()
        {
            TableLayoutPanel buttonLayout = new TableLayoutPanel
            {
                ColumnCount = 3,
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };
            buttonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            buttonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            buttonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
            buttonLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            SetupActionButton(btnBack);
            SetupActionButton(btnEdit);
            SetupActionButton(btnSave);

            buttonLayout.Controls.Add(btnBack, 0, 0);
            buttonLayout.Controls.Add(btnEdit, 1, 0);
            buttonLayout.Controls.Add(btnSave, 2, 0);

            panelButtons.Controls.Clear();
            panelButtons.Controls.Add(buttonLayout);
        }

        private static void SetupActionButton(Guna2Button button)
        {
            if (button == null)
            {
                return;
            }

            button.Dock = DockStyle.None;
            button.Anchor = AnchorStyles.None;
            button.Margin = new Padding(12, 0, 12, 0);
            button.MinimumSize = new Size(0, 49);
        }

        private void InitializeAmenities()
        {
            amenityMap.Add(chkRefrigerator, "Tủ lạnh");
            amenityMap.Add(chkAirConditioner, "Máy lạnh");
            amenityMap.Add(chkWashingMachine, "Máy giặt");
            amenityMap.Add(chkTable, "Bàn");
            amenityMap.Add(chkWardrobe, "Tủ áo");
            amenityMap.Add(chkChair, "Ghế");
        }

        private void ConfigureForm()
        {
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;

            cmbStatus.Items.Clear();
            cmbStatus.Items.AddRange(new object[] { "Trống", "Đang thuê", "Dự kiến", "Đang sửa", "Bảo trì" });
        }

        private void HookEvents()
        {
            btnEdit.Click += BtnEdit_Click;
            btnSave.Click += BtnSave_Click;
            btnBack.Click += (s, _) => Close();
            checkNone.CheckedChanged += CheckNone_CheckedChanged;
        }

        private void LoadRoomData()
        {
            txtRoomCode.Text = room.Code;
            txtArea.Text = room.Area?.ToString("0.##") ?? string.Empty;
            txtRentPrice.Text = room.RentPrice.ToString("0");
            txtNotes.Text = room.Notes;
            lblTitle.Text = $"Phòng {room.Code}";

            cmbStatus.SelectedItem = MapStatusToDisplay(room.Status);
            ApplyAmenities(room.Amenities);
            SetControlsReadOnly(true);
        }

        private void ApplyAmenities(string amenities)
        {
            foreach (Guna2CheckBox checkbox in amenityMap.Keys)
            {
                checkbox.CheckedChanged -= AmenityCheckBox_CheckedChanged;
                checkbox.Checked = false;
            }

            checkNone.CheckedChanged -= CheckNone_CheckedChanged;
            checkNone.Checked = false;

            if (!string.IsNullOrWhiteSpace(amenities))
            {
                string[] tokens = amenities.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(item => item.Trim())
                    .ToArray();

                foreach (KeyValuePair<Guna2CheckBox, string> pair in amenityMap)
                {
                    if (tokens.Any(token => AmenityEquals(token, pair.Value)))
                    {
                        pair.Key.Checked = true;
                    }
                }

                checkNone.Checked = amenityMap.Keys.All(cb => !cb.Checked);
            }
            else
            {
                checkNone.Checked = true;
            }

            foreach (Guna2CheckBox checkbox in amenityMap.Keys)
            {
                checkbox.CheckedChanged += AmenityCheckBox_CheckedChanged;
            }

            checkNone.CheckedChanged += CheckNone_CheckedChanged;
        }

        private void BtnEdit_Click(object sender, EventArgs e)
        {
            isEditMode = !isEditMode;
            SetControlsReadOnly(!isEditMode);

            if (!isEditMode)
            {
                LoadRoomData();
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (!isEditMode)
            {
                return;
            }

            if (!ValidateInputs(out double? area, out decimal rentPrice, out RoomStatus status))
            {
                return;
            }

            room.Area = area;
            room.RentPrice = rentPrice;
            room.Status = status;
            room.Notes = txtNotes.Text.Trim();
            room.Amenities = CollectAmenities();

            try
            {
                roomService.UpdateRoom(room);
                MessageBox.Show("Đã cập nhật thông tin phòng thành công.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                isEditMode = false;
                SetControlsReadOnly(true);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể cập nhật phòng.\nChi tiết: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateInputs(out double? area, out decimal rentPrice, out RoomStatus status)
        {
            area = null;
            rentPrice = 0;
            status = RoomStatus.Vacant;

            if (!string.IsNullOrWhiteSpace(txtArea.Text))
            {
                if (!double.TryParse(txtArea.Text, out double parsedArea) || parsedArea < 0)
                {
                    MessageBox.Show("Diện tích phải là số không âm.", "Dữ liệu không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtArea.Focus();
                    return false;
                }

                area = parsedArea;
            }

            if (!decimal.TryParse(txtRentPrice.Text, out rentPrice) || rentPrice < 0)
            {
                MessageBox.Show("Tiền thuê phải là số không âm.", "Dữ liệu không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtRentPrice.Focus();
                return false;
            }

            status = ParseStatus(cmbStatus.SelectedItem as string);
            return true;
        }

        private string CollectAmenities()
        {
            if (checkNone.Checked)
            {
                return "Không có nội thất";
            }

            List<string> amenities = new List<string>();
            foreach (KeyValuePair<Guna2CheckBox, string> pair in amenityMap)
            {
                if (pair.Key.Checked)
                {
                    amenities.Add(pair.Value);
                }
            }

            return string.Join(", ", amenities);
        }

        private static bool AmenityEquals(string source, string target)
        {
            string normalizedSource = InputSanitizer.RemoveDiacritics(source ?? string.Empty).Trim().ToLowerInvariant();
            string normalizedTarget = InputSanitizer.RemoveDiacritics(target ?? string.Empty).Trim().ToLowerInvariant();
            return normalizedSource == normalizedTarget;
        }

        private void SetControlsReadOnly(bool readOnly)
        {
            txtRoomCode.ReadOnly = true;
            txtArea.ReadOnly = readOnly;
            txtRentPrice.ReadOnly = readOnly;
            txtNotes.ReadOnly = readOnly;
            cmbStatus.Enabled = !readOnly;
            checkNone.Enabled = !readOnly;

            foreach (Guna2CheckBox checkbox in amenityMap.Keys)
            {
                checkbox.Enabled = !readOnly;
            }

            btnSave.Visible = !readOnly;
            btnEdit.Text = readOnly ? "Chỉnh sửa" : "Huỷ";
            btnEdit.FillColor = readOnly ? Color.FromArgb(155, 89, 182) : Color.FromArgb(231, 76, 60);
        }

        private static string MapStatusToDisplay(RoomStatus status)
        {
            switch (status)
            {
                case RoomStatus.Occupied:
                    return "Đang thuê";
                case RoomStatus.Reserved:
                    return "Dự kiến";
                case RoomStatus.UnderRepair:
                    return "Đang sửa";
                case RoomStatus.Maintenance:
                    return "Bảo trì";
                default:
                    return "Trống";
            }
        }

        private static RoomStatus ParseStatus(string display)
        {
            if (string.IsNullOrWhiteSpace(display))
            {
                return RoomStatus.Vacant;
            }

            string normalized = InputSanitizer.RemoveDiacritics(display).Trim().ToLowerInvariant();
            if (normalized.Contains("thue"))
            {
                return RoomStatus.Occupied;
            }

            if (normalized.Contains("du") || normalized.Contains("kien"))
            {
                return RoomStatus.Reserved;
            }

            if (normalized.Contains("sua"))
            {
                return RoomStatus.UnderRepair;
            }

            if (normalized.Contains("bao") || normalized.Contains("tri"))
            {
                return RoomStatus.Maintenance;
            }

            return RoomStatus.Vacant;
        }

        private void AmenityCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            if (checkNone.Checked)
            {
                checkNone.CheckedChanged -= CheckNone_CheckedChanged;
                checkNone.Checked = false;
                checkNone.CheckedChanged += CheckNone_CheckedChanged;
            }
        }

        private void CheckNone_CheckedChanged(object sender, EventArgs e)
        {
            if (checkNone.Checked)
            {
                foreach (Guna2CheckBox checkbox in amenityMap.Keys)
                {
                    checkbox.CheckedChanged -= AmenityCheckBox_CheckedChanged;
                    checkbox.Checked = false;
                    checkbox.CheckedChanged += AmenityCheckBox_CheckedChanged;
                }
            }
        }
    }
}


