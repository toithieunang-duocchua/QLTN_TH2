using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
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
    /// MÃ n hÃ¬nh Quáº£n lÃ½ thanh toÃ¡n vá»›i template UI thá»‘ng nháº¥t (header + tháº» thá»‘ng kÃª + bá»™ lá»c + báº£ng).
    /// </summary>
    public partial class FormPayment : Form
    {
        private readonly BindingSource paymentBindingSource = new BindingSource();
        private readonly List<PaymentRow> paymentStore = new List<PaymentRow>();

        private FlowLayoutPanel summaryPanel;
        private Guna2TextBox txtSearch;
        private Guna2ComboBox cboMonth;
        private Guna2ComboBox cboStatus;
        private Guna2Button btnReset;
        private Guna2Button btnExport;
        private Guna2Button btnGenerateNotice;
        private DataGridView dgvPayments;
        private Label lblEmptyState;
        private Label lblSummaryTotal;
        private Label lblSummaryTotalHint;
        private Label lblSummaryPending;
        private Label lblSummaryPendingHint;
        private Label lblSummaryCompleted;
        private Label lblSummaryCompletedHint;
        private Label lblSummaryOverdue;
        private Label lblSummaryOverdueHint;
        private FlowLayoutPanel breakdownPanel;
        private Label lblBreakdownTitle;
        private VietQRConfig cachedVietQrConfig;
        private static readonly HttpClient sharedHttpClient = new HttpClient();
        private Guna2TextBox txtAccountName;
        private Guna2TextBox txtAccountNumber;
        private Guna2TextBox txtBankCode;
        private Label lblAccountInfoHint;
        private string overrideAccountName = string.Empty;
        private string overrideAccountNumber = string.Empty;
        private string overrideBankCode = string.Empty;

        private IReadOnlyList<PaymentRow> filteredRows = Array.Empty<PaymentRow>();
        private bool isLayoutInitialized;
        private readonly Dictionary<string, int> paymentColumnMaxWidths = new Dictionary<string, int>();

        public FormPayment()
        {
            InitializeComponent();
            BuildLayout();
            LoadPaymentsFromDatabase();
            ApplyFiltersAndBind();
        }

        private async void BtnGenerateNotice_Click(object sender, EventArgs e)
        {
            IReadOnlyList<PaymentRow> targetRows = GetRowsForNoticeGeneration();
            if (targetRows.Count == 0)
            {
                MessageBox.Show("Không có bản ghi thanh toán để tạo thông báo phí.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using FolderBrowserDialog dialog = new FolderBrowserDialog
            {
                Description = "Chọn thư mục lưu thông báo phí cho từng phòng"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            Cursor previous = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;

            string periodLabel = DetermineNoticePeriodLabel(targetRows);
            int success = 0;
            List<string> failed = new List<string>();

            foreach (PaymentRow row in targetRows)
            {
                try
                {
                    await GenerateFeeNoticeForRowAsync(row, dialog.SelectedPath, periodLabel);
                    success++;
                }
                catch (Exception ex)
                {
                    failed.Add($"{row.RoomId}: {ex.Message}");
                }
            }

            Cursor.Current = previous;

            string summary = $"Đã tạo {success} thông báo phí.";
            if (failed.Count > 0)
            {
                summary += $"{Environment.NewLine}Không thể tạo cho: {string.Join(", ", failed)}";
                MessageBox.Show(summary, "Thông báo phí", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else
            {
                MessageBox.Show(summary, "Thông báo phí", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private IReadOnlyList<PaymentRow> GetRowsForNoticeGeneration()
        {
            List<PaymentRow> selectedRows = new List<PaymentRow>();

            if (dgvPayments.SelectedRows.Count > 0)
            {
                foreach (DataGridViewRow gridRow in dgvPayments.SelectedRows)
                {
                    if (gridRow.DataBoundItem is PaymentRow row)
                    {
                        selectedRows.Add(row);
                    }
                }
            }

            if (selectedRows.Count > 0)
            {
                return selectedRows;
            }

            return filteredRows ?? Array.Empty<PaymentRow>();
        }

        private string DetermineNoticePeriodLabel(IReadOnlyList<PaymentRow> rows)
        {
            if (cboMonth.SelectedItem is ComboItem<string> monthItem && !string.IsNullOrWhiteSpace(monthItem.Value))
            {
                if (DateTime.TryParseExact(monthItem.Value, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime month))
                {
                    return month.ToString("MM/yyyy");
                }

                return monthItem.Text;
            }

            PaymentRow sample = rows.FirstOrDefault();
            if (sample != null && DateTime.TryParseExact(sample.Period, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime period))
            {
                return period.ToString("MM/yyyy");
            }

            return DateTime.Now.ToString("MM/yyyy");
        }

        private void BuildLayout()
        {
            BackColor = Color.FromArgb(238, 242, 255);

            Guna2Panel root = new Guna2Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(28, 20, 28, 28),
                FillColor = BackColor
            };
            Controls.Add(root);

            Guna2Panel headerPanel = BuildHeaderSection();
            root.Controls.Add(headerPanel);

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

            summaryPanel.Controls.Add(CreateSummaryCard("Tổng hóa đơn", out lblSummaryTotal, out lblSummaryTotalHint, Color.FromArgb(14, 165, 233)));
            summaryPanel.Controls.Add(CreateSummaryCard("Chờ thanh toán", out lblSummaryPending, out lblSummaryPendingHint, Color.FromArgb(249, 115, 22)));
            summaryPanel.Controls.Add(CreateSummaryCard("Đã thanh toán", out lblSummaryCompleted, out lblSummaryCompletedHint, Color.FromArgb(16, 185, 129)));
            summaryPanel.Controls.Add(CreateSummaryCard("Quá hạn", out lblSummaryOverdue, out lblSummaryOverdueHint, Color.FromArgb(239, 68, 68)));

            FlowLayoutPanel filterPanel = BuildFilterPanel();
            root.Controls.Add(filterPanel);
            filterPanel.BringToFront();

            Guna2Panel accountPanel = BuildAccountInfoPanel();
            root.Controls.Add(accountPanel);
            accountPanel.BringToFront();

            Guna2Panel contentPanel = BuildContentPanel();
            root.Controls.Add(contentPanel);

            PrefillAccountInputs();
            isLayoutInitialized = true;
        }

        private Guna2Panel BuildHeaderSection()
        {
            Guna2Panel panel = new Guna2Panel
            {
                BorderRadius = 0,
                FillColor = Color.White,
                BorderThickness = 0,
                Dock = DockStyle.Top,
                Height = 140,
                Padding = new Padding(28, 20, 28, 20)
            };
            panel.ShadowDecoration.Enabled = false;

            Label lblTitle = new Label
            {
                Text = "Quản lý thanh toán",
                Font = new Font("Segoe UI Semibold", 24F, FontStyle.Bold),
                ForeColor = Color.FromArgb(27, 36, 48),
                AutoSize = true
            };
            panel.Controls.Add(lblTitle);

            Label lblSubtitle = new Label
            {
                Text = "Theo dõi hóa đơn, trạng thái VietQR và công nợ phòng.",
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
                Location = new Point(panel.Width - 320, 24)
            };
            panel.Controls.Add(actions);
            panel.Resize += (_, __) =>
            {
                actions.Location = new Point(panel.Width - actions.Width - 16, 24);
            };

            Guna2Button btnCreateInvoice = CreatePrimaryButton("Tạo hóa đơn mới");
            btnCreateInvoice.Click += (_, __) =>
            {
                using (FormCreateInvoice form = new FormCreateInvoice())
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                    {
                        LoadPaymentsFromDatabase();
                        ApplyFiltersAndBind();
                    }
                }
            };
            actions.Controls.Add(btnCreateInvoice);

            Guna2Button btnOpenConfig = CreateSecondaryButton("Cấu hình VietQR");
            btnOpenConfig.Click += (_, __) => AuthNavigationManager.LoadWinForm<FormPaymentInf>();
            actions.Controls.Add(btnOpenConfig);

            btnGenerateNotice = CreateSecondaryButton("Thông báo phí");
            btnGenerateNotice.Click += BtnGenerateNotice_Click;
            actions.Controls.Add(btnGenerateNotice);

            return panel;
        }

        private async Task GenerateFeeNoticeForRowAsync(PaymentRow row, string baseFolder, string periodLabel)
        {
            FeeNoticeContext context = LoadFeeNoticeContext(row);
            string houseSegment = $"Home_{MakeSafeSegment(context.HouseName ?? context.HouseCode ?? "ChuaCapNhat")}";
            string roomSegment = $"Phong_{MakeSafeSegment(context.RoomCode ?? row.RoomId ?? "Unknown")}";
            string periodSegment = $"Month_{MakeSafeSegment(periodLabel.Replace("/", "_").Replace("-", "_"))}";

            string targetFolder = Path.Combine(baseFolder, houseSegment, roomSegment, periodSegment);
            Directory.CreateDirectory(targetFolder);

            string fileName = $"{MakeSafeSegment(context.RoomCode ?? row.RoomId ?? "Room")}_{periodSegment}_ThongBao.txt";
            string filePath = Path.Combine(targetFolder, fileName);
            string content = RenderFeeNoticeContent(context, row, periodLabel);
            File.WriteAllText(filePath, content, Encoding.UTF8);

            await SaveQrImageIfNeededAsync(row, targetFolder, context.RoomCode ?? row.RoomId ?? "Room", periodSegment);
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
                Margin = new Padding(0, 6, 0, 12)
            };

            txtSearch = new Guna2TextBox
            {
                PlaceholderText = "Tìm theo phòng / người thuê / mã đơn...",
                BorderRadius = 10,
                Size = new Size(260, 44),
                Margin = new Padding(0, 0, 16, 12)
            };
            txtSearch.TextChanged += (_, __) => ApplyFiltersAndBind();
            panel.Controls.Add(txtSearch);

            cboMonth = new Guna2ComboBox
            {
                BorderRadius = 0,
                DrawMode = DrawMode.OwnerDrawFixed,
                DropDownStyle = ComboBoxStyle.DropDownList,
                ItemHeight = 36,
                Size = new Size(180, 44),
                Margin = new Padding(0, 0, 16, 12)
            };
            cboMonth.SelectedIndexChanged += (_, __) => ApplyFiltersAndBind();
            panel.Controls.Add(cboMonth);

            cboStatus = new Guna2ComboBox
            {
                BorderRadius = 0,
                DrawMode = DrawMode.OwnerDrawFixed,
                DropDownStyle = ComboBoxStyle.DropDownList,
                ItemHeight = 36,
                Size = new Size(180, 44),
                Margin = new Padding(0, 0, 16, 12)
            };
            cboStatus.SelectedIndexChanged += (_, __) => ApplyFiltersAndBind();
            panel.Controls.Add(cboStatus);

            btnReset = new Guna2Button
            {
                Text = "Đặt lại",
                BorderRadius = 0,
                FillColor = Color.White,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI Semibold", 10F),
                ForeColor = Color.FromArgb(71, 85, 105),
                Size = new Size(120, 44),
                Margin = new Padding(0, 0, 12, 12)
            };
            btnReset.Click += (_, __) => ResetFilters();
            panel.Controls.Add(btnReset);

            btnExport = new Guna2Button
            {
                Text = "Xuất CSV",
                BorderRadius = 0,
                FillColor = Color.FromArgb(16, 185, 129),
                Font = new Font("Segoe UI Semibold", 10F),
                ForeColor = Color.White,
                Size = new Size(130, 44),
                Margin = new Padding(0, 0, 0, 12)
            };
            btnExport.Click += (_, __) => ExportPayments();
            panel.Controls.Add(btnExport);

            PopulateFilterValues();
            return panel;
        }

        private Guna2Panel BuildAccountInfoPanel()
        {
            Guna2Panel panel = new Guna2Panel
            {
                BorderRadius = 0,
                FillColor = Color.White,
                BorderThickness = 0,
                Dock = DockStyle.Top,
                Padding = new Padding(24, 18, 24, 18),
                Margin = new Padding(0, 6, 0, 12),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            panel.ShadowDecoration.Enabled = false;

            Label heading = new Label
            {
                Text = "Thông tin tài khoản nhận tiền",
                Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true
            };
            panel.Controls.Add(heading);

            lblAccountInfoHint = new Label
            {
                Text = "Nhập đúng tên chủ tài khoản, số tài khoản và mã ngân hàng (BIN) để VietQR hiển thị chính xác.",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true,
                Location = new Point(0, 26)
            };
            panel.Controls.Add(lblAccountInfoHint);

            FlowLayoutPanel inputs = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 38, 0, 0)
            };
            panel.Controls.Add(inputs);

            inputs.Controls.Add(CreateAccountField("Tên tài khoản nhận", "Ví dụ: PLUMERIA FAMILY", 260, out txtAccountName));
            inputs.Controls.Add(CreateAccountField("Số tài khoản", "Nhập số tài khoản nhận", 200, out txtAccountNumber));
            txtAccountNumber.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                {
                    e.Handled = true;
                }
            };

            inputs.Controls.Add(CreateAccountField("Mã ngân hàng / BIN", "VD: VCB, 970436", 210, out txtBankCode));

            txtAccountName.TextChanged += AccountInfoInputChanged;
            txtAccountNumber.TextChanged += AccountInfoInputChanged;
            txtBankCode.TextChanged += AccountInfoInputChanged;


            return panel;
        }

        private Control CreateAccountField(string label, string placeholder, int width, out Guna2TextBox textBox)
        {
            Panel wrapper = new Panel
            {
                Width = width,
                Height = 82,
                Margin = new Padding(0, 0, 16, 14)
            };

            Label caption = new Label
            {
                Text = label,
                Font = new Font("Segoe UI Semibold", 9F),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true
            };
            wrapper.Controls.Add(caption);

            textBox = new Guna2TextBox
            {
                PlaceholderText = placeholder,
                BorderRadius = 0,
                Size = new Size(width, 40),
                Location = new Point(0, caption.Bottom + 4),
                Font = new Font("Segoe UI", 10F)
            };
            wrapper.Controls.Add(textBox);

            return wrapper;
        }

        private void AccountInfoInputChanged(object sender, EventArgs e)
        {
            overrideAccountName = txtAccountName?.Text?.Trim() ?? string.Empty;
            overrideAccountNumber = txtAccountNumber?.Text?.Trim() ?? string.Empty;
            overrideBankCode = txtBankCode?.Text?.Trim().ToUpperInvariant() ?? string.Empty;
            UpdateAccountInfoHint();
            
            // Tự động lưu vào database khi người dùng nhập
            SaveAccountInfoToDatabase();
        }

        private void SaveAccountInfoToDatabase()
        {
            if (string.IsNullOrWhiteSpace(overrideAccountName) || string.IsNullOrWhiteSpace(overrideAccountNumber))
            {
                return; // Chưa đủ thông tin để lưu
            }

            try
            {
                VietQRConfigService.UpdateAccountInfo(
                    accountName: overrideAccountName,
                    accountNo: overrideAccountNumber,
                    bankCode: overrideBankCode,
                    acqId: overrideBankCode
                );
                
                // Clear cache để load lại từ database
                cachedVietQrConfig = null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Payment] Không thể lưu cấu hình VietQR: {ex.Message}");
                // Không hiển thị lỗi cho người dùng vì đây là auto-save
            }
        }

        private void PrefillAccountInputs()
        {
            VietQRConfig config = LoadActiveVietQrConfig();
            if (config != null)
            {
                overrideAccountName = config.AccountName?.Trim() ?? overrideAccountName;
                overrideAccountNumber = config.AccountNo?.Trim() ?? overrideAccountNumber;
                overrideBankCode = string.IsNullOrWhiteSpace(config.BankCode)
                    ? (config.AcqId?.Trim() ?? overrideBankCode)
                    : config.BankCode.Trim().ToUpperInvariant();
            }

            if (txtAccountName != null && string.IsNullOrWhiteSpace(txtAccountName.Text) && !string.IsNullOrEmpty(overrideAccountName))
            {
                txtAccountName.Text = overrideAccountName;
            }

            if (txtAccountNumber != null && string.IsNullOrWhiteSpace(txtAccountNumber.Text) && !string.IsNullOrEmpty(overrideAccountNumber))
            {
                txtAccountNumber.Text = overrideAccountNumber;
            }

            if (txtBankCode != null && string.IsNullOrWhiteSpace(txtBankCode.Text) && !string.IsNullOrEmpty(overrideBankCode))
            {
                txtBankCode.Text = overrideBankCode;
            }

            UpdateAccountInfoHint();
        }

        private void UpdateAccountInfoHint()
        {
            if (lblAccountInfoHint == null)
            {
                return;
            }

            string name = string.IsNullOrWhiteSpace(overrideAccountName) ? "Chưa nhập" : overrideAccountName;
            string account = string.IsNullOrWhiteSpace(overrideAccountNumber) ? "--" : overrideAccountNumber;
            string bank = string.IsNullOrWhiteSpace(overrideBankCode) ? "--" : overrideBankCode;

            lblAccountInfoHint.Text = $"Tên: {name}   STK: {account}   Ngân hàng: {bank}";
        }

        private string RenderFeeNoticeContent(FeeNoticeContext context, PaymentRow row, string periodLabel)
        {
            var builder = new StringBuilder();
            builder.AppendLine($"KÍNH GỬI: Quý khách Phòng {context.RoomCode ?? row.RoomId}");
            builder.AppendLine($"V/V: THÔNG BÁO PHÍ THÁNG {periodLabel}");
            builder.AppendLine("Vui lòng kiểm tra nội dung chi tiết trong thông báo dưới đây.");
            builder.AppendLine();

            builder.AppendLine("[Thông tin căn nhà / phòng]");
            builder.AppendLine($" - Nhà: {context.HouseName ?? context.HouseCode ?? "Chưa cập nhật"}");
            builder.AppendLine($" - Mã nhà: {context.HouseCode ?? "—"}");
            builder.AppendLine($" - Địa chỉ: {context.HouseAddress ?? "Chưa cập nhật"}");
            builder.AppendLine($" - Phòng: {context.RoomCode ?? row.RoomId}");
            builder.AppendLine();

            string occupantNames = JoinOrFallback(context.Occupants.Select(o => o.Name), row.TenantName);
            string occupantPhones = JoinOrFallback(context.Occupants.Select(o => o.Phone), context.RepresentativePhone);
            string occupantEmails = JoinOrFallback(context.Occupants.Select(o => o.Email), context.RepresentativeEmail);

            builder.AppendLine("[Thông tin người ở]");
            builder.AppendLine($"[Khách hàng] {occupantNames}");
            builder.AppendLine($"[Điện thoại] {occupantPhones}");
            builder.AppendLine($"[Email] {occupantEmails}");
            builder.AppendLine($"[Số hợp đồng] {context.ContractNumber ?? row.ContractId ?? "Chưa có"}");
            builder.AppendLine($"[Ngày bắt đầu] {(context.ContractStart.HasValue ? context.ContractStart.Value.ToString("dd/MM/yyyy") : "--")}");
            builder.AppendLine($"[Ngày kết thúc] {(context.ContractEnd.HasValue ? context.ContractEnd.Value.ToString("dd/MM/yyyy") : "--")}");
            builder.AppendLine();

            builder.AppendLine("[Chi phí tháng]");
            builder.AppendLine($" - Tiền thuê phòng + phí phát sinh: {row.AmountDisplay}");
            if (!string.IsNullOrWhiteSpace(row.Description))
            {
                builder.AppendLine($" - Ghi chú: {row.Description}");
            }
            builder.AppendLine($"Tổng cộng phải thanh toán: {row.AmountDisplay}");
            builder.AppendLine($"Hạn thanh toán: {row.DueDate:dd/MM/yyyy}");
            builder.AppendLine();

            (string accountName, string accountNumber, string bankCode) = ResolveAccountInfoForNotice();
            builder.AppendLine("[Thông tin chuyển khoản]");
            builder.AppendLine($" - Tên tài khoản: {accountName}");
            builder.AppendLine($" - Số tài khoản: {accountNumber}");
            builder.AppendLine($" - Ngân hàng/BIN: {bankCode}");
            builder.AppendLine(" - Nội dung chuyển khoản: [Mã phòng] [Tháng] [Tên KH]");
            builder.AppendLine();

            builder.AppendLine("Rất mong Quý khách phản hồi nếu có thắc mắc để chúng tôi hỗ trợ kịp thời.");
            builder.AppendLine("Trân trọng cảm ơn!");

            return builder.ToString();
        }

        private (string AccountName, string AccountNumber, string BankCode) ResolveAccountInfoForNotice()
        {
            string name = string.IsNullOrWhiteSpace(overrideAccountName)
                ? cachedVietQrConfig?.AccountName
                : overrideAccountName;
            string account = string.IsNullOrWhiteSpace(overrideAccountNumber)
                ? cachedVietQrConfig?.AccountNo
                : overrideAccountNumber;
            string bank = string.IsNullOrWhiteSpace(overrideBankCode)
                ? (!string.IsNullOrWhiteSpace(cachedVietQrConfig?.BankCode) ? cachedVietQrConfig.BankCode : cachedVietQrConfig?.AcqId)
                : overrideBankCode;

            if (string.IsNullOrWhiteSpace(name))
            {
                name = "Chưa cấu hình";
            }

            if (string.IsNullOrWhiteSpace(account))
            {
                account = "Chưa cấu hình";
            }

            if (string.IsNullOrWhiteSpace(bank))
            {
                bank = "Chưa cấu hình";
            }

            return (name, account, bank);
        }

        private FeeNoticeContext LoadFeeNoticeContext(PaymentRow row)
        {
            FeeNoticeContext context = new FeeNoticeContext
            {
                RoomCode = row.RoomId
            };

            const string headerSql = @"
SELECT TOP 1 
    hd.id AS ContractDbId,
    hd.soHopDong,
    hd.ngayBatDau,
    hd.ngayKetThuc,
    p.maPhong,
    c.tenNha,
    c.maNha,
    c.diaChi,
    nt.hoTen AS DaiDien,
    nt.soDienThoai,
    nt.email
FROM hopdong AS hd
INNER JOIN phong AS p ON hd.idPhong = p.id
INNER JOIN cannha AS c ON p.idCanNha = c.id
INNER JOIN nguoithue AS nt ON nt.id = hd.idNguoiDaiDien
WHERE (hd.soHopDong = @ContractId)
   OR (@ContractId IS NULL AND p.maPhong = @RoomCode)
ORDER BY hd.ngayBatDau DESC, hd.id DESC";

            const string occupantsSql = @"
SELECT nt.hoTen, nt.soDienThoai, nt.email
FROM chitietnguoio AS ct
INNER JOIN nguoithue AS nt ON nt.id = ct.idNguoiThue
WHERE ct.idHopDong = @ContractId
  AND (ct.ngayKetThuc IS NULL OR ct.ngayKetThuc >= GETDATE())
  AND (ct.trangThai IS NULL OR ct.trangThai = N'Đang ở')
ORDER BY nt.hoTen";

            try
            {
                using SqlConnection connection = DatabaseConnection.Instance.GetConnection();
                connection.Open();

                using (SqlCommand command = new SqlCommand(headerSql, connection))
                {
                    command.Parameters.AddWithValue("@ContractId", string.IsNullOrWhiteSpace(row.ContractId) ? (object)DBNull.Value : row.ContractId);
                    command.Parameters.AddWithValue("@RoomCode", string.IsNullOrWhiteSpace(row.RoomId) ? (object)DBNull.Value : row.RoomId);

                    using SqlDataReader reader = command.ExecuteReader();
                    if (reader.Read())
                    {
                        context.ContractDbId = reader["ContractDbId"] as int?;
                        if (reader["ContractDbId"] != DBNull.Value)
                        {
                            context.ContractDbId = Convert.ToInt32(reader["ContractDbId"]);
                        }
                        context.ContractNumber = reader["soHopDong"]?.ToString();
                        context.ContractStart = reader["ngayBatDau"] as DateTime?;
                        context.ContractEnd = reader["ngayKetThuc"] as DateTime?;
                        context.RoomCode = reader["maPhong"]?.ToString() ?? row.RoomId;
                        context.HouseName = reader["tenNha"]?.ToString();
                        context.HouseCode = reader["maNha"]?.ToString();
                        context.HouseAddress = reader["diaChi"]?.ToString();
                        context.RepresentativeName = reader["DaiDien"]?.ToString();
                        context.RepresentativePhone = reader["soDienThoai"]?.ToString();
                        context.RepresentativeEmail = reader["email"]?.ToString();
                    }
                }

                if (context.ContractDbId.HasValue)
                {
                    using SqlCommand occupantCommand = new SqlCommand(occupantsSql, connection);
                    occupantCommand.Parameters.AddWithValue("@ContractId", context.ContractDbId.Value);

                    using SqlDataReader occupantReader = occupantCommand.ExecuteReader();
                    while (occupantReader.Read())
                    {
                        context.Occupants.Add(new OccupantInfo
                        {
                            Name = occupantReader["hoTen"]?.ToString(),
                            Phone = occupantReader["soDienThoai"]?.ToString(),
                            Email = occupantReader["email"]?.ToString()
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Payment] Không thể tải thông tin thông báo phí: {ex}");
            }

            return context;
        }

        private static string MakeSafeSegment(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return "Unknown";
            }

            string trimmed = input.Trim();
            char[] invalid = Path.GetInvalidFileNameChars();
            foreach (char c in invalid)
            {
                trimmed = trimmed.Replace(c.ToString(), "_");
            }

            return trimmed.Replace(" ", "_");
        }

        private static string JoinOrFallback(IEnumerable<string> values, string fallback)
        {
            string joined = string.Join(", ", values.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim()));
            if (string.IsNullOrWhiteSpace(joined))
            {
                return string.IsNullOrWhiteSpace(fallback) ? "Chưa cập nhật" : fallback;
            }

            return joined;
        }

        private async Task SaveQrImageIfNeededAsync(PaymentRow row, string targetFolder, string roomCode, string periodSegment)
        {
            if (string.IsNullOrWhiteSpace(row.QrCodeUrl))
            {
                return;
            }

            Image qrImage = await DownloadQrImageAsync(row.QrCodeUrl);
            if (qrImage == null)
            {
                return;
            }

            try
            {
                string fileName = $"{MakeSafeSegment(roomCode)}_{periodSegment}_QR.png";
                string filePath = Path.Combine(targetFolder, fileName);
                qrImage.Save(filePath, ImageFormat.Png);
            }
            finally
            {
                qrImage.Dispose();
            }
        }


        private Guna2Panel BuildContentPanel()
        {
            Guna2Panel panel = new Guna2Panel
            {
                BorderRadius = 0,
                FillColor = Color.White,
                BorderThickness = 0,
                Dock = DockStyle.Fill,
                Padding = new Padding(0)
            };
            panel.ShadowDecoration.Enabled = false;

            dgvPayments = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                DataSource = paymentBindingSource,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersHeight = 44,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            dgvPayments.CellContentClick += DgvPayments_CellContentClick;
            ConfigureGridColumns();
            dgvPayments.ColumnWidthChanged += DgvPayments_ColumnWidthChanged;

            Panel contentHost = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24, 58, 24, 24)
            };
            panel.Controls.Add(contentHost);

            TableLayoutPanel contentStack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            contentStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            contentStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            contentHost.Controls.Add(contentStack);

            Panel gridHost = new Panel
            {
                Dock = DockStyle.Fill
            };
            gridHost.Controls.Add(dgvPayments);

            lblEmptyState = CreateEmptyStateLabel();
            gridHost.Controls.Add(lblEmptyState);
            contentStack.Controls.Add(gridHost, 0, 0);

            Panel breakdownContainer = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 18, 0, 0)
            };

            lblBreakdownTitle = new Label
            {
                Text = "Tổng tiền theo phòng",
                Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                Dock = DockStyle.Top,
                Visible = false
            };
            breakdownContainer.Controls.Add(lblBreakdownTitle);

            breakdownPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                Margin = new Padding(0, 8, 0, 0),
                Visible = false
            };
            breakdownContainer.Controls.Add(breakdownPanel);

            contentStack.Controls.Add(breakdownContainer, 0, 1);

            return panel;
        }

        private void ConfigureGridColumns()
        {
            dgvPayments.Columns.Clear();
            paymentColumnMaxWidths.Clear();
            dgvPayments.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            dgvPayments.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            dgvPayments.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            dgvPayments.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvPayments.EnableHeadersVisualStyles = false;
            dgvPayments.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            dgvPayments.DefaultCellStyle.ForeColor = Color.FromArgb(31, 41, 55);
            dgvPayments.DefaultCellStyle.SelectionBackColor = Color.FromArgb(226, 232, 240);
            dgvPayments.DefaultCellStyle.SelectionForeColor = Color.FromArgb(31, 41, 55);
            dgvPayments.DefaultCellStyle.Padding = new Padding(8, 10, 8, 10);
            dgvPayments.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvPayments.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            dgvPayments.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            dgvPayments.AllowUserToResizeColumns = false;

            DataGridViewTextBoxColumn colPeriod = CreateTextColumn("colPeriod", "Tháng", nameof(PaymentRow.PeriodDisplay), 100, maxWidth: 120);
            DataGridViewTextBoxColumn colRoom = CreateTextColumn("colRoom", "Phòng", nameof(PaymentRow.RoomId), 110, maxWidth: 140);
            DataGridViewTextBoxColumn colTenant = CreateTextColumn("colTenant", "Người thuê", nameof(PaymentRow.TenantName), 180, true, 180, 300);
            DataGridViewTextBoxColumn colAmount = CreateTextColumn("colAmount", "Số tiền", nameof(PaymentRow.AmountDisplay), 140, maxWidth: 160);
            colAmount.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colAmount.DefaultCellStyle.Format = "N0";

            DataGridViewTextBoxColumn colDueDate = CreateTextColumn("colDueDate", "Hạn thanh toán", nameof(PaymentRow.DueDateDisplay), 160, maxWidth: 200);
            DataGridViewTextBoxColumn colStatus = CreateTextColumn("colStatus", "Trạng thái", nameof(PaymentRow.StatusDisplay), 150, maxWidth: 180);
            DataGridViewTextBoxColumn colDesc = CreateTextColumn("colDesc", "Mô tả", nameof(PaymentRow.Description), 220, true, 220);
            colDesc.DefaultCellStyle.WrapMode = DataGridViewTriState.True;

            DataGridViewLinkColumn colActionQr = new DataGridViewLinkColumn
            {
                Name = "colActionQr",
                HeaderText = "VietQR",
                Text = "VietQR",
                UseColumnTextForLinkValue = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 100,
                MinimumWidth = 100,
                Resizable = DataGridViewTriState.False
            };

            DataGridViewButtonColumn colActionView = new DataGridViewButtonColumn
            {
                Name = "colActionView",
                HeaderText = "Hành động",
                Text = "Xem chi tiết",
                UseColumnTextForButtonValue = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 130,
                MinimumWidth = 130,
                Resizable = DataGridViewTriState.False
            };

            dgvPayments.Columns.AddRange(
                colPeriod,
                colRoom,
                colTenant,
                colAmount,
                colDueDate,
                colStatus,
                colDesc,
                colActionQr,
                colActionView);
        }

        private void LoadPaymentsFromDatabase()
        {
            paymentStore.Clear();

            const string query = @"
SELECT TOP 300 Id, ContractId, RoomId, TenantName, Period, Amount, DueDate, Description, OrderId, Status, CreatedAt, PaidAt, QrCodeUrl, PaymentLink
FROM Payments
ORDER BY CreatedAt DESC";
            try
            {
                DataTable table = DatabaseConnection.Instance.ExecuteQuery(query);
                foreach (DataRow row in table.Rows)
                {
                    paymentStore.Add(new PaymentRow
                    {
                        Id = row.Field<int>("Id"),
                        ContractId = row.Field<string>("ContractId") ?? string.Empty,
                        RoomId = row.Field<string>("RoomId") ?? string.Empty,
                        TenantName = row.Field<string>("TenantName") ?? string.Empty,
                        Period = row.Field<string>("Period") ?? string.Empty,
                        Amount = row.Field<decimal>("Amount"),
                        DueDate = row.Field<DateTime>("DueDate"),
                        Description = row.Field<string>("Description") ?? string.Empty,
                        OrderId = row.Field<string>("OrderId") ?? string.Empty,
                        Status = (PaymentStatus)(row.Field<int>("Status")),
                        CreatedAt = row.Field<DateTime?>("CreatedAt"),
                        PaidAt = row.Field<DateTime?>("PaidAt"),
                        QrCodeUrl = row.Field<string>("QrCodeUrl") ?? string.Empty,
                        PaymentLink = row.Field<string>("PaymentLink") ?? string.Empty
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Payments] Unable to load payment data: {ex}");
                MessageBox.Show(
                    "Không thể tải danh sách thanh toán. Vui lòng kiểm tra kết nối cơ sở dữ liệu hoặc cấu hình nguồn dữ liệu.",
                    "Lỗi dữ liệu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                EnsureEmptyStateLabel();
                if (lblEmptyState != null)
                {
                    lblEmptyState.Text = "Không thể tải dữ liệu thanh toán.";
                    lblEmptyState.Visible = true;
                }
            }
        }

        private void ApplyFiltersAndBind()
        {
            if (!isLayoutInitialized || dgvPayments == null)
            {
                return;
            }

            EnsureEmptyStateLabel();

            IEnumerable<PaymentRow> query = paymentStore;

            string keyword = txtSearch.Text?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(keyword))
            {
                string normalized = keyword.ToLowerInvariant();
                query = query.Where(p =>
                    p.RoomId.ToLowerInvariant().Contains(normalized) ||
                    p.TenantName.ToLowerInvariant().Contains(normalized) ||
                    p.ContractId.ToLowerInvariant().Contains(normalized) ||
                    p.OrderId.ToLowerInvariant().Contains(normalized));
            }

            if (cboMonth.SelectedItem is ComboItem<string> monthItem && !string.IsNullOrEmpty(monthItem.Value))
            {
                query = query.Where(p => string.Equals(p.Period, monthItem.Value, StringComparison.OrdinalIgnoreCase));
            }

            if (cboStatus.SelectedItem is ComboItem<PaymentStatus?> statusItem && statusItem.Value.HasValue)
            {
                query = query.Where(p => p.Status == statusItem.Value.Value);
            }

            filteredRows = query.ToList();
            paymentBindingSource.DataSource = filteredRows;
            paymentBindingSource.ResetBindings(false);

            bool hasPayments = filteredRows.Count > 0;
            lblEmptyState.Visible = !hasPayments;
            dgvPayments.Enabled = hasPayments;
            if (!hasPayments)
            {
                lblEmptyState.BringToFront();
            }
            else
            {
                lblEmptyState.SendToBack();
            }

            if (dgvPayments.Rows.Count > 0)
            {
                dgvPayments.ClearSelection();
            }

            UpdateSummaryCards(filteredRows);
            UpdateBreakdownCards(filteredRows);
        }

        private void UpdateSummaryCards(IReadOnlyCollection<PaymentRow> rows)
        {
            CultureInfo vi = CultureInfo.GetCultureInfo("vi-VN");
            lblSummaryTotal.Text = rows.Count.ToString("N0", vi);
            lblSummaryTotalHint.Text = rows.Count > 0
                ? $"{rows.Count(r => r.Status == PaymentStatus.Completed)} đã thanh toán"
                : "Chưa có hóa đơn nào";

            int pending = rows.Count(r => r.Status == PaymentStatus.Pending || r.Status == PaymentStatus.Processing);
            lblSummaryPending.Text = pending.ToString("N0", vi);
            decimal pendingAmount = rows.Where(r => r.Status == PaymentStatus.Pending || r.Status == PaymentStatus.Processing)
                .Sum(r => r.Amount);
            lblSummaryPendingHint.Text = pending > 0
                ? $"{pendingAmount:#,##0} VNĐ cần xử lý"
                : "Không có hóa đơn chờ";

            int completed = rows.Count(r => r.Status == PaymentStatus.Completed);
            lblSummaryCompleted.Text = completed.ToString("N0", vi);
            decimal completedAmount = rows.Where(r => r.Status == PaymentStatus.Completed).Sum(r => r.Amount);
            lblSummaryCompletedHint.Text = completed > 0
                ? $"{completedAmount:#,##0} VNĐ đã nhận"
                : "Chưa ghi nhận";

            int overdue = rows.Count(r => r.Status != PaymentStatus.Completed && r.DueDate.Date < DateTime.Today);
            lblSummaryOverdue.Text = overdue.ToString("N0", vi);
            lblSummaryOverdueHint.Text = overdue > 0
                ? "Liên hệ khách để nhắc phí"
                : "Không có nợ quá hạn";
        }


        private void UpdateBreakdownCards(IReadOnlyCollection<PaymentRow> rows)
        {
            if (breakdownPanel == null)
            {
                return;
            }

            breakdownPanel.SuspendLayout();
            breakdownPanel.Controls.Clear();

            if (rows == null || rows.Count == 0)
            {
                breakdownPanel.Visible = false;
                if (lblBreakdownTitle != null)
                {
                    lblBreakdownTitle.Visible = false;
                }

                breakdownPanel.ResumeLayout();
                return;
            }

            List<PaymentBreakdown> breakdowns = rows
                .GroupBy(r => new { House = ExtractHouseCode(r.RoomId), Room = r.RoomId })
                .Select(group => new PaymentBreakdown
                {
                    HouseCode = group.Key.House,
                    RoomId = group.Key.Room,
                    TotalAmount = group.Sum(p => p.Amount),
                    PaidAmount = group.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount),
                    PendingAmount = group.Where(p => p.Status != PaymentStatus.Completed).Sum(p => p.Amount),
                    InvoiceCount = group.Count()
                })
                .OrderByDescending(b => b.PendingAmount)
                .ThenByDescending(b => b.TotalAmount)
                .Take(8)
                .ToList();

            bool hasBreakdown = breakdowns.Count > 0;
            breakdownPanel.Visible = hasBreakdown;
            if (lblBreakdownTitle != null)
            {
                lblBreakdownTitle.Visible = hasBreakdown;
            }

            foreach (PaymentBreakdown breakdown in breakdowns)
            {
                breakdownPanel.Controls.Add(CreateBreakdownCard(breakdown));
            }

            breakdownPanel.ResumeLayout();
        }

        private Control CreateBreakdownCard(PaymentBreakdown breakdown)
        {
            Guna2Panel card = new Guna2Panel
            {
                BorderRadius = 14,
                FillColor = Color.FromArgb(248, 250, 252),
                BorderThickness = 0,
                Width = 260,
                Height = 150,
                Margin = new Padding(0, 0, 16, 12),
                Padding = new Padding(16)
            };
            card.ShadowDecoration.Enabled = true;
            card.ShadowDecoration.Depth = 4;

            Label lblRoom = new Label
            {
                Text = string.IsNullOrWhiteSpace(breakdown.RoomId) ? "Phòng chưa gán" : breakdown.RoomId,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true
            };
            card.Controls.Add(lblRoom);

            Label lblHouse = new Label
            {
                Text = $"Nhà: {breakdown.HouseCode}",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true,
                Location = new Point(0, 28)
            };
            card.Controls.Add(lblHouse);

            CultureInfo vi = CultureInfo.GetCultureInfo("vi-VN");
            Label lblTotal = new Label
            {
                Text = $"Tổng: {breakdown.TotalAmount.ToString("#,##0", vi)} VNĐ ({breakdown.InvoiceCount} hóa đơn)",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true,
                Location = new Point(0, 50)
            };
            card.Controls.Add(lblTotal);

            Label lblPaid = new Label
            {
                Text = $"Đã thu: {breakdown.PaidAmount.ToString("#,##0", vi)} VNĐ",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(34, 197, 94),
                AutoSize = true,
                Location = new Point(0, 74)
            };
            card.Controls.Add(lblPaid);

            Label lblPending = new Label
            {
                Text = breakdown.PendingAmount <= 0
                    ? "Đã thu đủ kỳ này"
                    : $"Còn lại: {breakdown.PendingAmount.ToString("#,##0", vi)} VNĐ",
                Font = new Font("Segoe UI Semibold", 9.5F),
                ForeColor = breakdown.PendingAmount <= 0 ? Color.FromArgb(34, 197, 94) : Color.FromArgb(249, 115, 22),
                AutoSize = true,
                Location = new Point(0, 98)
            };
            card.Controls.Add(lblPending);

            return card;
        }

        private static string ExtractHouseCode(string roomId)
        {
            if (string.IsNullOrWhiteSpace(roomId))
            {
                return "KhÃ´ng xÃ¡c Ä‘á»‹nh";
            }

            int dashIndex = roomId.IndexOf('-');
            return dashIndex > 0 ? roomId.Substring(0, dashIndex) : roomId;
        }
        private void PopulateFilterValues()
        {
            cboMonth.Items.Clear();
            cboMonth.Items.Add(new ComboItem<string>("Tất cả tháng", string.Empty));
            for (int i = 0; i < 12; i++)
            {
                DateTime month = DateTime.Today.AddMonths(-i);
                string text = month.ToString("MM/yyyy");
                string value = month.ToString("yyyy-MM");
                cboMonth.Items.Add(new ComboItem<string>(text, value));
            }
            cboMonth.SelectedIndex = 0;

            cboStatus.Items.Clear();
            cboStatus.Items.Add(new ComboItem<PaymentStatus?>("Tất cả trạng thái", null));
            foreach (PaymentStatus status in Enum.GetValues(typeof(PaymentStatus)))
            {
                string label = status switch
                {
                    PaymentStatus.Pending => "Chờ thanh toán",
                    PaymentStatus.Processing => "Đang xử lý",
                    PaymentStatus.Completed => "Đã thanh toán",
                    PaymentStatus.Failed => "Lỗi",
                    PaymentStatus.Cancelled => "Đã hủy",
                    PaymentStatus.Expired => "Hết hạn",
                    _ => status.ToString()
                };
                cboStatus.Items.Add(new ComboItem<PaymentStatus?>(label, status));
            }
            cboStatus.SelectedIndex = 0;
        }

        private void ResetFilters()
        {
            txtSearch.Text = string.Empty;
            if (cboMonth.Items.Count > 0) { cboMonth.SelectedIndex = 0; }
            if (cboStatus.Items.Count > 0) { cboStatus.SelectedIndex = 0; }
        }

        private void ExportPayments()
        {
            if (filteredRows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Xuất danh sách thanh toán",
                Filter = "CSV file (*.csv)|*.csv",
                FileName = $"Payments_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                List<string> lines = new List<string>
                {
                    "ContractId,RoomId,TenantName,Period,Amount,DueDate,Status,Description"
                };

                foreach (PaymentRow row in filteredRows)
                {
                    string contract = EscapeCsv(row.ContractId);
                    string room = EscapeCsv(row.RoomId);
                    string tenant = EscapeCsv(row.TenantName);
                    string desc = EscapeCsv(row.Description);
                    lines.Add($"{contract},{room},{tenant},\"{row.Period}\",{row.Amount},\"{row.DueDate:yyyy-MM-dd}\",\"{row.Status}\",{desc}");
                }

                System.IO.File.WriteAllLines(dialog.FileName, lines);
                MessageBox.Show("Đã xuất danh sách.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"KhÃ´ng thá»ƒ xuáº¥t file.\nChi tiáº¿t: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void DgvPayments_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            string columnName = dgvPayments.Columns[e.ColumnIndex].Name;
            if (columnName == "colActionView")
            {
                if (paymentBindingSource[e.RowIndex] is PaymentRow row)
                {
                    ShowPaymentDetail(row);
                }
            }
            else if (columnName == "colActionQr")
            {
                if (paymentBindingSource[e.RowIndex] is PaymentRow row)
                {
                    await ShowQrPreviewAsync(row);
                }
            }
        }

        private void ShowPaymentDetail(PaymentRow row)
        {
            string message = $"Hóa đơn: {row.OrderId}\n" +
                             $"Hợp đồng: {row.ContractId}\n" +
                             $"Phòng: {row.RoomId}\n" +
                             $"Người thuê: {row.TenantName}\n" +
                             $"Tháng: {row.PeriodDisplay}\n" +
                             $"Số tiền: {row.AmountDisplay}\n" +
                             $"Hạn: {row.DueDateDisplay}\n" +
                             $"Trạng thái: {row.StatusDisplay}\n" +
                             (string.IsNullOrWhiteSpace(row.Description) ? string.Empty : $"Ghi chú: {row.Description}\n") +
                             (!string.IsNullOrEmpty(row.PaymentLink) ? $"Liên kết: {row.PaymentLink}\n" : string.Empty) +
                             (!string.IsNullOrEmpty(row.QrCodeUrl) ? $"QR URL: {row.QrCodeUrl}\n" : string.Empty);

            MessageBox.Show(message, "Chi tiết hóa đơn", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async Task ShowQrPreviewAsync(PaymentRow row)
        {
            if (row == null)
            {
                return;
            }

            Cursor previous = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;

            try
            {
                QrPreviewResult preview = await GenerateQrPreviewAsync(row);
                Cursor.Current = previous;

                using QrPreviewDialog dialog = new QrPreviewDialog(row, preview);
                dialog.ShowDialog(this);
            }
            catch (Exception ex)
            {
                Cursor.Current = previous;
                MessageBox.Show($"Không thể tạo VietQR: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private async Task<QrPreviewResult> GenerateQrPreviewAsync(PaymentRow row)
        {
            if (!string.IsNullOrWhiteSpace(row.QrCodeUrl))
            {
                Image cached = await DownloadQrImageAsync(row.QrCodeUrl);
                if (cached != null)
                {
                    return new QrPreviewResult(cached, row.QrCodeUrl, row.PaymentLink);
                }
            }

            VietQRConfig config = LoadActiveVietQrConfig();
            string accountName = string.IsNullOrWhiteSpace(overrideAccountName)
                ? (config?.AccountName ?? string.Empty)
                : overrideAccountName;
            string accountNumber = string.IsNullOrWhiteSpace(overrideAccountNumber)
                ? (config?.AccountNo ?? string.Empty)
                : overrideAccountNumber;
            string bankCode = string.IsNullOrWhiteSpace(overrideBankCode)
                ? (!string.IsNullOrWhiteSpace(config?.BankCode) ? config.BankCode : config?.AcqId)
                : overrideBankCode;

            if (string.IsNullOrWhiteSpace(accountName) || string.IsNullOrWhiteSpace(accountNumber) || string.IsNullOrWhiteSpace(bankCode))
            {
                throw new InvalidOperationException("Vui lòng nhập đầy đủ Tên tài khoản, Số tài khoản và Mã ngân hàng trong mục \"Thông tin tài khoản nhận\".");
            }

            long amount = Convert.ToInt64(Math.Round(row.Amount));
            if (amount <= 0)
            {
                throw new InvalidOperationException("Số tiền thanh toán không hợp lệ.");
            }

            string description = FormatMessagePattern(config?.MessagePattern, row.RoomId, row.Period, row.Amount);
            string template = string.IsNullOrWhiteSpace(config?.Template) ? "compact" : config.Template;

            VietQRApiClient apiClient = new VietQRApiClient(
                config?.ApiKey,
                string.IsNullOrWhiteSpace(config?.BaseUrl) ? "https://api.vietqr.io/v2" : config.BaseUrl,
                string.IsNullOrWhiteSpace(config?.ApiKeyHeader) ? "x-client-id" : config.ApiKeyHeader);

            string qrUrl = row.QrCodeUrl;
            Image qrImage = null;

            if (!string.IsNullOrWhiteSpace(config?.ApiKey))
            {
                VietQRRequest apiRequest = new VietQRRequest
                {
                    AccountName = accountName,
                    AccountNo = accountNumber,
                    BankId = bankCode,
                    AcqId = bankCode,
                    Amount = amount,
                    AddInfo = description,
                    Description = description,
                    Template = template,
                    Format = "text"
                };

                try
                {
                    VietQRResponse response = await apiClient.CreatePaymentQRAsync(apiRequest);
                    if (response?.Success == true)
                    {
                        if (response.Data != null && !string.IsNullOrWhiteSpace(response.Data.QrCodeUrl))
                        {
                            if (response.Data.QrCodeUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                            {
                                qrUrl = response.Data.QrCodeUrl;
                            }
                            else
                            {
                                qrImage = apiClient.Base64ToImage(response.Data.QrCodeUrl);
                            }
                        }

                        if (!string.IsNullOrWhiteSpace(response.Data?.PaymentLink))
                        {
                            row.PaymentLink = response.Data.PaymentLink;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[Payment] VietQR API fallback: {ex.Message}");
                }
            }

            if (string.IsNullOrWhiteSpace(qrUrl))
            {
                qrUrl = apiClient.CreateQuicklink(
                    bankCode,
                    accountNumber,
                    amount,
                    description,
                    accountName,
                    template);
            }

            row.QrCodeUrl = qrUrl;
            if (string.IsNullOrWhiteSpace(row.PaymentLink))
            {
                row.PaymentLink = qrUrl;
            }

            if (qrImage == null)
            {
                qrImage = await DownloadQrImageAsync(qrUrl);
            }

            if (qrImage == null)
            {
                throw new InvalidOperationException("Không thể tải hình VietQR.");
            }

            PersistQrInfo(row);
            return new QrPreviewResult(qrImage, qrUrl, row.PaymentLink);
        }

        private static async Task<Image> DownloadQrImageAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }

            try
            {
                using HttpResponseMessage response = await sharedHttpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();
                byte[] bytes = await response.Content.ReadAsByteArrayAsync();
                using MemoryStream stream = new MemoryStream(bytes);
                using Image temp = Image.FromStream(stream);
                return (Image)temp.Clone();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Payment] táº£i QR tháº¥t báº¡i: {ex.Message}");
                return null;
            }
        }

        private void PersistQrInfo(PaymentRow row)
        {
            if (row == null || row.Id <= 0)
            {
                return;
            }

            const string update = @"
UPDATE Payments
SET QrCodeUrl = @Qr,
    PaymentLink = @Link
WHERE Id = @Id";

            SqlParameter[] parameters =
            {
                new SqlParameter("@Qr", string.IsNullOrWhiteSpace(row.QrCodeUrl) ? (object)DBNull.Value : row.QrCodeUrl),
                new SqlParameter("@Link", string.IsNullOrWhiteSpace(row.PaymentLink) ? (object)DBNull.Value : row.PaymentLink),
                new SqlParameter("@Id", row.Id)
            };

            DatabaseConnection.Instance.ExecuteNonQuery(update, parameters);
        }

        private VietQRConfig LoadActiveVietQrConfig()
        {
            if (cachedVietQrConfig != null)
            {
                return cachedVietQrConfig;
            }

            VietQRConfig config = new VietQRConfig();
            bool hasConfig = false;

            try
            {
                using SqlConnection connection = DatabaseConnection.Instance.GetConnection();
                connection.Open();

                const string sql = "SELECT ConfigKey, ConfigValue FROM VietQRConfig WHERE IsActive = 1";
                using SqlCommand command = new SqlCommand(sql, connection);
                using SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    string key = reader["ConfigKey"]?.ToString();
                    string value = reader["ConfigValue"]?.ToString();

                    switch (key)
                    {
                        case "VietQR_ApiKeyHeader":
                            config.ApiKeyHeader = value;
                            break;
                        case "VietQR_ApiKey":
                            config.ApiKey = value;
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

                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        hasConfig = true;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Payment] không thể tải cấu hình VietQR: {ex.Message}");
            }

            cachedVietQrConfig = hasConfig ? config : null;
            return cachedVietQrConfig;
        }

        private static string FormatMessagePattern(string pattern, string roomId, string month, decimal amount)
        {
            string safePattern = string.IsNullOrWhiteSpace(pattern)
                ? "Thanh toán phòng {RoomId} tháng {Month}"
                : pattern;

            return safePattern
                .Replace("{RoomId}", roomId ?? string.Empty)
                .Replace("{Month}", month ?? string.Empty)
                .Replace("{Amount}", Convert.ToInt64(Math.Round(amount)).ToString(CultureInfo.InvariantCulture));
        }
        private void RegisterColumnMax(DataGridViewTextBoxColumn column, int? maxWidth)
        {
            if (column == null)
            {
                return;
            }

            if (maxWidth.HasValue && maxWidth.Value > 0)
            {
                paymentColumnMaxWidths[column.Name] = maxWidth.Value;
            }
        }

        private void DgvPayments_ColumnWidthChanged(object sender, DataGridViewColumnEventArgs e)
        {
            if (e?.Column == null)
            {
                return;
            }

            if (paymentColumnMaxWidths.TryGetValue(e.Column.Name, out int maxWidth) && e.Column.Width > maxWidth)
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
            string propertyName,
            int width,
            bool flexible = false,
            int fillWeight = 150,
            int? maxWidth = null)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                DataPropertyName = propertyName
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
                RegisterColumnMax(column, maxWidth);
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
                RegisterColumnMax(column, maxWidth);
            }

            return column;
        }

        private static Guna2Button CreatePrimaryButton(string text)
        {
            return new Guna2Button
            {
                Text = text,
                BorderRadius = 0,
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
                BorderRadius = 0,
                FillColor = Color.White,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Size = new Size(180, 44),
                Margin = new Padding(0, 0, 12, 0)
            };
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

        private Label CreateEmptyStateLabel()
        {
            return new Label
            {
                Text = "Chưa có hóa đơn nào.",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(107, 114, 128),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
        }

        private void EnsureEmptyStateLabel()
        {
            if (lblEmptyState != null)
            {
                return;
            }

            lblEmptyState = CreateEmptyStateLabel();
            Control parent = dgvPayments?.Parent;
            if (parent != null)
            {
                parent.Controls.Add(lblEmptyState);
                lblEmptyState.BringToFront();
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


        private sealed class PaymentBreakdown
        {
            public string HouseCode { get; set; } = "KhÃ´ng xÃ¡c Ä‘á»‹nh";
            public string RoomId { get; set; } = string.Empty;
            public decimal TotalAmount { get; set; }
            public decimal PaidAmount { get; set; }
            public decimal PendingAmount { get; set; }
            public int InvoiceCount { get; set; }
        }

        private sealed class QrPreviewResult
        {
            public QrPreviewResult(Image image, string sourceUrl, string paymentLink)
            {
                Image = image;
                SourceUrl = sourceUrl;
                PaymentLink = paymentLink;
            }

            public Image Image { get; }
            public string SourceUrl { get; }
            public string PaymentLink { get; }
        }

        private sealed class QrPreviewDialog : Form
        {
            private readonly PictureBox pictureBox;
            private readonly Label lblSource;
            private readonly LinkLabel linkPayment;

            public QrPreviewDialog(PaymentRow row, QrPreviewResult preview)
            {
                if (row == null)
                {
                    throw new ArgumentNullException(nameof(row));
                }

                Text = "VietQR";
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                StartPosition = FormStartPosition.CenterParent;
                Size = new Size(460, 540);
                Padding = new Padding(20);
                BackColor = Color.White;

                Label header = new Label
                {
                    Text = string.IsNullOrWhiteSpace(row.TenantName)
                        ? $"Phòng {row.RoomId}"
                        : $"{row.TenantName} Â· {row.RoomId}",
                    Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(30, 41, 59),
                    AutoSize = true
                };
                Controls.Add(header);

                Label subHeader = new Label
                {
                    Text = $"Ká»³: {row.PeriodDisplay}  |  Số tiền: {row.AmountDisplay}",
                    Font = new Font("Segoe UI", 10F),
                    ForeColor = Color.FromArgb(71, 85, 105),
                    AutoSize = true,
                    Location = new Point(0, 32)
                };
                Controls.Add(subHeader);

                pictureBox = new PictureBox
                {
                    SizeMode = PictureBoxSizeMode.Zoom,
                    BackColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle,
                    Location = new Point(0, 64),
                    Size = new Size(400, 320)
                };
                if (preview?.Image != null)
                {
                    pictureBox.Image = preview.Image;
                }
                Controls.Add(pictureBox);

                lblSource = new Label
                {
                    Text = string.IsNullOrWhiteSpace(preview?.SourceUrl)
                        ? "Mã VietQR nội bộ"
                        : preview.SourceUrl,
                    Font = new Font("Segoe UI", 9F),
                    ForeColor = Color.FromArgb(100, 116, 139),
                    AutoSize = true,
                    Location = new Point(0, 392)
                };
                Controls.Add(lblSource);

                linkPayment = new LinkLabel
                {
                    Visible = !string.IsNullOrWhiteSpace(preview?.PaymentLink),
                    Text = "Mở liên kết thanh toán",
                    AutoSize = true,
                    Location = new Point(0, 418)
                };
                if (linkPayment.Visible)
                {
                    linkPayment.Links.Clear();
                    linkPayment.Links.Add(0, linkPayment.Text.Length, preview.PaymentLink);
                    linkPayment.LinkClicked += LinkPayment_LinkClicked;
                }
                Controls.Add(linkPayment);

                Button closeButton = new Button
                {
                    Text = "Đóng",
                    DialogResult = DialogResult.OK,
                    Width = 120,
                    Height = 36,
                    Location = new Point(0, 450)
                };
                Controls.Add(closeButton);
            }

            private void LinkPayment_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
            {
                if (e.Link.LinkData is string url && !string.IsNullOrWhiteSpace(url))
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = url,
                            UseShellExecute = true
                        });
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"KhÃ´ng thá»ƒ má»Ÿ liÃªn káº¿t: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    if (pictureBox.Image != null)
                    {
                        pictureBox.Image.Dispose();
                    }

                    pictureBox.Dispose();
                }

                base.Dispose(disposing);
            }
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

        private sealed class FeeNoticeContext
        {
            public int? ContractDbId { get; set; }
            public string ContractNumber { get; set; }
            public DateTime? ContractStart { get; set; }
            public DateTime? ContractEnd { get; set; }
            public string RoomCode { get; set; }
            public string HouseName { get; set; }
            public string HouseCode { get; set; }
            public string HouseAddress { get; set; }
            public string RepresentativeName { get; set; }
            public string RepresentativePhone { get; set; }
            public string RepresentativeEmail { get; set; }
            public List<OccupantInfo> Occupants { get; } = new List<OccupantInfo>();
        }

        private sealed class OccupantInfo
        {
            public string Name { get; set; }
            public string Phone { get; set; }
            public string Email { get; set; }
        }

        private sealed class PaymentRow
        {
            public int Id { get; set; }
            public string ContractId { get; set; } = string.Empty;
            public string RoomId { get; set; } = string.Empty;
            public string TenantName { get; set; } = string.Empty;
            public string Period { get; set; } = string.Empty;
            public decimal Amount { get; set; }
            public DateTime DueDate { get; set; }
            public string Description { get; set; } = string.Empty;
            public string OrderId { get; set; } = string.Empty;
            public PaymentStatus Status { get; set; }
            public DateTime? CreatedAt { get; set; }
            public DateTime? PaidAt { get; set; }
            public string QrCodeUrl { get; set; } = string.Empty;
            public string PaymentLink { get; set; } = string.Empty;

            public string PeriodDisplay => DateTime.TryParseExact(Period, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt)
                ? dt.ToString("MM/yyyy")
                : Period;

            public string AmountDisplay => $"{Amount:#,##0} VNĐ";
            public string DueDateDisplay => DueDate.ToString("dd/MM/yyyy");
            public string StatusDisplay => Status switch
            {
                PaymentStatus.Completed => "Đã thanh toán",
                PaymentStatus.Pending => "Chờ thanh toán",
                PaymentStatus.Processing => "Đang xử lý",
                PaymentStatus.Failed => "Lỗi",
                PaymentStatus.Cancelled => "Đã hủy",
                PaymentStatus.Expired => "Hết hạn",
                _ => Status.ToString()
            };
        }
    }
}
