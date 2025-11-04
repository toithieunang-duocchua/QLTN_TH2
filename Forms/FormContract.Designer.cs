using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace QLTN.Forms
{
    partial class FormContract
    {
        private System.ComponentModel.IContainer components = null;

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
            this.panelTop = new Guna.UI2.WinForms.Guna2Panel();
            this.btnAddContract = new Guna.UI2.WinForms.Guna2Button();
            this.txtSearch = new Guna.UI2.WinForms.Guna2TextBox();
            this.lblTitle = new System.Windows.Forms.Label();
            this.panelMain.SuspendLayout();
            this.panelContent.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewContracts)).BeginInit();
            this.panelTop.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelMain
            // 
            this.panelMain.BackColor = System.Drawing.Color.FromArgb(248, 249, 250);
            this.panelMain.Controls.Add(this.panelContent);
            this.panelMain.Controls.Add(this.panelTop);
            this.panelMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelMain.Location = new System.Drawing.Point(0, 0);
            this.panelMain.Name = "panelMain";
            this.panelMain.Padding = new System.Windows.Forms.Padding(20);
            this.panelMain.Size = new System.Drawing.Size(1200, 760);
            this.panelMain.TabIndex = 0;
            // 
            // panelContent
            // 
            this.panelContent.BackColor = System.Drawing.Color.White;
            this.panelContent.Controls.Add(this.dataGridViewContracts);
            this.panelContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelContent.Location = new System.Drawing.Point(20, 150);
            this.panelContent.Name = "panelContent";
            this.panelContent.Padding = new System.Windows.Forms.Padding(20);
            this.panelContent.Size = new System.Drawing.Size(1160, 590);
            this.panelContent.TabIndex = 1;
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
            this.dataGridViewContracts.ColumnHeadersHeight = 48;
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
            this.dataGridViewContracts.Location = new System.Drawing.Point(20, 20);
            this.dataGridViewContracts.MultiSelect = false;
            this.dataGridViewContracts.Name = "dataGridViewContracts";
            this.dataGridViewContracts.ReadOnly = true;
            this.dataGridViewContracts.RowHeadersVisible = false;
            this.dataGridViewContracts.RowTemplate.Height = 48;
            this.dataGridViewContracts.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridViewContracts.Size = new System.Drawing.Size(1120, 550);
            this.dataGridViewContracts.TabIndex = 0;
            this.dataGridViewContracts.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DataGridViewContracts_CellContentClick);
            this.dataGridViewContracts.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DataGridViewContracts_CellFormatting);
            // 
            // ContractCodeColumn
            // 
            this.ContractCodeColumn.DataPropertyName = "Code";
            this.ContractCodeColumn.FillWeight = 15F;
            this.ContractCodeColumn.HeaderText = "Mã hợp đồng";
            this.ContractCodeColumn.Name = "ContractCodeColumn";
            this.ContractCodeColumn.ReadOnly = true;
            // 
            // CustomerNameColumn
            // 
            this.CustomerNameColumn.DataPropertyName = "CustomerName";
            this.CustomerNameColumn.FillWeight = 25F;
            this.CustomerNameColumn.HeaderText = "Khách hàng";
            this.CustomerNameColumn.Name = "CustomerNameColumn";
            this.CustomerNameColumn.ReadOnly = true;
            // 
            // RoomCodeColumn
            // 
            this.RoomCodeColumn.DataPropertyName = "RoomCode";
            this.RoomCodeColumn.FillWeight = 12F;
            this.RoomCodeColumn.HeaderText = "Phòng";
            this.RoomCodeColumn.Name = "RoomCodeColumn";
            this.RoomCodeColumn.ReadOnly = true;
            // 
            // StartDateColumn
            // 
            this.StartDateColumn.DataPropertyName = "StartDate";
            this.StartDateColumn.FillWeight = 13F;
            this.StartDateColumn.HeaderText = "Ngày bắt đầu";
            this.StartDateColumn.Name = "StartDateColumn";
            this.StartDateColumn.ReadOnly = true;
            // 
            // EndDateColumn
            // 
            this.EndDateColumn.DataPropertyName = "EndDate";
            this.EndDateColumn.FillWeight = 13F;
            this.EndDateColumn.HeaderText = "Ngày kết thúc";
            this.EndDateColumn.Name = "EndDateColumn";
            this.EndDateColumn.ReadOnly = true;
            // 
            // StatusColumn
            // 
            this.StatusColumn.DataPropertyName = "Status";
            this.StatusColumn.FillWeight = 18F;
            this.StatusColumn.HeaderText = "Trạng thái";
            this.StatusColumn.Name = "StatusColumn";
            this.StatusColumn.ReadOnly = true;
            // 
            // EditColumn
            // 
            this.EditColumn.FillWeight = 8F;
            this.EditColumn.HeaderText = "Sửa";
            this.EditColumn.Name = "EditColumn";
            this.EditColumn.ReadOnly = true;
            this.EditColumn.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            this.EditColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            this.EditColumn.Text = "Sửa";
            this.EditColumn.UseColumnTextForLinkValue = true;
            // 
            // DeleteColumn
            // 
            this.DeleteColumn.FillWeight = 8F;
            this.DeleteColumn.HeaderText = "Xóa";
            this.DeleteColumn.Name = "DeleteColumn";
            this.DeleteColumn.ReadOnly = true;
            this.DeleteColumn.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            this.DeleteColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            this.DeleteColumn.Text = "Xóa";
            this.DeleteColumn.UseColumnTextForLinkValue = true;
            // 
            // panelTop
            // 
            this.panelTop.BackColor = System.Drawing.Color.Transparent;
            this.panelTop.Controls.Add(this.btnAddContract);
            this.panelTop.Controls.Add(this.txtSearch);
            this.panelTop.Controls.Add(this.lblTitle);
            this.panelTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelTop.Location = new System.Drawing.Point(20, 20);
            this.panelTop.Name = "panelTop";
            this.panelTop.Size = new System.Drawing.Size(1160, 130);
            this.panelTop.TabIndex = 0;
            // 
            // btnAddContract
            // 
            this.btnAddContract.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnAddContract.BorderRadius = 8;
            this.btnAddContract.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnAddContract.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnAddContract.DisabledState.FillColor = System.Drawing.Color.FromArgb(169, 169, 169);
            this.btnAddContract.DisabledState.ForeColor = System.Drawing.Color.FromArgb(141, 141, 141);
            this.btnAddContract.FillColor = System.Drawing.Color.FromArgb(128, 90, 213);
            this.btnAddContract.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnAddContract.ForeColor = System.Drawing.Color.White;
            this.btnAddContract.Location = new System.Drawing.Point(940, 74);
            this.btnAddContract.Name = "btnAddContract";
            this.btnAddContract.Size = new System.Drawing.Size(200, 40);
            this.btnAddContract.TabIndex = 2;
            this.btnAddContract.Text = "+ Thêm hợp đồng";
            this.btnAddContract.Click += new System.EventHandler(this.BtnAddContract_Click);
            // 
            // txtSearch
            // 
            this.txtSearch.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtSearch.BorderRadius = 8;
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
            this.txtSearch.Location = new System.Drawing.Point(0, 74);
            this.txtSearch.Name = "txtSearch";
            this.txtSearch.PlaceholderText = "Tìm theo mã hợp đồng, khách hàng hoặc phòng...";
            this.txtSearch.SelectedText = "";
            this.txtSearch.Size = new System.Drawing.Size(920, 40);
            this.txtSearch.TabIndex = 1;
            this.txtSearch.TextChanged += new System.EventHandler(this.TxtSearch_TextChanged);
            // 
            // lblTitle
            // 
            this.lblTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 20F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(47, 47, 65);
            this.lblTitle.Location = new System.Drawing.Point(0, 0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(1160, 48);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Danh sách hợp đồng";
            // 
            // FormContract
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(248, 249, 250);
            this.ClientSize = new System.Drawing.Size(1200, 760);
            this.Controls.Add(this.panelMain);
            this.Name = "FormContract";
            this.Text = "Quản lý hợp đồng";
            this.panelMain.ResumeLayout(false);
            this.panelContent.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewContracts)).EndInit();
            this.panelTop.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private Guna2Panel panelMain;
        private Guna2Panel panelContent;
        private DataGridView dataGridViewContracts;
        private DataGridViewTextBoxColumn ContractCodeColumn;
        private DataGridViewTextBoxColumn CustomerNameColumn;
        private DataGridViewTextBoxColumn RoomCodeColumn;
        private DataGridViewTextBoxColumn StartDateColumn;
        private DataGridViewTextBoxColumn EndDateColumn;
        private DataGridViewTextBoxColumn StatusColumn;
        private DataGridViewLinkColumn EditColumn;
        private DataGridViewLinkColumn DeleteColumn;
        private Guna2Panel panelTop;
        private Guna2Button btnAddContract;
        private Guna2TextBox txtSearch;
        private Label lblTitle;
    }
}
