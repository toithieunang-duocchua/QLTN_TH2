using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using QLTN.API.VietQR;
using QLTN.Database;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Forms
{
    /// <summary>
    /// Form tạo hóa đơn thanh toán với tính năng tự động tính tiền điện nước
    /// </summary>
    public sealed class FormCreateInvoice : Form
    {
        private readonly TenantService tenantService = new TenantService();
        private readonly RoomService roomService = new RoomService();

        private Guna2ComboBox cboRoom;
        private Guna2ComboBox cboTenant;
        private Guna2TextBox txtPeriod;
        private Guna2TextBox txtRoomRent;
        private Guna2TextBox txtElectricityIndex;
        private Guna2TextBox txtWaterIndex;
        private Guna2TextBox txtElectricityAmount;
        private Guna2TextBox txtWaterAmount;
        private Guna2TextBox txtTotalAmount;
        private Guna2TextBox txtDescription;
        private Guna2DateTimePicker dtpDueDate;
        private Label lblElectricityUnit;
        private Label lblWaterUnit;
        private Label lblTotalLabel;

        // Giá mặc định
        private const decimal ELECTRICITY_PRICE = 3500; // 3,500 VNĐ/kWh
        private const decimal WATER_PRICE = 15000; // 15,000 VNĐ/m³

        public FormCreateInvoice()
        {
            InitializeComponent();
            BuildLayout();
            LoadRooms();
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            Text = "Tạo hóa đơn mới";
            Size = new Size(600, 700);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ResumeLayout(false);
        }

        private void BuildLayout()
        {
            BackColor = Color.FromArgb(248, 249, 250);

            Guna2Panel mainPanel = new Guna2Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24),
                FillColor = BackColor
            };
            Controls.Add(mainPanel);

            // Header
            Label lblTitle = new Label
            {
                Text = "Tạo hóa đơn thanh toán",
                Font = new Font("Segoe UI Semibold", 20F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                Location = new Point(0, 0)
            };
            mainPanel.Controls.Add(lblTitle);

            Label lblSubtitle = new Label
            {
                Text = "Nhập thông tin hóa đơn và chỉ số điện nước để tự động tính tổng",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true,
                Location = new Point(0, 40)
            };
            mainPanel.Controls.Add(lblSubtitle);

            // Scrollable panel for form fields
            Guna2Panel scrollPanel = new Guna2Panel
            {
                Location = new Point(0, 70),
                Size = new Size(Width - 48, Height - 180),
                AutoScroll = true,
                FillColor = Color.White,
                BorderRadius = 12,
                Padding = new Padding(20)
            };
            mainPanel.Controls.Add(scrollPanel);
            scrollPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            TableLayoutPanel formLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                ColumnStyles =
                {
                    new ColumnStyle(SizeType.Absolute, 150),
                    new ColumnStyle(SizeType.Percent, 100F)
                }
            };

            int row = 0;

            // Phòng
            formLayout.Controls.Add(CreateLabel("Phòng *:"), 0, row);
            cboRoom = CreateComboBox();
            cboRoom.SelectedIndexChanged += CboRoom_SelectedIndexChanged;
            formLayout.Controls.Add(cboRoom, 1, row++);
            formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

            // Người thuê
            formLayout.Controls.Add(CreateLabel("Người thuê:"), 0, row);
            cboTenant = CreateComboBox();
            cboTenant.Enabled = false;
            formLayout.Controls.Add(cboTenant, 1, row++);
            formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

            // Kỳ thanh toán
            formLayout.Controls.Add(CreateLabel("Kỳ thanh toán *:"), 0, row);
            txtPeriod = CreateTextBox();
            txtPeriod.PlaceholderText = "MM/yyyy (VD: 12/2024)";
            formLayout.Controls.Add(txtPeriod, 1, row++);
            formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

            // Hạn thanh toán
            formLayout.Controls.Add(CreateLabel("Hạn thanh toán *:"), 0, row);
            dtpDueDate = new Guna2DateTimePicker
            {
                BorderRadius = 8,
                Size = new Size(300, 40),
                Font = new Font("Segoe UI", 10F),
                Value = DateTime.Now.AddDays(7)
            };
            formLayout.Controls.Add(dtpDueDate, 1, row++);
            formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

            // Tiền phòng
            formLayout.Controls.Add(CreateLabel("Tiền phòng (VNĐ):"), 0, row);
            txtRoomRent = CreateTextBox();
            txtRoomRent.PlaceholderText = "0";
            txtRoomRent.TextChanged += CalculateTotal;
            txtRoomRent.KeyPress += NumericOnly_KeyPress;
            formLayout.Controls.Add(txtRoomRent, 1, row++);
            formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

            // Chỉ số điện
            formLayout.Controls.Add(CreateLabel("Chỉ số điện (kWh):"), 0, row);
            Panel electricityPanel = new Panel { AutoSize = true };
            txtElectricityIndex = CreateTextBox();
            txtElectricityIndex.PlaceholderText = "0";
            txtElectricityIndex.TextChanged += TxtElectricityIndex_TextChanged;
            txtElectricityIndex.KeyPress += NumericOnly_KeyPress;
            electricityPanel.Controls.Add(txtElectricityIndex);
            lblElectricityUnit = new Label
            {
                Text = $"× {ELECTRICITY_PRICE:N0} đ/kWh =",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true,
                Location = new Point(txtElectricityIndex.Right + 8, 8)
            };
            electricityPanel.Controls.Add(lblElectricityUnit);
            txtElectricityAmount = CreateTextBox();
            txtElectricityAmount.PlaceholderText = "0";
            txtElectricityAmount.ReadOnly = true;
            txtElectricityAmount.BackColor = Color.FromArgb(248, 249, 250);
            txtElectricityAmount.Location = new Point(lblElectricityUnit.Right + 8, 0);
            electricityPanel.Controls.Add(txtElectricityAmount);
            formLayout.Controls.Add(electricityPanel, 1, row++);
            formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

            // Chỉ số nước
            formLayout.Controls.Add(CreateLabel("Chỉ số nước (m³):"), 0, row);
            Panel waterPanel = new Panel { AutoSize = true };
            txtWaterIndex = CreateTextBox();
            txtWaterIndex.PlaceholderText = "0";
            txtWaterIndex.TextChanged += TxtWaterIndex_TextChanged;
            txtWaterIndex.KeyPress += NumericOnly_KeyPress;
            waterPanel.Controls.Add(txtWaterIndex);
            lblWaterUnit = new Label
            {
                Text = $"× {WATER_PRICE:N0} đ/m³ =",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true,
                Location = new Point(txtWaterIndex.Right + 8, 8)
            };
            waterPanel.Controls.Add(lblWaterUnit);
            txtWaterAmount = CreateTextBox();
            txtWaterAmount.PlaceholderText = "0";
            txtWaterAmount.ReadOnly = true;
            txtWaterAmount.BackColor = Color.FromArgb(248, 249, 250);
            txtWaterAmount.Location = new Point(lblWaterUnit.Right + 8, 0);
            waterPanel.Controls.Add(txtWaterAmount);
            formLayout.Controls.Add(waterPanel, 1, row++);
            formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

            // Tổng tiền
            formLayout.Controls.Add(CreateLabel("Tổng tiền (VNĐ) *:"), 0, row);
            Panel totalPanel = new Panel { AutoSize = true };
            txtTotalAmount = CreateTextBox();
            txtTotalAmount.PlaceholderText = "0";
            txtTotalAmount.ReadOnly = true;
            txtTotalAmount.BackColor = Color.FromArgb(226, 232, 240);
            txtTotalAmount.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
            txtTotalAmount.ForeColor = Color.FromArgb(239, 68, 68);
            totalPanel.Controls.Add(txtTotalAmount);
            lblTotalLabel = new Label
            {
                Text = "đ",
                Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(239, 68, 68),
                AutoSize = true,
                Location = new Point(txtTotalAmount.Right + 8, 8)
            };
            totalPanel.Controls.Add(lblTotalLabel);
            formLayout.Controls.Add(totalPanel, 1, row++);
            formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

            // Ghi chú
            formLayout.Controls.Add(CreateLabel("Ghi chú:"), 0, row);
            txtDescription = new Guna2TextBox
            {
                BorderRadius = 8,
                Size = new Size(300, 80),
                Font = new Font("Segoe UI", 10F),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical
            };
            formLayout.Controls.Add(txtDescription, 1, row++);
            formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));

            scrollPanel.Controls.Add(formLayout);

            // Buttons
            FlowLayoutPanel buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(24),
                Height = 70
            };
            mainPanel.Controls.Add(buttonPanel);

            Guna2Button btnCancel = new Guna2Button
            {
                Text = "Hủy",
                Size = new Size(120, 40),
                BorderRadius = 8,
                Font = new Font("Segoe UI", 10F),
                FillColor = Color.FromArgb(226, 232, 240),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            btnCancel.Click += (s, e) => DialogResult = DialogResult.Cancel;
            buttonPanel.Controls.Add(btnCancel);

            Guna2Button btnSave = new Guna2Button
            {
                Text = "Tạo hóa đơn",
                Size = new Size(140, 40),
                BorderRadius = 8,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                FillColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White
            };
            btnSave.Click += BtnSave_Click;
            buttonPanel.Controls.Add(btnSave);

            // Set default period
            txtPeriod.Text = DateTime.Now.ToString("MM/yyyy");
        }

        private Label CreateLabel(string text)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI Semibold", 10F),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(0, 10, 0, 0)
            };
        }

        private Guna2ComboBox CreateComboBox()
        {
            return new Guna2ComboBox
            {
                BorderRadius = 8,
                Size = new Size(300, 40),
                Font = new Font("Segoe UI", 10F)
            };
        }

        private Guna2TextBox CreateTextBox()
        {
            return new Guna2TextBox
            {
                BorderRadius = 8,
                Size = new Size(200, 40),
                Font = new Font("Segoe UI", 10F)
            };
        }

        private void NumericOnly_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void TxtElectricityIndex_TextChanged(object sender, EventArgs e)
        {
            if (decimal.TryParse(txtElectricityIndex.Text, out decimal index))
            {
                decimal amount = index * ELECTRICITY_PRICE;
                txtElectricityAmount.Text = amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
            }
            else
            {
                txtElectricityAmount.Text = "0";
            }
            CalculateTotal(sender, e);
        }

        private void TxtWaterIndex_TextChanged(object sender, EventArgs e)
        {
            if (decimal.TryParse(txtWaterIndex.Text, out decimal index))
            {
                decimal amount = index * WATER_PRICE;
                txtWaterAmount.Text = amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
            }
            else
            {
                txtWaterAmount.Text = "0";
            }
            CalculateTotal(sender, e);
        }

        private void CalculateTotal(object sender, EventArgs e)
        {
            decimal total = 0;

            // Tiền phòng
            if (decimal.TryParse(txtRoomRent.Text, out decimal roomRent))
            {
                total += roomRent;
            }

            // Tiền điện
            if (decimal.TryParse(txtElectricityAmount.Text.Replace(",", ""), NumberStyles.Number, CultureInfo.GetCultureInfo("vi-VN"), out decimal electricity))
            {
                total += electricity;
            }

            // Tiền nước
            if (decimal.TryParse(txtWaterAmount.Text.Replace(",", ""), NumberStyles.Number, CultureInfo.GetCultureInfo("vi-VN"), out decimal water))
            {
                total += water;
            }

            txtTotalAmount.Text = total.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
        }

        private void LoadRooms()
        {
            try
            {
                cboRoom.Items.Clear();
                cboRoom.Items.Add("-- Chọn phòng --");

                var houses = new HouseService().GetAllHouses();
                foreach (var house in houses)
                {
                    var rooms = roomService.GetRoomsByHouse(house.Id);
                    foreach (var room in rooms)
                    {
                        string displayText = $"{house.Name} - {room.Code}";
                        cboRoom.Items.Add(new ComboItem(displayText, room.Id));
                    }
                }

                cboRoom.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể tải danh sách phòng: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CboRoom_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboRoom.SelectedItem is ComboItem roomItem && roomItem.Value is int roomId)
            {
                try
                {
                    var room = roomService.GetRoomById(roomId);
                    if (room != null)
                    {
                        // Load tiền phòng mặc định
                        txtRoomRent.Text = room.RentPrice.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));

                        // Load người thuê đang ở phòng này
                        var tenants = tenantService.GetTenantSummaries();
                        var tenant = tenants.FirstOrDefault(t => t.RoomCode == room.Code);
                        
                        cboTenant.Items.Clear();
                        if (tenant != null)
                        {
                            cboTenant.Items.Add(new ComboItem($"{tenant.FullName} - {tenant.PhoneNumber}", tenant.Id));
                            cboTenant.SelectedIndex = 0;
                        }
                        else
                        {
                            cboTenant.Items.Add("-- Không có người thuê --");
                            cboTenant.SelectedIndex = 0;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Không thể tải thông tin phòng: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private async void BtnSave_Click(object sender, EventArgs e)
        {
            // Validation
            if (cboRoom.SelectedIndex <= 0)
            {
                MessageBox.Show("Vui lòng chọn phòng.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cboRoom.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtPeriod.Text))
            {
                MessageBox.Show("Vui lòng nhập kỳ thanh toán.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPeriod.Focus();
                return;
            }

            if (!decimal.TryParse(txtTotalAmount.Text.Replace(",", ""), NumberStyles.Number, CultureInfo.GetCultureInfo("vi-VN"), out decimal totalAmount) || totalAmount <= 0)
            {
                MessageBox.Show("Tổng tiền phải lớn hơn 0.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // Parse period from MM/yyyy to yyyy-MM
                string period = txtPeriod.Text.Trim();
                if (DateTime.TryParseExact(period, "MM/yyyy", CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime periodDate))
                {
                    period = periodDate.ToString("yyyy-MM");
                }

                // Get room and tenant info
                ComboItem roomItem = cboRoom.SelectedItem as ComboItem;
                int roomId = (int)roomItem.Value;
                Room room = roomService.GetRoomById(roomId);

                string tenantName = "--";
                if (cboTenant.SelectedItem is ComboItem tenantItem)
                {
                    var tenants = tenantService.GetTenantSummaries();
                    var tenant = tenants.FirstOrDefault(t => t.Id == (int)tenantItem.Value);
                    tenantName = tenant?.FullName ?? "--";
                }

                // Build description
                string description = $"Tiền phòng: {txtRoomRent.Text} đ";
                if (!string.IsNullOrWhiteSpace(txtElectricityIndex.Text) && decimal.Parse(txtElectricityIndex.Text) > 0)
                {
                    description += $"\nĐiện ({txtElectricityIndex.Text} kWh): {txtElectricityAmount.Text} đ";
                }
                if (!string.IsNullOrWhiteSpace(txtWaterIndex.Text) && decimal.Parse(txtWaterIndex.Text) > 0)
                {
                    description += $"\nNước ({txtWaterIndex.Text} m³): {txtWaterAmount.Text} đ";
                }
                if (!string.IsNullOrWhiteSpace(txtDescription.Text))
                {
                    description += $"\nGhi chú: {txtDescription.Text}";
                }

                // Insert into database
                const string query = @"
INSERT INTO Payments (ContractId, RoomId, TenantName, Period, Amount, DueDate, Status, Description, CreatedAt)
VALUES (@ContractId, @RoomId, @TenantName, @Period, @Amount, @DueDate, @Status, @Description, GETDATE());
SELECT CAST(SCOPE_IDENTITY() AS INT);";

                SqlParameter[] parameters = {
                    new SqlParameter("@ContractId", DBNull.Value),
                    new SqlParameter("@RoomId", room.Code),
                    new SqlParameter("@TenantName", tenantName),
                    new SqlParameter("@Period", period),
                    new SqlParameter("@Amount", totalAmount),
                    new SqlParameter("@DueDate", dtpDueDate.Value),
                    new SqlParameter("@Status", (int)PaymentStatus.Pending),
                    new SqlParameter("@Description", description)
                };

                int paymentId = Convert.ToInt32(DatabaseConnection.Instance.ExecuteScalar(query, parameters));

                // Tự động tạo QR code nếu có cấu hình VietQR
                await CreateQrCodeForPaymentAsync(paymentId, room.Code, period, totalAmount, description);

                MessageBox.Show("Đã tạo hóa đơn thành công!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể tạo hóa đơn: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task CreateQrCodeForPaymentAsync(int paymentId, string roomId, string period, decimal amount, string description)
        {
            try
            {
                // Load cấu hình VietQR từ database
                VietQRConfig config = LoadVietQRConfigFromDatabase();
                if (config == null || string.IsNullOrWhiteSpace(config.AccountName) || string.IsNullOrWhiteSpace(config.AccountNo))
                {
                    // Không có cấu hình, bỏ qua tạo QR
                    return;
                }

                string bankCode = !string.IsNullOrWhiteSpace(config.BankCode) ? config.BankCode : config.AcqId;
                if (string.IsNullOrWhiteSpace(bankCode))
                {
                    return;
                }

                // Tạo QR code
                VietQRApiClient apiClient = new VietQRApiClient(
                    config.ApiKey,
                    string.IsNullOrWhiteSpace(config.BaseUrl) ? "https://api.vietqr.io/v2" : config.BaseUrl,
                    string.IsNullOrWhiteSpace(config.ApiKeyHeader) ? "x-client-id" : config.ApiKeyHeader);

                string messagePattern = string.IsNullOrWhiteSpace(config.MessagePattern) 
                    ? $"P{roomId}_T{period}" 
                    : config.MessagePattern.Replace("{RoomId}", roomId).Replace("{Month}", period).Replace("{Amount}", amount.ToString());

                string qrUrl = apiClient.CreateQuicklink(
                    bankCode,
                    config.AccountNo,
                    (long)amount,
                    messagePattern,
                    config.AccountName,
                    string.IsNullOrWhiteSpace(config.Template) ? "compact" : config.Template);

                // Cập nhật QR vào database
                const string updateQuery = @"
UPDATE Payments 
SET QrCodeUrl = @QrUrl, PaymentLink = @PaymentLink
WHERE Id = @PaymentId";

                SqlParameter[] updateParams = {
                    new SqlParameter("@QrUrl", qrUrl),
                    new SqlParameter("@PaymentLink", qrUrl),
                    new SqlParameter("@PaymentId", paymentId)
                };

                DatabaseConnection.Instance.ExecuteNonQuery(updateQuery, updateParams);
            }
            catch (Exception ex)
            {
                // Không hiển thị lỗi cho người dùng vì hóa đơn đã được tạo thành công
                System.Diagnostics.Debug.WriteLine($"[CreateInvoice] Không thể tạo QR code: {ex.Message}");
            }
        }

        private VietQRConfig LoadVietQRConfigFromDatabase()
        {
            VietQRConfig config = new VietQRConfig();

            try
            {
                using (SqlConnection connection = DatabaseConnection.Instance.GetConnection())
                {
                    connection.Open();

                    const string sql = "SELECT ConfigKey, ConfigValue FROM VietQRConfig WHERE IsActive = 1";
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string key = reader["ConfigKey"]?.ToString();
                            string value = reader["ConfigValue"]?.ToString();

                            switch (key)
                            {
                                case "VietQR_ApiKey":
                                    config.ApiKey = value;
                                    break;
                                case "VietQR_ApiKeyHeader":
                                    config.ApiKeyHeader = value;
                                    break;
                                case "VietQR_AccountNo":
                                    config.AccountNo = value;
                                    break;
                                case "VietQR_AccountName":
                                    config.AccountName = value;
                                    break;
                                case "VietQR_AcqId":
                                    config.AcqId = value;
                                    break;
                                case "VietQR_BankCode":
                                    config.BankCode = value;
                                    break;
                                case "VietQR_BankName":
                                    config.BankName = value;
                                    break;
                                case "VietQR_BaseUrl":
                                    config.BaseUrl = value;
                                    break;
                                case "VietQR_Template":
                                    config.Template = value;
                                    break;
                                case "VietQR_MessagePattern":
                                    config.MessagePattern = value;
                                    break;
                            }
                        }
                    }
                }

                // Kiểm tra xem có đủ thông tin cơ bản không
                if (string.IsNullOrWhiteSpace(config.AccountName) || string.IsNullOrWhiteSpace(config.AccountNo))
                {
                    return null;
                }

                return config;
            }
            catch
            {
                return null;
            }
        }

        private class ComboItem
        {
            public string Text { get; }
            public object Value { get; }

            public ComboItem(string text, object value)
            {
                Text = text;
                Value = value;
            }

            public override string ToString() => Text;
        }
    }
}

