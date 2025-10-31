using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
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

        private const int MinCardWidth = 420;
        private const int ColumnSpacing = 16;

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
            flowLayoutHouses.Padding = new Padding(16);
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

            IEnumerable<House> view = houses;
            if (selectedHouse != null)
            {
                view = view.Where(h => h.Id == selectedHouse.Id);
            }

            List<House> houseCards = view.ToList();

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
                Width = MinCardWidth,
                BorderRadius = 14,
                FillColor = Color.White,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(229, 231, 235),
                Margin = new Padding(0, 0, ColumnSpacing, ColumnSpacing),
                Tag = house,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            card.ShadowDecoration.Enabled = true;
            card.ShadowDecoration.Depth = 4;

            card.MouseEnter += (_, __) => card.FillColor = Color.FromArgb(250, 250, 255);
            card.MouseLeave += (_, __) => card.FillColor = Color.White;

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(20, 18, 20, 18),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            FlowLayoutPanel actionColumn = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 24, 0)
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

            TableLayoutPanel infoLayout = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 3,
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0)
            };
            infoLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            infoLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            infoLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label lblName = new Label
            {
                Text = string.IsNullOrWhiteSpace(house.Name) ? "(Chưa đặt tên)" : house.Name,
                Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 55),
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6)
            };

            Label lblAddress = new Label
            {
                Text = string.IsNullOrWhiteSpace(house.Address) ? "Chưa cập nhật địa chỉ." : house.Address,
                Font = new Font("Segoe UI", 10.4F, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoEllipsis = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 6)
            };

            string areaPart = house.Area.HasValue ? $"{house.Area:#,##0.##} m2" : "Chưa rõ diện tích";
            string floorPart = house.FloorCount.HasValue ? $"{house.FloorCount} tầng" : "Chưa rõ số tầng";
            string roomPart = house.RoomCount > 0 ? $"Tổng {house.RoomCount} phòng" : "Chưa có phòng";

            Label lblMeta = new Label
            {
                Text = $"{areaPart} | {floorPart} | {roomPart}",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Italic),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoEllipsis = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };

            infoLayout.Controls.Add(lblName, 0, 0);
            infoLayout.Controls.Add(lblAddress, 0, 1);
            infoLayout.Controls.Add(lblMeta, 0, 2);

            layout.Controls.Add(actionColumn, 0, 0);
            layout.Controls.Add(infoLayout, 1, 0);

            card.Controls.Add(layout);

            void AdjustButtonWidths()
            {
                int targetWidth = Math.Max(150, Math.Min(230, card.Width / 4));
                int index = 0;
                foreach (Guna2Button button in actionColumn.Controls.OfType<Guna2Button>())
                {
                    button.Width = targetWidth;
                    button.Margin = index == 0 ? new Padding(0, 0, 0, 10) : new Padding(0, 10, 0, 0);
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
                BorderRadius = 10,
                FillColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 9.5F),
                Height = 36,
                Margin = new Padding(0),
                Cursor = Cursors.Hand
            };
        }

        private static Guna2Button CreateOutlineButton(string text)
        {
            return new Guna2Button
            {
                Text = text,
                BorderRadius = 10,
                FillColor = Color.White,
                BorderColor = Color.FromArgb(209, 213, 219),
                BorderThickness = 1,
                ForeColor = Color.FromArgb(55, 65, 81),
                Font = new Font("Segoe UI Semibold", 9.5F),
                Height = 36,
                Margin = new Padding(0),
                Cursor = Cursors.Hand
            };
        }

        private static Guna2Button CreateSecondaryButton(string text, Color fillColor, Color foreColor)
        {
            return new Guna2Button
            {
                Text = text,
                BorderRadius = 10,
                FillColor = fillColor,
                ForeColor = foreColor,
                Font = new Font("Segoe UI Semibold", 9.5F),
                Height = 36,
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

        private void UpdateCardWidths()
        {
            int availableWidth = flowLayoutHouses.ClientSize.Width - flowLayoutHouses.Padding.Horizontal;

            if (flowLayoutHouses.VerticalScroll.Visible)
            {
                availableWidth -= SystemInformation.VerticalScrollBarWidth;
            }

            availableWidth = Math.Max(availableWidth, MinCardWidth);
            int columns = DetermineColumnCount(availableWidth);
            int spacing = ColumnSpacing * (columns - 1);
            int targetWidth = Math.Max(MinCardWidth, (availableWidth - spacing) / columns);

            flowLayoutHouses.SuspendLayout();
            int index = 0;
            foreach (Control control in flowLayoutHouses.Controls)
            {
                if (control is Guna2Panel panel)
                {
                    if (panel.Width != targetWidth)
                    {
                        panel.Width = targetWidth;
                    }

                    int columnIndex = index % columns;
                    panel.Margin = columnIndex == columns - 1
                        ? new Padding(0, 0, 0, ColumnSpacing)
                        : new Padding(0, 0, ColumnSpacing, ColumnSpacing);

                    index++;
                }
            }
            flowLayoutHouses.ResumeLayout();
            HideHouseScrollBars();
        }

        private int DetermineColumnCount(int availableWidth)
        {
            if (availableWidth >= (MinCardWidth * 2) + ColumnSpacing)
            {
                return 2;
            }

            return 1;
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
