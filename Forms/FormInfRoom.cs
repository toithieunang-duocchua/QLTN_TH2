using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using QLTN.Models;
using QLTN.Services;
using QLTN.Utilities;
using QLTN.Database;

namespace QLTN.Forms
{
    public partial class FormInfRoom : Form
    {
        private readonly RoomService roomService = new RoomService();
        private readonly TenantService tenantService = new TenantService();
        private readonly Room room;
        private bool isEditMode;
        private readonly Dictionary<Guna2CheckBox, string> amenityMap = new Dictionary<Guna2CheckBox, string>();
        
        // Controls
        private Guna2TextBox txtRoomCode;
        private Guna2ComboBox cmbStatus;
        private Guna2TextBox txtArea;
        private Guna2TextBox txtRentPrice;
        private Guna2ComboBox cmbVehicle;
        private Guna2NumericUpDown numVehicleCount;
        private Label lblVehicleInfo;
        private Label lblContractPeriod;
        private Guna2Button btnTenants;
        private Guna2Button btnBack;
        private Guna2Button btnEdit;
        private Guna2Button btnSave;
        
        // Amenity checkboxes
        private Guna2CheckBox chkRefrigerator;
        private Guna2CheckBox chkAirConditioner;
        private Guna2CheckBox chkWashingMachine;
        private Guna2CheckBox chkTable;
        private Guna2CheckBox chkWardrobe;
        private Guna2CheckBox chkChair;
        private Guna2CheckBox checkNone;

        public FormInfRoom(Room room)
        {
            this.room = room ?? throw new ArgumentNullException(nameof(room));
            InitializeShell();
            BuildNewLayout();
            InitializeAmenities();
            ConfigureForm();
            HookEvents();
            LoadRoomData();
        }

        private void InitializeShell()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(8F, 16F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(700, 650);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Chi tiết phòng";
            BackColor = Color.White;
            ResumeLayout(false);
        }

        private void BuildNewLayout()
        {
            // Main panel với padding
            Panel mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(30, 20, 30, 20),
                AutoScroll = true
            };
            Controls.Add(mainPanel);

            // Title
            Label lblTitle = new Label
            {
                Text = $"Phòng {room.Code}",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235),
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 20)
            };
            mainPanel.Controls.Add(lblTitle);

            // Content panel
            TableLayoutPanel contentPanel = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 7
            };
            contentPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
            contentPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            
            int row = 0;
            
            // Mã phòng
            AddField(contentPanel, "Mã phòng", out txtRoomCode, row, 0, 1);
            txtRoomCode.ReadOnly = true;
            txtRoomCode.FillColor = Color.FromArgb(240, 240, 240);
            
            // Trạng thái
            AddComboField(contentPanel, "Trạng thái", out cmbStatus, row, 1);
            row++;
            
            // Diện tích
            AddField(contentPanel, "Diện tích (m²)", out txtArea, row, 0);
            
            // Giá thuê
            AddField(contentPanel, "Giá thuê (VNĐ)", out txtRentPrice, row, 1);
            row++;
            
            // Nội thất
            Label lblFurniture = new Label
            {
                Text = "Nội thất:",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 10, 0, 5),
                TextAlign = ContentAlignment.MiddleLeft
            };
            contentPanel.Controls.Add(lblFurniture, 0, row);
            Panel furniturePanel = CreateFurniturePanel();
            contentPanel.Controls.Add(furniturePanel, 1, row);
            row++;
            
            // Phương tiện
            AddComboField(contentPanel, "Phương tiện", out cmbVehicle, row, 0);
            FlowLayoutPanel vehicleFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            numVehicleCount = new Guna2NumericUpDown
            {
                Minimum = 0,
                Maximum = 10,
                Value = 0,
                Font = new Font("Segoe UI", 10),
                Size = new Size(80, 36),
                Enabled = false,
                Margin = new Padding(0, 5, 10, 5)
            };
            lblVehicleInfo = new Label
            {
                Text = "Số xe: 0",
                AutoSize = true,
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(100, 116, 139),
                Margin = new Padding(0, 10, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft
            };
            vehicleFlow.Controls.Add(numVehicleCount);
            vehicleFlow.Controls.Add(lblVehicleInfo);
            contentPanel.Controls.Add(vehicleFlow, 1, row);
            row++;
            
            // Thời gian hợp đồng
            Label lblContract = new Label
            {
                Text = "Hợp đồng:",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 10, 0, 5),
                TextAlign = ContentAlignment.MiddleLeft
            };
            contentPanel.Controls.Add(lblContract, 0, row);
            lblContractPeriod = new Label
            {
                Text = "Thời gian hợp đồng: Chưa có",
                AutoSize = true,
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(100, 116, 139),
                Margin = new Padding(0, 10, 0, 5),
                TextAlign = ContentAlignment.MiddleLeft
            };
            contentPanel.Controls.Add(lblContractPeriod, 1, row);
            row++;
            
            // Button Người thuê
            btnTenants = new Guna2Button
            {
                Text = "Người thuê",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                FillColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White,
                BorderRadius = 8,
                Size = new Size(150, 40),
                Enabled = false
            };
            contentPanel.Controls.Add(new Label { Text = "", AutoSize = true }, 0, row);
            contentPanel.Controls.Add(btnTenants, 1, row);
            
            mainPanel.Controls.Add(contentPanel);
            contentPanel.Location = new Point(0, lblTitle.Bottom + 10);
            contentPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            
            // Buttons panel
            Panel buttonsPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 70,
                Padding = new Padding(30, 15, 30, 15),
                BackColor = Color.FromArgb(249, 250, 251)
            };
            Controls.Add(buttonsPanel);
            
            FlowLayoutPanel buttonFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true
            };
            
            btnSave = new Guna2Button
            {
                Text = "Xác nhận",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                FillColor = Color.FromArgb(46, 204, 113),
                ForeColor = Color.White,
                BorderRadius = 8,
                Size = new Size(120, 40),
                Visible = false,
                Margin = new Padding(10, 0, 0, 0)
            };
            
            btnEdit = new Guna2Button
            {
                Text = "Chỉnh sửa",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                FillColor = Color.FromArgb(155, 89, 182),
                ForeColor = Color.White,
                BorderRadius = 8,
                Size = new Size(120, 40),
                Margin = new Padding(10, 0, 0, 0)
            };
            
            btnBack = new Guna2Button
            {
                Text = "Quay lại",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                FillColor = Color.FromArgb(149, 165, 166),
                ForeColor = Color.White,
                BorderRadius = 8,
                Size = new Size(120, 40),
                Margin = new Padding(10, 0, 0, 0)
            };
            
            buttonFlow.Controls.Add(btnSave);
            buttonFlow.Controls.Add(btnEdit);
            buttonFlow.Controls.Add(btnBack);
            buttonsPanel.Controls.Add(buttonFlow);
        }

        private void AddField(TableLayoutPanel panel, string label, out Guna2TextBox textBox, int row, int col, int colSpan = 1)
        {
            Label lbl = new Label
            {
                Text = label + ":",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 10, 0, 5),
                TextAlign = ContentAlignment.MiddleLeft
            };
            panel.Controls.Add(lbl, col, row);
            
            textBox = new Guna2TextBox
            {
                BorderRadius = 8,
                Font = new Font("Segoe UI", 10),
                Dock = DockStyle.Fill,
                ReadOnly = true,
                FillColor = Color.FromArgb(240, 240, 240),
                Margin = new Padding(0, 5, 0, 5)
            };
            panel.Controls.Add(textBox, col + 1, row);
            if (colSpan > 1)
            {
                panel.SetColumnSpan(textBox, colSpan);
            }
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        private void AddComboField(TableLayoutPanel panel, string label, out Guna2ComboBox combo, int row, int col)
        {
            Label lbl = new Label
            {
                Text = label + ":",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 10, 0, 5),
                TextAlign = ContentAlignment.MiddleLeft
            };
            panel.Controls.Add(lbl, col, row);
            
            combo = new Guna2ComboBox
            {
                BorderRadius = 8,
                Font = new Font("Segoe UI", 10),
                Dock = DockStyle.Fill,
                Enabled = false,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Margin = new Padding(0, 5, 0, 5)
            };
            panel.Controls.Add(combo, col + 1, row);
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        private Panel CreateFurniturePanel()
        {
            Panel panel = new Panel { AutoSize = true, Dock = DockStyle.Fill };
            FlowLayoutPanel flow = new FlowLayoutPanel
            {
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true
            };
            
            chkRefrigerator = CreateCheckBox("Tủ lạnh");
            chkAirConditioner = CreateCheckBox("Máy lạnh");
            chkWashingMachine = CreateCheckBox("Máy giặt");
            chkTable = CreateCheckBox("Bàn");
            chkWardrobe = CreateCheckBox("Tủ áo");
            chkChair = CreateCheckBox("Ghế");
            checkNone = CreateCheckBox("Không có nội thất");
            
            flow.Controls.Add(chkRefrigerator);
            flow.Controls.Add(chkAirConditioner);
            flow.Controls.Add(chkWashingMachine);
            flow.Controls.Add(chkTable);
            flow.Controls.Add(chkWardrobe);
            flow.Controls.Add(chkChair);
            flow.Controls.Add(checkNone);
            
            panel.Controls.Add(flow);
            return panel;
        }

        private Guna2CheckBox CreateCheckBox(string text)
        {
            return new Guna2CheckBox
            {
                Text = text,
                Font = new Font("Segoe UI", 9),
                AutoSize = true,
                Enabled = false,
                Margin = new Padding(5, 5, 15, 5)
            };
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
            cmbStatus.Items.AddRange(new object[] { "Trống", "Đang thuê", "Dự kiến", "Đang sửa", "Bảo trì" });
            cmbVehicle.Items.AddRange(new object[] { "Không có", "Có xe" });
        }

        private void HookEvents()
        {
            btnEdit.Click += BtnEdit_Click;
            btnSave.Click += BtnSave_Click;
            btnBack.Click += (s, _) => Close();
            btnTenants.Click += BtnTenants_Click;
            cmbVehicle.SelectedIndexChanged += CmbVehicle_SelectedIndexChanged;
            numVehicleCount.ValueChanged += NumVehicleCount_ValueChanged;
            checkNone.CheckedChanged += CheckNone_CheckedChanged;
        }

        private void LoadRoomData()
        {
            txtRoomCode.Text = room.Code;
            txtArea.Text = room.Area?.ToString("0.##") ?? string.Empty;
            txtRentPrice.Text = room.RentPrice.ToString("N0");
            cmbStatus.SelectedItem = MapStatusToDisplay(room.Status);
            ApplyAmenities(room.Amenities);
            
            // Load vehicle data
            LoadVehicleData();
            
            // Load contract data
            LoadContractData();
            
            // Load tenant count
            int tenantCount = GetTenantCount();
            btnTenants.Enabled = tenantCount > 0;
            if (tenantCount > 0)
            {
                btnTenants.Text = $"Người thuê ({tenantCount})";
            }
            
            isEditMode = false;
            SetControlsReadOnly(true);
        }

        private void LoadVehicleData()
        {
            try
            {
                const string query = @"
SELECT COUNT(*) as VehicleCount
FROM thongtinxe AS tx
INNER JOIN hopdong AS hd ON hd.id = tx.idHopDong
INNER JOIN phong AS p ON p.id = hd.idPhong
WHERE p.id = @RoomId AND tx.tinhTrangSuDung = N'Đang gửi'";
                
                SqlParameter[] parameters = { new SqlParameter("@RoomId", room.Id) };
                object result = DatabaseConnection.Instance.ExecuteScalar(query, parameters);
                int vehicleCount = result != null ? Convert.ToInt32(result) : 0;
                
                if (vehicleCount > 0)
                {
                    cmbVehicle.SelectedIndex = 1; // "Có xe"
                    numVehicleCount.Value = vehicleCount;
                    numVehicleCount.Maximum = GetTenantCount();
                    UpdateVehicleInfo();
                }
                else
                {
                    cmbVehicle.SelectedIndex = 0; // "Không có"
                    numVehicleCount.Value = 0;
                }
            }
            catch
            {
                cmbVehicle.SelectedIndex = 0;
                numVehicleCount.Value = 0;
            }
        }

        private void LoadContractData()
        {
            try
            {
                const string query = @"
SELECT TOP 1 hd.ngayBatDau, hd.ngayKetThuc, hd.trangThai
FROM hopdong AS hd
INNER JOIN phong AS p ON p.id = hd.idPhong
WHERE p.id = @RoomId AND hd.trangThai = N'Dang hieu luc'
ORDER BY hd.ngayBatDau DESC";
                
                SqlParameter[] parameters = { new SqlParameter("@RoomId", room.Id) };
                DataTable table = DatabaseConnection.Instance.ExecuteQuery(query, parameters);
                
                if (table.Rows.Count > 0)
                {
                    DataRow row = table.Rows[0];
                    DateTime start = row.Field<DateTime>("ngayBatDau");
                    DateTime end = row.Field<DateTime>("ngayKetThuc");
                    lblContractPeriod.Text = $"Thời gian hợp đồng: {start:dd/MM/yyyy} - {end:dd/MM/yyyy}";
                }
                else
                {
                    lblContractPeriod.Text = "Thời gian hợp đồng: Chưa có";
                }
            }
            catch
            {
                lblContractPeriod.Text = "Thời gian hợp đồng: Chưa có";
            }
        }

        private int GetTenantCount()
        {
            try
            {
                const string query = @"
SELECT COUNT(DISTINCT hd.idNguoiDaiDien) as TenantCount
FROM hopdong AS hd
INNER JOIN phong AS p ON p.id = hd.idPhong
WHERE p.id = @RoomId AND hd.trangThai = N'Dang hieu luc'";
                
                SqlParameter[] parameters = { new SqlParameter("@RoomId", room.Id) };
                object result = DatabaseConnection.Instance.ExecuteScalar(query, parameters);
                return result != null ? Convert.ToInt32(result) : 0;
            }
            catch
            {
                return 0;
            }
        }

        private void ApplyAmenities(string amenities)
        {
            foreach (Guna2CheckBox checkbox in amenityMap.Keys)
            {
                checkbox.Checked = false;
            }
            checkNone.Checked = false;

            if (!string.IsNullOrWhiteSpace(amenities) && !amenities.Contains("Không có nội thất"))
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
            }
            else
            {
                checkNone.Checked = true;
            }
        }

        private static bool AmenityEquals(string source, string target)
        {
            string normalizedSource = InputSanitizer.RemoveDiacritics(source ?? string.Empty).Trim().ToLowerInvariant();
            string normalizedTarget = InputSanitizer.RemoveDiacritics(target ?? string.Empty).Trim().ToLowerInvariant();
            return normalizedSource == normalizedTarget;
        }

        private void SetControlsReadOnly(bool readOnly)
        {
            txtArea.ReadOnly = readOnly;
            txtRentPrice.ReadOnly = readOnly;
            cmbStatus.Enabled = !readOnly;
            
            Color backColor = readOnly ? Color.FromArgb(240, 240, 240) : Color.White;
            txtArea.FillColor = backColor;
            txtRentPrice.FillColor = backColor;
            
            foreach (Guna2CheckBox checkbox in amenityMap.Keys)
            {
                checkbox.Enabled = !readOnly;
            }
            checkNone.Enabled = !readOnly;
            
            cmbVehicle.Enabled = !readOnly;
            numVehicleCount.Enabled = !readOnly && cmbVehicle.SelectedIndex == 1;
            
            btnSave.Visible = !readOnly;
            btnEdit.Text = readOnly ? "Chỉnh sửa" : "Huỷ";
            btnEdit.FillColor = readOnly ? Color.FromArgb(155, 89, 182) : Color.FromArgb(231, 76, 60);
        }

        private void BtnEdit_Click(object sender, EventArgs e)
        {
            if (!isEditMode)
            {
                isEditMode = true;
                SetControlsReadOnly(false);
                txtArea.Focus();
            }
            else
            {
                isEditMode = false;
                LoadRoomData();
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (!isEditMode) return;

            if (!ValidateInputs(out double? area, out decimal rentPrice, out RoomStatus status))
            {
                return;
            }

            // Validate vehicle count
            int tenantCount = GetTenantCount();
            if (cmbVehicle.SelectedIndex == 1 && numVehicleCount.Value > tenantCount)
            {
                MessageBox.Show($"Số xe không được vượt quá số người thuê ({tenantCount} người).", 
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            room.Area = area;
            room.RentPrice = rentPrice;
            room.Status = status;
            room.Amenities = CollectAmenities();

            try
            {
                roomService.UpdateRoom(room);
                
                // Update vehicle count in database
                UpdateVehicleInDatabase();
                
                MessageBox.Show("Đã cập nhật thông tin phòng thành công.", "Thành công", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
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

        private void UpdateVehicleInDatabase()
        {
            try
            {
                // Get current vehicle count from database
                const string getCurrentQuery = @"
SELECT COUNT(*) as VehicleCount
FROM thongtinxe AS tx
INNER JOIN hopdong AS hd ON hd.id = tx.idHopDong
INNER JOIN phong AS p ON p.id = hd.idPhong
WHERE p.id = @RoomId AND tx.tinhTrangSuDung = N'Đang gửi'";
                
                SqlParameter[] getParams = { new SqlParameter("@RoomId", room.Id) };
                object currentResult = DatabaseConnection.Instance.ExecuteScalar(getCurrentQuery, getParams);
                int currentCount = currentResult != null ? Convert.ToInt32(currentResult) : 0;
                int newCount = (int)numVehicleCount.Value;
                
                if (cmbVehicle.SelectedIndex == 0) // "Không có"
                {
                    // Set all vehicles to inactive
                    const string updateQuery = @"
UPDATE tx
SET tx.tinhTrangSuDung = N'Ngừng sử dụng',
    tx.ngayCapNhat = GETDATE()
FROM thongtinxe AS tx
INNER JOIN hopdong AS hd ON hd.id = tx.idHopDong
INNER JOIN phong AS p ON p.id = hd.idPhong
WHERE p.id = @RoomId AND tx.tinhTrangSuDung = N'Đang gửi'";
                    
                    DatabaseConnection.Instance.ExecuteNonQuery(updateQuery, getParams);
                }
                // Note: Adding vehicles would require more complex logic with tenant selection
                // For now, we only handle disabling vehicles when set to "Không có"
            }
            catch (Exception ex)
            {
                // Log error but don't block the room update
                System.Diagnostics.Debug.WriteLine($"Error updating vehicle: {ex.Message}");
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
                    MessageBox.Show("Diện tích phải là số không âm.", "Dữ liệu không hợp lệ", 
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtArea.Focus();
                    return false;
                }
                area = parsedArea;
            }

            if (!decimal.TryParse(txtRentPrice.Text.Replace(",", "").Replace(".", ""), out rentPrice) || rentPrice < 0)
            {
                MessageBox.Show("Giá thuê phải là số không âm.", "Dữ liệu không hợp lệ", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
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

        private static string MapStatusToDisplay(RoomStatus status)
        {
            switch (status)
            {
                case RoomStatus.Occupied: return "Đang thuê";
                case RoomStatus.Reserved: return "Dự kiến";
                case RoomStatus.UnderRepair: return "Đang sửa";
                case RoomStatus.Maintenance: return "Bảo trì";
                default: return "Trống";
            }
        }

        private static RoomStatus ParseStatus(string display)
        {
            if (string.IsNullOrWhiteSpace(display))
            {
                return RoomStatus.Vacant;
            }

            string normalized = InputSanitizer.RemoveDiacritics(display).Trim().ToLowerInvariant();
            if (normalized.Contains("thue")) return RoomStatus.Occupied;
            if (normalized.Contains("du") || normalized.Contains("kien")) return RoomStatus.Reserved;
            if (normalized.Contains("sua")) return RoomStatus.UnderRepair;
            if (normalized.Contains("bao") || normalized.Contains("tri")) return RoomStatus.Maintenance;
            return RoomStatus.Vacant;
        }

        private void CmbVehicle_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbVehicle.SelectedIndex == 1) // "Có xe"
            {
                numVehicleCount.Enabled = isEditMode;
                int tenantCount = GetTenantCount();
                numVehicleCount.Maximum = tenantCount;
                if (numVehicleCount.Value > tenantCount)
                {
                    numVehicleCount.Value = tenantCount;
                }
            }
            else
            {
                numVehicleCount.Enabled = false;
                numVehicleCount.Value = 0;
            }
            UpdateVehicleInfo();
        }

        private void NumVehicleCount_ValueChanged(object sender, EventArgs e)
        {
            UpdateVehicleInfo();
        }

        private void UpdateVehicleInfo()
        {
            int count = (int)numVehicleCount.Value;
            int tenantCount = GetTenantCount();
            lblVehicleInfo.Text = $"Số xe: {count} / {tenantCount} người";
            
            if (count > tenantCount)
            {
                lblVehicleInfo.ForeColor = Color.Red;
            }
            else
            {
                lblVehicleInfo.ForeColor = Color.FromArgb(100, 116, 139);
            }
        }

        private void CheckNone_CheckedChanged(object sender, EventArgs e)
        {
            if (checkNone.Checked)
            {
                foreach (Guna2CheckBox checkbox in amenityMap.Keys)
                {
                    checkbox.Checked = false;
                }
            }
        }

        private void BtnTenants_Click(object sender, EventArgs e)
        {
            try
            {
                FormMainSystem mainForm = Application.OpenForms.OfType<FormMainSystem>().FirstOrDefault();
                if (mainForm == null)
                {
                    MessageBox.Show("Không tìm thấy form chính.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Navigate to tenant form and filter by room
                FormTenant formTenant = new FormTenant
                {
                    TopLevel = false,
                    FormBorderStyle = FormBorderStyle.None,
                    Dock = DockStyle.Fill
                };
                
                mainForm.LoadFormIntoMainPanel(formTenant);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể mở trang người thuê.\nChi tiết: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
