using System;
using System.Drawing;
using System.Windows.Forms;

namespace QLTN.Utilities
{
    /// <summary>
    /// Utility helpers to keep FlowLayoutPanel based card collections responsive on smaller resolutions.
    /// </summary>
    public static class ResponsiveLayoutHelper
    {
        public static void AttachFlowLayoutResizer(
            FlowLayoutPanel panel,
            Func<int> availableWidthProvider = null,
            int minItemWidth = 240,
            int spacing = 16)
        {
            if (panel == null)
            {
                return;
            }

            void Handler(object sender, EventArgs e) => ResizeItems();

            panel.SizeChanged += Handler;
            panel.ControlAdded += Handler;
            panel.ControlRemoved += Handler;
            panel.HandleCreated += Handler;
            panel.Disposed += (_, __) =>
            {
                panel.SizeChanged -= Handler;
                panel.ControlAdded -= Handler;
                panel.ControlRemoved -= Handler;
                panel.HandleCreated -= Handler;
            };

            ResizeItems();

            void ResizeItems()
            {
                if (panel.IsDisposed || panel.Controls.Count == 0)
                {
                    return;
                }

                int availableWidth = availableWidthProvider?.Invoke()
                    ?? panel.Parent?.ClientSize.Width
                    ?? panel.ClientSize.Width;

                if (availableWidth <= 0)
                {
                    availableWidth = panel.ClientSize.Width;
                }

                availableWidth -= panel.Margin.Horizontal + panel.Padding.Horizontal;
                if (panel.Parent != null)
                {
                    availableWidth = Math.Min(
                        availableWidth,
                        panel.Parent.ClientSize.Width - panel.Margin.Horizontal);
                }

                if (availableWidth <= minItemWidth)
                {
                    availableWidth = Math.Max(minItemWidth, panel.ClientSize.Width - panel.Padding.Horizontal);
                }

                int columnDenominator = minItemWidth + spacing;
                int columns = columnDenominator > 0 ? availableWidth / columnDenominator : 1;
                columns = Math.Max(1, Math.Min(panel.Controls.Count, columns));

                int totalSpacing = spacing * Math.Max(0, columns - 1);
                int targetWidth = Math.Max(minItemWidth, (availableWidth - totalSpacing) / columns);

                panel.SuspendLayout();
                try
                {
                    int index = 0;
                    foreach (Control control in panel.Controls)
                    {
                        control.Width = targetWidth;
                        bool isRowEnd = ((index + 1) % columns) == 0;
                        int rightSpacing = isRowEnd ? 0 : spacing;
                        control.Margin = new Padding(0, 0, rightSpacing, spacing);
                        index++;
                    }
                }
                finally
                {
                    panel.ResumeLayout();
                }
            }
        }
    }
}
