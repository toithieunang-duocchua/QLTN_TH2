using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using QLTN.Controls;

namespace QLTN.Forms
{
    /// <summary>
    /// Provides a shared look & feel that mirrors the HTML prototype:
    /// - Soft gradient background similar to the web mockups
    /// - Rounded translucent content surfaces
    /// - Consistent accent colours for primary actions and links
    /// - Utility helpers to centre content and style common controls
    /// </summary>
    public partial class ThemedForm : Form
    {
        private static readonly Color DefaultBackgroundTopColor = Color.FromArgb(249, 250, 255);
        private static readonly Color DefaultBackgroundBottomColor = Color.FromArgb(232, 238, 255);
        protected static readonly Color SurfaceColor = Color.FromArgb(245, 255, 255, 255);
        protected static readonly Color SurfaceBorderColor = Color.FromArgb(180, 226, 232, 240);
        protected static readonly Color PrimaryAccentColor = Color.FromArgb(59, 130, 246);
        protected static readonly Color PrimaryAccentHoverColor = Color.FromArgb(37, 99, 235);
        protected static readonly Color PrimaryAccentPressedColor = Color.FromArgb(29, 78, 216);
        protected static readonly Color SecondaryTextColor = Color.FromArgb(71, 85, 105);
        protected static readonly Color InputBackColor = Color.FromArgb(255, 255, 255);
        protected static readonly Color InputFocusBackColor = Color.FromArgb(248, 250, 255);
        protected static readonly Color InputTextColor = Color.FromArgb(17, 24, 39);

        protected virtual Color BackgroundGradientTopColor => DefaultBackgroundTopColor;
        protected virtual Color BackgroundGradientBottomColor => DefaultBackgroundBottomColor;

        protected ThemedForm()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor,
                     true);
            BackColor = BackgroundGradientTopColor;
            TryApplyAppIcon();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams createParams = base.CreateParams;
                createParams.ExStyle |= 0x02000000; // WS_EX_COMPOSITED
                return createParams;
            }
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);

            Color target = Parent?.BackColor ?? BackgroundGradientTopColor;
            if (target == Color.Transparent)
            {
                target = BackgroundGradientTopColor;
            }

            BackColor = target;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (!ShouldRenderOwnBackground())
            {
                base.OnPaintBackground(e);
                return;
            }

            Rectangle bounds = ClientRectangle;
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                e.Graphics.Clear(BackgroundGradientTopColor);
                return;
            }

            using (LinearGradientBrush brush = new LinearGradientBrush(
                       bounds,
                       BackgroundGradientTopColor,
                       BackgroundGradientBottomColor,
                       LinearGradientMode.Vertical))
            {
                e.Graphics.FillRectangle(brush, bounds);
            }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_ERASEBKGND = 0x0014;
            if (m.Msg == WM_ERASEBKGND)
            {
                m.Result = IntPtr.Zero;
                return;
            }

            base.WndProc(ref m);
        }

        private bool ShouldRenderOwnBackground()
        {
            return Parent == null || ReferenceEquals(TopLevelControl, this);
        }

        /// <summary>
        /// Creates a rounded surface panel that mimics the blurred glass panel from the HTML prototype.
        /// The caller is responsible for positioning the panel (typically by calling <see cref="AttachCentering"/>).
        /// </summary>
        protected Panel CreateSurfacePanel(Size size, int cornerRadius = 12)
        {
            SurfacePanel panel = new SurfacePanel
            {
                Size = size,
                BackColor = Color.Transparent
            };

            panel.Paint += (sender, args) => PaintSurfacePanel(panel, args, cornerRadius);

            return panel;
        }

        private static void PaintSurfacePanel(Control panel, PaintEventArgs e, int cornerRadius)
        {
            Rectangle bounds = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddRoundedRectanglePath(bounds, cornerRadius);

                using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(45, 15, 23, 42)))
                {
                    Rectangle shadowRect = bounds;
                    shadowRect.Offset(4, 6);
                    using (GraphicsPath shadowPath = new GraphicsPath())
                    {
                        shadowPath.AddRoundedRectanglePath(shadowRect, cornerRadius + 2);
                        e.Graphics.FillPath(shadowBrush, shadowPath);
                    }
                }

                using (SolidBrush fillBrush = new SolidBrush(SurfaceColor))
                {
                    e.Graphics.FillPath(fillBrush, path);
                }

                using (Pen borderPen = new Pen(SurfaceBorderColor))
                {
                    e.Graphics.DrawPath(borderPen, path);
                }
            }
        }

        /// <summary>
        /// Keeps the specified control centred within the form whenever the form is resized.
        /// </summary>
        protected void AttachCentering(Control control, int verticalOffset = 0)
        {
            CenterControl(control, verticalOffset);
            Resize += (_, __) => CenterControl(control, verticalOffset);
        }

        protected void CenterControl(Control control, int verticalOffset = 0)
        {
            if (control?.Parent == null)
            {
                return;
            }

            int x = Math.Max((control.Parent.ClientSize.Width - control.Width) / 2, 0);
            int y = Math.Max((control.Parent.ClientSize.Height - control.Height) / 2 + verticalOffset, 0);
            control.Location = new Point(x, y);
        }

        protected static int CenterContentX(int parentWidth, int contentWidth)
        {
            return Math.Max((parentWidth - contentWidth) / 2, 0);
        }

        private static Icon cachedAppIcon;
        private static bool appIconLoaded;
        private static readonly object IconSync = new object();

        private void TryApplyAppIcon()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            {
                return;
            }

            Icon iconToUse = GetOrLoadAppIcon();
            if (iconToUse != null)
            {
                try
                {
                    Icon = (Icon)iconToUse.Clone();
                }
                catch
                {
                    // Ignore icon assignment issues and retain default icon
                }
            }
        }

        private static Icon GetOrLoadAppIcon()
        {
            if (appIconLoaded)
            {
                return cachedAppIcon;
            }

            lock (IconSync)
            {
                if (!appIconLoaded)
                {
                    cachedAppIcon = LoadAppIconFromAssets();
                    appIconLoaded = true;
                }
            }

            return cachedAppIcon;
        }

        private static Icon LoadAppIconFromAssets()
        {
            try
            {
                string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
                string pngPath = Path.Combine(baseDirectory, "Assets", "qltn.png");

                if (!File.Exists(pngPath))
                {
                    return null;
                }

                using (Bitmap bitmap = new Bitmap(pngPath))
                {
                    IntPtr hIcon = bitmap.GetHicon();
                    try
                    {
                        Icon icon = Icon.FromHandle(hIcon);
                        return (Icon)icon.Clone();
                    }
                    finally
                    {
                        DestroyIcon(hIcon);
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        /// <summary>
        /// Applies the accent styling and hover feedback used by the HTML prototype to a primary action button.
        /// </summary>
        protected void StylePrimaryButton(Button button)
        {
            if (button == null)
            {
                return;
            }

            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = PrimaryAccentColor;
            button.ForeColor = Color.White;
            button.Cursor = Cursors.Hand;

            button.MouseEnter -= PrimaryButtonMouseEnter;
            button.MouseLeave -= PrimaryButtonMouseLeave;
            button.MouseDown -= PrimaryButtonMouseDown;
            button.MouseUp -= PrimaryButtonMouseUp;

            button.MouseEnter += PrimaryButtonMouseEnter;
            button.MouseLeave += PrimaryButtonMouseLeave;
            button.MouseDown += PrimaryButtonMouseDown;
            button.MouseUp += PrimaryButtonMouseUp;
        }

        private static bool TryResolveActiveButton(object sender, out Button button)
        {
            button = sender as Button;
            if (button == null || button.IsDisposed || button.Disposing)
            {
                button = null;
                return false;
            }

            return true;
        }

        private static void WithActiveButton(object sender, Action<Button> applyChanges)
        {
            if (applyChanges == null || !TryResolveActiveButton(sender, out Button button))
            {
                return;
            }

            try
            {
                applyChanges(button);
            }
            catch (ObjectDisposedException)
            {
                // Control already torn down because a navigation swapped forms mid‑click.
            }
        }

        private void PrimaryButtonMouseEnter(object sender, EventArgs e)
        {
            WithActiveButton(sender, button => button.BackColor = PrimaryAccentHoverColor);
        }

        private void PrimaryButtonMouseLeave(object sender, EventArgs e)
        {
            WithActiveButton(sender, button => button.BackColor = PrimaryAccentColor);
        }

        private void PrimaryButtonMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            WithActiveButton(sender, button =>
            {
                // Kiểm tra IsDisposed để tránh ObjectDisposedException
                if (button.IsDisposed || button.Disposing)
                {
                    return;
                }

                try
                {
                    button.BackColor = PrimaryAccentPressedColor;
                    button.Padding = new Padding(
                        button.Padding.Left,
                        button.Padding.Top + 1,
                        button.Padding.Right,
                        button.Padding.Bottom - 1);
                }
                catch (ObjectDisposedException)
                {
                    // Button đã bị dispose, bỏ qua
                }
            });
        }

        private void PrimaryButtonMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            WithActiveButton(sender, button =>
            {
                // Kiểm tra IsDisposed trước mỗi lần truy cập thuộc tính
                // để tránh ObjectDisposedException khi form bị dispose trong quá trình click
                if (button.IsDisposed || button.Disposing)
                {
                    return;
                }

                try
                {
                    button.Padding = new Padding(
                        button.Padding.Left,
                        Math.Max(button.Padding.Top - 1, 0),
                        button.Padding.Right,
                        button.Padding.Bottom + 1);
                }
                catch (ObjectDisposedException)
                {
                    return;
                }

                if (button.IsDisposed || button.Disposing)
                {
                    return;
                }

                if (!button.IsHandleCreated)
                {
                    try
                    {
                        button.BackColor = PrimaryAccentColor;
                    }
                    catch (ObjectDisposedException)
                    {
                        // Button đã bị dispose, bỏ qua
                    }
                    return;
                }

                if (button.IsDisposed || button.Disposing)
                {
                    return;
                }

                try
                {
                    Point cursor = button.PointToClient(Cursor.Position);
                    if (!button.IsDisposed && !button.Disposing)
                    {
                        button.BackColor = button.ClientRectangle.Contains(cursor)
                            ? PrimaryAccentHoverColor
                            : PrimaryAccentColor;
                    }
                }
                catch (ObjectDisposedException)
                {
                    // Button đã bị dispose, bỏ qua
                }
            });
        }

        /// <summary>
        /// Applies the muted grey link style from the prototype, including hover feedback.
        /// </summary>
        protected void StyleMutedLink(LinkLabel link)
        {
            if (link == null)
            {
                return;
            }

            link.LinkBehavior = LinkBehavior.HoverUnderline;
            link.LinkColor = SecondaryTextColor;
            link.ActiveLinkColor = PrimaryAccentColor;
            link.VisitedLinkColor = SecondaryTextColor;

            link.MouseEnter -= LinkMouseEnter;
            link.MouseLeave -= LinkMouseLeave;
            link.MouseEnter += LinkMouseEnter;
            link.MouseLeave += LinkMouseLeave;
        }

        private void LinkMouseEnter(object sender, EventArgs e)
        {
            if (sender is LinkLabel link)
            {
                link.LinkColor = PrimaryAccentColor;
            }
        }

        private void LinkMouseLeave(object sender, EventArgs e)
        {
            if (sender is LinkLabel link)
            {
                link.LinkColor = SecondaryTextColor;
            }
        }

        /// <summary>
        /// Applies consistent styling to text inputs, including subtle focus feedback.
        /// </summary>
        protected void StyleInputTextBox(TextBox textBox)
        {
            if (textBox == null)
            {
                return;
            }

            textBox.BorderStyle = BorderStyle.FixedSingle;
            textBox.BackColor = InputBackColor;
            textBox.ForeColor = InputTextColor;
            textBox.Margin = Padding.Empty;

            textBox.Enter -= InputTextBoxEnter;
            textBox.Leave -= InputTextBoxLeave;

            textBox.Enter += InputTextBoxEnter;
            textBox.Leave += InputTextBoxLeave;

            SetValidationState(textBox, ValidationState.Neutral);
        }

        /// <summary>
        /// Applies a light palette (black text on white background) for high contrast inputs.
        /// Should be called after <see cref="StyleInputTextBox(TextBox)"/>.
        /// </summary>
        protected void ApplyLightInputPalette(StyledTextBox textBox)
        {
            if (textBox == null)
            {
                return;
            }

            textBox.ForeColor = Color.Black;
            textBox.BackColor = Color.White;
            textBox.NeutralBorderColor = Color.FromArgb(150, 150, 150);
            textBox.ErrorBorderColor = Color.FromArgb(220, 70, 70);
            textBox.SuccessBorderColor = Color.FromArgb(70, 180, 120);
        }

        /// <summary>
        /// Creates a standardised inline error label sized to the supplied width.
        /// Callers should place the label directly beneath the related field.
        /// </summary>
        protected Label CreateFieldErrorLabel(int width, ContentAlignment alignment = ContentAlignment.MiddleLeft)
        {
            return new Label
            {
                AutoSize = false,
                Size = new Size(width, 0),
                MaximumSize = new Size(width, 0),
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(255, 107, 107),
                TextAlign = alignment,
                Visible = false,
                Height = 0,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            };
        }

        private void InputTextBoxEnter(object sender, EventArgs e)
        {
            if (sender is TextBox textBox)
            {
                textBox.BackColor = InputFocusBackColor;
            }
        }

        private void InputTextBoxLeave(object sender, EventArgs e)
        {
            if (sender is TextBox textBox)
            {
                textBox.BackColor = InputBackColor;
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }

        protected void SetValidationState(TextBox textBox, ValidationState state)
        {
            if (textBox is StyledTextBox styledTextBox)
            {
                styledTextBox.SetValidationState(state);
            }
        }

        protected void ResetValidationStates(params TextBox[] textBoxes)
        {
            if (textBoxes == null)
            {
                return;
            }

            foreach (TextBox textBox in textBoxes)
            {
                SetValidationState(textBox, ValidationState.Neutral);
            }
        }

        /// <summary>
        /// Helper method to enable double buffering for a control using reflection
        /// </summary>
        protected static void SetDoubleBuffered(Control control)
        {
            if (control == null || control.IsDisposed)
            {
                return;
            }

            try
            {
                // Try to set DoubleBuffered property directly
                typeof(Control).InvokeMember(
                    "DoubleBuffered",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.SetProperty,
                    null,
                    control,
                    new object[] { true });
            }
            catch
            {
                // If reflection fails, try SetStyle
                try
                {
                    control.GetType().InvokeMember(
                        "SetStyle",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.InvokeMethod,
                        null,
                        control,
                        new object[] { ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true });
                }
                catch
                {
                    // Ignore if both methods fail
                }
            }
        }

        private sealed class SurfacePanel : Panel
        {
            public SurfacePanel()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
                SetStyle(ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint |
                         ControlStyles.ResizeRedraw, true);
                UpdateStyles();
                BackColor = Color.Transparent;
            }
        }

        protected TControl FindControlRecursive<TControl>(string controlName) where TControl : Control
        {
            if (string.IsNullOrEmpty(controlName))
            {
                return null;
            }

            Control[] matches = Controls.Find(controlName, true);
            return matches.Length > 0 ? matches[0] as TControl : null;
        }

        protected static void ApplyRoundedCorners(Control control, int radius, Corners corners)
        {
            if (control == null)
            {
                return;
            }

            if (radius <= 0)
            {
                control.Region = null;
                return;
            }

            if (control.Width <= 0 || control.Height <= 0)
            {
                return;
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                int width = control.Width;
                int height = control.Height;

                bool topLeft = corners.HasFlag(Corners.TopLeft);
                bool topRight = corners.HasFlag(Corners.TopRight);
                bool bottomRight = corners.HasFlag(Corners.BottomRight);
                bool bottomLeft = corners.HasFlag(Corners.BottomLeft);

                if (topLeft)
                {
                    path.AddArc(0, 0, radius, radius, 180, 90);
                }
                else
                {
                    path.AddLine(0, 0, radius, 0);
                }

                if (topRight)
                {
                    path.AddArc(width - radius, 0, radius, radius, 270, 90);
                }
                else
                {
                    path.AddLine(width, 0, width, radius);
                }

                if (bottomRight)
                {
                    path.AddArc(width - radius, height - radius, radius, radius, 0, 90);
                }
                else
                {
                    path.AddLine(width, height, width - radius, height);
                }

                if (bottomLeft)
                {
                    path.AddArc(0, height - radius, radius, radius, 90, 90);
                }
                else
                {
                    path.AddLine(0, height, 0, height - radius);
                }

                path.CloseAllFigures();
                control.Region = new Region(path);
            }
        }

        [Flags]
        protected enum Corners
        {
            None = 0,
            TopLeft = 1,
            TopRight = 2,
            BottomRight = 4,
            BottomLeft = 8,
            All = TopLeft | TopRight | BottomRight | BottomLeft
        }
    }
}
