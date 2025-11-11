using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using QLTN.Controls;

namespace QLTN.Forms
{
    public partial class ThemedForm
    {
        protected FlowLayoutPanel CreateCenteredContentPanel(int width, out Panel surfacePanel, Padding? padding = null, double heightRatio = 0.85, int verticalOffset = 0)
        {
            surfacePanel = CreateSurfacePanel(new Size(width, 100));
            surfacePanel.AutoSize = true;
            surfacePanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            surfacePanel.MinimumSize = new Size(width, 0);
            surfacePanel.MaximumSize = new Size(width, (int)(ClientSize.Height * heightRatio));
            FlowLayoutPanel innerFlow = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Padding = padding ?? new Padding(36, 24, 36, 24),
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };
            // Bật double buffering cho innerFlow để giảm flicker
            SetDoubleBuffered(innerFlow);
            surfacePanel.Controls.Add(innerFlow);
            Controls.Add(surfacePanel);
            AttachCentering(surfacePanel, verticalOffset);
            Panel capturedPanel = surfacePanel;
            Resize += (_, __) =>
            {
                if (capturedPanel.IsDisposed)
                {
                    return;
                }
                capturedPanel.MaximumSize = new Size(width, (int)(ClientSize.Height * heightRatio));
                CenterControl(capturedPanel, verticalOffset);
            };
            return innerFlow;
        }

        protected Panel CreateAuthFrostedPanel(Size size, int cornerRadius, Color fillTop, Color fillBottom, Color borderColor)
        {
            Panel panel = new Panel
            {
                Size = size,
                BackColor = Color.Transparent,
                Padding = new Padding(36, 32, 36, 24)
            };
            // Bật double buffering cho panel để giảm flicker
            SetDoubleBuffered(panel);

            panel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
                if (rect.Width <= 0 || rect.Height <= 0)
                {
                    return;
                }

                using (GraphicsPath path = CreateRoundedRectanglePath(rect, cornerRadius))
                using (LinearGradientBrush brush = new LinearGradientBrush(rect, fillTop, fillBottom, LinearGradientMode.Vertical))
                {
                    e.Graphics.FillPath(brush, path);
                }

                Rectangle innerRect = new Rectangle(rect.X + 6, rect.Y + 6, rect.Width - 12, rect.Height - 12);
                using (GraphicsPath innerPath = CreateRoundedRectanglePath(innerRect, Math.Max(8, cornerRadius - 6)))
                using (LinearGradientBrush innerBrush = new LinearGradientBrush(
                           innerRect,
                           Color.FromArgb(90, Color.White),
                           Color.FromArgb(20, Color.White),
                           LinearGradientMode.Vertical))
                {
                    e.Graphics.FillPath(innerBrush, innerPath);
                }

                using (GraphicsPath path = CreateRoundedRectanglePath(rect, cornerRadius))
                using (Pen borderPen = new Pen(borderColor, 1.4f))
                {
                    e.Graphics.DrawPath(borderPen, path);
                }
            };

            panel.Resize += (_, __) => panel.Invalidate();
            return panel;
        }

        protected static GraphicsPath CreateRoundedRectanglePath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            Size size = new Size(diameter, diameter);
            Rectangle arc = new Rectangle(rect.Location, size);

            path.AddArc(arc, 180, 90);
            arc.X = rect.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = rect.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = rect.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected void DrawAccentGlow(Graphics graphics, RectangleF ellipseBounds, Color centerColor)
        {
            if (graphics == null || centerColor.A == 0 || ellipseBounds.Width <= 0 || ellipseBounds.Height <= 0)
            {
                return;
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(ellipseBounds);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = centerColor;
                    brush.SurroundColors = new[] { Color.FromArgb(0, centerColor) };
                    graphics.FillPath(brush, path);
                }
            }
        }

        protected Panel CreateFieldGroup(string labelText, StyledTextBox textBox, int width, int bottomMargin = 10, int spacing = 4)
        {
            return CreateFieldGroup(labelText, textBox, width, out _, bottomMargin, spacing);
        }

        protected Panel CreateFieldGroup(string labelText, StyledTextBox textBox, int width, out Label errorLabel, int bottomMargin = 10, int spacing = 4, int errorSpacing = 4)
        {
            Panel group = new Panel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Width = width,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, bottomMargin)
            };
            Label fieldLabel = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 10),
                ForeColor = SecondaryTextColor,
                AutoSize = true,
                Location = new Point(0, 0)
            };
            group.Controls.Add(fieldLabel);
            textBox.Width = width;
            textBox.Location = new Point(0, fieldLabel.Bottom + spacing);
            group.Controls.Add(textBox);

            Label createdErrorLabel = CreateFieldErrorLabel(width);
            createdErrorLabel.Location = new Point(0, textBox.Bottom + errorSpacing);
            group.Controls.Add(createdErrorLabel);

            void RefreshHeight(Label targetLabel)
            {
                int contentBottom = textBox.Bottom;
                if (targetLabel.Visible && targetLabel.Height > 0)
                {
                    contentBottom = targetLabel.Bottom;
                }

                group.Height = contentBottom;
            }

            RefreshHeight(createdErrorLabel);
            createdErrorLabel.VisibleChanged += (_, __) => RefreshHeight(createdErrorLabel);
            createdErrorLabel.SizeChanged += (_, __) => RefreshHeight(createdErrorLabel);
            createdErrorLabel.Tag = (Action)(() => RefreshHeight(createdErrorLabel));

            errorLabel = createdErrorLabel;

            return group;
        }

        protected Panel CreatePasswordFieldGroup(string labelText, StyledTextBox textBox, int width, out PasswordToggleButton toggleButton, int bottomMargin = 14, int spacing = 6)
        {
            return CreatePasswordFieldGroup(labelText, textBox, width, out toggleButton, out _, bottomMargin, spacing);
        }

        protected Panel CreatePasswordFieldGroup(string labelText, StyledTextBox textBox, int width, out PasswordToggleButton toggleButton, out Label errorLabel, int bottomMargin = 14, int spacing = 6, int errorSpacing = 6)
        {
            Panel group = new Panel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Width = width,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, bottomMargin)
            };

            Label fieldLabel = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 10),
                ForeColor = SecondaryTextColor,
                AutoSize = true,
                Location = new Point(0, 0)
            };
            group.Controls.Add(fieldLabel);

            Panel container = CreatePasswordInputContainer(textBox, width, out toggleButton);
            container.Location = new Point(0, fieldLabel.Bottom + spacing);
            container.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            group.Controls.Add(container);

            group.Resize += (_, __) =>
            {
                if (!group.IsDisposed && !container.IsDisposed)
                {
                    container.Width = group.Width;
                }
            };

            Label createdErrorLabel = CreateFieldErrorLabel(width);
            createdErrorLabel.Location = new Point(0, container.Bottom + errorSpacing);
            group.Controls.Add(createdErrorLabel);

            void RefreshHeight(Label targetLabel)
            {
                int contentBottom = container.Bottom;
                if (targetLabel.Visible && targetLabel.Height > 0)
                {
                    contentBottom = targetLabel.Bottom;
                }

                group.Height = contentBottom;
            }

            RefreshHeight(createdErrorLabel);
            createdErrorLabel.VisibleChanged += (_, __) => RefreshHeight(createdErrorLabel);
            createdErrorLabel.SizeChanged += (_, __) => RefreshHeight(createdErrorLabel);
            createdErrorLabel.Tag = (Action)(() => RefreshHeight(createdErrorLabel));

            errorLabel = createdErrorLabel;

            return group;
        }

        protected Panel CreatePasswordInputContainer(StyledTextBox textBox, int width, out PasswordToggleButton toggleButton)
        {
            if (textBox == null)
            {
                throw new ArgumentNullException(nameof(textBox));
            }

            Panel container = new Panel
            {
                Size = new Size(width, textBox.Height),
                MinimumSize = new Size(width, textBox.Height),
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            int toggleWidth = Math.Max(40, textBox.Height + 4);

            textBox.Dock = DockStyle.Fill;
            textBox.Margin = Padding.Empty;

            Panel toggleHost = new Panel
            {
                Dock = DockStyle.Right,
                Width = toggleWidth,
                Margin = new Padding(0),
                Padding = new Padding(6, 0, 0, 0),
                BackColor = Color.Transparent
            };

            toggleButton = new PasswordToggleButton
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };
            toggleButton.SetPasswordVisible(false);

            toggleHost.Controls.Add(toggleButton);
            container.Controls.Add(textBox);
            container.Controls.Add(toggleHost);

            container.Resize += (_, __) =>
            {
                if (!container.IsDisposed)
                {
                    container.Height = textBox.Height;
                    toggleHost.Height = textBox.Height;
                }
            };

            return container;
        }
    }
}
