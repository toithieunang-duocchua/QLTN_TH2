using System.Drawing;
using System.Windows.Forms;

namespace QLTN.Controls
{
    public sealed class TransparentPictureBox : PictureBox
    {
        public TransparentPictureBox()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            // Avoid painting an opaque background so parent gradient shows through
        }
    }
}
