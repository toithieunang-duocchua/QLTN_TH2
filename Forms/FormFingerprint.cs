using System.Windows.Forms;

namespace QLTN.Forms
{
    public sealed class FormFingerprint : ThemedForm
    {
        private readonly UcFingerprint fingerprintControl;

        public FormFingerprint()
        {
            Text = "QLTN - Trang Vân Tay";
            fingerprintControl = new UcFingerprint
            {
                Dock = DockStyle.Fill
            };

            Controls.Add(fingerprintControl);
        }
    }
}

