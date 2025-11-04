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

            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            grid.EnableHeadersVisualStyles = false;

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Hợp đồng",
                DataPropertyName = "ContractId",
                Width = 120
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Phòng",
                DataPropertyName = "RoomId",
                Width = 80
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Khách thuê",
                DataPropertyName = "TenantName",
                Width = 160
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Kỳ thanh toán",
                DataPropertyName = "Period",
                Width = 140
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Số tiền",
                DataPropertyName = "Amount",
                DefaultCellStyle = new DataGridViewCellStyle { Format = "C0", FormatProvider = CultureInfo.GetCultureInfo("vi-VN") },
                Width = 120
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Trạng thái",
                DataPropertyName = "StatusDisplay",
                Width = 140
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Hạn thanh toán",
                DataPropertyName = "DueDate",
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" },
                Width = 140
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Thanh toán gần nhất",
                DataPropertyName = "PaidAt",
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" },
                Width = 160
            });

            grid.CellFormatting += PaymentsGrid_CellFormatting;
            return grid;
        }

        private void InitializeComponent()
        {
            // TODO: Implement Designer initialization
            this.Text = "Quản lý thanh toán";
            this.Size = new Size(1200, 800);
        }

        private void RefreshPeriodOptions()
        {
            // TODO: Implement period options refresh
        }

        private void UpdateSummaryCards()
        {
            // TODO: Implement summary cards update
        }

        private void ApplyFilters()
        {
            // TODO: Implement filters
        }

        private async Task LoadPaymentsAsync()
        {
            // TODO: Implement async payment loading
            await Task.CompletedTask;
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
            // TODO: Implement cell formatting
        }

        #endregion
    }
}
