using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using QLTN.Services;

namespace QLTN.Forms
{
    /// <summary>
    /// Quick dialog to create a maintenance request from the dashboard.
    /// </summary>
    public sealed class FormCreateMaintenanceRequest : ThemedForm
    {
        private readonly MaintenanceRequestService service = new MaintenanceRequestService();
        private ComboBox cboRoom;
        private TextBox txtRequester;
        private TextBox txtCategory;
        private ComboBox cboPriority;
        private TextBox txtDescription;
        private DateTimePicker dtpRequestDate;
        private NumericUpDown nudCost;
        private TextBox txtNotes;
        private Button btnSave;
        private Button btnCancel;

        public int CreatedRequestId { get; private set; }

        public FormCreateMaintenanceRequest()
        {
            InitializeComponent();
            BuildLayout();
            LoadRoomOptions();
        }

        private void InitializeComponent()
        {
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(640, 520);
            Text = "Tạo yêu cầu bảo trì";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
        }

        private void BuildLayout()
        {
            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(28, 24, 28, 20)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(layout);

            TableLayoutPanel form = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 6,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 0, 0, 16)
            };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layout.Controls.Add(form, 0, 0);

            cboRoom = CreateCombo();
            txtRequester = CreateTextBox();
            txtCategory = CreateTextBox();
            cboPriority = CreateCombo();
            cboPriority.Items.AddRange(new[] { "Khẩn cấp", "Cao", "Trung bình", "Thấp" });
            cboPriority.SelectedIndex = 2;
            txtDescription = CreateTextBox(multiline: true);
            dtpRequestDate = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd/MM/yyyy",
                Dock = DockStyle.Fill
            };
            nudCost = new NumericUpDown
            {
                Dock = DockStyle.Fill,
                Maximum = 1000000000,
                DecimalPlaces = 0,
                ThousandsSeparator = true
            };
            txtNotes = CreateTextBox(multiline: true);

            AddField(form, "Phòng", cboRoom, 0, 0);
            AddField(form, "Người yêu cầu", txtRequester, 0, 1);
            AddField(form, "Loại yêu cầu", txtCategory, 1, 1);
            AddField(form, "Mức ưu tiên", cboPriority, 1, 0);
            AddField(form, "Ngày yêu cầu", dtpRequestDate, 0, 2);
            AddField(form, "Chi phí dự kiến (đ)", nudCost, 1, 2);
            AddField(form, "Mô tả chi tiết", txtDescription, 0, 3, colspan: 2, height: 120);
            AddField(form, "Ghi chú", txtNotes, 0, 4, colspan: 2, height: 90);

            FlowLayoutPanel actions = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Fill,
                AutoSize = true
            };
            layout.Controls.Add(actions, 0, 1);

            btnSave = new Button
            {
                Text = "Lưu",
                Width = 120,
                Height = 38,
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.None
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += (_, __) => SaveRequest();
            actions.Controls.Add(btnSave);

            btnCancel = new Button
            {
                Text = "Hủy",
                Width = 120,
                Height = 38,
                Margin = new Padding(0, 0, 12, 0),
                DialogResult = DialogResult.Cancel
            };
            actions.Controls.Add(btnCancel);

            AcceptButton = btnSave;
            CancelButton = btnCancel;
        }

        private static TextBox CreateTextBox(bool multiline = false)
        {
            return new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = multiline,
                Height = multiline ? 100 : 30,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private static ComboBox CreateCombo()
        {
            return new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
        }

        private void AddField(TableLayoutPanel layout, string labelText, Control control, int column, int row, int colspan = 1, int height = 0)
        {
            Label label = new Label
            {
                Text = labelText,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(55, 65, 81),
                AutoSize = true,
                Padding = new Padding(0, 8, 0, 4)
            };

            int targetRow = row * 2;
            if (layout.RowCount <= targetRow + 1)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }

            layout.Controls.Add(label, column, targetRow);
            layout.SetColumnSpan(label, colspan);

            if (height > 0)
            {
                control.Height = height;
            }

            layout.Controls.Add(control, column, targetRow + 1);
            layout.SetColumnSpan(control, colspan);
            layout.RowStyles[targetRow + 1] = new RowStyle(SizeType.AutoSize);
        }

        private void LoadRoomOptions()
        {
            IReadOnlyList<MaintenanceRequestService.RoomOption> rooms = service.GetRoomOptions();
            cboRoom.Items.Clear();
            foreach (MaintenanceRequestService.RoomOption room in rooms)
            {
                cboRoom.Items.Add(room);
            }

            if (cboRoom.Items.Count > 0)
            {
                cboRoom.SelectedIndex = 0;
            }
        }

        private void SaveRequest()
        {
            if (cboRoom.SelectedItem is not MaintenanceRequestService.RoomOption room)
            {
                MessageBox.Show("Vui lòng chọn phòng.", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtRequester.Text))
            {
                MessageBox.Show("Vui lòng nhập người yêu cầu.", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtRequester.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtDescription.Text))
            {
                MessageBox.Show("Vui lòng mô tả sự cố.", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtDescription.Focus();
                return;
            }

            MaintenanceRequestService.MaintenanceRequestCreateModel model = new MaintenanceRequestService.MaintenanceRequestCreateModel
            {
                RoomId = room.Id,
                Requester = txtRequester.Text.Trim(),
                Category = txtCategory.Text.Trim(),
                Description = txtDescription.Text.Trim(),
                Priority = cboPriority.SelectedItem?.ToString() ?? "Trung bình",
                RequestDate = dtpRequestDate.Value.Date,
                Cost = nudCost.Value > 0 ? nudCost.Value : null,
                Notes = txtNotes.Text.Trim()
            };

            try
            {
                CreatedRequestId = service.CreateRequest(model);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể tạo yêu cầu.\nChi tiết: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
