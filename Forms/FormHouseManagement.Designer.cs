using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace QLTN.Forms
{
    partial class FormHouseManagement
    {
        private System.ComponentModel.IContainer components = null;
        private Guna2Panel panelHeader;
        private Label lblTitle;
        private Label lblSubtitle;
        private Guna2Button btnExportHouses;
        private Guna2Button btnAddHouse;
        private Guna2Panel panelContent;
        private Guna2Panel panelHouseList;
        private FlowLayoutPanel flowLayoutHouses;
        private Label lblEmptyState;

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
            this.panelHeader = new Guna.UI2.WinForms.Guna2Panel();
            this.lblTitle = new System.Windows.Forms.Label();
            this.btnExportHouses = new Guna.UI2.WinForms.Guna2Button();
            this.btnAddHouse = new Guna.UI2.WinForms.Guna2Button();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.panelContent = new Guna.UI2.WinForms.Guna2Panel();
            this.panelHouseList = new Guna.UI2.WinForms.Guna2Panel();
            this.flowLayoutHouses = new System.Windows.Forms.FlowLayoutPanel();
            this.lblEmptyState = new System.Windows.Forms.Label();
            this.panelHeader.SuspendLayout();
            this.panelContent.SuspendLayout();
            this.panelHouseList.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelHeader
            // 
            this.panelHeader.BackColor = System.Drawing.Color.FromArgb(59, 130, 246);
            this.panelHeader.Controls.Add(this.lblTitle);
            this.panelHeader.Controls.Add(this.btnExportHouses);
            this.panelHeader.Controls.Add(this.btnAddHouse);
            this.panelHeader.Controls.Add(this.lblSubtitle);
            this.panelHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelHeader.Location = new System.Drawing.Point(0, 0);
            this.panelHeader.Name = "panelHeader";
            this.panelHeader.Padding = new System.Windows.Forms.Padding(24, 16, 24, 16);
            this.panelHeader.Size = new System.Drawing.Size(1024, 100);
            this.panelHeader.TabIndex = 0;
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 20F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.White;
            this.lblTitle.Location = new System.Drawing.Point(24, 16);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(185, 46);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Quản lý nhà";
            // 
            // btnExportHouses
            // 
            this.btnExportHouses.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnExportHouses.BorderRadius = 8;
            this.btnExportHouses.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnExportHouses.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnExportHouses.DisabledState.FillColor = System.Drawing.Color.FromArgb(169, 169, 169);
            this.btnExportHouses.DisabledState.ForeColor = System.Drawing.Color.FromArgb(141, 141, 141);
            this.btnExportHouses.FillColor = System.Drawing.Color.FromArgb(16, 185, 129);
            this.btnExportHouses.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnExportHouses.ForeColor = System.Drawing.Color.White;
            this.btnExportHouses.Location = new System.Drawing.Point(688, 24);
            this.btnExportHouses.Name = "btnExportHouses";
            this.btnExportHouses.Size = new System.Drawing.Size(150, 48);
            this.btnExportHouses.TabIndex = 3;
            this.btnExportHouses.Text = "📤 Xuất file";
            this.btnExportHouses.Cursor = System.Windows.Forms.Cursors.Hand;
            // 
            // btnAddHouse
            // 
            this.btnAddHouse.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnAddHouse.BorderRadius = 8;
            this.btnAddHouse.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnAddHouse.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnAddHouse.DisabledState.FillColor = System.Drawing.Color.FromArgb(169, 169, 169);
            this.btnAddHouse.DisabledState.ForeColor = System.Drawing.Color.FromArgb(141, 141, 141);
            this.btnAddHouse.FillColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnAddHouse.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnAddHouse.ForeColor = System.Drawing.Color.White;
            this.btnAddHouse.Location = new System.Drawing.Point(850, 24);
            this.btnAddHouse.Name = "btnAddHouse";
            this.btnAddHouse.Size = new System.Drawing.Size(150, 48);
            this.btnAddHouse.TabIndex = 2;
            this.btnAddHouse.Text = "+ Thêm nhà";
            this.btnAddHouse.Cursor = System.Windows.Forms.Cursors.Hand;
            // 
            // lblSubtitle
            // 
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(224, 242, 254);
            this.lblSubtitle.Location = new System.Drawing.Point(24, 62);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(253, 21);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Quản lý danh sách căn nhà hiện có";
            // 
            // panelContent
            // 
            this.panelContent.BackColor = System.Drawing.Color.FromArgb(249, 250, 251);
            this.panelContent.Controls.Add(this.panelHouseList);
            this.panelContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelContent.Location = new System.Drawing.Point(0, 100);
            this.panelContent.Name = "panelContent";
            this.panelContent.Padding = new System.Windows.Forms.Padding(20);
            this.panelContent.Size = new System.Drawing.Size(1024, 476);
            this.panelContent.TabIndex = 1;
            // 
            // panelHouseList
            // 
            this.panelHouseList.BackColor = System.Drawing.Color.White;
            this.panelHouseList.BorderColor = System.Drawing.Color.FromArgb(229, 231, 235);
            this.panelHouseList.BorderRadius = 12;
            this.panelHouseList.BorderThickness = 1;
            this.panelHouseList.Controls.Add(this.flowLayoutHouses);
            this.panelHouseList.Controls.Add(this.lblEmptyState);
            this.panelHouseList.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelHouseList.Location = new System.Drawing.Point(20, 20);
            this.panelHouseList.Name = "panelHouseList";
            this.panelHouseList.Padding = new System.Windows.Forms.Padding(0);
            this.panelHouseList.ShadowDecoration.Depth = 10;
            this.panelHouseList.ShadowDecoration.Enabled = true;
            this.panelHouseList.ShadowDecoration.Parent = this.panelHouseList;
            this.panelHouseList.Size = new System.Drawing.Size(984, 436);
            this.panelHouseList.TabIndex = 0;
            // 
            // flowLayoutHouses
            // 
            this.flowLayoutHouses.AutoScroll = true;
            this.flowLayoutHouses.BackColor = System.Drawing.Color.White;
            this.flowLayoutHouses.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flowLayoutHouses.Location = new System.Drawing.Point(0, 0);
            this.flowLayoutHouses.Name = "flowLayoutHouses";
            this.flowLayoutHouses.Size = new System.Drawing.Size(984, 436);
            this.flowLayoutHouses.TabIndex = 0;
            // 
            // lblEmptyState
            // 
            this.lblEmptyState.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblEmptyState.Font = new System.Drawing.Font("Segoe UI", 11F);
            this.lblEmptyState.ForeColor = System.Drawing.Color.FromArgb(107, 114, 128);
            this.lblEmptyState.Location = new System.Drawing.Point(0, 0);
            this.lblEmptyState.Name = "lblEmptyState";
            this.lblEmptyState.Size = new System.Drawing.Size(984, 436);
            this.lblEmptyState.TabIndex = 1;
            this.lblEmptyState.Text = "Chưa có căn nhà nào.";
            this.lblEmptyState.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblEmptyState.Visible = false;
            // 
            // FormHouseManagement
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(1024, 576);
            this.Controls.Add(this.panelContent);
            this.Controls.Add(this.panelHeader);
            this.MinimumSize = new System.Drawing.Size(1024, 576);
            this.Name = "FormHouseManagement";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Quản lý nhà";
            this.panelHeader.ResumeLayout(false);
            this.panelHeader.PerformLayout();
            this.panelContent.ResumeLayout(false);
            this.panelHouseList.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
