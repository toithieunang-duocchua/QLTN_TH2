using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using QLTN.Controls;
using QLTN.Database;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Forms
{
    /// <summary>
    /// Lightweight tenant directory with search and status filtering.
    /// </summary>
    public sealed class MainTenantsForm : ThemedForm
    {
        private readonly TenantService tenantService = new TenantService();
        
        private Panel surfacePanel;
        private StyledTextBox searchTextBox;
        private ComboBox statusComboBox;
        private ListView tenantsListView;
        private readonly List<Tenant> allTenants = new List<Tenant>();

        public MainTenantsForm()
        {
            InitializeComponent();
            BuildLayout();
            Load += (_, __) => LoadTenantsFromDatabase();
        }

        private void BuildLayout()
        {
            Text = "Người thuê - Hệ thống QLTN";

            surfacePanel = CreateSurfacePanel(new Size(840, 520));
            surfacePanel.Anchor = AnchorStyles.None;
            Controls.Add(surfacePanel);
            AttachCentering(surfacePanel);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(30),
                BackColor = Color.Transparent
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            surfacePanel.Controls.Add(layout);

            Label titleLabel = new Label
            {
                Text = "Danh sách người thuê",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Top,
                Height = 46,
                TextAlign = ContentAlignment.MiddleLeft
            };
            layout.Controls.Add(titleLabel, 0, 0);

            Label subtitleLabel = new Label
            {
                Text = "Quản lý hồ sơ khách thuê, hợp đồng và tình trạng cư trú.",
                Font = new Font("Segoe UI", 11),
                ForeColor = SecondaryTextColor,
                AutoSize = false,
                Height = 24,
                Dock = DockStyle.Top,
                Margin = new Padding(0, 4, 0, 12),
                TextAlign = ContentAlignment.MiddleLeft
            };
            layout.Controls.Add(subtitleLabel, 0, 1);

            FlowLayoutPanel filterPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 16)
            };
            layout.Controls.Add(filterPanel, 0, 2);

            Label searchLabel = new Label
            {
                Text = "Tìm kiếm:",
                Font = new Font("Segoe UI", 10),
                ForeColor = SecondaryTextColor,
                AutoSize = true,
                Margin = new Padding(0, 6, 12, 0)
            };
            filterPanel.Controls.Add(searchLabel);

            searchTextBox = new StyledTextBox
            {
                Width = 220,
                Font = new Font("Segoe UI", 10),
                Margin = new Padding(0, 0, 12, 0)
            };
            StyleInputTextBox(searchTextBox);
            searchTextBox.TextChanged += (_, __) => ApplyTenantFilter();
            filterPanel.Controls.Add(searchTextBox);

            Label statusLabel = new Label
            {
                Text = "Trạng thái:",
                Font = new Font("Segoe UI", 10),
                ForeColor = SecondaryTextColor,
                AutoSize = true,
                Margin = new Padding(0, 6, 12, 0)
            };
            filterPanel.Controls.Add(statusLabel);

            statusComboBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Width = 160,
                Font = new Font("Segoe UI", 10),
                BackColor = Color.FromArgb(55, 55, 55),
                ForeColor = Color.White,
                Margin = new Padding(0, 0, 12, 0)
            };
            statusComboBox.Items.AddRange(new object[] { "Tất cả", "Đang ở", "Sắp trả phòng", "Tiềm năng" });
            statusComboBox.SelectedIndex = 0;
            statusComboBox.SelectedIndexChanged += (_, __) => ApplyTenantFilter();
            filterPanel.Controls.Add(statusComboBox);

            Button addTenantButton = new Button
            {
                Text = "Thêm người thuê",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Size = new Size(170, 36),
                Margin = new Padding(18, 0, 0, 0)
            };
            StylePrimaryButton(addTenantButton);
            addTenantButton.Click += (_, __) => ShowAddTenantForm();
            filterPanel.Controls.Add(addTenantButton);

            Button refreshButton = new Button
            {
                Text = "Làm mới",
                Font = new Font("Segoe UI", 10),
                Size = new Size(120, 36),
                Margin = new Padding(12, 0, 0, 0)
            };
            StylePrimaryButton(refreshButton);
            refreshButton.BackColor = Color.FromArgb(100, 116, 139);
            refreshButton.ForeColor = Color.White;
            refreshButton.FlatStyle = FlatStyle.Flat;
            refreshButton.FlatAppearance.BorderSize = 0;
            refreshButton.Click += (_, __) => LoadTenantsFromDatabase();
            filterPanel.Controls.Add(refreshButton);

            tenantsListView = new ListView
            {
                View = View.Details,
                FullRowSelect = true,
                HideSelection = false,
                BorderStyle = BorderStyle.None,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(50, 50, 50),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10),
                Margin = new Padding(0),
                MultiSelect = false
            };
            tenantsListView.Columns.Add("Họ tên", 220);
            tenantsListView.Columns.Add("Số điện thoại", 120);
            tenantsListView.Columns.Add("Phòng", 100);
            tenantsListView.Columns.Add("Tòa nhà", 100);
            tenantsListView.Columns.Add("Trạng thái", 140);
            tenantsListView.Columns.Add("Ghi chú", 220);
            tenantsListView.DoubleClick += TenantsListView_DoubleClick;
            layout.Controls.Add(tenantsListView, 0, 3);
        }

        private void LoadTenantsFromDatabase()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                allTenants.Clear();

                IReadOnlyList<Tenant> tenants = tenantService.GetTenantSummaries();
                allTenants.AddRange(tenants);

                ApplyTenantFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tải danh sách người thuê: {ex.Message}",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void ApplyTenantFilter()
        {
            if (tenantsListView == null)
            {
                return;
            }

            string keyword = (searchTextBox?.Text ?? string.Empty).Trim();
            string status = statusComboBox?.SelectedItem?.ToString() ?? "Tất cả";

            tenantsListView.BeginUpdate();
            tenantsListView.Items.Clear();

            IEnumerable<Tenant> filtered = allTenants;

            if (!string.IsNullOrEmpty(keyword))
            {
                string normalized = keyword.ToLowerInvariant();
                filtered = filtered.Where(tenant =>
                    (tenant.FullName ?? "").ToLowerInvariant().Contains(normalized) ||
                    (tenant.PhoneNumber ?? "").ToLowerInvariant().Contains(normalized) ||
                    (tenant.RoomCode ?? "").ToLowerInvariant().Contains(normalized) ||
                    (tenant.Email ?? "").ToLowerInvariant().Contains(normalized));
            }

            if (!string.IsNullOrEmpty(status) && !status.Equals("Tất cả", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(tenant =>
                {
                    string contractStatus = tenant.ContractStatus ?? "";
                    switch (status)
                    {
                        case "Đang ở":
                            return contractStatus.Contains("Dang thue") || contractStatus.Contains("Đang thuê");
                        case "Sắp trả phòng":
                            return contractStatus.Contains("Sap tra") || contractStatus.Contains("Sắp trả");
                        case "Tiềm năng":
                            return string.IsNullOrEmpty(contractStatus) || contractStatus.Contains("Tiem nang");
                        default:
                            return true;
                    }
                });
            }

            foreach (Tenant tenant in filtered)
            {
                ListViewItem item = new ListViewItem(tenant.FullName ?? "");
                item.SubItems.Add(tenant.PhoneNumber ?? "");
                item.SubItems.Add(tenant.RoomCode ?? "---");
                item.SubItems.Add(tenant.HouseName ?? "---");
                
                string statusDisplay = GetTenantStatusDisplay(tenant);
                item.SubItems.Add(statusDisplay);
                
                item.SubItems.Add(tenant.Notes ?? "");
                item.Tag = tenant;
                tenantsListView.Items.Add(item);
            }

            tenantsListView.EndUpdate();
        }

        private string GetTenantStatusDisplay(Tenant tenant)
        {
            if (string.IsNullOrWhiteSpace(tenant.ContractStatus))
            {
                return "Tiềm năng";
            }

            string status = tenant.ContractStatus.ToLowerInvariant();
            if (status.Contains("dang thue") || status.Contains("đang thuê"))
            {
                return "Đang ở";
            }
            else if (status.Contains("sap tra") || status.Contains("sắp trả"))
            {
                return "Sắp trả phòng";
            }
            else if (status.Contains("het han") || status.Contains("hết hạn"))
            {
                return "Hết hạn";
            }
            else
            {
                return tenant.ContractStatus;
            }
        }

        private void ShowAddTenantForm()
        {
            try
            {
                using (FormAddTenant form = new FormAddTenant())
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                    {
                        LoadTenantsFromDatabase();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể mở form thêm người thuê: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TenantsListView_DoubleClick(object sender, EventArgs e)
        {
            if (tenantsListView.SelectedItems.Count == 0)
            {
                return;
            }

            ListViewItem selectedItem = tenantsListView.SelectedItems[0];
            if (selectedItem.Tag is Tenant tenant)
            {
                try
                {
                    // Mở form quản lý tenant (FormTenant là form quản lý danh sách, không phải chi tiết)
                    // Có thể tạo form chi tiết riêng hoặc hiển thị thông tin trong MessageBox
                    string info = $"Thông tin người thuê:\n\n" +
                                 $"Họ tên: {tenant.FullName}\n" +
                                 $"Số điện thoại: {tenant.PhoneNumber}\n" +
                                 $"Email: {tenant.Email ?? "---"}\n" +
                                 $"Phòng: {tenant.RoomCode ?? "---"}\n" +
                                 $"Tòa nhà: {tenant.HouseName ?? "---"}\n" +
                                 $"Trạng thái: {GetTenantStatusDisplay(tenant)}\n" +
                                 $"Ghi chú: {tenant.Notes ?? "---"}";
                    
                    MessageBox.Show(info, "Chi tiết người thuê", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Không thể hiển thị chi tiết người thuê: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(6F, 13F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1024, 576);
            Name = "MainTenantsForm";
            Text = "Người thuê";
            ResumeLayout(false);
        }

    }
}
