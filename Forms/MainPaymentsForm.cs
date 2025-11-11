using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;
using QLTN.Controls;
using QLTN.Database;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Forms
{
    /// <summary>
    /// Màn hình quản lý thanh toán với tích hợp VietQR.
    /// </summary>
    public sealed class MainPaymentsForm : ThemedForm
    {
        private Panel surfacePanel;
        private FlowLayoutPanel summaryPanel;
        private StyledTextBox searchTextBox;
        private ComboBox statusComboBox;
        private ComboBox periodComboBox;
        private DataGridView paymentsGrid;
        private DataTable paymentsTable;
        private BindingSource paymentsBindingSource;

        private Label totalInvoicesValueLabel;
        private Label totalInvoicesHintLabel;
        private Label outstandingValueLabel;
        private Label outstandingHintLabel;
        private Label overdueValueLabel;
        private Label overdueHintLabel;

        private Panel qrPreviewPanel;
#pragma warning disable CS0169 // Field is never used - TODO: Implement QR preview functionality
        private Label qrPreviewStatusLabel;
        private Label qrPreviewInfoLabel;
        private LinkLabel qrPreviewLinkLabel;
        private PictureBox qrPreviewPictureBox;
#pragma warning restore CS0169

        private PaymentService paymentService;
        private VietQRConfig vietQrConfig;

        #region Khởi tạo

        public MainPaymentsForm()
        {
            InitializeComponent();
            InitializePaymentsTable();
            InitializeServices();
            BuildLayout();

            RefreshPeriodOptions();
            UpdateSummaryCards();
            ApplyFilters();

            _ = LoadPaymentsAsync();
        }

        private void InitializePaymentsTable()
        {
            paymentsTable = new DataTable("Payments");
            paymentsTable.Columns.Add("ContractId", typeof(string));
            paymentsTable.Columns.Add("RoomId", typeof(string));
            paymentsTable.Columns.Add("TenantName", typeof(string));
            paymentsTable.Columns.Add("Period", typeof(string));
            paymentsTable.Columns.Add("Amount", typeof(decimal));
            paymentsTable.Columns.Add("StatusCode", typeof(string));
            paymentsTable.Columns.Add("StatusDisplay", typeof(string));
            paymentsTable.Columns.Add("DueDate", typeof(DateTime));
            paymentsTable.Columns.Add("PaidAt", typeof(DateTime));
            paymentsTable.Columns.Add("OrderId", typeof(string));
            paymentsTable.Columns.Add("QrCodeUrl", typeof(string));
            paymentsTable.Columns.Add("PaymentLink", typeof(string));
            paymentsTable.Columns.Add("Description", typeof(string));
            paymentsTable.Columns.Add("CreatedAt", typeof(DateTime));
            paymentsTable.Columns.Add("IsOverdue", typeof(bool));

            paymentsBindingSource = new BindingSource
            {
                DataSource = paymentsTable
            };
        }

        private void InitializeServices()
        {
            try
            {
                vietQrConfig = LoadVietQrConfig();
                paymentService = new PaymentService(vietQrConfig, DatabaseConnection.Instance);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể khởi tạo dịch vụ thanh toán: {ex.Message}",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private VietQRConfig LoadVietQrConfig()
        {
            VietQRConfig config = new VietQRConfig();

            try
            {
                using (var connection = DatabaseConnection.Instance.GetConnection())
                {
                    connection.Open();

                    const string sql = "SELECT ConfigKey, ConfigValue FROM VietQRConfig WHERE IsActive = 1";
                    using (var command = new System.Data.SqlClient.SqlCommand(sql, connection))
                    using (var reader = command.ExecuteReader())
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
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tải cấu hình VietQR: {ex.Message}",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            return config;
        }

        #endregion

        #region Xây dựng giao diện

        private void BuildLayout()
        {
            Text = "Quản lý thanh toán";

            surfacePanel = CreateSurfacePanel(new Size(960, 560));
            surfacePanel.Dock = DockStyle.Fill;
            Controls.Add(surfacePanel);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 7,
                Padding = new Padding(28),
                BackColor = Color.Transparent
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            surfacePanel.Controls.Add(layout);

            var titleLabel = new Label
            {
                Text = "Quản lý thanh toán",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Top,
                Height = 48,
                TextAlign = ContentAlignment.MiddleLeft
            };
            layout.Controls.Add(titleLabel, 0, 0);

            var subtitleLabel = new Label
            {
                Text = "Theo dõi hóa đơn, cập nhật tiến độ thanh toán và tạo mã VietQR cho khách thuê.",
                Font = new Font("Segoe UI", 11),
                ForeColor = SecondaryTextColor,
                Dock = DockStyle.Top,
                Height = 26,
                Margin = new Padding(0, 4, 0, 18),
                TextAlign = ContentAlignment.MiddleLeft
            };
            layout.Controls.Add(subtitleLabel, 0, 1);

            summaryPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, 16),
                BackColor = Color.Transparent
            };
            layout.Controls.Add(summaryPanel, 0, 2);

            summaryPanel.Controls.Add(CreateSummaryCard("Tổng số kỳ", out totalInvoicesValueLabel, out totalInvoicesHintLabel));
            summaryPanel.Controls.Add(CreateSummaryCard("Chờ thanh toán", out outstandingValueLabel, out outstandingHintLabel));
            summaryPanel.Controls.Add(CreateSummaryCard("Quá hạn", out overdueValueLabel, out overdueHintLabel));

            var filterPanel = BuildFilterPanel();
            layout.Controls.Add(filterPanel, 0, 3);

            paymentsGrid = BuildPaymentsGrid();
            paymentsGrid.DataSource = paymentsBindingSource;
            layout.Controls.Add(paymentsGrid, 0, 4);

            qrPreviewPanel = BuildQrPreviewPanel();
            layout.Controls.Add(qrPreviewPanel, 0, 5);

            var actionsPanel = BuildActionsPanel();
            layout.Controls.Add(actionsPanel, 0, 6);
        }

        private FlowLayoutPanel BuildFilterPanel()
        {
            FlowLayoutPanel panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, 12),
                BackColor = Color.Transparent
            };

            searchTextBox = new StyledTextBox
            {
                Width = 220,
                Font = new Font("Segoe UI", 10),
                Margin = new Padding(0, 0, 12, 8)
            };
            searchTextBox.BackColor = InputBackColor;
            searchTextBox.ForeColor = Color.White;
            searchTextBox.BorderStyle = BorderStyle.FixedSingle;
            searchTextBox.TextChanged += (_, __) => ApplyFilters();
            panel.Controls.Add(LabeledControl("Từ khóa", searchTextBox));

            statusComboBox = CreateFilterComboBox(new[]
            {
                "Tất cả",
                "Chờ thanh toán",
                "Đang xử lý",
                "Quá hạn",
                "Đã thanh toán"
            });
            statusComboBox.SelectedIndexChanged += (_, __) => ApplyFilters();
            panel.Controls.Add(LabeledControl("Trạng thái", statusComboBox));

            periodComboBox = CreateFilterComboBox(Array.Empty<string>());
            periodComboBox.SelectedIndexChanged += (_, __) => ApplyFilters();
            panel.Controls.Add(LabeledControl("Kỳ thanh toán", periodComboBox));

            return panel;
        }

        private ComboBox CreateFilterComboBox(string[] items)
        {
            ComboBox comboBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10),
                BackColor = InputBackColor,
                ForeColor = Color.White,
                Width = 180,
                Margin = new Padding(0, 0, 12, 8)
            };

            if (items.Length > 0)
            {
                comboBox.Items.AddRange(items);
                comboBox.SelectedIndex = 0;
            }

            return comboBox;
        }

        private DataGridView BuildPaymentsGrid()
        {
            DataGridView grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                BackgroundColor = Color.FromArgb(48, 48, 48),
                BorderStyle = BorderStyle.None,
                GridColor = Color.FromArgb(66, 66, 66),
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(60, 60, 60);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.EnableHeadersVisualStyles = false;
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            grid.DefaultCellStyle.ForeColor = Color.White;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(80, 80, 80);
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
            grid.DefaultCellStyle.Padding = new Padding(8, 10, 8, 10);
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            grid.AllowUserToResizeColumns = false;

            // Cột cố định
            grid.Columns.Add(CreateTextColumn("colContract", "Hợp đồng", "ContractId", 120, maxWidth: 150));
            grid.Columns.Add(CreateTextColumn("colRoom", "Phòng", "RoomId", 100, maxWidth: 130));
            grid.Columns.Add(CreateTextColumn("colTenant", "Khách thuê", "TenantName", 180, true, 200, 300));
            grid.Columns.Add(CreateTextColumn("colPeriod", "Kỳ thanh toán", "Period", 140, maxWidth: 180));
            grid.Columns.Add(CreateTextColumn("colAmount", "Số tiền", "Amount", 140, maxWidth: 160));
            grid.Columns[4].DefaultCellStyle = new DataGridViewCellStyle { Format = "C0", FormatProvider = CultureInfo.GetCultureInfo("vi-VN"), Alignment = DataGridViewContentAlignment.MiddleRight };
            grid.Columns.Add(CreateTextColumn("colStatus", "Trạng thái", "StatusDisplay", 150, maxWidth: 180));
            grid.Columns.Add(CreateTextColumn("colDueDate", "Hạn thanh toán", "DueDate", 160, maxWidth: 200));
            grid.Columns[6].DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" };
            grid.Columns.Add(CreateTextColumn("colPaidAt", "Thanh toán gần nhất", "PaidAt", 180, maxWidth: 220));
            grid.Columns[7].DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" };

            grid.CellFormatting += PaymentsGrid_CellFormatting;
            return grid;
        }

        private DataGridViewTextBoxColumn CreateTextColumn(string name, string header, string dataProperty, int width, bool flexible = false, int fillWeight = 150, int? maxWidth = null)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                DataPropertyName = dataProperty
            };

            if (flexible)
            {
                column.MinimumWidth = width;
                column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                column.FillWeight = fillWeight;
                column.Resizable = DataGridViewTriState.False;
                if (maxWidth.HasValue && maxWidth.Value < width)
                {
                    column.MinimumWidth = maxWidth.Value;
                }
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
            }

            return column;
        }

        private void InitializeComponent()
        {
            // TODO: Implement Designer initialization
            this.Text = "Quản lý thanh toán";
            this.Size = new Size(1200, 800);
        }

        private void RefreshPeriodOptions()
        {
            if (periodComboBox == null)
            {
                return;
            }

            try
            {
                periodComboBox.Items.Clear();
                periodComboBox.Items.Add("Tất cả");

                const string query = @"
SELECT DISTINCT Period
FROM Payments
WHERE Period IS NOT NULL AND Period != ''
ORDER BY Period DESC";

                DataTable table = DatabaseConnection.Instance.ExecuteQuery(query);
                foreach (DataRow row in table.Rows)
                {
                    string period = row.Field<string>("Period");
                    if (!string.IsNullOrWhiteSpace(period))
                    {
                        // Format period từ yyyy-MM thành MM/yyyy
                        if (DateTime.TryParseExact(period, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime periodDate))
                        {
                            periodComboBox.Items.Add(periodDate.ToString("MM/yyyy"));
                        }
                        else
                        {
                            periodComboBox.Items.Add(period);
                        }
                    }
                }

                periodComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể tải danh sách kỳ thanh toán: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateSummaryCards()
        {
            if (paymentsTable == null || paymentsTable.Rows.Count == 0)
            {
                totalInvoicesValueLabel.Text = "0";
                totalInvoicesHintLabel.Text = "Chưa có hóa đơn nào";
                outstandingValueLabel.Text = "0";
                outstandingHintLabel.Text = "Không có khoản chờ";
                overdueValueLabel.Text = "0";
                overdueHintLabel.Text = "Không có công nợ quá hạn";
                return;
            }

            CultureInfo vi = CultureInfo.GetCultureInfo("vi-VN");
            int total = paymentsTable.Rows.Count;
            int outstanding = 0;
            int overdue = 0;
            decimal outstandingAmount = 0;
            decimal overdueAmount = 0;

            foreach (DataRow row in paymentsTable.Rows)
            {
                string statusCode = row.Field<string>("StatusCode") ?? row.Field<string>("StatusDisplay") ?? "";
                bool isOverdue = row.Field<bool>("IsOverdue");
                decimal amount = row.Field<decimal>("Amount");

                if (statusCode.Contains("Chờ") || statusCode.Contains("Pending") || statusCode == "0")
                {
                    outstanding++;
                    outstandingAmount += amount;
                }

                if (isOverdue)
                {
                    overdue++;
                    overdueAmount += amount;
                }
            }

            totalInvoicesValueLabel.Text = total.ToString("N0", vi);
            totalInvoicesHintLabel.Text = $"Tổng {total} hóa đơn trong hệ thống";

            outstandingValueLabel.Text = outstanding.ToString("N0", vi);
            outstandingHintLabel.Text = outstanding > 0 
                ? $"Tổng {outstandingAmount.ToString("N0", vi)} đ đang chờ" 
                : "Không có khoản chờ";

            overdueValueLabel.Text = overdue.ToString("N0", vi);
            overdueHintLabel.Text = overdue > 0 
                ? $"{overdue} hóa đơn quá hạn, tổng {overdueAmount.ToString("N0", vi)} đ" 
                : "Không có công nợ quá hạn";
        }

        private void ApplyFilters()
        {
            if (paymentsTable == null || paymentsBindingSource == null)
            {
                return;
            }

            try
            {
                IEnumerable<DataRow> query = paymentsTable.AsEnumerable();

                // Filter by search keyword
                string keyword = searchTextBox?.Text?.Trim() ?? string.Empty;
                if (!string.IsNullOrEmpty(keyword))
                {
                    string normalized = keyword.ToLowerInvariant();
                    query = query.Where(row =>
                        (row.Field<string>("RoomId") ?? "").ToLowerInvariant().Contains(normalized) ||
                        (row.Field<string>("TenantName") ?? "").ToLowerInvariant().Contains(normalized) ||
                        (row.Field<string>("ContractId") ?? "").ToLowerInvariant().Contains(normalized));
                }

                // Filter by status
                string statusFilter = statusComboBox?.SelectedItem?.ToString() ?? "Tất cả";
                if (statusFilter != "Tất cả")
                {
                    switch (statusFilter)
                    {
                        case "Chờ thanh toán":
                            query = query.Where(row =>
                                (row.Field<string>("StatusCode") ?? "").Contains("Pending") ||
                                (row.Field<string>("StatusDisplay") ?? "").Contains("Chờ"));
                            break;
                        case "Đang xử lý":
                            query = query.Where(row =>
                                (row.Field<string>("StatusCode") ?? "").Contains("Processing") ||
                                (row.Field<string>("StatusDisplay") ?? "").Contains("Xử lý"));
                            break;
                        case "Quá hạn":
                            query = query.Where(row => row.Field<bool>("IsOverdue"));
                            break;
                        case "Đã thanh toán":
                            query = query.Where(row =>
                                (row.Field<string>("StatusCode") ?? "").Contains("Completed") ||
                                (row.Field<string>("StatusDisplay") ?? "").Contains("Đã"));
                            break;
                    }
                }

                // Filter by period
                string periodFilter = periodComboBox?.SelectedItem?.ToString() ?? "Tất cả";
                if (periodFilter != "Tất cả")
                {
                    // Convert MM/yyyy back to yyyy-MM if needed
                    string periodValue = periodFilter;
                    if (DateTime.TryParseExact(periodFilter, "MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime periodDate))
                    {
                        periodValue = periodDate.ToString("yyyy-MM");
                    }

                    string finalPeriodValue = periodValue;
                    query = query.Where(row => (row.Field<string>("Period") ?? "") == finalPeriodValue);
                }

                // Create filtered DataTable
                DataTable filteredTable = paymentsTable.Clone();
                foreach (DataRow row in query)
                {
                    filteredTable.ImportRow(row);
                }

                paymentsBindingSource.DataSource = filteredTable;
                UpdateSummaryCards();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi áp dụng bộ lọc: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async Task LoadPaymentsAsync()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                if (paymentService != null)
                {
                    List<PaymentInfo> payments = await paymentService.GetPaymentsAsync();
                    await Task.Run(() => PopulatePaymentsTable(payments));
                }
                else
                {
                    // Fallback: load directly from database
                    await Task.Run(() => LoadPaymentsFromDatabase());
                }

                RefreshPeriodOptions();
                ApplyFilters();
                UpdateSummaryCards();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tải danh sách thanh toán: {ex.Message}",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void PopulatePaymentsTable(List<PaymentInfo> payments)
        {
            if (paymentsTable == null)
            {
                return;
            }

            if (InvokeRequired)
            {
                Invoke(new Action(() => PopulatePaymentsTable(payments)));
                return;
            }

            paymentsTable.Rows.Clear();

            foreach (PaymentInfo payment in payments)
            {
                bool isOverdue = payment.DueDate < DateTime.Now && payment.Status != PaymentStatus.Completed;
                string statusDisplay = GetStatusDisplay(payment.Status);
                string statusCode = payment.Status.ToString();

                paymentsTable.Rows.Add(
                    payment.ContractId ?? string.Empty,
                    payment.RoomId ?? string.Empty,
                    payment.TenantName ?? string.Empty,
                    payment.Period ?? string.Empty,
                    payment.Amount,
                    statusCode,
                    statusDisplay,
                    payment.DueDate,
                    payment.PaidAt ?? (DateTime?)null,
                    payment.OrderId ?? string.Empty,
                    payment.QrCodeUrl ?? string.Empty,
                    payment.PaymentLink ?? string.Empty,
                    payment.Description ?? string.Empty,
                    payment.CreatedAt,
                    isOverdue
                );
            }
        }

        private void LoadPaymentsFromDatabase()
        {
            if (paymentsTable == null)
            {
                return;
            }

            if (InvokeRequired)
            {
                Invoke(new Action(LoadPaymentsFromDatabase));
                return;
            }

            try
            {
                paymentsTable.Rows.Clear();

                const string query = @"
SELECT ContractId, RoomId, TenantName, Period, Amount, Status, DueDate, PaidAt, OrderId, QrCodeUrl, PaymentLink, Description, CreatedAt
FROM Payments
ORDER BY CreatedAt DESC";

                DataTable table = DatabaseConnection.Instance.ExecuteQuery(query);
                foreach (DataRow row in table.Rows)
                {
                    int statusValue = row.Field<int>("Status");
                    PaymentStatus status = Enum.IsDefined(typeof(PaymentStatus), statusValue)
                        ? (PaymentStatus)statusValue
                        : PaymentStatus.Pending;

                    DateTime dueDate = row.Field<DateTime>("DueDate");
                    bool isOverdue = dueDate < DateTime.Now && status != PaymentStatus.Completed;
                    string statusDisplay = GetStatusDisplay(status);
                    string statusCode = status.ToString();

                    paymentsTable.Rows.Add(
                        row.Field<string>("ContractId") ?? string.Empty,
                        row.Field<string>("RoomId") ?? string.Empty,
                        row.Field<string>("TenantName") ?? string.Empty,
                        row.Field<string>("Period") ?? string.Empty,
                        row.Field<decimal>("Amount"),
                        statusCode,
                        statusDisplay,
                        dueDate,
                        row["PaidAt"] != DBNull.Value ? row.Field<DateTime?>("PaidAt") : (DateTime?)null,
                        row.Field<string>("OrderId") ?? string.Empty,
                        row.Field<string>("QrCodeUrl") ?? string.Empty,
                        row.Field<string>("PaymentLink") ?? string.Empty,
                        row.Field<string>("Description") ?? string.Empty,
                        row.Field<DateTime?>("CreatedAt") ?? DateTime.Now,
                        isOverdue
                    );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể tải dữ liệu thanh toán: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string GetStatusDisplay(PaymentStatus status)
        {
            switch (status)
            {
                case PaymentStatus.Pending:
                    return "Chờ thanh toán";
                case PaymentStatus.Processing:
                    return "Đang xử lý";
                case PaymentStatus.Completed:
                    return "Đã thanh toán";
                case PaymentStatus.Failed:
                    return "Thất bại";
                case PaymentStatus.Cancelled:
                    return "Đã hủy";
                case PaymentStatus.Expired:
                    return "Hết hạn";
                default:
                    return "Chưa xác định";
            }
        }

        private Control CreateSummaryCard(string title, out Label valueLabel, out Label hintLabel)
        {
            Color accentColor = Color.FromArgb(59, 130, 246);
            return CreateSummaryCard(title, out valueLabel, out hintLabel, accentColor);
        }

        private Control CreateSummaryCard(string title, out Label valueLabel, out Label hintLabel, Color accentColor)
        {
            Panel card = new Panel
            {
                Size = new Size(280, 140),
                Margin = new Padding(0, 0, 18, 18),
                BackColor = Color.FromArgb(60, 60, 60),
                Padding = new Padding(20)
            };

            var titleLabel = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 11),
                ForeColor = Color.FromArgb(180, 180, 180),
                Dock = DockStyle.Top,
                Height = 24
            };
            card.Controls.Add(titleLabel);

            valueLabel = new Label
            {
                Text = "0",
                Font = new Font("Segoe UI", 32, FontStyle.Bold),
                ForeColor = accentColor,
                Dock = DockStyle.Top,
                Height = 48
            };
            card.Controls.Add(valueLabel);

            hintLabel = new Label
            {
                Text = string.Empty,
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(180, 180, 180),
                Dock = DockStyle.Fill
            };
            card.Controls.Add(hintLabel);

            return card;
        }

        private Panel BuildQrPreviewPanel()
        {
            Panel panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };
            return panel;
        }

        private Panel BuildActionsPanel()
        {
            Panel panel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = Color.White
            };
            return panel;
        }

        private Control LabeledControl(string label, Control control)
        {
            Panel container = new Panel
            {
                AutoSize = true,
                Margin = new Padding(5)
            };
            
            Label lbl = new Label
            {
                Text = label,
                Dock = DockStyle.Top,
                Height = 20
            };
            
            control.Dock = DockStyle.Top;
            
            container.Controls.Add(control);
            container.Controls.Add(lbl);
            return container;
        }

        private void PaymentsGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            DataGridView grid = sender as DataGridView;
            if (grid == null)
            {
                return;
            }

            DataRowView rowView = grid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (rowView == null)
            {
                return;
            }

            DataRow row = rowView.Row;

            // Format status column with colors
            if (grid.Columns[e.ColumnIndex].Name == "colStatus")
            {
                string status = row.Field<string>("StatusDisplay") ?? "";
                if (status.Contains("Chờ") || status.Contains("Pending"))
                {
                    e.CellStyle.ForeColor = Color.FromArgb(249, 115, 22); // Orange
                }
                else if (status.Contains("Đã") || status.Contains("Completed"))
                {
                    e.CellStyle.ForeColor = Color.FromArgb(16, 185, 129); // Green
                }
                else if (status.Contains("Quá") || status.Contains("Overdue") || row.Field<bool>("IsOverdue"))
                {
                    e.CellStyle.ForeColor = Color.FromArgb(239, 68, 68); // Red
                }
                else if (status.Contains("Xử lý") || status.Contains("Processing"))
                {
                    e.CellStyle.ForeColor = Color.FromArgb(59, 130, 246); // Blue
                }
            }

            // Format amount column
            if (grid.Columns[e.ColumnIndex].Name == "colAmount")
            {
                if (row["Amount"] != DBNull.Value)
                {
                    decimal amount = row.Field<decimal>("Amount");
                    e.Value = amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " đ";
                    e.FormattingApplied = true;
                }
            }

            // Format date columns
            if (grid.Columns[e.ColumnIndex].Name == "colDueDate" || grid.Columns[e.ColumnIndex].Name == "colPaidAt")
            {
                if (row[e.ColumnIndex] != DBNull.Value && row[e.ColumnIndex] is DateTime date)
                {
                    e.Value = date.ToString("dd/MM/yyyy");
                    e.FormattingApplied = true;

                    // Highlight overdue dates
                    if (grid.Columns[e.ColumnIndex].Name == "colDueDate" && date < DateTime.Now && row.Field<string>("StatusDisplay")?.Contains("Chờ") == true)
                    {
                        e.CellStyle.ForeColor = Color.FromArgb(239, 68, 68); // Red
                    }
                }
            }
        }

        #endregion
    }
}
