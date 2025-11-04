using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Controls
{
    /// <summary>
    /// Header hiển thị ngữ cảnh căn nhà đang theo dõi và cho phép chuyển nhà nhanh.
    /// </summary>
    public sealed class HouseContextHeader : UserControl
    {
        private readonly HouseService houseService = new HouseService();
        private readonly RoomService roomService = new RoomService();

        private readonly TableLayoutPanel layoutRoot;
        private readonly TableLayoutPanel topLayout;
        private readonly FlowLayoutPanel titleFlow;
        private readonly FlowLayoutPanel selectionPanel;
        private readonly Label lblTitle;
        private readonly Label lblHouseName;
        private readonly Label lblAddress;
        private readonly Label lblMeta;
        private readonly Label lblSelectorCaption;
        private readonly ComboBox cboHouse;

        private readonly List<HouseOption> options = new List<HouseOption>();
        private bool suppressEvents;

        public bool AllowAllOption { get; set; } = true;
        public bool ShowRoomStatistics { get; set; } = true;

        public HouseContextHeader()
        {
            DoubleBuffered = true;
            Dock = DockStyle.Top;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(24, 18, 24, 18);
            BackColor = Color.White;

            layoutRoot = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 3
            };
            layoutRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layoutRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layoutRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layoutRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            topLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Margin = new Padding(0, 0, 0, 12)
            };
            topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            topLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            titleFlow = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };

            lblTitle = new Label
            {
                Text = "Đang xem",
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(55, 65, 81),
                Margin = new Padding(0, 0, 12, 0)
            };

            lblHouseName = new Label
            {
                Text = "Tất cả",
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(59, 130, 246),
                Margin = new Padding(0)
            };

            titleFlow.Controls.Add(lblTitle);
            titleFlow.Controls.Add(lblHouseName);

            lblAddress = new Label
            {
                Text = "Đang tải dữ liệu nhà...",
                AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Regular),
                ForeColor = Color.FromArgb(107, 114, 128),
                Margin = new Padding(0, 0, 0, 4)
            };

            lblMeta = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9, FontStyle.Italic),
                ForeColor = Color.FromArgb(100, 116, 139),
                Margin = new Padding(0),
                Visible = false
            };

            lblSelectorCaption = new Label
            {
                Text = "Chọn nhà",
                AutoSize = true,
                Font = new Font("Segoe UI", 9, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 116, 139),
                Margin = new Padding(0, 0, 0, 6)
            };

            cboHouse = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 11F, FontStyle.Regular),
                Width = 260,
                Margin = new Padding(0)
            };
            cboHouse.SelectedIndexChanged += CboHouseOnSelectedIndexChanged;

            selectionPanel = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Margin = new Padding(24, 0, 0, 0)
            };
            selectionPanel.Controls.Add(lblSelectorCaption);
            selectionPanel.Controls.Add(cboHouse);

            topLayout.Controls.Add(titleFlow, 0, 0);
            topLayout.Controls.Add(selectionPanel, 1, 0);

            layoutRoot.Controls.Add(topLayout, 0, 0);
            layoutRoot.Controls.Add(lblAddress, 0, 1);
            layoutRoot.Controls.Add(lblMeta, 0, 2);

            Controls.Add(layoutRoot);

            Resize += (_, __) => UpdateResponsiveLayout();
            Load += (_, __) => LoadHouseOptions();
            HouseSelectionManager.HouseChanged += HandleExternalSelection;
            HouseSelectionManager.HousesChanged += HandleHouseListChanged;

            UpdateResponsiveLayout();
        }

        private void UpdateResponsiveLayout()
        {
            bool isCompact = Width < 720;

            topLayout.SuspendLayout();
            selectionPanel.SuspendLayout();

            if (isCompact)
            {
                topLayout.ColumnStyles.Clear();
                topLayout.ColumnCount = 1;
                topLayout.RowStyles.Clear();
                topLayout.RowCount = 2;
                topLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                topLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

                topLayout.SetColumn(titleFlow, 0);
                topLayout.SetRow(titleFlow, 0);
                topLayout.SetColumn(selectionPanel, 0);
                topLayout.SetRow(selectionPanel, 1);

                selectionPanel.Margin = new Padding(0, 12, 0, 0);

                int comboWidth = Math.Max(220, Width - Padding.Horizontal - 60);
                cboHouse.Width = comboWidth;
            }
            else
            {
                topLayout.ColumnStyles.Clear();
                topLayout.ColumnCount = 2;
                topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                topLayout.RowStyles.Clear();
                topLayout.RowCount = 1;
                topLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

                topLayout.SetColumn(titleFlow, 0);
                topLayout.SetRow(titleFlow, 0);
                topLayout.SetColumn(selectionPanel, 1);
                topLayout.SetRow(selectionPanel, 0);

                selectionPanel.Margin = new Padding(24, 0, 0, 0);
                cboHouse.Width = 260;
            }

            selectionPanel.ResumeLayout();
            topLayout.ResumeLayout();
        }

        private void LoadHouseOptions()
        {
            suppressEvents = true;
            options.Clear();

            if (AllowAllOption)
            {
                options.Add(HouseOption.All);
            }

            try
            {
                IReadOnlyList<House> houses = houseService.GetAllHouses();
                foreach (House house in houses)
                {
                    string displayName = string.IsNullOrWhiteSpace(house.Name) ? "(Chưa đặt tên)" : house.Name;
                    options.Add(new HouseOption(house, displayName));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tải danh sách nhà.{Environment.NewLine}Chi tiết: {ex.Message}",
                    "Lỗi dữ liệu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            cboHouse.DataSource = null;
            cboHouse.Items.Clear();
            cboHouse.DisplayMember = nameof(HouseOption.DisplayText);
            cboHouse.ValueMember = nameof(HouseOption.House);
            cboHouse.DataSource = options.ToList();

            int defaultIndex = AllowAllOption ? 0 : (options.Count > 0 ? 0 : -1);

            House current = HouseSelectionManager.CurrentHouse;
            if (current != null)
            {
                int index = options.FindIndex(o => o.House?.Id == current.Id);
                if (index >= 0)
                {
                    defaultIndex = index;
                }
            }

            if (defaultIndex >= 0 && defaultIndex < cboHouse.Items.Count)
            {
                cboHouse.SelectedIndex = defaultIndex;
            }

            UpdateHeader(GetSelectedHouse());
            suppressEvents = false;
        }

        private void CboHouseOnSelectedIndexChanged(object sender, EventArgs e)
        {
            if (suppressEvents)
            {
                return;
            }

            House house = GetSelectedHouse();
            UpdateHeader(house);
            HouseSelectionManager.SetSelectedHouse(house);
        }

        private void UpdateHeader(House house)
        {
            if (house == null)
            {
                lblHouseName.Text = "Tất cả";
                lblAddress.Text = options.Count <= 1
                    ? "Chưa có dữ liệu nhà. Nhấn \"Thêm nhà\" để bắt đầu quản lý."
                    : "Đang hiển thị dữ liệu của tất cả nhà.";
                lblMeta.Visible = false;
            }
            else
            {
                lblHouseName.Text = string.IsNullOrWhiteSpace(house.Name) ? "(Chưa đặt tên)" : house.Name;
                lblAddress.Text = string.IsNullOrWhiteSpace(house.Address)
                    ? "Chưa cập nhật địa chỉ."
                    : house.Address;

                if (ShowRoomStatistics)
                {
                    int roomCount = house.RoomCount;
                    if (roomCount <= 0)
                    {
                        try
                        {
                            roomCount = roomService.GetRoomsByHouse(house.Id).Count;
                        }
                        catch
                        {
                            roomCount = 0;
                        }
                    }

                    lblMeta.Visible = true;
                    lblMeta.Text = roomCount > 0
                        ? $"Tổng số phòng: {roomCount}"
                        : "Chưa có phòng nào.";
                }
                else
                {
                    lblMeta.Visible = false;
                }
            }

            lblAddress.Margin = lblMeta.Visible ? new Padding(0, 0, 0, 4) : new Padding(0);
            UpdateResponsiveLayout();
        }

        private House GetSelectedHouse()
        {
            if (cboHouse.SelectedItem is HouseOption option)
            {
                return option.House;
            }

            return null;
        }

        private void HandleExternalSelection(House house)
        {
            if (suppressEvents)
            {
                return;
            }

            suppressEvents = true;

            int index = options.FindIndex(o => o.House?.Id == house?.Id);
            if (index < 0)
            {
                index = AllowAllOption ? 0 : -1;
            }

            if (index >= 0 && index < cboHouse.Items.Count)
            {
                cboHouse.SelectedIndex = index;
            }

            UpdateHeader(house);
            suppressEvents = false;
        }

        private void HandleHouseListChanged()
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(new Action(LoadHouseOptions));
            }
            else
            {
                LoadHouseOptions();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                HouseSelectionManager.HouseChanged -= HandleExternalSelection;
                HouseSelectionManager.HousesChanged -= HandleHouseListChanged;
            }

            base.Dispose(disposing);
        }

        private sealed class HouseOption
        {
            public static readonly HouseOption All = new HouseOption(null, "Tất cả");

            public HouseOption(House house, string displayText)
            {
                House = house;
                DisplayText = displayText;
            }

            public House House { get; }
            public string DisplayText { get; }

            public override string ToString() => DisplayText;
        }
    }
}
