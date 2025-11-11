namespace QLTN.Forms
{
    partial class FormRoom
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.panelContent = new System.Windows.Forms.Panel();
            this.dataGridViewRooms = new System.Windows.Forms.DataGridView();
            this.panelHeader = new Guna.UI2.WinForms.Guna2Panel();
            this.lblHouseName = new System.Windows.Forms.Label();
            this.lblHouseAddress = new System.Windows.Forms.Label();
            this.btnExportRooms = new System.Windows.Forms.Button();
            this.btnAddRoom = new System.Windows.Forms.Button();
            this.btnBack = new System.Windows.Forms.Button();
            this.panelContent.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewRooms)).BeginInit();
            this.panelHeader.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelContent
            // 
            this.panelContent.Controls.Add(this.dataGridViewRooms);
            this.panelContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelContent.Location = new System.Drawing.Point(0, 110);
            this.panelContent.Name = "panelContent";
            this.panelContent.Padding = new System.Windows.Forms.Padding(30, 24, 30, 32);
            this.panelContent.Size = new System.Drawing.Size(1200, 590);
            this.panelContent.TabIndex = 0;
            this.panelContent.BackColor = System.Drawing.Color.White;
            // 
            // dataGridViewRooms
            // 
            this.dataGridViewRooms.AllowUserToAddRows = false;
            this.dataGridViewRooms.AllowUserToDeleteRows = false;
            this.dataGridViewRooms.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dataGridViewRooms.BackgroundColor = System.Drawing.Color.White;
            this.dataGridViewRooms.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.dataGridViewRooms.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridViewRooms.ColumnHeadersHeight = 45;
            this.dataGridViewRooms.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dataGridViewRooms.GridColor = System.Drawing.Color.FromArgb(229, 231, 235);
            this.dataGridViewRooms.Location = new System.Drawing.Point(30, 24);
            this.dataGridViewRooms.Name = "dataGridViewRooms";
            this.dataGridViewRooms.ReadOnly = true;
            this.dataGridViewRooms.RowHeadersVisible = false;
            this.dataGridViewRooms.RowTemplate.Height = 48;
            this.dataGridViewRooms.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridViewRooms.Size = new System.Drawing.Size(1140, 534);
            this.dataGridViewRooms.TabIndex = 0;
            this.dataGridViewRooms.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DataGridViewRooms_CellClick);
            // 
            // panelHeader
            // 
            this.panelHeader.BackColor = System.Drawing.Color.FromArgb(59, 130, 246);
            this.panelHeader.Controls.Add(this.lblHouseName);
            this.panelHeader.Controls.Add(this.lblHouseAddress);
            this.panelHeader.Controls.Add(this.btnExportRooms);
            this.panelHeader.Controls.Add(this.btnAddRoom);
            this.panelHeader.Controls.Add(this.btnBack);
            this.panelHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelHeader.Location = new System.Drawing.Point(0, 0);
            this.panelHeader.Name = "panelHeader";
            this.panelHeader.Size = new System.Drawing.Size(1200, 110);
            this.panelHeader.TabIndex = 1;
            // 
            // lblHouseName
            // 
            this.lblHouseName.AutoSize = true;
            this.lblHouseName.Font = new System.Drawing.Font("Segoe UI Semibold", 22F, System.Drawing.FontStyle.Bold);
            this.lblHouseName.ForeColor = System.Drawing.Color.White;
            this.lblHouseName.Location = new System.Drawing.Point(36, 22);
            this.lblHouseName.Name = "lblHouseName";
            this.lblHouseName.Size = new System.Drawing.Size(100, 50);
            this.lblHouseName.TabIndex = 0;
            this.lblHouseName.Text = "Nha A";
            // 
            // lblHouseAddress
            // 
            this.lblHouseAddress.AutoSize = true;
            this.lblHouseAddress.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.lblHouseAddress.ForeColor = System.Drawing.Color.White;
            this.lblHouseAddress.Location = new System.Drawing.Point(40, 74);
            this.lblHouseAddress.Name = "lblHouseAddress";
            this.lblHouseAddress.Size = new System.Drawing.Size(200, 23);
            this.lblHouseAddress.TabIndex = 1;
            this.lblHouseAddress.Text = "19 Nguyen Thi Thap, Quan 7";
            // 
            // btnExportRooms
            // 
            this.btnExportRooms.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnExportRooms.BackColor = System.Drawing.Color.FromArgb(16, 185, 129);
            this.btnExportRooms.FlatAppearance.BorderSize = 0;
            this.btnExportRooms.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnExportRooms.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnExportRooms.ForeColor = System.Drawing.Color.White;
            this.btnExportRooms.Location = new System.Drawing.Point(716, 30);
            this.btnExportRooms.Name = "btnExportRooms";
            this.btnExportRooms.Size = new System.Drawing.Size(140, 50);
            this.btnExportRooms.TabIndex = 4;
            this.btnExportRooms.Text = "Xuất file";
            this.btnExportRooms.UseVisualStyleBackColor = false;
            this.btnExportRooms.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnExportRooms.Click += new System.EventHandler(this.BtnExportRooms_Click);
            // 
            // btnAddRoom
            // 
            this.btnAddRoom.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnAddRoom.BackColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnAddRoom.FlatAppearance.BorderSize = 0;
            this.btnAddRoom.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAddRoom.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnAddRoom.ForeColor = System.Drawing.Color.White;
            this.btnAddRoom.Location = new System.Drawing.Point(1029, 30);
            this.btnAddRoom.Name = "btnAddRoom";
            this.btnAddRoom.Size = new System.Drawing.Size(140, 50);
            this.btnAddRoom.TabIndex = 2;
            this.btnAddRoom.Text = "+ Thêm phòng";
            this.btnAddRoom.UseVisualStyleBackColor = false;
            this.btnAddRoom.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAddRoom.Click += new System.EventHandler(this.BtnAddRoom_Click);
            // 
            // btnBack
            // 
            this.btnBack.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnBack.BackColor = System.Drawing.Color.White;
            this.btnBack.FlatAppearance.BorderSize = 1;
            this.btnBack.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(209, 213, 219);
            this.btnBack.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnBack.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnBack.ForeColor = System.Drawing.Color.FromArgb(55, 65, 81);
            this.btnBack.Location = new System.Drawing.Point(869, 30);
            this.btnBack.Name = "btnBack";
            this.btnBack.Size = new System.Drawing.Size(140, 50);
            this.btnBack.TabIndex = 3;
            this.btnBack.Text = "← Quay lại";
            this.btnBack.UseVisualStyleBackColor = false;
            this.btnBack.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnBack.Click += new System.EventHandler(this.BtnBack_Click);
            // 
            // FormRoom
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(1200, 700);
            this.Controls.Add(this.panelContent);
            this.Controls.Add(this.panelHeader);
            this.Name = "FormRoom";
            this.Text = "Quản lý phòng";
            this.panelContent.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewRooms)).EndInit();
            this.panelHeader.ResumeLayout(false);
            this.panelHeader.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panelContent;
        private System.Windows.Forms.DataGridView dataGridViewRooms;
        private Guna.UI2.WinForms.Guna2Panel panelHeader;
        private System.Windows.Forms.Label lblHouseName;
        private System.Windows.Forms.Label lblHouseAddress;
        private System.Windows.Forms.Button btnExportRooms;
        private System.Windows.Forms.Button btnAddRoom;
        private System.Windows.Forms.Button btnBack;
    }
}



