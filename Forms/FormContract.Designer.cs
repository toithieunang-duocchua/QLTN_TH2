using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace QLTN.Forms
{
    partial class FormContract
    {
        private System.ComponentModel.IContainer components = null;
        private Guna2Panel panelMain;
        private Guna2Panel panelContent;
        private DataGridView dataGridViewContracts;
        private Label lblEmptyState;
        private DataGridViewTextBoxColumn ContractCodeColumn;
        private DataGridViewTextBoxColumn CustomerNameColumn;
        private DataGridViewTextBoxColumn RoomCodeColumn;
        private DataGridViewTextBoxColumn StartDateColumn;
        private DataGridViewTextBoxColumn EndDateColumn;
        private DataGridViewTextBoxColumn StatusColumn;
        private DataGridViewLinkColumn EditColumn;
        private DataGridViewLinkColumn DeleteColumn;
        private Guna2Panel panelHeader;
        private Label lblTitle;
        private Label lblSubtitle;
        private Guna2Button btnAddContract;
        private FlowLayoutPanel summaryPanel;
        private FlowLayoutPanel filterPanel;
        private Guna2TextBox txtSearch;
        private Guna2ComboBox cboStatusFilter;
        private Guna2Button btnExportContracts;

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
            this.dataGridViewContracts = new System.Windows.Forms.DataGridView();
            this.ContractCodeColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.CustomerNameColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.RoomCodeColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.StartDateColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.EndDateColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.StatusColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.EditColumn = new System.Windows.Forms.DataGridViewLinkColumn();
            this.DeleteColumn = new System.Windows.Forms.DataGridViewLinkColumn();
            this.lblEmptyState = new System.Windows.Forms.Label();
            this.panelHeader = new Guna.UI2.WinForms.Guna2Panel();
            this.btnAddContract = new Guna.UI2.WinForms.Guna2Button();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblTitle = new System.Windows.Forms.Label();
            this.summaryPanel = new System.Windows.Forms.FlowLayoutPanel();
            this.filterPanel = new System.Windows.Forms.FlowLayoutPanel();
            this.txtSearch = new Guna.UI2.WinForms.Guna2TextBox();
            this.cboStatusFilter = new Guna.UI2.WinForms.Guna2ComboBox();
            this.btnExportContracts = new Guna.UI2.WinForms.Guna2Button();
            this.panelMain.SuspendLayout();
            this.panelContent.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewContracts)).BeginInit();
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
            this.panelContent.Controls.Add(this.dataGridViewContracts);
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
            // dataGridViewContracts
            // 
            this.dataGridViewContracts.AllowUserToAddRows = false;
            this.dataGridViewContracts.AllowUserToDeleteRows = false;
            this.dataGridViewContracts.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dataGridViewContracts.BackgroundColor = System.Drawing.Color.White;
            this.dataGridViewContracts.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.dataGridViewContracts.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal;
            this.dataGridViewContracts.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None;
            this.dataGridViewContracts.ColumnHeadersHeight = 44;
            this.dataGridViewContracts.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dataGridViewContracts.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.ContractCodeColumn,
            this.CustomerNameColumn,
            this.RoomCodeColumn,
            this.StartDateColumn,
            this.EndDateColumn,
            this.StatusColumn,
            this.EditColumn,
            this.DeleteColumn});
            this.dataGridViewContracts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dataGridViewContracts.EnableHeadersVisualStyles = false;
            this.dataGridViewContracts.GridColor = System.Drawing.Color.FromArgb(235, 235, 235);
            this.dataGridViewContracts.Location = new System.Drawing.Point(24, 58);
            this.dataGridViewContracts.MultiSelect = false;
            this.dataGridViewContracts.Name = "dataGridViewContracts";
            this.dataGridViewContracts.ReadOnly = true;
            this.dataGridViewContracts.RowHeadersVisible = false;
            this.dataGridViewContracts.RowTemplate.Height = 48;
            this.dataGridViewContracts.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridViewContracts.Size = new System.Drawing.Size(1096, 376);
            this.dataGridViewContracts.TabIndex = 0;
            this.dataGridViewContracts.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DataGridViewContracts_CellContentClick);
            this.dataGridViewContracts.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DataGridViewContracts_CellFormatting);
            // 
            // ContractCodeColumn
            // 
            this.ContractCodeColumn.DataPropertyName = "Code";
            this.ContractCodeColumn.HeaderText = "Số hợp đồng";
            this.ContractCodeColumn.Name = "ContractCodeColumn";
            this.ContractCodeColumn.ReadOnly = true;
            // 
            // CustomerNameColumn
            // 
            this.CustomerNameColumn.DataPropertyName = "CustomerName";
            this.CustomerNameColumn.HeaderText = "Khách thuê";
            this.CustomerNameColumn.Name = "CustomerNameColumn";
            this.CustomerNameColumn.ReadOnly = true;
            // 
            // RoomCodeColumn
            // 
            this.RoomCodeColumn.DataPropertyName = "RoomCode";
            this.RoomCodeColumn.HeaderText = "Phòng";
            this.RoomCodeColumn.Name = "RoomCodeColumn";
            this.RoomCodeColumn.ReadOnly = true;
            // 
            // StartDateColumn
            // 
            this.StartDateColumn.DataPropertyName = "StartDate";
            this.StartDateColumn.HeaderText = "Ngày bắt đầu";
            this.StartDateColumn.Name = "StartDateColumn";
            this.StartDateColumn.ReadOnly = true;
            // 
            // EndDateColumn
            // 
            this.EndDateColumn.DataPropertyName = "EndDate";
            this.EndDateColumn.HeaderText = "Ngày kết thúc";
            this.EndDateColumn.Name = "EndDateColumn";
            this.EndDateColumn.ReadOnly = true;
            // 
            // StatusColumn
            // 
            this.StatusColumn.DataPropertyName = "Status";
            this.StatusColumn.HeaderText = "Trạng thái";
            this.StatusColumn.Name = "StatusColumn";
            this.StatusColumn.ReadOnly = true;
            // 
            // EditColumn
            // 
            this.EditColumn.HeaderText = "Sửa";
            this.EditColumn.Name = "EditColumn";
            this.EditColumn.ReadOnly = true;
            this.EditColumn.Text = "Sửa";
            this.EditColumn.UseColumnTextForLinkValue = true;
            // 
            // DeleteColumn
            // 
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
            this.lblEmptyState.Text = "Chưa có hợp đồng nào.";
            this.lblEmptyState.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblEmptyState.Visible = false;
            // 
            // panelHeader
            // 
            this.panelHeader.BackColor = System.Drawing.Color.Transparent;
            this.panelHeader.BorderRadius = 22;
            this.panelHeader.Controls.Add(this.btnAddContract);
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
            // btnAddContract
            // 
            this.btnAddContract.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnAddContract.BorderRadius = 12;
            this.btnAddContract.FillColor = System.Drawing.Color.FromArgb(99, 102, 241);
            this.btnAddContract.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnAddContract.ForeColor = System.Drawing.Color.White;
            this.btnAddContract.Location = new System.Drawing.Point(916, 62);
            this.btnAddContract.Name = "btnAddContract";
            this.btnAddContract.Size = new System.Drawing.Size(204, 46);
            this.btnAddContract.TabIndex = 2;
            this.btnAddContract.Text = "+ Thêm hợp đồng";
            this.btnAddContract.Click += new System.EventHandler(this.BtnAddContract_Click);
            // 
            // lblSubtitle
            // 
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 11F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblSubtitle.Location = new System.Drawing.Point(4, 72);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(384, 25);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Theo dõi hợp đồng, tình trạng hiệu lực và gia hạn.";
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 22F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(31, 41, 55);
            this.lblTitle.Location = new System.Drawing.Point(0, 10);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(254, 50);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Quản lý hợp đồng";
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
            this.filterPanel.Controls.Add(this.btnExportContracts);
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
            this.txtSearch.PlaceholderText = "Tìm theo số HĐ, người thuê, phòng...";
            this.txtSearch.SelectedText = "";
            this.txtSearch.Size = new System.Drawing.Size(280, 44);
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
            this.cboStatusFilter.Location = new System.Drawing.Point(296, 12);
            this.cboStatusFilter.Margin = new System.Windows.Forms.Padding(0, 0, 16, 12);
            this.cboStatusFilter.Name = "cboStatusFilter";
            this.cboStatusFilter.Size = new System.Drawing.Size(200, 42);
            this.cboStatusFilter.TabIndex = 1;
            // 
            // btnExportContracts
            // 
            this.btnExportContracts.BorderRadius = 12;
            this.btnExportContracts.FillColor = System.Drawing.Color.FromArgb(16, 185, 129);
            this.btnExportContracts.Font = new System.Drawing.Font("Segoe UI Semibold", 10F, System.Drawing.FontStyle.Bold);
            this.btnExportContracts.ForeColor = System.Drawing.Color.White;
            this.btnExportContracts.Location = new System.Drawing.Point(512, 12);
            this.btnExportContracts.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.btnExportContracts.Name = "btnExportContracts";
            this.btnExportContracts.Size = new System.Drawing.Size(150, 44);
            this.btnExportContracts.TabIndex = 2;
            this.btnExportContracts.Text = "Xuất CSV";
            this.btnExportContracts.Click += new System.EventHandler(this.BtnExportContracts_Click);
            // 
            // FormContract
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1200, 760);
            this.Controls.Add(this.panelMain);
            this.Name = "FormContract";
            this.Text = "FormContract";
            this.panelMain.ResumeLayout(false);
            this.panelMain.PerformLayout();
            this.panelContent.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewContracts)).EndInit();
            this.panelHeader.ResumeLayout(false);
            this.panelHeader.PerformLayout();
            this.filterPanel.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion
    }
}
