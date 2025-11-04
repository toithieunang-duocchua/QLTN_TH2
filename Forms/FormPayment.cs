using Guna.UI2.WinForms;
using QLTN.Database;
using QLTN.Models;
using QLTN.Services;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace QLTN.Forms
{
    public partial class FormPayment : Form
    {
        private FlowLayoutPanel flowPanel;
        private Guna2Panel header;
        private Guna2Panel mainPanel;
        private Label loadingLabel;

        public FormPayment()
        {
            this.AutoScaleMode = AutoScaleMode.None;
            InitializeComponent();
            this.Load += FormPayment_Load;
            this.Resize += FormPayment_Resize;
        }

        private void FormPayment_Load(object sender, EventArgs e)
        {
            this.BackColor = Color.FromArgb(245, 247, 250);
            this.Padding = new Padding(0);

            header = new Guna2Panel
            {
                Dock = DockStyle.Top,
                Height = 100,
                BackColor = Color.FromArgb(128, 90, 213),
                ShadowDecoration = { Depth = 2, Shadow = new Padding(0, 0, 0, 5) },
                Padding = new Padding(20, 15, 20, 10)
            };

            Guna2HtmlLabel title = new Guna2HtmlLabel
            {
                Text = "Quản lý thanh toán",
                Font = new Font("Segoe UI Semibold", 20F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(20, 10)
            };

            Guna2HtmlLabel subtitle = new Guna2HtmlLabel
            {
                Text = "Thông tin thanh toán các phòng",
                Font = new Font("Segoe UI", 15F, FontStyle.Regular),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(22, 45)
            };

            header.Controls.Add(title);
            header.Controls.Add(subtitle);

            mainPanel = new Guna2Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(245, 247, 250)
            };

            flowPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(20),
                BackColor = Color.FromArgb(245, 247, 250),
                WrapContents = true
            };

            mainPanel.Controls.Add(flowPanel);

            this.Controls.Add(mainPanel);
            this.Controls.Add(header);

            // Loading indicator
            loadingLabel = new Label
            {
                Text = "Đang tải dữ liệu thanh toán...",
                Font = new Font("Segoe UI", 12F),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true,
                Location = new Point(flowPanel.Width / 2 - 100, 50)
            };
            flowPanel.Controls.Add(loadingLabel);

            // Load data asynchronously
            LoadPaymentsAsync();
        }

        private void LoadPaymentsAsync()
        {
            try
            {
                flowPanel.Controls.Remove(loadingLabel);
                flowPanel.Controls.Clear();

                // Load payments từ database
                var payments = GetPaymentsFromDatabase();

                if (payments.Count == 0)
                {
                    Label emptyLabel = new Label
                    {
                        Text = "Chưa có thông tin thanh toán nào",
                        Font = new Font("Segoe UI", 12F),
                        ForeColor = Color.FromArgb(100, 116, 139),
                        AutoSize = true,
                        Dock = DockStyle.Fill,
                        TextAlign = ContentAlignment.MiddleCenter
                    };
                    flowPanel.Controls.Add(emptyLabel);
                    return;
                }

                // Create cards
                foreach (var payment in payments)
                {
                    var card = CreateRoomCard(payment);
                    flowPanel.Controls.Add(card);
                }

                UpdateCardWidths();
            }
            catch (Exception ex)
            {
                flowPanel.Controls.Remove(loadingLabel);
                MessageBox.Show($"Lỗi tải dữ liệu: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private List<Payments> GetPaymentsFromDatabase()
        {
            var payments = new List<Payments>();

            try
            {
                using (SqlConnection conn = DatabaseConnection.Instance.GetConnection())
                {
                    conn.Open();
                    string query = @"
                        SELECT TOP 100
                            Id, ContractId, RoomId, TenantName, Period, 
                            Amount, DueDate, Description, OrderId, Status,
                            CreatedAt, PaidAt, QrCodeUrl, PaymentLink,
                            BankCode, BankName, TransactionId, UpdatedAt
                        FROM Payments
                        ORDER BY CreatedAt DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                payments.Add(new Payments
                                {
                                    Id = reader.GetInt32(0),
                                    ContractId = reader.IsDBNull(1) ? null : reader.GetString(1),
                                    RoomId = reader.IsDBNull(2) ? null : reader.GetString(2),
                                    TenantName = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    Period = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    Amount = reader.IsDBNull(5) ? 0 : reader.GetDecimal(5),
                                    DueDate = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6),
                                    Description = reader.IsDBNull(7) ? null : reader.GetString(7),
                                    OrderId = reader.IsDBNull(8) ? null : reader.GetString(8),
                                    Status = reader.IsDBNull(9) ? 0 : reader.GetInt32(9),
                                    CreatedAt = reader.IsDBNull(10) ? (DateTime?)null : reader.GetDateTime(10),
                                    PaidAt = reader.IsDBNull(11) ? (DateTime?)null : reader.GetDateTime(11),
                                    QrCodeUrl = reader.IsDBNull(12) ? null : reader.GetString(12),
                                    PaymentLink = reader.IsDBNull(13) ? null : reader.GetString(13),
                                    BankCode = reader.IsDBNull(14) ? null : reader.GetString(14),
                                    BankName = reader.IsDBNull(15) ? null : reader.GetString(15),
                                    TransactionId = reader.IsDBNull(16) ? null : reader.GetString(16),
                                    UpdatedAt = reader.IsDBNull(17) ? (DateTime?)null : reader.GetDateTime(17)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi kết nối database: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return payments;
        }

        private Guna2Panel CreateRoomCard(Payments payment)
        {
            Guna2Panel card = new Guna2Panel
            {
                Height = 100,
                Width = 700, 
                BorderRadius = 12,
                BorderThickness = 1,
                BorderColor = Color.Gainsboro,
                FillColor = Color.White,
                BackColor = Color.White,
                Margin = new Padding(10, 10, 10, 0),
                ShadowDecoration = { Depth = 2, Shadow = new Padding(3) }
            };

            card.MouseEnter += (s, _) => card.FillColor = Color.FromArgb(249, 250, 252);
            card.MouseLeave += (s, _) => card.FillColor = Color.White;
            card.Click += (s, e) => OpenPaymentDetail(payment);
            card.Cursor = Cursors.Hand;

            // Room info
            Label lblRoom = new Label
            {
                Text = $"Phòng {payment.RoomId}",
                Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold),
                ForeColor = Color.FromArgb(33, 37, 41),
                AutoSize = true,
                Location = new Point(20, 15),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };

            // Tenant and status
            Label lblTenant = new Label
            {
                Text = (string.IsNullOrEmpty(payment.TenantName) ? "Chưa xác định" : payment.TenantName) + "     •",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(73, 80, 87),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };

            string statusText = GetPaymentStatusText(payment.Status);
            Color statusColor = GetPaymentStatusColor(payment.Status);

            Label lblStatus = new Label
            {
                Text = statusText,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                ForeColor = statusColor,
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };

            FlowLayoutPanel infoPanel = new FlowLayoutPanel
            {
                Location = new Point(20, 45),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            infoPanel.Controls.Add(lblTenant);
            infoPanel.Controls.Add(lblStatus);

            // Amount info
            Label lblAmount = new Label
            {
                Text = $"Số tiền: {payment.Amount:N0} VNĐ  •  {payment.Period}",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(108, 117, 125),
                AutoSize = true,
                Location = new Point(20, 70),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            card.Controls.Add(lblAmount);

            card.Controls.Add(lblRoom);
            card.Controls.Add(infoPanel);

            return card;
        }

        private string GetPaymentStatusText(int status)
        {
            // Status: 0 = Pending, 1 = Paid, 2 = Overdue, 3 = Cancelled
            switch (status)
            {
                case 1:
                    return "Đã thanh toán";
                case 0:
                    return "Chờ thanh toán";
                case 2:
                    return "Quá hạn";
                case 3:
                    return "Đã hủy";
                default:
                    return "Không xác định";
            }
        }

        private Color GetPaymentStatusColor(int status)
        {
            // Status: 0 = Pending, 1 = Paid, 2 = Overdue, 3 = Cancelled
            switch (status)
            {
                case 1: // Paid
                    return Color.FromArgb(40, 167, 69);
                case 0: // Pending
                    return Color.FromArgb(255, 193, 7);
                case 2: // Overdue
                    return Color.FromArgb(220, 53, 69);
                case 3: // Cancelled
                    return Color.FromArgb(108, 117, 125);
                default:
                    return Color.Gray;
            }
        }

        private void OpenPaymentDetail(Payments payment)
        {
            // Open payment detail form
            var detailForm = new FormPaymentInf();
            detailForm.ShowDialog(this);
        }

        private void FormPayment_Resize(object sender, EventArgs e)
        {
            UpdateCardWidths();
        }

        private void UpdateCardWidths()
        {
            if (flowPanel == null) return;

            foreach (Control ctrl in flowPanel.Controls)
            {
                ctrl.Width = flowPanel.ClientSize.Width - 40; 
            }
        }

    }
}
