using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QLTN.Controls
{
    public class LargeCheckBox : CheckBox
    {
        private int glyphSize = 36;
        private bool stretchGlyphToFit;
        private int glyphMargin = 3;

        public LargeCheckBox()
        {
            AutoSize = false;
            Size = new Size(56, 56);
            BackColor = Color.Transparent;
            ForeColor = Color.White;
            Cursor = Cursors.Hand;
            DoubleBuffered = true;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            TextAlign = ContentAlignment.MiddleLeft;

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
        }

        public int GlyphSize
        {
            get => glyphSize;
            set
            {
                int clamped = Math.Max(18, value);
                if (glyphSize != clamped)
                {
                    glyphSize = clamped;
                    Invalidate();
                }
            }
        }

        public Color BorderColor { get; set; } = Color.FromArgb(150, 150, 150);

        public Color CheckedBorderColor { get; set; } = Color.FromArgb(220, 53, 69);

        public Color CheckedFillColor { get; set; } = Color.FromArgb(220, 53, 69);

        public Color CheckmarkColor { get; set; } = Color.White;

        public int TextOffset { get; set; } = 18;

        public bool StretchGlyphToFit
        {
            get => stretchGlyphToFit;
            set
            {
                if (stretchGlyphToFit != value)
                {
                    stretchGlyphToFit = value;
                    Invalidate();
                }
            }
        }

        public int GlyphMargin
        {
            get => glyphMargin;
            set
            {
                int clamped = Math.Max(0, value);
                if (glyphMargin != clamped)
                {
                    glyphMargin = clamped;
                    Invalidate();
                }
            }
        }

        public Color UncheckedFillColor { get; set; } = Color.Transparent;

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Color background = BackColor;
            if (background == Color.Transparent && Parent != null)
            {
                background = Parent.BackColor;
            }

            e.Graphics.Clear(background);

            int availableHeight = Math.Max(0, Height);
            int availableWidth = Math.Max(0, Width - (string.IsNullOrEmpty(Text) ? 0 : Math.Max(0, TextOffset)));

            int glyphSide;
            if (stretchGlyphToFit)
            {
                int maxWidth = availableWidth > 0 ? availableWidth : availableHeight;
                glyphSide = Math.Min(availableHeight, maxWidth);
            }
            else
            {
                glyphSide = Math.Min(glyphSize, Math.Max(0, availableHeight - 2));
            }

            glyphSide = Math.Max(18, glyphSide);

            int margin = Math.Min(glyphMargin, Math.Max(0, (glyphSide - 4) / 2));
            int glyphWidth = Math.Max(4, glyphSide - margin * 2);
            int verticalPadding = Math.Max((availableHeight - glyphWidth) / 2, 0);

            Rectangle glyphRect = new Rectangle(
                margin,
                verticalPadding,
                glyphWidth,
                glyphWidth);

            Rectangle borderRect = Rectangle.Inflate(glyphRect, -1, -1);

            // Chỉ vẽ border màu trắng, không vẽ border đen
            Color borderColor = Color.White;
            if (!Enabled)
            {
                borderColor = Color.FromArgb(120, Color.White);
            }

            if (borderRect.Width > 0 && borderRect.Height > 0)
            {
                using (Pen borderPen = new Pen(borderColor, 2))
                {
                    e.Graphics.DrawRectangle(borderPen, borderRect);
                }
            }

            if (UncheckedFillColor.A > 0 && glyphRect.Width > 0 && glyphRect.Height > 0)
            {
                using (SolidBrush backgroundBrush = new SolidBrush(UncheckedFillColor))
                {
                    e.Graphics.FillRectangle(backgroundBrush, glyphRect);
                }
            }

            Rectangle interiorRect = Rectangle.Inflate(borderRect, -1, -1);

            if (Checked)
            {
                Rectangle fillRect = Rectangle.Inflate(borderRect, -2, -2);
                if (fillRect.Width > 0 && fillRect.Height > 0)
                {
                    using (SolidBrush fillBrush = new SolidBrush(CheckedFillColor))
                    {
                        e.Graphics.FillRectangle(fillBrush, fillRect);
                    }
                }

                float thickness = Math.Max(2f, glyphRect.Width / 5f);
                using (Pen checkPen = new Pen(CheckmarkColor, thickness))
                {
                    checkPen.StartCap = LineCap.Round;
                    checkPen.EndCap = LineCap.Round;

                    PointF p1 = new PointF(
                        borderRect.Left + borderRect.Width * 0.18f,
                        borderRect.Top + borderRect.Height * 0.55f);
                    PointF p2 = new PointF(
                        borderRect.Left + borderRect.Width * 0.42f,
                        borderRect.Bottom - borderRect.Height * 0.2f);
                    PointF p3 = new PointF(
                        borderRect.Right - borderRect.Width * 0.18f,
                        borderRect.Top + borderRect.Height * 0.22f);

                    e.Graphics.DrawLines(checkPen, new[] { p1, p2, p3 });
                }
            }

            Rectangle textRect = new Rectangle(
                glyphRect.Right + TextOffset,
                0,
                Math.Max(0, Width - glyphRect.Right - TextOffset),
                Height);

            if (!string.IsNullOrEmpty(Text) && textRect.Width > 0)
            {
                Color textColor = Enabled ? ForeColor : SystemColors.GrayText;
                TextRenderer.DrawText(
                    e.Graphics,
                    Text,
                    Font,
                    textRect,
                    textColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }

            if (Focused && ShowFocusCues && textRect.Width > 0)
            {
                ControlPaint.DrawFocusRectangle(e.Graphics, textRect);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (!stretchGlyphToFit)
            {
                int minHeight = glyphSize + 6;
                if (Height < minHeight)
                {
                    Height = minHeight;
                }
            }
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            Invalidate();
        }
    }
}
