using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Forms
{
    public sealed partial class UcFingerprint : UserControl
    {
        private IContainer components;

        private ComboBox cboRoom;
        private TextBox txtTenant;
        private Button btnRefresh;
        private Button btnSendInvite;
        private Button btnMarkEnrolled;
        private Button btnMarkNotEnrolled;
        private Button btnMarkInvited;
        private DataGridView dgvFingerprint;
        private Label lblCount;
        private Label lblTitle;

        private readonly FingerprintIntegrationSettings settings;
        private readonly FingerprintEnrollmentService enrollmentService;
        private readonly FingerprintInviteService inviteService;
        private readonly BindingSource bindingSource = new BindingSource();

        private IReadOnlyList<FingerprintRoom> cachedRooms = Array.Empty<FingerprintRoom>();
        private bool isLoading;

        public UcFingerprint()
        {
            InitializeComponent();

            settings = new FingerprintIntegrationSettings();
            enrollmentService = new FingerprintEnrollmentService(settings);
            inviteService = new FingerprintInviteService(settings);
            lblTitle.Text = $"Trang Vân Tay - {settings.HouseName}";

            ConfigureGrid();
            _ = LoadRoomsAsync();
            _ = RefreshGridAsync();
        }

        private void ConfigureGrid()
        {
            dgvFingerprint.AutoGenerateColumns = false;
            dgvFingerprint.AllowUserToAddRows = false;
            dgvFingerprint.AllowUserToDeleteRows = false;
            dgvFingerprint.MultiSelect = false;
            dgvFingerprint.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvFingerprint.ReadOnly = true;
            dgvFingerprint.RowHeadersVisible = false;
            dgvFingerprint.DataSource = bindingSource;

            dgvFingerprint.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "RoomCode",
                HeaderText = "Phòng",
                Width = 90
            });

            dgvFingerprint.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "TenantName",
                HeaderText = "Khách thuê",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            });

            dgvFingerprint.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Email",
                HeaderText = "Email",
                Width = 180
            });

            dgvFingerprint.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Phone",
                HeaderText = "Số điện thoại",
                Width = 120
            });

            dgvFingerprint.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "StatusText",
                HeaderText = "Trạng thái",
                Width = 110
            });

            dgvFingerprint.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "LastInviteAt",
                HeaderText = "Gửi gần nhất",
                Width = 130,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy HH:mm" }
            });

            dgvFingerprint.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "LastUpdateAt",
                HeaderText = "Cập nhật",
                Width = 130,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy HH:mm" }
            });

            dgvFingerprint.SelectionChanged += (_, __) => UpdateActionButtons();
        }

        private async Task LoadRoomsAsync()
        {
            try
            {
                SetLoading(true);
                cachedRooms = await Task.Run(() => enrollmentService.GetRooms());

                cboRoom.Items.Clear();
                cboRoom.Items.Add(new RoomFilterItem("(Tất cả phòng)", null));
                foreach (FingerprintRoom room in cachedRooms)
                {
                    cboRoom.Items.Add(new RoomFilterItem(room.RoomCode, room.RoomCode));
                }

                if (cboRoom.Items.Count > 0)
                {
                    cboRoom.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tải danh sách phòng: {ex.Message}",
                    "Fingerprint",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                SetLoading(false);
            }
        }

        private async Task RefreshGridAsync()
        {
            string roomFilter = (cboRoom.SelectedItem as RoomFilterItem)?.RoomCode;
            string tenantFilter = string.IsNullOrWhiteSpace(txtTenant.Text) ? null : txtTenant.Text.Trim();

            try
            {
                SetLoading(true);
                IReadOnlyList<FingerprintEnrollment> rows =
                    await Task.Run(() => enrollmentService.GetEnrollments(roomFilter, tenantFilter));

                bindingSource.DataSource = new BindingList<FingerprintEnrollment>(new List<FingerprintEnrollment>(rows));
                lblCount.Text = $"{rows.Count} bản ghi";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tải dữ liệu vân tay: {ex.Message}",
                    "Fingerprint",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                SetLoading(false);
                UpdateActionButtons();
            }
        }

        private async Task SendInviteAsync()
        {
            FingerprintEnrollment selected = GetSelectedEnrollment();
            if (selected == null)
            {
                MessageBox.Show("Vui lòng chọn dòng muốn gửi form.", "Fingerprint", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(selected.Email))
            {
                MessageBox.Show("Không có email để gửi lời mời.", "Fingerprint", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                SetLoading(true);
                int enrollmentId = selected.EnrollmentId > 0
                    ? selected.EnrollmentId
                    : enrollmentService.EnsureEnrollmentRecord(selected.RoomId, selected.TenantId);

                FingerprintInviteRequest payload = new FingerprintInviteRequest
                {
                    House = settings.HouseName,
                    Room = selected.RoomCode,
                    FullName = string.IsNullOrWhiteSpace(selected.TenantName) ? selected.RoomCode : selected.TenantName,
                    Email = selected.Email,
                    Phone = selected.Phone ?? string.Empty,
                    RegistrationCode = GenerateRegistrationCode(selected.RoomCode)
                };

                FingerprintInviteResult result = await inviteService.SendInviteAsync(payload);
                enrollmentService.MarkInviteSent(enrollmentId);
                await RefreshGridAsync();

                MessageBox.Show(
                    $"Đã gửi lời mời, link Prefill:\n{result.PrefillUrl}",
                    "Fingerprint",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể gửi form: {ex.Message}",
                    "Fingerprint",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                SetLoading(false);
            }
        }

        private async Task UpdateStatusAsync(FingerprintStatus status, string successMessage)
        {
            FingerprintEnrollment selected = GetSelectedEnrollment();
            if (selected == null)
            {
                MessageBox.Show("Vui lòng chọn dòng cần cập nhật.", "Fingerprint", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                SetLoading(true);
                int enrollmentId = selected.EnrollmentId > 0
                    ? selected.EnrollmentId
                    : enrollmentService.EnsureEnrollmentRecord(selected.RoomId, selected.TenantId);

                enrollmentService.UpdateStatus(enrollmentId, status);
                await RefreshGridAsync();

                MessageBox.Show(successMessage, "Fingerprint", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể cập nhật trạng thái: {ex.Message}",
                    "Fingerprint",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                SetLoading(false);
            }
        }

        private void SetLoading(bool loading)
        {
            isLoading = loading;
            Cursor = loading ? Cursors.WaitCursor : Cursors.Default;
            SetButtonEnabled(btnRefresh, !loading);

            if (loading)
            {
                SetButtonEnabled(btnSendInvite, false);
                SetButtonEnabled(btnMarkEnrolled, false);
                SetButtonEnabled(btnMarkInvited, false);
                SetButtonEnabled(btnMarkNotEnrolled, false);
            }
            else
            {
                UpdateActionButtons();
            }
        }

        private static void SetButtonEnabled(Button button, bool enabled)
        {
            if (button != null)
            {
                button.Enabled = enabled;
            }
        }

        private void UpdateActionButtons()
        {
            bool hasSelection = GetSelectedEnrollment() != null;
            btnSendInvite.Enabled = hasSelection && !isLoading;
            btnMarkInvited.Enabled = hasSelection && !isLoading;
            btnMarkEnrolled.Enabled = hasSelection && !isLoading;
            btnMarkNotEnrolled.Enabled = hasSelection && !isLoading;
        }

        private FingerprintEnrollment GetSelectedEnrollment()
        {
            return bindingSource.Current as FingerprintEnrollment;
        }

        private static string GenerateRegistrationCode(string roomCode)
        {
            return $"{roomCode}_{DateTime.Now:MMddyyyy}";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components?.Dispose();
                inviteService?.Dispose();
            }

            base.Dispose(disposing);
        }

        #region Event Wiring

        private async void BtnRefresh_Click(object sender, EventArgs e)
        {
            await RefreshGridAsync();
        }

        private async void BtnSendInvite_Click(object sender, EventArgs e)
        {
            await SendInviteAsync();
        }

        private async void BtnMarkEnrolled_Click(object sender, EventArgs e)
        {
            await UpdateStatusAsync(FingerprintStatus.Enrolled, "Đã đánh dấu ĐÃ CÓ VÂN TAY.");
        }

        private async void BtnMarkNotEnrolled_Click(object sender, EventArgs e)
        {
            await UpdateStatusAsync(FingerprintStatus.NotSet, "Đã đánh dấu CHƯA CÓ VÂN TAY.");
        }

        private async void BtnMarkInvited_Click(object sender, EventArgs e)
        {
            await UpdateStatusAsync(FingerprintStatus.Invited, "Đã đánh dấu ĐÃ GỬI LỜI MỜI.");
        }

        private async void TxtTenant_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                await RefreshGridAsync();
            }
        }

        #endregion

        private void InitializeComponent()
        {
            components = new Container();
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(244, 246, 250);
            Padding = new Padding(16);

            lblTitle = new Label
            {
                Text = "Trang Vân Tay - Plumeria",
                Dock = DockStyle.Top,
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                Height = 42,
                TextAlign = ContentAlignment.MiddleLeft
            };

            FlowLayoutPanel filterPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 58,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = false,
                Padding = new Padding(0, 8, 0, 8)
            };

            cboRoom = new ComboBox
            {
                Width = 180,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            txtTenant = new TextBox
            {
                Width = 200
            };
            txtTenant.KeyDown += TxtTenant_KeyDown;

            btnRefresh = new Button
            {
                Text = "Tải lại",
                AutoSize = true,
                BackColor = Color.FromArgb(34, 139, 230),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Padding = new Padding(12, 6, 12, 6)
            };
            btnRefresh.FlatAppearance.BorderSize = 0;
            btnRefresh.Click += BtnRefresh_Click;

            filterPanel.Controls.Add(new Label
            {
                Text = "Phòng:",
                AutoSize = true,
                Margin = new Padding(0, 8, 4, 0)
            });
            filterPanel.Controls.Add(cboRoom);
            filterPanel.Controls.Add(new Label
            {
                Text = "Khách thuê:",
                AutoSize = true,
                Margin = new Padding(20, 8, 4, 0)
            });
            filterPanel.Controls.Add(txtTenant);
            filterPanel.Controls.Add(btnRefresh);

            FlowLayoutPanel actionPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 62,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0, 0, 0, 8)
            };

            btnSendInvite = CreateActionButton("Gửi form");
            btnSendInvite.Click += BtnSendInvite_Click;

            btnMarkInvited = CreateActionButton("Đánh dấu ĐÃ GỬI");
            btnMarkInvited.Click += BtnMarkInvited_Click;

            btnMarkEnrolled = CreateActionButton("Đánh dấu ĐÃ CÓ");
            btnMarkEnrolled.Click += BtnMarkEnrolled_Click;

            btnMarkNotEnrolled = CreateActionButton("Đánh dấu CHƯA CÓ");
            btnMarkNotEnrolled.Click += BtnMarkNotEnrolled_Click;

            actionPanel.Controls.AddRange(new Control[]
            {
                btnSendInvite,
                btnMarkInvited,
                btnMarkEnrolled,
                btnMarkNotEnrolled
            });

            dgvFingerprint = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White
            };

            lblCount = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 24,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.Gray
            };
            lblCount.Text = "0 bản ghi";

            Controls.Add(lblCount);
            Controls.Add(dgvFingerprint);
            Controls.Add(actionPanel);
            Controls.Add(filterPanel);
            Controls.Add(lblTitle);
        }

        private Button CreateActionButton(string text)
        {
            Button btn = new Button
            {
                Text = text,
                AutoSize = true,
                BackColor = Color.FromArgb(52, 211, 153),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(0, 0, 12, 0),
                Padding = new Padding(14, 8, 14, 8)
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private sealed class RoomFilterItem
        {
            public RoomFilterItem(string display, string roomCode)
            {
                Display = display;
                RoomCode = roomCode;
            }

            public string Display { get; }
            public string RoomCode { get; }

            public override string ToString()
            {
                return Display;
            }
        }
    }
}
