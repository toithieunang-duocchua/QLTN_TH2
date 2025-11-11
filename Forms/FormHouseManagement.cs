using System;
using System.Collections.Generic;
using System.Globalization;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Forms
{
    public partial class FormHouseManagement : Form, IHouseAware
    {
        private readonly HouseService houseService = new HouseService();
        private IReadOnlyList<House> houses = Array.Empty<House>();
        private House selectedHouse;

        private const int ColumnSpacing = 24;
        private const int Columns = 2; // Luôn luôn 2 nhà trên 1 hàng - CHIẾM HẾT chiều ngang

        public FormHouseManagement()
        {
            InitializeComponent();
            ConfigureLayout();
            HookEvents();
            HouseSelectionManager.Register(this, this);
        }

        private void ConfigureLayout()
        {
            DoubleBuffered = true;
            EnableDoubleBuffering(flowLayoutHouses);
            EnableDoubleBuffering(panelHouseList);

            flowLayoutHouses.WrapContents = true;
            flowLayoutHouses.AutoScroll = true;
            flowLayoutHouses.AutoScrollMargin = new Size(0, 16);
            flowLayoutHouses.FlowDirection = FlowDirection.LeftToRight;
            flowLayoutHouses.Padding = new Padding(20, 20, 20, 20);
            flowLayoutHouses.Margin = new Padding(0);
            flowLayoutHouses.ControlAdded += (_, __) => HideHouseScrollBars();
            flowLayoutHouses.ControlRemoved += (_, __) => HideHouseScrollBars();
            flowLayoutHouses.SizeChanged += (_, __) => HideHouseScrollBars();
            flowLayoutHouses.HandleCreated += (_, __) => HideHouseScrollBars();

            lblEmptyState.Visible = false;
            lblEmptyState.TextAlign = ContentAlignment.MiddleCenter;
            lblEmptyState.Text = "Chưa có căn nhà nào. Nhấn \"Thêm nhà\" để bắt đầu.";
        }

        private void HookEvents()
        {
            Load += (_, __) => RefreshHouseList();
            btnAddHouse.Click += BtnAddHouse_Click;
            btnExportHouses.Click += BtnExportHouses_Click;
            Resize += (_, __) => UpdateCardWidths();
        }

        private void BtnAddHouse_Click(object sender, EventArgs e)
        {
            using (FormAddHouse form = new FormAddHouse())
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    RefreshHouseList();
                    HouseSelectionManager.NotifyHouseListChanged();
                }
            }
        }

        private void RefreshHouseList()
        {
            try
            {
                houses = houseService.GetAllHouses();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tải danh sách nhà.{Environment.NewLine}Chi tiết: {ex.Message}",
                    "Lỗi dữ liệu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                houses = Array.Empty<House>();
            }

            // Luôn hiển thị TẤT CẢ nhà, không filter theo selectedHouse
            List<House> houseCards = houses.ToList();

            flowLayoutHouses.SuspendLayout();
            flowLayoutHouses.Controls.Clear();

            if (houseCards.Count == 0)
            {
                lblEmptyState.Dock = DockStyle.Fill;
                lblEmptyState.Text = houses.Count == 0
                    ? "Chưa có căn nhà nào. Nhấn \"Thêm nhà\" để bắt đầu."
                    : "Không tìm thấy căn nhà phù hợp với lựa chọn hiện tại.";
                lblEmptyState.Visible = true;
                if (!panelHouseList.Controls.Contains(lblEmptyState))
                {
                    panelHouseList.Controls.Add(lblEmptyState);
                }

                lblEmptyState.BringToFront();
            }
            else
            {
                lblEmptyState.Visible = false;
                foreach (House house in houseCards)
                {
                    flowLayoutHouses.Controls.Add(CreateHouseCard(house));
                }
            }

            flowLayoutHouses.ResumeLayout();
            UpdateCardWidths();
            HideHouseScrollBars();
        }

        private Control CreateHouseCard(House house)
        {
            Guna2Panel card = new Guna2Panel
            {
                Width = 500, // Initial width, sẽ được update bởi UpdateCardWidths
                Height = 155, // Tăng height để hiển thị đủ nội dung
                BorderRadius = 12,
                FillColor = Color.White,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(229, 231, 235),
                Margin = new Padding(0, 0, ColumnSpacing, ColumnSpacing),
                Tag = house,
                AutoSize = false // QUAN TRỌNG: Tắt AutoSize để card scale theo width!
            };
            card.ShadowDecoration.Enabled = true;
            card.ShadowDecoration.Depth = 6;
            card.ShadowDecoration.Shadow = new Padding(0, 2, 4, 4);

            card.MouseEnter += (_, __) =>
            {
                card.FillColor = Color.FromArgb(250, 251, 252);
                card.BorderColor = Color.FromArgb(59, 130, 246);
            };
            card.MouseLeave += (_, __) =>
            {
                card.FillColor = Color.White;
                card.BorderColor = Color.FromArgb(229, 231, 235);
            };

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(20, 18, 20, 18),
                AutoSize = false // Tắt AutoSize
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Thông tin nhà bên trái
            TableLayoutPanel infoLayout = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 3,
                Dock = DockStyle.Fill,
                AutoSize = false,
                Margin = new Padding(0)
            };
            infoLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            infoLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            infoLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label lblName = new Label
            {
                Text = string.IsNullOrWhiteSpace(house.Name) ? "(Chưa đặt tên)" : house.Name,
                Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 55),
                AutoSize = true,
                Dock = DockStyle.Top,
                Margin = new Padding(0, 0, 0, 8)
            };

            Label lblAddress = new Label
            {
                Text = string.IsNullOrWhiteSpace(house.Address) ? "Chưa cập nhật địa chỉ." : house.Address,
                Font = new Font("Segoe UI", 10.2F, FontStyle.Regular),
                ForeColor = Color.FromArgb(107, 114, 128),
                AutoEllipsis = true,
                AutoSize = true,
                Dock = DockStyle.Top,
                Margin = new Padding(0, 0, 0, 8)
            };

            string areaPart = house.Area.HasValue ? $"{house.Area:#,##0.##} m²" : "Chưa rõ diện tích";
            string floorPart = house.FloorCount.HasValue ? $"{house.FloorCount} tầng" : "Chưa rõ số tầng";
            string roomPart = house.RoomCount > 0 ? $"{house.RoomCount} phòng" : "Chưa có phòng";

            Label lblMeta = new Label
            {
                Text = $"{areaPart} - {floorPart} - {roomPart}",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                Dock = DockStyle.Top,
                Margin = new Padding(0)
            };

            infoLayout.Controls.Add(lblName, 0, 0);
            infoLayout.Controls.Add(lblAddress, 0, 1);
            infoLayout.Controls.Add(lblMeta, 0, 2);

            // Các button bên phải
            FlowLayoutPanel actionColumn = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(16, 0, 0, 0),
                Padding = new Padding(0),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            Guna2Button btnRooms = CreatePrimaryButton("Xem phòng");
            btnRooms.Tag = house;
            btnRooms.Click += (_, __) => NavigateToRooms(house);

            Guna2Button btnEdit = CreateOutlineButton("Chỉnh sửa");
            btnEdit.Tag = house;
            btnEdit.Click += (_, __) => OpenEditPopup(house);

            Guna2Button btnDelete = CreateSecondaryButton("Xóa", Color.FromArgb(239, 68, 68), Color.White);
            btnDelete.Tag = house;
            btnDelete.Click += (_, __) => DeleteHouse(house);

            actionColumn.Controls.Add(btnRooms);
            actionColumn.Controls.Add(btnEdit);
            actionColumn.Controls.Add(btnDelete);

            layout.Controls.Add(infoLayout, 0, 0);
            layout.Controls.Add(actionColumn, 1, 0);

            card.Controls.Add(layout);

            void AdjustButtonWidths()
            {
                // Button width tỉ lệ với card width
                int cardWidth = card.Width;
                int targetWidth = Math.Max(120, Math.Min(200, cardWidth / 4));
                
                int index = 0;
                foreach (Guna2Button button in actionColumn.Controls.OfType<Guna2Button>())
                {
                    button.Width = targetWidth;
                    button.Margin = index == 0 ? new Padding(0, 0, 0, 8) : new Padding(0, 8, 0, 0);
                    index++;
                }
            }

            card.SizeChanged += (_, __) => AdjustButtonWidths();
            AdjustButtonWidths();

            return card;
        }

        private static Guna2Button CreatePrimaryButton(string text)
        {
            return new Guna2Button
            {
                Text = text,
                BorderRadius = 8,
                FillColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                Height = 38,
                Margin = new Padding(0),
                Cursor = Cursors.Hand
            };
        }

        private static Guna2Button CreateOutlineButton(string text)
        {
            return new Guna2Button
            {
                Text = text,
                BorderRadius = 8,
                FillColor = Color.White,
                BorderColor = Color.FromArgb(209, 213, 219),
                BorderThickness = 1,
                ForeColor = Color.FromArgb(55, 65, 81),
                Font = new Font("Segoe UI Semibold", 9.5F),
                Height = 38,
                Margin = new Padding(0),
                Cursor = Cursors.Hand
            };
        }

        private static Guna2Button CreateSecondaryButton(string text, Color fillColor, Color foreColor)
        {
            return new Guna2Button
            {
                Text = text,
                BorderRadius = 8,
                FillColor = fillColor,
                ForeColor = foreColor,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                Height = 38,
                Margin = new Padding(0),
                Cursor = Cursors.Hand
            };
        }

        private void OpenEditPopup(House house)
        {
            using (FormEditHousePopup form = new FormEditHousePopup(house))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    RefreshHouseList();
                    HouseSelectionManager.NotifyHouseListChanged();
                }
            }
        }

        private void NavigateToRooms(House house)
        {
            FormMainSystem mainForm = Application.OpenForms.OfType<FormMainSystem>().FirstOrDefault();
            if (mainForm == null)
            {
                return;
            }

            HouseSelectionManager.SetSelectedHouse(house);

            FormRoom formRoom = new FormRoom(house)
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };

            mainForm.LoadFormIntoMainPanel(formRoom);
        }

        private void DeleteHouse(House house)
        {
            DialogResult confirm = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa nhà \"{house.Name}\"?{Environment.NewLine}Mọi phòng và dữ liệu liên quan sẽ bị xóa theo.",
                "Xác nhận xóa",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            try
            {
                bool deleted = houseService.DeleteHouse(house.Id);
                if (!deleted)
                {
                    MessageBox.Show(
                        "Không tìm thấy căn nhà để xóa.",
                        "Thông báo",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể xóa nhà.{Environment.NewLine}Chi tiết: {ex.Message}",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            RefreshHouseList();
            HouseSelectionManager.NotifyHouseListChanged();
        }

        private void BtnExportHouses_Click(object sender, EventArgs e)
        {
            if (houses.Count == 0)
            {
                MessageBox.Show("Không có nhà nào để xuất.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV files (*.csv)|*.csv";
                sfd.FileName = $"DanhSachNha_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                sfd.Title = "Xuất danh sách nhà & phòng";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        ExportSummary summary = ExportHousesToCsv(sfd.FileName);
                        MessageBox.Show(
                            $"Đã xuất {summary.HouseCount} nhà / {summary.RoomCount} phòng ({summary.RowCount} dòng) thành công!",
                            "Thành công",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            $"Lỗi khi xuất file: {ex.Message}",
                            "Lỗi",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
            }
        }

        private ExportSummary ExportHousesToCsv(string filePath)
        {
            IReadOnlyList<HouseRoomExportRow> exportRows = houseService.GetHouseRoomExportRows();
            if (exportRows.Count == 0)
            {
                throw new InvalidOperationException("Chưa có dữ liệu nhà/phòng trong hệ thống.");
            }

            HashSet<int> houseIds = new HashSet<int>();
            int roomCount = 0;

            using (FileStream stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                writer.WriteLine("Ma nha,Ten nha,Dia chi,Dien tich nha (m2),So tang,Tong so phong,Ma phong,Tang phong,Dien tich phong (m2),Gia thue (VND),Trang thai phong");

                foreach (HouseRoomExportRow row in exportRows)
                {
                    houseIds.Add(row.HouseId);
                    if (!string.IsNullOrWhiteSpace(row.RoomCode))
                    {
                        roomCount++;
                    }

                    string[] values =
                    {
                        EscapeCsv(row.HouseCode),
                        EscapeCsv(string.IsNullOrWhiteSpace(row.HouseName) ? "(Chưa đặt tên)" : row.HouseName),
                        EscapeCsv(row.Address ?? string.Empty),
                        EscapeCsv(FormatNumber(row.HouseArea)),
                        EscapeCsv(row.FloorCount?.ToString(CultureInfo.InvariantCulture) ?? string.Empty),
                        EscapeCsv(row.TotalRooms.ToString(CultureInfo.InvariantCulture)),
                        EscapeCsv(row.RoomCode),
                        EscapeCsv(row.RoomFloor?.ToString(CultureInfo.InvariantCulture) ?? string.Empty),
                        EscapeCsv(FormatNumber(row.RoomArea)),
                        EscapeCsv(FormatCurrency(row.RoomRent)),
                        EscapeCsv(FormatRoomStatus(row.RoomStatus))
                    };

                    writer.WriteLine(string.Join(",", values));
                }
            }

            return new ExportSummary
            {
                RowCount = exportRows.Count,
                HouseCount = houseIds.Count,
                RoomCount = roomCount
            };
        }

        private static string EscapeCsv(string value)
        {
            value ??= string.Empty;
            string sanitized = value.Replace("\"", "\"\"");
            return $"\"{sanitized}\"";
        }

        private static string FormatNumber(decimal? value)
        {
            return value.HasValue ? value.Value.ToString("0.##", CultureInfo.InvariantCulture) : string.Empty;
        }

        private static string FormatCurrency(decimal? value)
        {
            return value.HasValue ? value.Value.ToString("N0", CultureInfo.InvariantCulture) : string.Empty;
        }

        private static string FormatRoomStatus(string databaseStatus)
        {
            if (string.IsNullOrWhiteSpace(databaseStatus))
            {
                return "Chưa cập nhật";
            }

            string normalized = databaseStatus.Trim();
            if (normalized.IndexOf("dang", StringComparison.OrdinalIgnoreCase) >= 0 &&
                normalized.IndexOf("thue", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Dang thue";
            }

            if (normalized.IndexOf("du", StringComparison.OrdinalIgnoreCase) >= 0 &&
                normalized.IndexOf("kien", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Du kien";
            }

            if (normalized.IndexOf("sua", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Dang sua";
            }

            if (normalized.IndexOf("bao", StringComparison.OrdinalIgnoreCase) >= 0 ||
                normalized.IndexOf("tri", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Bao tri";
            }

            if (normalized.IndexOf("trong", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Trong";
            }

            return normalized;
        }

        private sealed class ExportSummary
        {
            public int RowCount { get; set; }
            public int HouseCount { get; set; }
            public int RoomCount { get; set; }
        }
        private void UpdateCardWidths()
        {
            if (flowLayoutHouses.Controls.Count == 0)
            {
                return;
            }

            // Láº¥y chiá»u rá»™ng THá»°C Táº¾ cá»§a container
            int containerWidth = flowLayoutHouses.ClientSize.Width;
            int paddingTotal = flowLayoutHouses.Padding.Horizontal;
            int availableWidth = containerWidth - paddingTotal;

            // CÔNG THỨC ĐƠN GIẢN: Chia đều cho 2 cards
            // 2 cards chiếm HẾT chiều ngang
            // targetWidth = (availableWidth - spacing giữa 2 cards) / 2
            int targetWidth = (availableWidth - ColumnSpacing) / Columns;

            // DEBUG
            System.Diagnostics.Debug.WriteLine($"Container: {containerWidth}px, Available: {availableWidth}px, CardWidth: {targetWidth}px");

            flowLayoutHouses.SuspendLayout();
            
            int index = 0;
            foreach (Control control in flowLayoutHouses.Controls)
            {
                if (control is Guna2Panel panel)
                {
                    // Luôn dùng targetWidth - KHÔNG giới hạn
                    panel.Width = targetWidth;

                    // Margin: Card trái có margin phải, card phải không có
                    int columnIndex = index % Columns;
                    panel.Margin = (columnIndex == 0)
                        ? new Padding(0, 0, ColumnSpacing, ColumnSpacing)
                        : new Padding(0, 0, 0, ColumnSpacing);

                    index++;
                }
            }
            
            flowLayoutHouses.ResumeLayout();
            HideHouseScrollBars();
        }


        private void HideHouseScrollBars()
        {
            if (!flowLayoutHouses.IsHandleCreated)
            {
                return;
            }

            ShowScrollBar(flowLayoutHouses.Handle, SB_HORZ, false);
            ShowScrollBar(flowLayoutHouses.Handle, SB_VERT, false);
        }

        private const int SB_HORZ = 0;
        private const int SB_VERT = 1;

        [DllImport("user32.dll")]
        private static extern bool ShowScrollBar(IntPtr hWnd, int wBar, bool bShow);

        private static void EnableDoubleBuffering(Control control)
        {
            if (control == null || SystemInformation.TerminalServerSession)
            {
                return;
            }

            System.Reflection.PropertyInfo property = control.GetType()
                .GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            property?.SetValue(control, true, null);
        }

        public bool WantsHouseListNotifications => true;

        public void OnHouseChanged(House selectedHouse)
        {
            this.selectedHouse = selectedHouse;
            RefreshHouseList();
        }

        public void OnHouseListChanged()
        {
            RefreshHouseList();
        }
    }
}

