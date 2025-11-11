using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace QLTN.Forms
{
    partial class FormTenant
    {
        private System.ComponentModel.IContainer components = null;
        private Guna2Panel panelMain;
        private Guna2Panel panelContent;
        private DataGridView dataGridViewTenants;
        private Label lblEmptyState;
        private DataGridViewTextBoxColumn TenantNameColumn;
        private DataGridViewTextBoxColumn RoomColumn;
        private DataGridViewTextBoxColumn PhoneColumn;
        private DataGridViewTextBoxColumn StatusColumn;
        private DataGridViewLinkColumn EditColumn;
        private DataGridViewLinkColumn DeleteColumn;
        private Guna2Panel panelHeader;
        private Label lblTitle;
        private Label lblSubtitle;
        private Guna2Button btnAddTenant;
        private FlowLayoutPanel summaryPanel;
        private FlowLayoutPanel filterPanel;
        private Guna2TextBox txtSearch;
        private Guna2ComboBox cboStatusFilter;
        private Guna2Button btnExportTenant;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.panelMain = new Guna.UI2.WinForms.Guna2Panel();
            this.panelContent = new Guna.UI2.WinForms.Guna2Panel();
            this.dataGridViewTenants = new System.Windows.Forms.DataGridView();
            this.TenantNameColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.RoomColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.PhoneColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.StatusColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.EditColumn = new System.Windows.Forms.DataGridViewLinkColumn();
            this.DeleteColumn = new System.Windows.Forms.DataGridViewLinkColumn();
            this.lblEmptyState = new System.Windows.Forms.Label();
            this.panelHeader = new Guna.UI2.WinForms.Guna2Panel();
            this.btnAddTenant = new Guna.UI2.WinForms.Guna2Button();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblTitle = new System.Windows.Forms.Label();
            this.summaryPanel = new System.Windows.Forms.FlowLayoutPanel();
            this.filterPanel = new System.Windows.Forms.FlowLayoutPanel();
            this.txtSearch = new Guna.UI2.WinForms.Guna2TextBox();
            this.cboStatusFilter = new Guna.UI2.WinForms.Guna2ComboBox();
            this.btnExportTenant = new Guna.UI2.WinForms.Guna2Button();
            this.panelMain.SuspendLayout();
            this.panelContent.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewTenants)).BeginInit();
            this.panelHeader.SuspendLayout();
            this.filterPanel.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelMain
            // 
            this.panelMain.BackColor = System.Drawing.Color.FromArgb(238, 242, 255);
            this.panelMain.Controls.Add(this.panelContent);
            this.panelMain.Controls.Add(this.filterPanel);
            this.panelMain.Controls.Add(this.summaryPanel);
            this.panelMain.Controls.Add(this.panelHeader);
            this.panelMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelMain.Location = new System.Drawing.Point(0, 0);
            this.panelMain.Name = "panelMain";
            this.panelMain.Padding = new System.Windows.Forms.Padding(28, 20, 28, 28);
            this.panelMain.Size = new System.Drawing.Size(1200, 760);
            this.panelMain.TabIndex = 0;
            // 
            // panelContent
            // 
            this.panelContent.BackColor = System.Drawing.Color.White;
            this.panelContent.Controls.Add(this.dataGridViewTenants);
            this.panelContent.Controls.Add(this.lblEmptyState);
            this.panelContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelContent.Location = new System.Drawing.Point(28, 274);
            this.panelContent.Name = "panelContent";
            this.panelContent.Padding = new System.Windows.Forms.Padding(24, 58, 24, 24);
            this.panelContent.ShadowDecoration.Enabled = true;
            this.panelContent.ShadowDecoration.Depth = 10;
            this.panelContent.Size = new System.Drawing.Size(1144, 458);
            this.panelContent.TabIndex = 3;
            // 
            // dataGridViewTenants
            // 
            this.dataGridViewTenants.AllowUserToAddRows = false;
            this.dataGridViewTenants.AllowUserToDeleteRows = false;
            this.dataGridViewTenants.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dataGridViewTenants.BackgroundColor = System.Drawing.Color.White;
            this.dataGridViewTenants.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.dataGridViewTenants.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal;
            this.dataGridViewTenants.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None;
            this.dataGridViewTenants.ColumnHeadersHeight = 44;
            this.dataGridViewTenants.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dataGridViewTenants.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.TenantNameColumn,
            this.RoomColumn,
            this.PhoneColumn,
            this.StatusColumn,
            this.EditColumn,
            this.DeleteColumn});
            this.dataGridViewTenants.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dataGridViewTenants.EnableHeadersVisualStyles = false;
            this.dataGridViewTenants.GridColor = System.Drawing.Color.FromArgb(235, 235, 235);
            this.dataGridViewTenants.Location = new System.Drawing.Point(24, 58);
            this.dataGridViewTenants.MultiSelect = false;
            this.dataGridViewTenants.Name = "dataGridViewTenants";
            this.dataGridViewTenants.ReadOnly = true;
            this.dataGridViewTenants.RowHeadersVisible = false;
            this.dataGridViewTenants.RowTemplate.Height = 48;
            this.dataGridViewTenants.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridViewTenants.Size = new System.Drawing.Size(1096, 376);
            this.dataGridViewTenants.TabIndex = 0;
            this.dataGridViewTenants.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DataGridViewTenants_CellContentClick);
            // 
            // TenantNameColumn
            // 
            this.TenantNameColumn.HeaderText = "Người thuê";
            this.TenantNameColumn.Name = "TenantNameColumn";
            this.TenantNameColumn.ReadOnly = true;
            // 
            // RoomColumn
            // 
            this.RoomColumn.HeaderText = "Phòng";
            this.RoomColumn.Name = "RoomColumn";
            this.RoomColumn.ReadOnly = true;
            // 
            // PhoneColumn
            // 
            this.PhoneColumn.HeaderText = "Số điện thoại";
            this.PhoneColumn.Name = "PhoneColumn";
            this.PhoneColumn.ReadOnly = true;
            // 
            // StatusColumn
            // 
            this.StatusColumn.HeaderText = "Trạng thái hợp đồng";
            this.StatusColumn.Name = "StatusColumn";
            this.StatusColumn.ReadOnly = true;
            // 
            // EditColumn
            // 
            this.EditColumn.FillWeight = 10F;
            this.EditColumn.HeaderText = "Sửa";
            this.EditColumn.Name = "EditColumn";
            this.EditColumn.ReadOnly = true;
            this.EditColumn.Text = "Sửa";
            this.EditColumn.UseColumnTextForLinkValue = true;
            // 
            // DeleteColumn
            // 
            this.DeleteColumn.FillWeight = 10F;
            this.DeleteColumn.HeaderText = "Xóa";
            this.DeleteColumn.Name = "DeleteColumn";
            this.DeleteColumn.ReadOnly = true;
            this.DeleteColumn.Text = "Xóa";
            this.DeleteColumn.UseColumnTextForLinkValue = true;
            // 
            // lblEmptyState
            // 
            this.lblEmptyState.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblEmptyState.Font = new System.Drawing.Font("Segoe UI", 11F);
            this.lblEmptyState.ForeColor = System.Drawing.Color.FromArgb(107, 114, 128);
            this.lblEmptyState.Location = new System.Drawing.Point(24, 58);
            this.lblEmptyState.Name = "lblEmptyState";
            this.lblEmptyState.Size = new System.Drawing.Size(1096, 376);
            this.lblEmptyState.TabIndex = 1;
            this.lblEmptyState.Text = "Chưa có người thuê nào.";
            this.lblEmptyState.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblEmptyState.Visible = false;
            // 
            // panelHeader
            // 
            this.panelHeader.BackColor = System.Drawing.Color.Transparent;
            this.panelHeader.BorderRadius = 22;
            this.panelHeader.Controls.Add(this.btnAddTenant);
            this.panelHeader.Controls.Add(this.lblSubtitle);
            this.panelHeader.Controls.Add(this.lblTitle);
            this.panelHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelHeader.FillColor = System.Drawing.Color.White;
            this.panelHeader.Location = new System.Drawing.Point(28, 20);
            this.panelHeader.Name = "panelHeader";
            this.panelHeader.Padding = new System.Windows.Forms.Padding(24, 20, 24, 20);
            this.panelHeader.ShadowDecoration.Enabled = true;
            this.panelHeader.ShadowDecoration.Depth = 8;
            this.panelHeader.Size = new System.Drawing.Size(1144, 128);
            this.panelHeader.TabIndex = 0;
            // 
            // btnAddTenant
            // 
            this.btnAddTenant.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnAddTenant.BorderRadius = 12;
            this.btnAddTenant.FillColor = System.Drawing.Color.FromArgb(99, 102, 241);
            this.btnAddTenant.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnAddTenant.ForeColor = System.Drawing.Color.White;
            this.btnAddTenant.Location = new System.Drawing.Point(916, 62);
            this.btnAddTenant.Name = "btnAddTenant";
            this.btnAddTenant.Size = new System.Drawing.Size(204, 46);
            this.btnAddTenant.TabIndex = 2;
            this.btnAddTenant.Text = "+ Thêm người thuê";
            this.btnAddTenant.Click += new System.EventHandler(this.BtnAddTenant_Click);
            // 
            // lblSubtitle
            // 
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 11F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblSubtitle.Location = new System.Drawing.Point(4, 72);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(365, 25);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Theo dõi hợp đồng, lịch trả và thông tin liên hệ.";
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 22F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(31, 41, 55);
            this.lblTitle.Location = new System.Drawing.Point(0, 10);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(287, 50);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Quản lý người thuê";
            // 
            // summaryPanel
            // 
            this.summaryPanel.AutoSize = true;
            this.summaryPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.summaryPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.summaryPanel.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight;
            this.summaryPanel.Location = new System.Drawing.Point(28, 148);
            this.summaryPanel.Margin = new System.Windows.Forms.Padding(0);
            this.summaryPanel.Name = "summaryPanel";
            this.summaryPanel.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.summaryPanel.Size = new System.Drawing.Size(1144, 12);
            this.summaryPanel.TabIndex = 1;
            this.summaryPanel.WrapContents = true;
            // 
            // filterPanel
            // 
            this.filterPanel.AutoSize = true;
            this.filterPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.filterPanel.Controls.Add(this.txtSearch);
            this.filterPanel.Controls.Add(this.cboStatusFilter);
            this.filterPanel.Controls.Add(this.btnExportTenant);
            this.filterPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.filterPanel.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight;
            this.filterPanel.Location = new System.Drawing.Point(28, 160);
            this.filterPanel.Margin = new System.Windows.Forms.Padding(0);
            this.filterPanel.Name = "filterPanel";
            this.filterPanel.Padding = new System.Windows.Forms.Padding(0, 12, 0, 12);
            this.filterPanel.Size = new System.Drawing.Size(1144, 60);
            this.filterPanel.TabIndex = 2;
            this.filterPanel.WrapContents = true;
            // 
            // txtSearch
            // 
            this.txtSearch.BorderRadius = 10;
            this.txtSearch.Cursor = System.Windows.Forms.Cursors.IBeam;
            this.txtSearch.DefaultText = "";
            this.txtSearch.DisabledState.BorderColor = System.Drawing.Color.FromArgb(208, 208, 208);
            this.txtSearch.DisabledState.FillColor = System.Drawing.Color.FromArgb(226, 226, 226);
            this.txtSearch.DisabledState.ForeColor = System.Drawing.Color.FromArgb(138, 138, 138);
            this.txtSearch.DisabledState.PlaceholderForeColor = System.Drawing.Color.FromArgb(138, 138, 138);
            this.txtSearch.FocusedState.BorderColor = System.Drawing.Color.FromArgb(94, 148, 255);
            this.txtSearch.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.txtSearch.ForeColor = System.Drawing.Color.Black;
            this.txtSearch.HoverState.BorderColor = System.Drawing.Color.FromArgb(94, 148, 255);
            this.txtSearch.Location = new System.Drawing.Point(0, 12);
            this.txtSearch.Margin = new System.Windows.Forms.Padding(0, 0, 16, 12);
            this.txtSearch.Name = "txtSearch";
            this.txtSearch.PlaceholderText = "Tìm theo tên, phòng hoặc số điện thoại...";
            this.txtSearch.SelectedText = "";
            this.txtSearch.Size = new System.Drawing.Size(320, 44);
            this.txtSearch.TabIndex = 0;
            this.txtSearch.TextChanged += new System.EventHandler(this.TxtSearch_TextChanged);
            // 
            // cboStatusFilter
            // 
            this.cboStatusFilter.BackColor = System.Drawing.Color.Transparent;
            this.cboStatusFilter.BorderRadius = 10;
            this.cboStatusFilter.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.cboStatusFilter.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboStatusFilter.FocusedColor = System.Drawing.Color.FromArgb(94, 148, 255);
            this.cboStatusFilter.FocusedState.BorderColor = System.Drawing.Color.FromArgb(94, 148, 255);
            this.cboStatusFilter.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.cboStatusFilter.ForeColor = System.Drawing.Color.FromArgb(68, 88, 112);
            this.cboStatusFilter.ItemHeight = 36;
            this.cboStatusFilter.Location = new System.Drawing.Point(336, 12);
            this.cboStatusFilter.Margin = new System.Windows.Forms.Padding(0, 0, 16, 12);
            this.cboStatusFilter.Name = "cboStatusFilter";
            this.cboStatusFilter.Size = new System.Drawing.Size(200, 42);
            this.cboStatusFilter.TabIndex = 1;
            // 
            // btnExportTenant
            // 
            this.btnExportTenant.BorderRadius = 12;
            this.btnExportTenant.FillColor = System.Drawing.Color.FromArgb(16, 185, 129);
            this.btnExportTenant.Font = new System.Drawing.Font("Segoe UI Semibold", 10F, System.Drawing.FontStyle.Bold);
            this.btnExportTenant.ForeColor = System.Drawing.Color.White;
            this.btnExportTenant.Location = new System.Drawing.Point(552, 12);
            this.btnExportTenant.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.btnExportTenant.Name = "btnExportTenant";
            this.btnExportTenant.Size = new System.Drawing.Size(150, 44);
            this.btnExportTenant.TabIndex = 2;
            this.btnExportTenant.Text = "Xuất CSV";
            this.btnExportTenant.Click += new System.EventHandler(this.BtnExportTenant_Click);
            // 
            // FormTenant
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1200, 760);
            this.Controls.Add(this.panelMain);
            this.Name = "FormTenant";
            this.Text = "FormTenant";
            this.panelMain.ResumeLayout(false);
            this.panelMain.PerformLayout();
            this.panelContent.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewTenants)).EndInit();
            this.panelHeader.ResumeLayout(false);
            this.panelHeader.PerformLayout();
            this.filterPanel.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion
    }
}
