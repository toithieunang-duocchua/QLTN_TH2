using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using QLTN.Database;
using QLTN.Models;
using QLTN.Services;
using QLTN.Utilities;

namespace QLTN.Forms
{
    /// <summary>
    /// Trang thống kê tài chính: tổng hợp doanh thu, chi phí, công nợ theo tháng.
    /// </summary>
    public sealed class MainStatisticsForm : ThemedForm
    {
        private readonly HouseService houseService = new HouseService();
        private readonly DatabaseConnection database = DatabaseConnection.Instance;

        private Panel surfacePanel;
        private FlowLayoutPanel summaryPanel;
        private ComboBox cboMonth;
        private ComboBox cboYear;
        private ComboBox cboHouse;
        private ComboBox cboViewMode;
        private Guna2Button btnRefresh;
        private Guna2Button btnExport;
        private DataGridView dgvStatistics;
        private BindingSource statisticsBindingSource;
        private Label lblEmptyState;
        private Label lblStatusMessage;

        private Label lblCollectedValue;
        private Label lblCollectedHint;
        private Label lblExpectedValue;
        private Label lblExpectedHint;
        private Label lblDebtValue;
        private Label lblDebtHint;
        private Label lblExpenseValue;
        private Label lblExpenseHint;

        private bool filtersInitialized;
        private bool isLoading;

        private StatisticsSnapshot currentSnapshot = StatisticsSnapshot.Empty;
        private List<InvoiceRow> invoiceRows = new List<InvoiceRow>();

        public MainStatisticsForm()
        {
            InitializeComponent();
            BuildLayout();
            Load += async (_, __) => await InitializeAsync();
        }

        private void BuildLayout()
        {
            Text = "Báo cáo thống kê";
            surfacePanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(244, 246, 250)
            };
            Controls.Add(surfacePanel);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(28),
                BackColor = Color.Transparent
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            surfacePanel.Controls.Add(layout);

            layout.Controls.Add(BuildHeader(), 0, 0);

            summaryPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 18, 0, 10)
            };
            summaryPanel.Controls.Add(CreateSummaryCard("Đã thu", out lblCollectedValue, out lblCollectedHint, Color.FromArgb(59, 130, 246)));
            summaryPanel.Controls.Add(CreateSummaryCard("Dự kiến", out lblExpectedValue, out lblExpectedHint, Color.FromArgb(16, 185, 129)));
            summaryPanel.Controls.Add(CreateSummaryCard("Công nợ", out lblDebtValue, out lblDebtHint, Color.FromArgb(249, 115, 22)));
            summaryPanel.Controls.Add(CreateSummaryCard("Chi phí", out lblExpenseValue, out lblExpenseHint, Color.FromArgb(239, 68, 68)));
            layout.Controls.Add(summaryPanel, 0, 1);

            ResponsiveLayoutHelper.AttachFlowLayoutResizer(
                summaryPanel,
                () => Math.Max(360, ClientSize.Width - 56));

            layout.Controls.Add(BuildFilterPanel(), 0, 2);
            layout.Controls.Add(BuildGridPanel(), 0, 3);
            layout.Controls.Add(BuildFooterPanel(), 0, 4);
        }

        private Control BuildHeader()
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };

            Label title = new Label
            {
                Text = "Thống kê tài chính",
                Font = new Font("Segoe UI Semibold", 20F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                AutoSize = true
            };
            header.Controls.Add(title);

            Label subtitle = new Label
            {
                Text = "Theo dõi doanh thu – chi phí – công nợ cho từng tháng, áp dụng bộ lọc theo nhà và chế độ xem.",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true,
                Location = new Point(0, title.Bottom + 6)
            };
            header.Controls.Add(subtitle);

            return header;
        }

        private Control BuildFilterPanel()
        {
            FlowLayoutPanel filterPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 12, 0, 12)
            };

            cboMonth = CreateFilterCombo();
            cboYear = CreateFilterCombo();
            cboHouse = CreateFilterCombo(220);
            cboViewMode = CreateFilterCombo(180);

            filterPanel.Controls.Add(CreateFilterField("Tháng", cboMonth));
            filterPanel.Controls.Add(CreateFilterField("Năm", cboYear));
            filterPanel.Controls.Add(CreateFilterField("Nhà", cboHouse));
            filterPanel.Controls.Add(CreateFilterField("Chế độ xem", cboViewMode));

            btnRefresh = CreatePrimaryButton("Tải dữ liệu");
            btnRefresh.Margin = new Padding(0, 18, 12, 0);
            btnRefresh.Click += async (_, __) => await RefreshStatisticsAsync();

            btnExport = CreateSecondaryButton("Xuất CSV");
            btnExport.Margin = new Padding(0, 18, 0, 0);
            btnExport.Click += BtnExport_Click;
            btnExport.Enabled = false;

            filterPanel.Controls.Add(btnRefresh);
            filterPanel.Controls.Add(btnExport);

            cboMonth.SelectedIndexChanged += FiltersChanged;
            cboYear.SelectedIndexChanged += FiltersChanged;
            cboHouse.SelectedIndexChanged += FiltersChanged;
            cboViewMode.SelectedIndexChanged += ViewModeChanged;

            return filterPanel;
        }

        private Control BuildGridPanel()
        {
            Panel container = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            dgvStatistics = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            dgvStatistics.EnableHeadersVisualStyles = false;
            dgvStatistics.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            dgvStatistics.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85);
            dgvStatistics.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            dgvStatistics.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dgvStatistics.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 8, 10, 8);
            dgvStatistics.DefaultCellStyle.BackColor = Color.White;
            dgvStatistics.DefaultCellStyle.ForeColor = Color.FromArgb(31, 41, 55);
            dgvStatistics.DefaultCellStyle.SelectionBackColor = Color.FromArgb(243, 244, 255);
            dgvStatistics.DefaultCellStyle.SelectionForeColor = Color.FromArgb(79, 70, 229);
            dgvStatistics.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            dgvStatistics.DefaultCellStyle.Padding = new Padding(8, 6, 8, 6);
            dgvStatistics.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 250, 252);

            statisticsBindingSource = new BindingSource();
            dgvStatistics.DataSource = statisticsBindingSource;

            lblEmptyState = new Label
            {
                Text = "Chưa có dữ liệu cho bộ lọc hiện tại.",
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(100, 116, 139),
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                Visible = false
            };

            container.Controls.Add(dgvStatistics);
            container.Controls.Add(lblEmptyState);
            return container;
        }
        private Control BuildFooterPanel()
        {
            Panel footer = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 12, 0, 0)
            };

            lblStatusMessage = new Label
            {
                Text = "Chưa tải dữ liệu.",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true
            };
            footer.Controls.Add(lblStatusMessage);

            return footer;
        }

        private async Task InitializeAsync()
        {
            PopulateMonthYearFilters();
            PopulateViewModes();
            await LoadHouseFiltersAsync();
            filtersInitialized = true;
            await RefreshStatisticsAsync();
        }

        private void PopulateMonthYearFilters()
        {
            cboMonth.Items.Clear();
            var now = DateTime.Now;
            for (int month = 1; month <= 12; month++)
            {
                string label = $"Tháng {month:00}";
                cboMonth.Items.Add(new ComboItem<int>(label, month));
            }

            cboYear.Items.Clear();
            int currentYear = now.Year;
            for (int year = currentYear - 2; year <= currentYear + 1; year++)
            {
                cboYear.Items.Add(new ComboItem<int>(year.ToString(), year));
            }

            cboMonth.SelectedIndex = now.Month - 1;
            cboYear.SelectedIndex = Math.Max(0, cboYear.FindStringExact(currentYear.ToString()));
        }

        private void PopulateViewModes()
        {
            cboViewMode.Items.Clear();
            cboViewMode.Items.Add(new ComboItem<StatisticsViewMode>("Theo phòng", StatisticsViewMode.Room));
            cboViewMode.Items.Add(new ComboItem<StatisticsViewMode>("Theo nhà", StatisticsViewMode.House));
            cboViewMode.SelectedIndex = 0;
        }

        private async Task LoadHouseFiltersAsync()
        {
            try
            {
                IReadOnlyList<House> houses = await Task.Run(() => houseService.GetAllHouses());
                cboHouse.Items.Clear();
                cboHouse.Items.Add(new ComboItem<int?>("Tất cả nhà", null));
                foreach (House house in houses.OrderBy(h => h.Name))
                {
                    string display = string.IsNullOrWhiteSpace(house.Name)
                        ? $"{house.Code ?? "Nhà"} (ID {house.Id})"
                        : house.Name;
                    cboHouse.Items.Add(new ComboItem<int?>(display, house.Id));
                }
                cboHouse.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tải danh sách nhà. Chi tiết: {ex.Message}",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                cboHouse.Items.Clear();
                cboHouse.Items.Add(new ComboItem<int?>("Toàn bộ hệ thống", null));
                cboHouse.SelectedIndex = 0;
            }
        }

        private async void FiltersChanged(object sender, EventArgs e)
        {
            if (!filtersInitialized)
            {
                return;
            }

            await RefreshStatisticsAsync();
        }

        private void ViewModeChanged(object sender, EventArgs e)
        {
            if (!filtersInitialized)
            {
                return;
            }

            ApplyViewMode();
        }

        private StatisticsFilter GetCurrentFilter()
        {
            int month = ((ComboItem<int>)cboMonth.SelectedItem)?.Value ?? DateTime.Now.Month;
            int year = ((ComboItem<int>)cboYear.SelectedItem)?.Value ?? DateTime.Now.Year;
            int? houseId = ((ComboItem<int?>)cboHouse.SelectedItem)?.Value;
            return new StatisticsFilter(month, year, houseId);
        }

        private StatisticsViewMode GetCurrentViewMode()
        {
            return ((ComboItem<StatisticsViewMode>)cboViewMode.SelectedItem)?.Value ?? StatisticsViewMode.Room;
        }

        private async Task RefreshStatisticsAsync()
        {
            if (isLoading || !filtersInitialized)
            {
                return;
            }

            isLoading = true;
            SetLoadingState(true);

            try
            {
                StatisticsFilter filter = GetCurrentFilter();
                currentSnapshot = await Task.Run(() => QueryStatistics(filter));
                invoiceRows = currentSnapshot.InvoiceRows;
                UpdateSummaryCards(currentSnapshot);
                ApplyViewMode();
                lblStatusMessage.Text = $"Đã cập nhật lúc {DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                currentSnapshot = StatisticsSnapshot.Empty;
                invoiceRows = new List<InvoiceRow>();
                UpdateSummaryCards(currentSnapshot);
                ApplyViewMode();
                lblStatusMessage.Text = $"Không thể tải dữ liệu thống kê: {ex.Message}";
            }
            finally
            {
                SetLoadingState(false);
                isLoading = false;
            }
        }

        private StatisticsSnapshot QueryStatistics(StatisticsFilter filter)
        {
            List<InvoiceRow> invoices = new List<InvoiceRow>();
            decimal collected = 0;
            decimal expected = 0;
            decimal expenses = 0;

            using (SqlConnection connection = database.GetConnection())
            {
                connection.Open();

                collected = ExecuteScalarDecimal(connection, @"
                    SELECT ISNULL(SUM(tt.soTien), 0)
                    FROM thanhtoan tt
                    INNER JOIN thongbaophi tbp ON tt.idThongBaoPhi = tbp.id
                    INNER JOIN hopdong hd ON tbp.idHopDong = hd.id
                    INNER JOIN phong p ON hd.idPhong = p.id
                    WHERE MONTH(tt.ngayThanhToan) = @Month
                      AND YEAR(tt.ngayThanhToan) = @Year
                      AND (@HouseId IS NULL OR p.idCanNha = @HouseId);", filter);

                expected = ExecuteScalarDecimal(connection, @"
                    SELECT ISNULL(SUM(tbp.tongTien), 0)
                    FROM thongbaophi tbp
                    INNER JOIN hopdong hd ON tbp.idHopDong = hd.id
                    INNER JOIN phong p ON hd.idPhong = p.id
                    WHERE MONTH(tbp.hanThanhToan) = @Month
                      AND YEAR(tbp.hanThanhToan) = @Year
                      AND (@HouseId IS NULL OR p.idCanNha = @HouseId);", filter);

                expenses = ExecuteScalarDecimal(connection, @"
                    SELECT ISNULL(SUM(cp.soTien), 0)
                    FROM chiphiphatsinh cp
                    LEFT JOIN phong p ON cp.idPhong = p.id
                    WHERE MONTH(cp.ngayChi) = @Month
                      AND YEAR(cp.ngayChi) = @Year
                      AND (
                            @HouseId IS NULL
                            OR (cp.idPhong IS NOT NULL AND p.idCanNha = @HouseId)
                            OR (cp.idPhong IS NULL)
                          );", filter);

                using (SqlCommand command = new SqlCommand(@"
                    SELECT 
                        COALESCE(cn.tenNha, '(Chưa đặt tên)') AS HouseName,
                        p.maPhong,
                        nt.hoTen AS TenantName,
                        tbp.tongTien,
                        ISNULL(SUM(tt.soTien), 0) AS PaidAmount,
                        tbp.trangThaiThanhToan,
                        tbp.hanThanhToan,
                        MAX(tt.ngayThanhToan) AS LastPaymentDate
                    FROM thongbaophi tbp
                    INNER JOIN hopdong hd ON tbp.idHopDong = hd.id
                    INNER JOIN phong p ON hd.idPhong = p.id
                    LEFT JOIN cannha cn ON p.idCanNha = cn.id
                    LEFT JOIN nguoithue nt ON hd.idNguoiDaiDien = nt.id
                    LEFT JOIN thanhtoan tt ON tt.idThongBaoPhi = tbp.id
                    WHERE MONTH(tbp.hanThanhToan) = @Month
                      AND YEAR(tbp.hanThanhToan) = @Year
                      AND (@HouseId IS NULL OR p.idCanNha = @HouseId)
                    GROUP BY cn.tenNha, p.maPhong, nt.hoTen, tbp.tongTien, tbp.trangThaiThanhToan, tbp.hanThanhToan
                    ORDER BY cn.tenNha, p.maPhong;", connection))
                {
                    AddFilterParameters(command, filter);
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            decimal invoiceAmount = reader.GetDecimal(reader.GetOrdinal("tongTien"));
                            decimal paidAmount = reader.GetDecimal(reader.GetOrdinal("PaidAmount"));
                            paidAmount = Math.Max(0, Math.Min(invoiceAmount, paidAmount));

                            invoices.Add(new InvoiceRow
                            {
                                HouseName = reader["HouseName"] as string ?? "(Chưa đặt tên)",
                                RoomCode = reader["maPhong"] as string ?? string.Empty,
                                TenantName = reader["TenantName"] as string ?? "(Chưa cập nhật)",
                                InvoiceAmount = invoiceAmount,
                                PaidAmount = paidAmount,
                                Status = reader["trangThaiThanhToan"] as string ?? "Chưa cập nhật",
                                DueDate = reader.GetDateTime(reader.GetOrdinal("hanThanhToan")),
                                LastPaymentDate = reader.IsDBNull(reader.GetOrdinal("LastPaymentDate"))
                                    ? (DateTime?)null
                                    : reader.GetDateTime(reader.GetOrdinal("LastPaymentDate"))
                            });
                        }
                    }
                }
            }

            decimal outstanding = Math.Max(0, expected - collected);
            decimal netProfit = collected - expenses;

            return new StatisticsSnapshot(collected, expected, outstanding, expenses, netProfit, invoices);
        }

        private decimal ExecuteScalarDecimal(SqlConnection connection, string sql, StatisticsFilter filter)
        {
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                AddFilterParameters(command, filter);
                object result = command.ExecuteScalar();
                if (result == null || result == DBNull.Value)
                {
                    return 0;
                }
                return Convert.ToDecimal(result, CultureInfo.InvariantCulture);
            }
        }

        private static void AddFilterParameters(SqlCommand command, StatisticsFilter filter)
        {
            command.Parameters.AddWithValue("@Month", filter.Month);
            command.Parameters.AddWithValue("@Year", filter.Year);
            command.Parameters.AddWithValue("@HouseId", (object?)filter.HouseId ?? DBNull.Value);
        }

        private void ApplyViewMode()
        {
            statisticsBindingSource.SuspendBinding();
            dgvStatistics.Columns.Clear();

            if (GetCurrentViewMode() == StatisticsViewMode.Room)
            {
                ConfigureRoomColumns();
                statisticsBindingSource.DataSource = invoiceRows;
            }
            else
            {
                List<HouseAggregateRow> aggregates = BuildAggregatedRows(invoiceRows);
                ConfigureHouseColumns();
                statisticsBindingSource.DataSource = aggregates;
            }

            statisticsBindingSource.ResumeBinding();

            bool hasData = statisticsBindingSource.Count > 0;
            dgvStatistics.Visible = hasData;
            lblEmptyState.Visible = !hasData;
            btnExport.Enabled = hasData;
        }
        private void ConfigureRoomColumns()
        {
            dgvStatistics.Columns.Add(CreateTextColumn("HouseName", "Nhà", 180));
            dgvStatistics.Columns.Add(CreateTextColumn("RoomCode", "Phòng", 110));
            dgvStatistics.Columns.Add(CreateTextColumn("TenantName", "Người thuê", 180));
            dgvStatistics.Columns.Add(CreateCurrencyColumn("InvoiceAmount", "Phải thu"));
            dgvStatistics.Columns.Add(CreateCurrencyColumn("PaidAmount", "Đã thu"));
            dgvStatistics.Columns.Add(CreateCurrencyColumn("OutstandingAmount", "Còn nợ"));
            dgvStatistics.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "DueDate",
                HeaderText = "Hạn thanh toán",
                Width = 140,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Format = "dd/MM/yyyy",
                    Alignment = DataGridViewContentAlignment.MiddleLeft
                }
            });
            dgvStatistics.Columns.Add(CreateTextColumn("Status", "Trạng thái", 160));
        }

        private void ConfigureHouseColumns()
        {
            dgvStatistics.Columns.Add(CreateTextColumn("HouseName", "Nhà", 220));
            dgvStatistics.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "RoomCount",
                HeaderText = "Số phòng",
                Width = 110,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    Format = "N0"
                }
            });
            dgvStatistics.Columns.Add(CreateCurrencyColumn("ExpectedAmount", "Phải thu"));
            dgvStatistics.Columns.Add(CreateCurrencyColumn("CollectedAmount", "Đã thu"));
            dgvStatistics.Columns.Add(CreateCurrencyColumn("OutstandingAmount", "Còn nợ"));
            dgvStatistics.Columns.Add(CreateCurrencyColumn("NetProfit", "Lợi nhuận"));
        }

        private static List<HouseAggregateRow> BuildAggregatedRows(IEnumerable<InvoiceRow> invoices)
        {
            return invoices
                .GroupBy(row => string.IsNullOrWhiteSpace(row.HouseName) ? "(Chưa đặt tên)" : row.HouseName)
                .Select(group => new HouseAggregateRow
                {
                    HouseName = group.Key,
                    RoomCount = group.Select(r => r.RoomCode).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                    ExpectedAmount = group.Sum(r => r.InvoiceAmount),
                    CollectedAmount = group.Sum(r => r.PaidAmount),
                    OutstandingAmount = group.Sum(r => r.OutstandingAmount),
                    NetProfit = group.Sum(r => r.PaidAmount) - group.Sum(r => r.OutstandingAmount)
                })
                .OrderByDescending(row => row.CollectedAmount)
                .ToList();
        }

        private void UpdateSummaryCards(StatisticsSnapshot snapshot)
        {
            lblCollectedValue.Text = FormatCurrency(snapshot.RevenueCollected);
            lblCollectedHint.Text = snapshot.RevenueCollected > 0
                ? "Đã ghi nhận các khoản thanh toán trong tháng."
                : "Chưa phát sinh thanh toán.";

            lblExpectedValue.Text = FormatCurrency(snapshot.RevenueExpected);
            lblExpectedHint.Text = snapshot.RevenueExpected > 0
                ? "Từ các thông báo phí đã gửi trong tháng."
                : "Chưa tạo thông báo phí.";

            lblDebtValue.Text = FormatCurrency(snapshot.Outstanding);
            lblDebtHint.Text = snapshot.Outstanding > 0
                ? "Cần nhắc khách thanh toán đúng hạn."
                : "Không còn công nợ.";

            lblExpenseValue.Text = FormatCurrency(snapshot.Expenses);
            lblExpenseHint.Text = snapshot.Expenses > 0
                ? $"Lợi nhuận ròng: {FormatCurrency(snapshot.NetProfit)}"
                : "Chưa ghi nhận chi phí.";
        }

        private static string FormatCurrency(decimal value)
        {
            return value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " ₫";
        }

        private static string FormatNumber(decimal value)
        {
            return value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
        }

        private void SetLoadingState(bool loading)
        {
            btnRefresh.Enabled = !loading;
            Cursor = loading ? Cursors.WaitCursor : Cursors.Default;
            if (loading)
            {
                lblStatusMessage.Text = "Đang tải dữ liệu thống kê...";
            }
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            if (statisticsBindingSource.Count == 0)
            {
                MessageBox.Show(
                    "Không có dữ liệu để xuất.",
                    "Thông báo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            using (SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "CSV (Comma delimited)|*.csv",
                FileName = $"BaoCao_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    if (GetCurrentViewMode() == StatisticsViewMode.Room)
                    {
                        ExportRoomRows(dialog.FileName, invoiceRows);
                    }
                    else
                    {
                        ExportHouseRows(dialog.FileName, BuildAggregatedRows(invoiceRows));
                    }
                    lblStatusMessage.Text = $"Đã xuất dữ liệu: {dialog.FileName}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Không thể xuất dữ liệu.\nChi tiết: {ex.Message}",
                        "Lỗi",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private static void ExportRoomRows(string filePath, IEnumerable<InvoiceRow> rows)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("Nha,Phong,Nguoi thue,Pha thu,Da thu,Cong no,Han thanh toan,Trang thai,Lan thanh toan cuoi");

            foreach (InvoiceRow row in rows)
            {
                builder.AppendLine(string.Join(",",
                    EscapeCsv(row.HouseName),
                    EscapeCsv(row.RoomCode),
                    EscapeCsv(row.TenantName),
                    EscapeCsv(FormatNumber(row.InvoiceAmount)),
                    EscapeCsv(FormatNumber(row.PaidAmount)),
                    EscapeCsv(FormatNumber(row.OutstandingAmount)),
                    EscapeCsv(row.DueDate.ToString("dd/MM/yyyy")),
                    EscapeCsv(row.Status),
                    EscapeCsv(row.LastPaymentDate?.ToString("dd/MM/yyyy") ?? "-")));
            }

            File.WriteAllText(filePath, builder.ToString(), Encoding.UTF8);
        }

        private static void ExportHouseRows(string filePath, IEnumerable<HouseAggregateRow> rows)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("Nha,So phong,Pha thu,Da thu,Cong no,Loi nhuan");

            foreach (HouseAggregateRow row in rows)
            {
                builder.AppendLine(string.Join(",",
                    EscapeCsv(row.HouseName),
                    EscapeCsv(row.RoomCount.ToString()),
                    EscapeCsv(FormatNumber(row.ExpectedAmount)),
                    EscapeCsv(FormatNumber(row.CollectedAmount)),
                    EscapeCsv(FormatNumber(row.OutstandingAmount)),
                    EscapeCsv(FormatNumber(row.NetProfit))));
            }

            File.WriteAllText(filePath, builder.ToString(), Encoding.UTF8);
        }

        private static string EscapeCsv(string value)
        {
            value ??= string.Empty;
            string normalized = value.Replace("\"", "\"\"");
            return $"\"{normalized}\"";
        }

        private static Guna2Panel CreateSummaryCard(string title, out Label valueLabel, out Label hintLabel, Color accentColor)
        {
            Guna2Panel panel = new Guna2Panel
            {
                BorderRadius = 18,
                FillColor = Color.White,
                BorderThickness = 0,
                Size = new Size(230, 120),
                Margin = new Padding(0, 0, 16, 12),
                Padding = new Padding(18, 16, 18, 14)
            };
            panel.ShadowDecoration.Enabled = true;
            panel.ShadowDecoration.Depth = 6;

            Label lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true
            };
            panel.Controls.Add(lblTitle);

            valueLabel = new Label
            {
                Text = "0 ₫",
                Font = new Font("Segoe UI Semibold", 24F, FontStyle.Bold),
                ForeColor = accentColor,
                Location = new Point(0, 32),
                AutoSize = true
            };
            panel.Controls.Add(valueLabel);

            hintLabel = new Label
            {
                Text = "Đang cập nhật...",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(0, 70),
                MaximumSize = new Size(panel.Width - 32, 0),
                AutoSize = true
            };
            panel.Controls.Add(hintLabel);

            return panel;
        }

        private static ComboBox CreateFilterCombo(int width = 140)
        {
            return new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = width,
                Font = new Font("Segoe UI", 10F)
            };
        }

        private static FlowLayoutPanel CreateFilterField(string labelText, Control control)
        {
            FlowLayoutPanel panel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 18, 0)
            };

            Label label = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true
            };
            panel.Controls.Add(label);

            control.Margin = new Padding(0, 4, 0, 0);
            panel.Controls.Add(control);

            return panel;
        }

        private static Guna2Button CreatePrimaryButton(string text)
        {
            return new Guna2Button
            {
                Text = text,
                BorderRadius = 10,
                FillColor = Color.FromArgb(59, 130, 246),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                Size = new Size(150, 42),
                Cursor = Cursors.Hand
            };
        }

        private static Guna2Button CreateSecondaryButton(string text)
        {
            return new Guna2Button
            {
                Text = text,
                BorderRadius = 10,
                FillColor = Color.White,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(209, 213, 219),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Size = new Size(150, 42),
                Cursor = Cursors.Hand
            };
        }

        private static DataGridViewTextBoxColumn CreateTextColumn(string propertyName, string headerText, int width)
        {
            return new DataGridViewTextBoxColumn
            {
                DataPropertyName = propertyName,
                HeaderText = headerText,
                Width = width,
                MinimumWidth = 80,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            };
        }

        private static DataGridViewTextBoxColumn CreateCurrencyColumn(string propertyName, string headerText)
        {
            return new DataGridViewTextBoxColumn
            {
                DataPropertyName = propertyName,
                HeaderText = headerText,
                Width = 140,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleRight,
                    Format = "N0"
                }
            };
        }
        private sealed class ComboItem<T>
        {
            public string Label { get; }
            public T Value { get; }

            public ComboItem(string label, T value)
            {
                Label = label;
                Value = value;
            }

            public override string ToString()
            {
                return Label;
            }
        }

        private sealed class StatisticsSnapshot
        {
            public static StatisticsSnapshot Empty { get; } = new StatisticsSnapshot(0, 0, 0, 0, 0, new List<InvoiceRow>());

            public decimal RevenueCollected { get; }
            public decimal RevenueExpected { get; }
            public decimal Outstanding { get; }
            public decimal Expenses { get; }
            public decimal NetProfit { get; }
            public List<InvoiceRow> InvoiceRows { get; }

            public StatisticsSnapshot(
                decimal revenueCollected,
                decimal revenueExpected,
                decimal outstanding,
                decimal expenses,
                decimal netProfit,
                List<InvoiceRow> invoiceRows)
            {
                RevenueCollected = revenueCollected;
                RevenueExpected = revenueExpected;
                Outstanding = outstanding;
                Expenses = expenses;
                NetProfit = netProfit;
                InvoiceRows = invoiceRows ?? new List<InvoiceRow>();
            }
        }

        private sealed class InvoiceRow
        {
            public string HouseName { get; set; } = string.Empty;
            public string RoomCode { get; set; } = string.Empty;
            public string TenantName { get; set; } = string.Empty;
            public decimal InvoiceAmount { get; set; }
            public decimal PaidAmount { get; set; }
            public string Status { get; set; } = string.Empty;
            public DateTime DueDate { get; set; }
            public DateTime? LastPaymentDate { get; set; }
            public decimal OutstandingAmount => Math.Max(0, InvoiceAmount - PaidAmount);
        }

        private sealed class HouseAggregateRow
        {
            public string HouseName { get; set; } = string.Empty;
            public int RoomCount { get; set; }
            public decimal ExpectedAmount { get; set; }
            public decimal CollectedAmount { get; set; }
            public decimal OutstandingAmount { get; set; }
            public decimal NetProfit { get; set; }
        }

        private sealed class StatisticsFilter
        {
            public int Month { get; }
            public int Year { get; }
            public int? HouseId { get; }

            public StatisticsFilter(int month, int year, int? houseId)
            {
                Month = month;
                Year = year;
                HouseId = houseId;
            }
        }

        private enum StatisticsViewMode
        {
            Room,
            House
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(6F, 13F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1280, 720);
            Name = "MainStatisticsForm";
            Text = "Báo cáo thống kê";
            ResumeLayout(false);
        }
    }
}
