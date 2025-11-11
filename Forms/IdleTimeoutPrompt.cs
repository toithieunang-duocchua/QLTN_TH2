using System;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace QLTN.Forms
{
    /// <summary>
    /// Hộp thoại hiển thị khi người dùng không hoạt động để hỏi tiếp tục hay đăng xuất.
    /// </summary>
    internal sealed class IdleTimeoutPrompt : Form
    {
        private readonly Label lblTitle;
        private readonly Label lblMessage;
        private readonly Guna2Button btnContinue;
        private readonly Guna2Button btnLogout;

        public IdleTimeoutPrompt()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ControlBox = false;
            BackColor = Color.FromArgb(248, 250, 252);
            Font = new Font("Segoe UI", 9F);
            Size = new Size(480, 240);
            MinimumSize = new Size(440, 220);
            Padding = new Padding(18);
            KeyPreview = true;
            Text = "Phiên làm việc tạm dừng";

            Panel container = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(28, 22, 28, 22)
            };
            Controls.Add(container);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                BackColor = Color.White,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // status
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // title
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // message
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // hint
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // buttons
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // separator
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            container.Controls.Add(layout);
            layout.BringToFront();

            Guna2ControlBox closeControl = new Guna2ControlBox
            {
                FillColor = Color.FromArgb(241, 245, 249),
                IconColor = Color.FromArgb(71, 85, 105),
                BorderRadius = 8,
                HoverState = { FillColor = Color.FromArgb(248, 113, 113), IconColor = Color.White },
                Size = new Size(36, 28),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            closeControl.Click += (_, __) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            container.Controls.Add(closeControl);
            closeControl.BringToFront();

            void PositionClose()
            {
                closeControl.Location = new Point(container.Width - closeControl.Width - 6, 6);
            }
            container.Resize += (_, __) => PositionClose();
            PositionClose();

            Label lblStatus = new Label
            {
                Text = "Phiên làm việc tạm dừng",
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235),
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 10)
            };

            lblTitle = new Label
            {
                Text = "Bạn vẫn đang xử lý chứ?",
                Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold),
                ForeColor = Color.FromArgb(29, 36, 56),
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 8)
            };

            lblMessage = new Label
            {
                Text = "Hệ thống chưa phát hiện thao tác nào trong 1 phút gần đây. Chọn Tiếp tục phiên để tiếp tục công việc, hoặc Đóng phiên để trở về màn hình đăng nhập.",
                Font = new Font("Segoe UI", 10.4F),
                ForeColor = Color.FromArgb(75, 85, 99),
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6)
            };

            Label lblHint = new Label
            {
                Text = "Nếu không phản hồi trong 30 giây tới, bạn sẽ được đăng xuất tự động.",
                Font = new Font("Segoe UI", 9.2F, FontStyle.Italic),
                ForeColor = Color.FromArgb(120, 130, 150),
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 14)
            };

            FlowLayoutPanel buttonPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = false,
                WrapContents = false,
                Margin = new Padding(0, 12, 0, 10),
                Padding = new Padding(0),
                Dock = DockStyle.Fill,
                Height = 48
            };
            buttonPanel.MinimumSize = new Size(0, 48);

            btnContinue = CreateActionButton("Tiếp tục phiên", primary: true);
            btnContinue.DialogResult = DialogResult.OK;
            btnContinue.Margin = new Padding(12, 0, 0, 0);
            btnContinue.Click += (_, __) => DialogResult = DialogResult.OK;

            btnLogout = CreateActionButton("Đóng phiên", primary: false);
            btnLogout.DialogResult = DialogResult.Cancel;
            btnLogout.Margin = new Padding(0);
            btnLogout.Click += (_, __) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            buttonPanel.Controls.Add(btnLogout);
            buttonPanel.Controls.Add(btnContinue);

            AcceptButton = btnContinue;
            CancelButton = btnLogout;

            Panel separator = new Panel
            {
                Height = 2,
                BackColor = Color.FromArgb(229, 234, 244),
                Margin = new Padding(0, 4, 0, 0),
                MaximumSize = new Size(int.MaxValue, 2),
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top
            };

            layout.Controls.Add(lblStatus, 0, 0);
            layout.Controls.Add(lblTitle, 0, 1);
            layout.Controls.Add(lblMessage, 0, 2);
            layout.Controls.Add(lblHint, 0, 3);
            layout.Controls.Add(buttonPanel, 0, 4);
            layout.Controls.Add(separator, 0, 5);

            void updateWrap(object sender, EventArgs args)
            {
                int maxWidth = layout.ClientSize.Width;
                if (maxWidth <= 0)
                {
                    return;
                }

                int textWidth = Math.Max(200, maxWidth);
                lblMessage.MaximumSize = new Size(textWidth, 0);
                lblHint.MaximumSize = new Size(textWidth, 0);
            }

            layout.SizeChanged += updateWrap;
            updateWrap(this, EventArgs.Empty);
        }

        private static Guna2Button CreateActionButton(string text, bool primary)
        {
            Guna2Button button = new Guna2Button
            {
                Text = text,
                BorderRadius = 10,
                Font = new Font("Segoe UI Semibold", 10.2F, FontStyle.Bold),
                Size = new Size(160, 42),
                MinimumSize = new Size(150, 42),
                Cursor = Cursors.Hand,
                AutoRoundedCorners = false
            };

            if (primary)
            {
                button.FillColor = Color.FromArgb(37, 99, 235);
                button.ForeColor = Color.White;
                button.BorderThickness = 0;
                button.HoverState.FillColor = Color.FromArgb(29, 78, 216);
                button.PressedColor = Color.FromArgb(30, 64, 175);
            }
            else
            {
                button.FillColor = Color.White;
                button.ForeColor = Color.FromArgb(30, 64, 175);
                button.BorderColor = Color.FromArgb(191, 219, 254);
                button.BorderThickness = 1;
                button.HoverState.FillColor = Color.FromArgb(239, 246, 255);
                button.HoverState.BorderColor = Color.FromArgb(147, 197, 253);
                button.PressedColor = Color.FromArgb(219, 234, 254);
            }

            button.DisabledState.FillColor = Color.FromArgb(226, 232, 240);
            button.DisabledState.ForeColor = Color.FromArgb(148, 163, 184);
            button.DisabledState.BorderColor = Color.FromArgb(203, 213, 225);

            return button;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            btnContinue.Select();
        }
    }
}
