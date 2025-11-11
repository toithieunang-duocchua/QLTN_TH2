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
            btnRefresh.Click += (_, __) => RefreshFinanceData();
            filters.Controls.Add(btnRefresh);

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
                ? "KhÃ´ng cÃ³ giao dá»‹ch nÃ o trong bá»™ lá»c hiá»‡n táº¡i."
                : $"{rows.Count} giao dá»‹ch Ä‘Æ°á»£c hiá»ƒn thá»‹.";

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

            lblCollectedValue.Text = collected.ToString("N0", vi) + " â‚«";
            lblCollectedHint.Text = $"ÄÃ£ thu cá»§a {rows.Count(r => r.IsCollected)} hÃ³a Ä‘Æ¡n.";

            lblPendingValue.Text = pending.ToString("N0", vi) + " â‚«";
            lblPendingHint.Text = pending > 0 ? "CÃ²n chá» thanh toÃ¡n." : "KhÃ´ng cÃ²n khoáº£n chá».";

            lblOverdueValue.Text = overdue.ToString("N0", vi) + " â‚«";
            lblOverdueHint.Text = overdue > 0 ? $"{rows.Count(r => r.IsOverdue)} hÃ³a Ä‘Æ¡n quÃ¡ háº¡n." : "KhÃ´ng cÃ³ cÃ´ng ná»£ quÃ¡ háº¡n.";

            double rate = totalExpected <= 0 ? 0 : (double)(collected / totalExpected) * 100d;
            lblCollectionRateValue.Text = $"{rate:0.#}%";
            lblCollectionRateHint.Text = totalExpected <= 0
                ? "Chưa có dữ liệu kỳ này."
                : $"ÄÃ£ thu {collected.ToString("N0", vi)} / {totalExpected.ToString("N0", vi)}.";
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
            dgvCashflow.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Phòng",
                DataPropertyName = nameof(FinanceTransactionRow.RoomId),
                Width = 110
            });
            dgvCashflow.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Khách thuê",
                DataPropertyName = nameof(FinanceTransactionRow.TenantName),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            });
            dgvCashflow.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Hạn thanh toán",
                DataPropertyName = nameof(FinanceTransactionRow.DueDate),
                Width = 130,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" }
            });
            dgvCashflow.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Thanh toán",
                DataPropertyName = nameof(FinanceTransactionRow.PaidAt),
                Width = 130,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy HH:mm" }
            });
            dgvCashflow.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Trạng thái",
                DataPropertyName = nameof(FinanceTransactionRow.StatusDisplay),
                Width = 110
            });
            dgvCashflow.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Sá»‘ tiá»n (â‚«)",
                DataPropertyName = nameof(FinanceTransactionRow.Amount),
                Width = 130,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Format = "N0",
                    Alignment = DataGridViewContentAlignment.MiddleRight
                }
            });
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
                PaymentStatus.Completed => "ÄÃ£ thu",
                PaymentStatus.Pending => "Chá» thu",
                PaymentStatus.Processing => "Äang xá»­ lÃ½",
                PaymentStatus.Failed => "Tháº¥t báº¡i",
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





