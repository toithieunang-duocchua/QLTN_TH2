using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace QLTN.Forms
{
    partial class FormVerification
    {
        private System.ComponentModel.IContainer components = null;
        private Guna2Panel panelDesignerPlaceholder;
        private Label lblDesignerHint;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                // Cleanup countdown timer
                if (_countdownTimer != null)
                {
                    _countdownTimer.Stop();
                    _countdownTimer.Dispose();
                    _countdownTimer = null;
                }
                
                if (components != null)
                {
                    components.Dispose();
                }
                if (lblDesignerHint != null && !lblDesignerHint.IsDisposed)
                {
                    lblDesignerHint.Dispose();
                }
                if (panelDesignerPlaceholder != null && !panelDesignerPlaceholder.IsDisposed)
                {
                    panelDesignerPlaceholder.Dispose();
                }
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.panelDesignerPlaceholder = new Guna.UI2.WinForms.Guna2Panel();
            this.lblDesignerHint = new System.Windows.Forms.Label();
            this.panelDesignerPlaceholder.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelDesignerPlaceholder
            // 
            this.panelDesignerPlaceholder.BackColor = System.Drawing.Color.White;
            this.panelDesignerPlaceholder.BorderColor = System.Drawing.Color.FromArgb(220, 220, 220);
            this.panelDesignerPlaceholder.BorderRadius = 12;
            this.panelDesignerPlaceholder.BorderThickness = 1;
            this.panelDesignerPlaceholder.Controls.Add(this.lblDesignerHint);
            this.panelDesignerPlaceholder.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelDesignerPlaceholder.Location = new System.Drawing.Point(0, 0);
            this.panelDesignerPlaceholder.Name = "panelDesignerPlaceholder";
            this.panelDesignerPlaceholder.Size = new System.Drawing.Size(1024, 576);
            this.panelDesignerPlaceholder.TabIndex = 0;
            // 
            // lblDesignerHint
            // 
            this.lblDesignerHint.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.lblDesignerHint.AutoSize = true;
            this.lblDesignerHint.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDesignerHint.ForeColor = System.Drawing.Color.FromArgb(150, 150, 150);
            this.lblDesignerHint.Location = new System.Drawing.Point(412, 278);
            this.lblDesignerHint.Name = "lblDesignerHint";
            this.lblDesignerHint.Size = new System.Drawing.Size(200, 28);
            this.lblDesignerHint.TabIndex = 0;
            this.lblDesignerHint.Text = "Kéo thả Guna2 controls vào đây";
            // 
            // FormVerification
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(240, 242, 245); // Màu sáng cho Designer
            this.ClientSize = new System.Drawing.Size(1024, 576);
            this.Controls.Add(this.panelDesignerPlaceholder);
            this.MinimumSize = new System.Drawing.Size(1024, 576);
            this.Name = "FormVerification";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Xác minh";
            this.Load += new System.EventHandler(this.FormVerification_Load);
            this.panelDesignerPlaceholder.ResumeLayout(false);
            this.panelDesignerPlaceholder.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion
    }
}

