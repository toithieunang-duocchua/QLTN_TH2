using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using QLTN.Database;
using QLTN.Models;
using QLTN.Utilities;

namespace QLTN.Forms
{
    /// <summary>
    /// Financial overview screen: revenue vs pending vs overdue plus cashflow grid.
    /// </summary>
    public sealed class MainFinanceForm : ThemedForm
    {
        private readonly List<FinanceTransactionRow> transactions = new List<FinanceTransactionRow>();
        private readonly BindingSource transactionBindingSource = new BindingSource();

        private Panel surfacePanel;
        private FlowLayoutPanel summaryPanel;
        private FlowLayoutPanel insightsPanel;
        private ComboBox cboMonth;
        private ComboBox cboYear;
        private ComboBox cboHouse;
        private ComboBox cboStatus;
        private DataGridView dgvCashflow;
        private Label lblStatusBar;

        private Label lblCollectedValue;
        private Label lblCollectedHint;
        private Label lblPendingValue;
        private Label lblPendingHint;
        private Label lblOverdueValue;
        private Label lblOverdueHint;
        private Label lblCollectionRateValue;
        private Label lblCollectionRateHint;

        public MainFinanceForm()
        {
            InitializeComponent();
            BuildLayout();
            Load += (_, __) => RefreshFinanceData();
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(6F, 13F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1280, 720);
            Name = nameof(MainFinanceForm);
            Text = "Tài chính";
            ResumeLayout(false);
        }

        private void BuildLayout()
        {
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
                RowCount = 4,
                Padding = new Padding(28),
                BackColor = Color.Transparent
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));
            surfacePanel.Controls.Add(layout);

            layout.Controls.Add(BuildHeader(), 0, 0);

            summaryPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 18, 0, 12)
            };
            summaryPanel.Controls.Add(CreateSummaryCard("Đã thu", out lblCollectedValue, out lblCollectedHint, Color.FromArgb(16, 185, 129)));
            summaryPanel.Controls.Add(CreateSummaryCard("Chờ thu", out lblPendingValue, out lblPendingHint, Color.FromArgb(59, 130, 246)));
            summaryPanel.Controls.Add(CreateSummaryCard("Quá hạn", out lblOverdueValue, out lblOverdueHint, Color.FromArgb(239, 68, 68)));
            summaryPanel.Controls.Add(CreateSummaryCard("Tỷ lệ thu", out lblCollectionRateValue, out lblCollectionRateHint, Color.FromArgb(249, 115, 22)));
            layout.Controls.Add(summaryPanel, 0, 1);

            ResponsiveLayoutHelper.AttachFlowLayoutResizer(
                summaryPanel,
                () => Math.Max(360, ClientSize.Width - 56));

            layout.Controls.Add(BuildUpperContent(), 0, 2);
            layout.Controls.Add(BuildLowerContent(), 0, 3);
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
                Text = "Tổng quan tài chính",
                Font = new Font("Segoe UI Semibold", 24F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                AutoSize = true
            };
            header.Controls.Add(title);

            Label subtitle = new Label
            {
                Text = "Theo dõi tình trạng thu phí - công nợ - tỷ lệ thu hồi theo tháng và từng tòa nhà.",
                Font = new Font("Segoe UI", 10.5F),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true,
                Location = new Point(0, title.Bottom + 6)
            };
            header.Controls.Add(subtitle);

            return header;
        }

        private Control BuildUpperContent()
        {
            TableLayoutPanel panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 18)
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));

            panel.Controls.Add(BuildFilterPanel(), 0, 0);
            panel.Controls.Add(BuildInsightPanel(), 1, 0);

            return panel;
        }

        private Control BuildLowerContent()
        {
            Panel container = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            dgvCashflow = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackgroundColor = Color.White,
                RowHeadersVisible = false,
                DataSource = transactionBindingSource
            };
            ConfigureCashflowColumns();
            container.Controls.Add(dgvCashflow);

            lblStatusBar = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(71, 85, 105),
                Padding = new Padding(4, 0, 0, 0)
            };
            container.Controls.Add(lblStatusBar);

            return container;
        }

        private Control BuildFilterPanel()
        {
            FlowLayoutPanel filters = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 18, 0)
            };

            cboMonth = CreateFilterComboBox(150);
            cboYear = CreateFilterComboBox(120);
            cboHouse = CreateFilterComboBox(200);
            cboStatus = CreateFilterComboBox(160);

            filters.Controls.Add(CreateFilterField("Tháng", cboMonth));
            filters.Controls.Add(CreateFilterField("Năm", cboYear));
            filters.Controls.Add(CreateFilterField("Tất cả nhà ", cboHouse));
            filters.Controls.Add(CreateFilterField("Trạng thái", cboStatus));

            Button btnRefresh = CreatePrimaryButton("Tải dữ liệu");
            btnRefresh.Margin = new Padding(0, 22, 12, 0);
            btnRefresh.Click += (_, __) => ImportDataFromFile();
            filters.Controls.Add(btnRefresh);

            Button btnLoadFromDB = CreateSecondaryButton("Tải từ DB");
            btnLoadFromDB.Margin = new Padding(0, 22, 12, 0);
            btnLoadFromDB.Click += (_, __) => RefreshFinanceData();
            filters.Controls.Add(btnLoadFromDB);

            Button btnExport = CreateSecondaryButton("Xuất CSV");
            btnExport.Margin = new Padding(0, 22, 0, 0);
            btnExport.Click += (_, __) => ExportCashflow();
            filters.Controls.Add(btnExport);

            cboMonth.SelectedIndexChanged += (_, __) => ApplyFilters();
            cboYear.SelectedIndexChanged += (_, __) => ApplyFilters();
            cboHouse.SelectedIndexChanged += (_, __) => ApplyFilters();
            cboStatus.SelectedIndexChanged += (_, __) => ApplyFilters();

            return filters;
        }

        private Control BuildInsightPanel()
        {
            Panel panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(20),
                Margin = new Padding(0)
            };
            panel.Paint += (_, e) =>
            {
                using Pen borderPen = new Pen(Color.FromArgb(229, 231, 235));
                e.Graphics.DrawRectangle(borderPen, 0, 0, panel.Width - 1, panel.Height - 1);
            };

            Label title = new Label
            {
                Text = "Ghi chú nhanh",
                Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                Dock = DockStyle.Top
            };
            panel.Controls.Add(title);

            insightsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(0, 10, 0, 0)
            };
            panel.Controls.Add(insightsPanel);

            return panel;
        }

        private Control CreateSummaryCard(string title, out Label valueLabel, out Label hintLabel, Color accentColor)
        {
            Panel card = new Panel
            {
                Width = 240,
                Height = 120,
                BackColor = Color.White,
                Padding = new Padding(18, 16, 18, 12),
                Margin = new Padding(0, 0, 16, 12)
            };
            card.Paint += (_, e) =>
            {
                using Pen borderPen = new Pen(Color.FromArgb(226, 232, 240));
                e.Graphics.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
            };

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
                Font = new Font("Segoe UI Semibold", 26F, FontStyle.Bold),
                ForeColor = accentColor,
                AutoSize = true,
                Location = new Point(0, 32)
            };
            card.Controls.Add(valueLabel);

            hintLabel = new Label
            {
                Text = "--",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true,
                Location = new Point(0, 74)
            };
            card.Controls.Add(hintLabel);

            return card;
        }

        #region Data loading

        private void RefreshFinanceData()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                LoadTransactions();
                PopulateFilters();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tải dữ liệu tài chính.\nChi tiết: {ex.Message}",
                    "Tài chính",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void ImportDataFromFile()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = "CSV Files (*.csv)|*.csv|Excel Files (*.xlsx;*.xls)|*.xlsx;*.xls|All Files (*.*)|*.*";
                dialog.Title = "Chọn file dữ liệu để import";
                dialog.Multiselect = false;

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    Cursor = Cursors.WaitCursor;
                    string filePath = dialog.FileName;
                    string extension = Path.GetExtension(filePath).ToLowerInvariant();

                    List<FinanceTransactionRow> importedRows = new List<FinanceTransactionRow>();

                    if (extension == ".csv")
                    {
                        importedRows = ImportFromCsv(filePath);
                    }
                    else if (extension == ".xlsx" || extension == ".xls")
                    {
                        MessageBox.Show("Chức năng import Excel sẽ được bổ sung sau. Vui lòng sử dụng file CSV.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    else
                    {
                        MessageBox.Show("Định dạng file không được hỗ trợ. Vui lòng chọn file CSV hoặc Excel.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (importedRows.Count == 0)
                    {
                        MessageBox.Show("Không có dữ liệu hợp lệ trong file.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    // Import vào database
                    ImportToDatabase(importedRows);

                    // Load lại và hiển thị
                    LoadTransactions();
                    PopulateFilters();
                    ApplyFilters();

                    MessageBox.Show($"Đã import thành công {importedRows.Count} bản ghi.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Không thể import dữ liệu từ file.\nChi tiết: {ex.Message}",
                        "Lỗi",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                finally
                {
                    Cursor = Cursors.Default;
                }
            }
        }

        private List<FinanceTransactionRow> ImportFromCsv(string filePath)
        {
            List<FinanceTransactionRow> rows = new List<FinanceTransactionRow>();
            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);

            if (lines.Length < 2)
            {
                throw new Exception("File CSV phải có ít nhất 1 dòng header và 1 dòng dữ liệu.");
            }

            // Parse header để xác định vị trí cột
            string[] headers = ParseCsvLine(lines[0]);
            Dictionary<string, int> columnIndex = new Dictionary<string, int>();
            for (int i = 0; i < headers.Length; i++)
            {
                string header = headers[i].Trim().ToLowerInvariant();
                columnIndex[header] = i;
            }

            // Xác định các cột cần thiết
            int roomIndex = GetColumnIndex(columnIndex, new[] { "room", "roomid", "phòng", "mã phòng" });
            int tenantIndex = GetColumnIndex(columnIndex, new[] { "tenant", "tenantname", "người thuê", "khách thuê" });
            int amountIndex = GetColumnIndex(columnIndex, new[] { "amount", "số tiền", "tiền", "amount (vnđ)" });
            int dueDateIndex = GetColumnIndex(columnIndex, new[] { "duedate", "hạn thanh toán", "hạn", "ngày hạn" });
            int periodIndex = GetColumnIndex(columnIndex, new[] { "period", "kỳ", "tháng", "month" });
            int statusIndex = GetColumnIndex(columnIndex, new[] { "status", "trạng thái", "statuscode" });
            int paidAtIndex = GetColumnIndex(columnIndex, new[] { "paidat", "thanh toán", "ngày thanh toán", "paid at" });

            if (roomIndex < 0 || amountIndex < 0 || dueDateIndex < 0)
            {
                throw new Exception("File CSV thiếu các cột bắt buộc: RoomId/Room, Amount/Số tiền, DueDate/Hạn thanh toán");
            }

            // Parse từng dòng dữ liệu
            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                {
                    continue;
                }

                try
                {
                    string[] values = ParseCsvLine(lines[i]);
                    if (values.Length <= Math.Max(roomIndex, Math.Max(amountIndex, dueDateIndex)))
                    {
                        continue; // Bỏ qua dòng không đủ cột
                    }

                    FinanceTransactionRow row = new FinanceTransactionRow
                    {
                        RoomId = GetCsvValue(values, roomIndex) ?? string.Empty,
                        TenantName = GetCsvValue(values, tenantIndex) ?? string.Empty,
                        Period = GetCsvValue(values, periodIndex) ?? DateTime.Now.ToString("yyyy-MM")
                    };

                    // Parse số tiền
                    string amountStr = GetCsvValue(values, amountIndex);
                    if (decimal.TryParse(amountStr?.Replace(",", "").Replace(".", "").Trim(), NumberStyles.Number, CultureInfo.GetCultureInfo("vi-VN"), out decimal amount))
                    {
                        row.Amount = amount;
                    }
                    else
                    {
                        continue; // Bỏ qua nếu không parse được số tiền
                    }

                    // Parse ngày hạn
                    string dueDateStr = GetCsvValue(values, dueDateIndex);
                    if (DateTime.TryParse(dueDateStr, CultureInfo.GetCultureInfo("vi-VN"), DateTimeStyles.None, out DateTime dueDate))
                    {
                        row.DueDate = dueDate;
                    }
                    else if (DateTime.TryParseExact(dueDateStr, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out dueDate))
                    {
                        row.DueDate = dueDate;
                    }
                    else
                    {
                        row.DueDate = DateTime.Now.AddDays(7); // Mặc định 7 ngày
                    }

                    // Parse ngày thanh toán (nếu có)
                    string paidAtStr = GetCsvValue(values, paidAtIndex);
                    if (!string.IsNullOrWhiteSpace(paidAtStr) && DateTime.TryParse(paidAtStr, CultureInfo.GetCultureInfo("vi-VN"), DateTimeStyles.None, out DateTime paidAt))
                    {
                        row.PaidAt = paidAt;
                        row.Status = PaymentStatus.Completed;
                    }
                    else
                    {
                        row.PaidAt = null;
                        // Parse trạng thái
                        string statusStr = GetCsvValue(values, statusIndex)?.ToLowerInvariant() ?? "";
                        if (statusStr.Contains("đã") || statusStr.Contains("completed") || statusStr.Contains("thu"))
                        {
                            row.Status = PaymentStatus.Completed;
                        }
                        else if (statusStr.Contains("xử lý") || statusStr.Contains("processing"))
                        {
                            row.Status = PaymentStatus.Processing;
                        }
                        else
                        {
                            row.Status = PaymentStatus.Pending;
                        }
                    }

                    rows.Add(row);
                }
                catch
                {
                    // Bỏ qua dòng lỗi, tiếp tục với dòng tiếp theo
                    continue;
                }
            }

            return rows;
        }

        private int GetColumnIndex(Dictionary<string, int> columnIndex, string[] possibleNames)
        {
            foreach (string name in possibleNames)
            {
                if (columnIndex.ContainsKey(name))
                {
                    return columnIndex[name];
                }
            }
            return -1;
        }

        private string GetCsvValue(string[] values, int index)
        {
            if (index < 0 || index >= values.Length)
            {
                return null;
            }
            return values[index]?.Trim().Trim('"') ?? string.Empty;
        }

        private string[] ParseCsvLine(string line)
        {
            List<string> fields = new List<string>();
            bool inQuotes = false;
            StringBuilder currentField = new StringBuilder();

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        // Escaped quote
                        currentField.Append('"');
                        i++; // Skip next quote
                    }
                    else
                    {
                        // Toggle quote state
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    // End of field
                    fields.Add(currentField.ToString());
                    currentField.Clear();
                }
                else
                {
                    currentField.Append(c);
                }
            }

            // Add last field
            fields.Add(currentField.ToString());

            return fields.ToArray();
        }

        private void ImportToDatabase(List<FinanceTransactionRow> rows)
        {
            using (System.Data.SqlClient.SqlConnection connection = DatabaseConnection.Instance.GetConnection())
            {
                connection.Open();

                foreach (FinanceTransactionRow row in rows)
                {
                    try
                    {
                        // Parse period nếu chưa có
                        string period = row.Period;
                        if (string.IsNullOrWhiteSpace(period))
                        {
                            period = row.DueDate.ToString("yyyy-MM");
                        }
                        else if (DateTime.TryParseExact(period, "MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime periodDate))
                        {
                            period = periodDate.ToString("yyyy-MM");
                        }

                        const string query = @"
INSERT INTO Payments (ContractId, RoomId, TenantName, Period, Amount, DueDate, PaidAt, Status, Description, CreatedAt)
VALUES (@ContractId, @RoomId, @TenantName, @Period, @Amount, @DueDate, @PaidAt, @Status, @Description, GETDATE())";

                        System.Data.SqlClient.SqlParameter[] parameters = {
                            new System.Data.SqlClient.SqlParameter("@ContractId", DBNull.Value),
                            new System.Data.SqlClient.SqlParameter("@RoomId", row.RoomId ?? string.Empty),
                            new System.Data.SqlClient.SqlParameter("@TenantName", row.TenantName ?? string.Empty),
                            new System.Data.SqlClient.SqlParameter("@Period", period),
                            new System.Data.SqlClient.SqlParameter("@Amount", row.Amount),
                            new System.Data.SqlClient.SqlParameter("@DueDate", row.DueDate),
                            new System.Data.SqlClient.SqlParameter("@PaidAt", row.PaidAt ?? (object)DBNull.Value),
                            new System.Data.SqlClient.SqlParameter("@Status", (int)row.Status),
                            new System.Data.SqlClient.SqlParameter("@Description", $"Import từ file - {DateTime.Now:dd/MM/yyyy HH:mm}")
                        };

                        using (System.Data.SqlClient.SqlCommand command = new System.Data.SqlClient.SqlCommand(query, connection))
                        {
                            command.Parameters.AddRange(parameters);
                            command.ExecuteNonQuery();
                        }
                    }
                    catch
                    {
                        // Bỏ qua bản ghi lỗi, tiếp tục với bản ghi tiếp theo
                        continue;
                    }
                }
            }
        }

        private void LoadTransactions()
        {
            transactions.Clear();

            const string query = @"
SELECT Id, ContractId, RoomId, TenantName, Period, Amount, DueDate, PaidAt, Status
FROM Payments
ORDER BY DueDate DESC";

            DataTable table = DatabaseConnection.Instance.ExecuteQuery(query);
            foreach (DataRow row in table.Rows)
            {
                transactions.Add(new FinanceTransactionRow
                {
                    Id = row.Field<int>("Id"),
                    ContractId = row.Field<string>("ContractId") ?? string.Empty,
                    RoomId = row.Field<string>("RoomId") ?? string.Empty,
                    TenantName = row.Field<string>("TenantName") ?? string.Empty,
                    Period = row.Field<string>("Period") ?? string.Empty,
                    Amount = row.Field<decimal>("Amount"),
                    DueDate = row.Field<DateTime>("DueDate"),
                    PaidAt = row.Field<DateTime?>("PaidAt"),
                    Status = (PaymentStatus)row.Field<int>("Status")
                });
            }
        }

        private void PopulateFilters()
        {
            PopulateCombo(cboMonth, GetDistinctPeriods(transactions.Select(t => t.DueDate.ToString("MM"))), "Tháng");
            PopulateCombo(cboYear, GetDistinctPeriods(transactions.Select(t => t.DueDate.Year.ToString(CultureInfo.InvariantCulture))), "Năm");
            PopulateCombo(cboHouse, GetDistinctPeriods(transactions.Select(t => t.HouseCode)), "Tòa nhà");
            PopulateCombo(cboStatus, new[]
            {
                new ComboItem<string>("Tất cả trạng thái", string.Empty),
                new ComboItem<string>("Đã thu", PaymentStatus.Completed.ToString()),
                new ComboItem<string>("Đang chờ", "Pending"),
                new ComboItem<string>("Quá hạn", "Overdue")
            }, "Trạng thái");

            cboStatus.SelectedIndex = 0;
        }

        private static IEnumerable<ComboItem<string>> GetDistinctPeriods(IEnumerable<string> source)
        {
            List<string> values = source
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct()
                .OrderByDescending(s => s)
                .ToList();

            List<ComboItem<string>> items = new List<ComboItem<string>> { new ComboItem<string>("Tất cả", string.Empty) };
            items.AddRange(values.Select(v => new ComboItem<string>(v, v)));
            return items;
        }

        private static void PopulateCombo(ComboBox combo, IEnumerable<ComboItem<string>> items, string placeholder)
        {
            combo.Items.Clear();
            foreach (ComboItem<string> item in items)
            {
                combo.Items.Add(item);
            }

            if (combo.Items.Count == 0)
            {
                combo.Items.Add(new ComboItem<string>($"Không có {placeholder.ToLowerInvariant()}", string.Empty));
            }

            combo.SelectedIndex = 0;
        }

        #endregion

        private void ApplyFilters()
        {
            IEnumerable<FinanceTransactionRow> query = transactions;

            if (cboMonth.SelectedItem is ComboItem<string> month && !string.IsNullOrWhiteSpace(month.Value))
            {
                query = query.Where(t => t.DueDate.ToString("MM") == month.Value);
            }

            if (cboYear.SelectedItem is ComboItem<string> year && !string.IsNullOrWhiteSpace(year.Value))
            {
                query = query.Where(t => t.DueDate.Year.ToString(CultureInfo.InvariantCulture) == year.Value);
            }

            if (cboHouse.SelectedItem is ComboItem<string> house && !string.IsNullOrWhiteSpace(house.Value))
            {
                query = query.Where(t => string.Equals(t.HouseCode, house.Value, StringComparison.OrdinalIgnoreCase));
            }

            if (cboStatus.SelectedItem is ComboItem<string> status && !string.IsNullOrWhiteSpace(status.Value))
            {
                if (status.Value == "Overdue")
                {
                    query = query.Where(t => t.IsOverdue);
                }
                else if (Enum.TryParse(status.Value, out PaymentStatus parsed))
                {
                    query = query.Where(t => t.Status == parsed);
                }
            }

            List<FinanceTransactionRow> rows = query.ToList();
            transactionBindingSource.DataSource = rows;
            lblStatusBar.Text = rows.Count == 0
                ? "Không có giao dịch nào trong bộ lọc hiện tại."
                : $"{rows.Count} giao dịch được hiển thị.";

            dgvCashflow.Enabled = rows.Count > 0;
            if (rows.Count > 0)
            {
                dgvCashflow.ClearSelection();
            }

            UpdateSummaryCards(rows);
            UpdateInsights(rows);
        }

        private void UpdateSummaryCards(IReadOnlyList<FinanceTransactionRow> rows)
        {
            CultureInfo vi = CultureInfo.GetCultureInfo("vi-VN");
            decimal collected = rows.Where(r => r.IsCollected).Sum(r => r.Amount);
            decimal pending = rows.Where(r => !r.IsCollected && !r.IsOverdue).Sum(r => r.Amount);
            decimal overdue = rows.Where(r => r.IsOverdue).Sum(r => r.Amount);
            decimal totalExpected = collected + pending + overdue;

            lblCollectedValue.Text = collected.ToString("N0", vi) + " ₫";
            lblCollectedHint.Text = $"Đã thu của {rows.Count(r => r.IsCollected)} hóa đơn.";

            lblPendingValue.Text = pending.ToString("N0", vi) + " ₫";
            lblPendingHint.Text = pending > 0 ? "Còn chờ thanh toán." : "Không còn khoản chờ.";

            lblOverdueValue.Text = overdue.ToString("N0", vi) + " ₫";
            lblOverdueHint.Text = overdue > 0 ? $"{rows.Count(r => r.IsOverdue)} hóa đơn quá hạn." : "Không có công nợ quá hạn.";

            double rate = totalExpected <= 0 ? 0 : (double)(collected / totalExpected) * 100d;
            lblCollectionRateValue.Text = $"{rate:0.#}%";
            lblCollectionRateHint.Text = totalExpected <= 0
                ? "Chưa có dữ liệu kỳ này."
                : $"Đã thu {collected.ToString("N0", vi)} / {totalExpected.ToString("N0", vi)}.";
        }

        private void UpdateInsights(IReadOnlyCollection<FinanceTransactionRow> rows)
        {
            insightsPanel.Controls.Clear();
            if (rows.Count == 0)
            {
                insightsPanel.Controls.Add(CreateInsightLabel("Không có dữ liệu để phân tích."));
                return;
            }

            FinanceTransactionRow newest = rows.OrderByDescending(r => r.DueDate).First();
            insightsPanel.Controls.Add(CreateInsightLabel($"Hóa đơn mới nhất: {newest.RoomId} - hạn {newest.DueDate:dd/MM}."));

            FinanceTransactionRow overdue = rows.FirstOrDefault(r => r.IsOverdue);
            if (overdue != null)
            {
                insightsPanel.Controls.Add(CreateInsightLabel($"Cảnh báo: {overdue.RoomId} đã quá hạn từ {overdue.DueDate:dd/MM}."));
            }
            else
            {
                insightsPanel.Controls.Add(CreateInsightLabel("Hiện không có công nợ quá hạn."));
            }

            decimal avgTicket = rows.Average(r => r.Amount);
            string avgLabel = avgTicket.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
            insightsPanel.Controls.Add(CreateInsightLabel($"Giá trị hóa đơn trung bình: {avgLabel} đ"));
        }

        private static Label CreateInsightLabel(string text)
        {
            return new Label
            {
                AutoSize = true,
                Text = "• " + text,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(55, 65, 81),
                Margin = new Padding(0, 0, 0, 6)
            };
        }

        private void ExportCashflow()
        {
            if (transactionBindingSource.List is not List<FinanceTransactionRow> rows || rows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất.", "Tài chính", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "CSV Files (*.csv)|*.csv",
                FileName = $"cashflow_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            StringBuilder builder = new StringBuilder();
            builder.AppendLine("Id,RoomId,Tenant,DueDate,PaidAt,Status,Amount");
            foreach (FinanceTransactionRow row in rows)
            {
                builder.AppendLine(string.Join(",",
                    row.Id,
                    EscapeCsv(row.RoomId),
                    EscapeCsv(row.TenantName),
                    row.DueDate.ToString("dd/MM/yyyy"),
                    row.PaidAt?.ToString("dd/MM/yyyy HH:mm") ?? "-",
                    row.StatusDisplay,
                    row.Amount.ToString("0.##", CultureInfo.InvariantCulture)));
            }

            File.WriteAllText(dialog.FileName, builder.ToString(), Encoding.UTF8);
            MessageBox.Show("Xuất báo cáo thành công.", "Tài chính", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static string EscapeCsv(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return "\"\"";
            }

            return $"\"{input.Replace("\"", "\"\"")}\"";
        }

        private void ConfigureCashflowColumns()
        {
            dgvCashflow.Columns.Clear();
            
            // Cấu hình style chung
            dgvCashflow.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            dgvCashflow.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            dgvCashflow.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            dgvCashflow.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvCashflow.EnableHeadersVisualStyles = false;
            dgvCashflow.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            dgvCashflow.DefaultCellStyle.ForeColor = Color.FromArgb(31, 41, 55);
            dgvCashflow.DefaultCellStyle.SelectionBackColor = Color.FromArgb(226, 232, 240);
            dgvCashflow.DefaultCellStyle.SelectionForeColor = Color.FromArgb(31, 41, 55);
            dgvCashflow.DefaultCellStyle.Padding = new Padding(8, 10, 8, 10);
            dgvCashflow.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvCashflow.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            dgvCashflow.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            dgvCashflow.AllowUserToResizeColumns = false;
            
            // Cột cố định
            dgvCashflow.Columns.Add(CreateTextColumn("colRoom", "Phòng", nameof(FinanceTransactionRow.RoomId), 110, maxWidth: 140));
            dgvCashflow.Columns.Add(CreateTextColumn("colTenant", "Khách thuê", nameof(FinanceTransactionRow.TenantName), 200, true, 220, 320));
            dgvCashflow.Columns.Add(CreateTextColumn("colDueDate", "Hạn thanh toán", nameof(FinanceTransactionRow.DueDate), 160, maxWidth: 200));
            dgvCashflow.Columns[2].DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" };
            dgvCashflow.Columns.Add(CreateTextColumn("colPaidAt", "Thanh toán", nameof(FinanceTransactionRow.PaidAt), 160, maxWidth: 200));
            dgvCashflow.Columns[3].DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy HH:mm" };
            dgvCashflow.Columns.Add(CreateTextColumn("colStatus", "Trạng thái", nameof(FinanceTransactionRow.StatusDisplay), 150, maxWidth: 180));
            dgvCashflow.Columns.Add(CreateTextColumn("colAmount", "Số tiền (đ)", nameof(FinanceTransactionRow.Amount), 140, maxWidth: 160));
            dgvCashflow.Columns[5].DefaultCellStyle = new DataGridViewCellStyle
            {
                Format = "N0",
                Alignment = DataGridViewContentAlignment.MiddleRight
            };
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

        private ComboBox CreateFilterComboBox(int width)
        {
            return new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = width,
                Font = new Font("Segoe UI", 10F),
                Margin = new Padding(0, 18, 16, 0)
            };
        }

        private Control CreateFilterField(string labelText, Control control)
        {
            Panel panel = new Panel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0)
            };

            Label label = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true,
                Location = new Point(0, 0)
            };
            panel.Controls.Add(label);

            control.Location = new Point(0, label.Bottom + 4);
            panel.Controls.Add(control);

            return panel;
        }

        private Button CreatePrimaryButton(string text)
        {
            Button button = new Button
            {
                Text = text,
                Width = 140,
                Height = 42,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10F),
                BackColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private Button CreateSecondaryButton(string text)
        {
            Button button = new Button
            {
                Text = text,
                Width = 140,
                Height = 42,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10F),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(30, 41, 59),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            return button;
        }

        #region Nested types

        private sealed class FinanceTransactionRow
        {
            public int Id { get; set; }
            public string ContractId { get; set; }
            public string RoomId { get; set; }
            public string TenantName { get; set; }
            public string Period { get; set; }
            public decimal Amount { get; set; }
            public DateTime DueDate { get; set; }
            public DateTime? PaidAt { get; set; }
            public PaymentStatus Status { get; set; }

            public string HouseCode => ExtractHouseCode(RoomId);
            public bool IsOverdue => Status != PaymentStatus.Completed && DueDate.Date < DateTime.Today;
            public bool IsCollected => Status == PaymentStatus.Completed;

            public string StatusDisplay => Status switch
            {
                PaymentStatus.Completed => "Đã thu",
                PaymentStatus.Pending => "Chờ thu",
                PaymentStatus.Processing => "Đang xử lý",
                PaymentStatus.Failed => "Thất bại",
                _ => Status.ToString()
            };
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

        internal static string ExtractHouseCode(string roomId)
        {
            if (string.IsNullOrWhiteSpace(roomId))
            {
                return "N/A";
            }

            int idx = roomId.IndexOf('_');
            if (idx > 0)
            {
                return roomId.Substring(0, idx);
            }

                        if (roomId.Length > 8)
            {
                int maxLength = Math.Min(roomId.Length, 10);
                return roomId.Substring(0, maxLength);
            }

            return roomId;
        }

        #endregion
    }
}





