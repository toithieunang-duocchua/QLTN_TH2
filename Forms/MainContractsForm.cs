using System;
using System.Windows.Forms;

namespace QLTN.Forms
{
    /// <summary>
    /// Wrapper for FormContract to integrate with MainSystem navigation.
    /// </summary>
    public sealed class MainContractsForm : ThemedForm
    {
        private FormContract contractForm;

        public MainContractsForm()
        {
            InitializeComponent();
            contractForm = new FormContract
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };
            Controls.Add(contractForm);
            contractForm.Show();
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(1024, 576);
            Name = "MainContractsForm";
            Text = "Hợp đồng";
            ResumeLayout(false);
        }
    }
}
