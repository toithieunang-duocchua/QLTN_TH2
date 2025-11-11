using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Drawing2D;
using QLTN.Controls;

namespace QLTN.Forms
{
    /// <summary>
    /// Entry point shell that keeps the themed background fixed while
    /// swapping authentication flows (login, register, verify, ...).
    /// </summary>
    public partial class LoginForm : ThemedForm
    {
        private TransitionHostPanel contentPanel;
        private static readonly Size TargetFormSize = new Size(1024, 720);
        private static readonly Color PrimaryGradientTop = Color.FromArgb(18, 24, 61);      // Deep indigo
        private static readonly Color PrimaryGradientBottom = Color.FromArgb(37, 99, 235);  // Accent blue
        private static readonly Color AccentGlowPrimary = Color.FromArgb(155, 56, 189, 248);
        private static readonly Color AccentGlowSecondary = Color.FromArgb(120, 59, 130, 246);

        public LoginForm()
        {
            InitializeComponent();
            
            // Override BackColor in design mode so the designer shows correctly
            if (DesignMode)
            {
                this.BackColor = Color.FromArgb(240, 242, 245);
            }
            
            // Do not call SetupShell here; keep the designer usable
        }

        protected override Color BackgroundGradientTopColor => PrimaryGradientTop;
        protected override Color BackgroundGradientBottomColor => PrimaryGradientBottom;

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // In design mode, skip the dark background from ThemedForm
            if (DesignMode)
            {
                e.Graphics.Clear(BackColor);
                return;
            }
            
            base.OnPaintBackground(e);
            DrawAccentGlows(e.Graphics);
        }

        private void SetupShell()
        {
            // Only run while live, never during design time
            if (DesignMode) return;

            // Configure size and position for the LoginForm
            Size = TargetFormSize;
            MinimumSize = TargetFormSize;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            
            // Center the form immediately once SetupShell runs
            CenterToScreen();

            // Replace the placeholder panel with TransitionHostPanel at runtime
            if (panelDesignerPlaceholder != null && Controls.Contains(panelDesignerPlaceholder))
            {
                Controls.Remove(panelDesignerPlaceholder);
                panelDesignerPlaceholder.Dispose();
            }

            contentPanel = new TransitionHostPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            Controls.Add(contentPanel);

            AuthNavigationManager.Initialize(contentPanel);
            AuthNavigationManager.Navigate<LoginContentForm>();
        }

        private void DrawAccentGlows(Graphics graphics)
        {
            if (graphics == null)
            {
                return;
            }

            int width = ClientSize.Width;
            int height = ClientSize.Height;

            if (width <= 0 || height <= 0)
            {
                return;
            }

            SmoothingMode previousSmoothing = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            // Top-left soft glow
            RectangleF topLeftEllipse = new RectangleF(
                -0.35f * width,
                -0.45f * height,
                width * 0.9f,
                height * 1.3f);

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(topLeftEllipse);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = AccentGlowPrimary;
                    brush.SurroundColors = new[] { Color.FromArgb(0, AccentGlowPrimary) };
                    graphics.FillPath(brush, path);
                }
            }

            // Bottom-right glow
            RectangleF bottomRightEllipse = new RectangleF(
                width * 0.45f,
                height * 0.2f,
                width * 0.85f,
                height * 1.05f);

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(bottomRightEllipse);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = AccentGlowSecondary;
                    brush.SurroundColors = new[] { Color.FromArgb(0, AccentGlowSecondary) };
                    graphics.FillPath(brush, path);
                }
            }

            graphics.SmoothingMode = previousSmoothing;
        }

        private void LoginForm_Load(object sender, System.EventArgs e)
        {
            SetupShell();
        }
    }
}
