using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QLTN.Controls
{
    /// <summary>
    /// Custom eye button that toggles password visibility with polished monochrome styling.
    /// </summary>
    public sealed class PasswordToggleButton : Control
    {
        private bool isHovered;
        private bool isPressed;

        public PasswordToggleButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            Size = new Size(40, 32);
            TabStop = false;
            BackColor = Color.Transparent;
        }

        public bool PasswordVisible { get; private set; }

        public event EventHandler<bool> PasswordVisibilityChanged;

        public void SetPasswordVisible(bool visible, bool raiseEvent = false)
        {
            if (PasswordVisible == visible)
            {
                return;
            }

            PasswordVisible = visible;
            Invalidate();

            if (raiseEvent)
            {
                PasswordVisibilityChanged?.Invoke(this, PasswordVisible);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float radius = Math.Min(bounds.Width, bounds.Height) / 2.5f;

            // Màu xám trắng đen thôi
            Color baseColor = PasswordVisible
                ? Color.FromArgb(200, 200, 200)  // Xám sáng khi hiện
                : Color.FromArgb(90, 90, 90);    // Xám đậm khi ẩn

            if (isHovered)
            {
                baseColor = BlendColor(baseColor, Color.White, 0.15f);
            }

            if (isPressed)
            {
                baseColor = BlendColor(baseColor, Color.Black, 0.15f);
            }

            using (GraphicsPath path = CreateRoundedPath(bounds, radius))
            using (LinearGradientBrush brush = new LinearGradientBrush(
                       bounds,
                       BlendColor(baseColor, Color.White, 0.20f),
                       BlendColor(baseColor, Color.Black, 0.20f),
                       LinearGradientMode.Vertical))
            using (Pen borderPen = new Pen(BlendColor(baseColor, Color.Black, 0.3f), 1.0f))
            {
                RectangleF shadow = bounds;
                shadow.Offset(0f, 1.5f);
                using (GraphicsPath shadowPath = CreateRoundedPath(shadow, radius))
                using (PathGradientBrush shadowBrush = new PathGradientBrush(shadowPath)
                {
                    CenterColor = Color.FromArgb(40, Color.Black),
                    SurroundColors = new[] { Color.Transparent }
                })
                {
                    e.Graphics.FillPath(shadowBrush, shadowPath);
                }

                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(borderPen, path);
            }

            if (Focused)
            {
                using (GraphicsPath focus = CreateRoundedPath(bounds, radius - 2f))
                using (Pen focusPen = new Pen(Color.FromArgb(100, Color.White), 1f)
                {
                    DashStyle = DashStyle.Dot
                })
                {
                    e.Graphics.DrawPath(focusPen, focus);
                }
            }

            DrawEyeIcon(e.Graphics);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            isHovered = false;
            isPressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                isPressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (isPressed && e.Button == MouseButtons.Left)
            {
                isPressed = false;
                Invalidate();
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            SetPasswordVisible(!PasswordVisible, true);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            if (BackColor.A == 0 && Parent != null)
            {
                InvokePaintBackground(Parent, pevent);
            }
            else
            {
                base.OnPaintBackground(pevent);
            }
        }

        private void DrawEyeIcon(Graphics g)
        {
            float w = Width;
            float h = Height;

            float eyeWidth = w * 0.58f;
            float eyeHeight = h * 0.44f;
            RectangleF eyeBounds = new RectangleF(
                (w - eyeWidth) / 2f,
                (h - eyeHeight) / 2f,
                eyeWidth,
                eyeHeight);

            // Màu trắng cho con mắt
            using (GraphicsPath eyePath = CreateEyePath(eyeBounds))
            using (SolidBrush eyeBrush = new SolidBrush(Color.White))
            using (Pen outline = new Pen(Color.FromArgb(140, 140, 140), 1.5f))
            {
                g.FillPath(eyeBrush, eyePath);
                g.DrawPath(outline, eyePath);
            }

            float irisSize = eyeBounds.Height * 0.64f;
            RectangleF irisBounds = new RectangleF(
                (w - irisSize) / 2f,
                (h - irisSize) / 2f,
                irisSize,
                irisSize);

            // Màu xám cho iris
            using (LinearGradientBrush irisBrush = new LinearGradientBrush(
                       irisBounds,
                       Color.FromArgb(180, 180, 180),  // Xám sáng
                       Color.FromArgb(120, 120, 120),  // Xám đậm
                       LinearGradientMode.ForwardDiagonal))
            using (SolidBrush pupilBrush = new SolidBrush(Color.Black))  // Đen cho pupil
            {
                g.FillEllipse(irisBrush, irisBounds);

                float pupilSize = irisBounds.Height * 0.45f;
                RectangleF pupilBounds = new RectangleF(
                    (w - pupilSize) / 2f,
                    (h - pupilSize) / 2f,
                    pupilSize,
                    pupilSize);
                g.FillEllipse(pupilBrush, pupilBounds);

                // Highlight trắng
                float highlightSize = pupilSize * 0.46f;
                RectangleF highlightBounds = new RectangleF(
                    pupilBounds.Left + pupilBounds.Width * 0.2f,
                    pupilBounds.Top + pupilBounds.Height * 0.2f,
                    highlightSize,
                    highlightSize);
                using (SolidBrush highlight = new SolidBrush(Color.FromArgb(200, Color.White)))
                {
                    g.FillEllipse(highlight, highlightBounds);
                }
            }

            // Dấu gạch chéo màu xám
            if (!PasswordVisible)
            {
                using (Pen slash = new Pen(Color.FromArgb(160, 160, 160), 2.4f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                })
                {
                    g.DrawLine(
                        slash,
                        new PointF(w * 0.28f, h * 0.74f),
                        new PointF(w * 0.72f, h * 0.28f));
                }
            }
        }

        private static GraphicsPath CreateRoundedPath(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float diameter = radius * 2f;

            if (diameter <= 0f)
            {
                path.AddRectangle(bounds);
                path.CloseFigure();
                return path;
            }

            if (diameter > bounds.Height)
            {
                diameter = bounds.Height;
            }

            RectangleF arc = new RectangleF(bounds.Location, new SizeF(diameter, diameter));
            path.AddArc(arc, 180, 90);

            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);

            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);

            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);

            path.CloseFigure();
            return path;
        }

        private static GraphicsPath CreateEyePath(RectangleF bounds)
        {
            GraphicsPath path = new GraphicsPath();

            PointF left = new PointF(bounds.Left, bounds.Top + bounds.Height / 2f);
            PointF top = new PointF(bounds.Left + bounds.Width / 2f, bounds.Top);
            PointF right = new PointF(bounds.Right, bounds.Top + bounds.Height / 2f);
            PointF bottom = new PointF(bounds.Left + bounds.Width / 2f, bounds.Bottom);

            path.AddBezier(left,
                new PointF(bounds.Left + bounds.Width * 0.18f, bounds.Top + bounds.Height * 0.05f),
                new PointF(bounds.Right - bounds.Width * 0.18f, bounds.Top + bounds.Height * 0.05f),
                right);

            path.AddBezier(right,
                new PointF(bounds.Right - bounds.Width * 0.18f, bounds.Bottom - bounds.Height * 0.05f),
                new PointF(bounds.Left + bounds.Width * 0.18f, bounds.Bottom - bounds.Height * 0.05f),
                left);

            path.CloseFigure();
            return path;
        }

        private static Color BlendColor(Color a, Color b, double amount)
        {
            double ratio = Math.Max(0d, Math.Min(1d, amount));
            int r = (int)Math.Round(a.R + (b.R - a.R) * ratio);
            int g = (int)Math.Round(a.G + (b.G - a.G) * ratio);
            int bComp = (int)Math.Round(a.B + (b.B - a.B) * ratio);
            return Color.FromArgb(a.A, r, g, bComp);
        }
    }
}
