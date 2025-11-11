using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Forms
{
    public partial class FormRoom : Form
    {
        private readonly House house;
        private readonly RoomService roomService = new RoomService();
        private readonly BindingSource roomBindingSource = new BindingSource();
        private List<Room> rooms = new List<Room>();

        public FormRoom(House house)
        {
            this.house = house ?? throw new ArgumentNullException(nameof(house));
            InitializeComponent();
            ConfigureLayout();
            HookEvents();
            LoadRoomData();
        }

        private void ConfigureLayout()
        {
            lblHouseName.Text = house.Name;
            lblHouseAddress.Text = house.Address;

            // Styling DataGridView
            dataGridViewRooms.EnableHeadersVisualStyles = false;
            dataGridViewRooms.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 251);
            dataGridViewRooms.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(75, 85, 99);
            dataGridViewRooms.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            dataGridViewRooms.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dataGridViewRooms.ColumnHeadersDefaultCellStyle.Padding = new Padding(8);
            
            dataGridViewRooms.DefaultCellStyle.BackColor = Color.White;
            dataGridViewRooms.DefaultCellStyle.ForeColor = Color.FromArgb(31, 41, 55);
            dataGridViewRooms.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            dataGridViewRooms.DefaultCellStyle.SelectionBackColor = Color.FromArgb(239, 246, 255);
            dataGridViewRooms.DefaultCellStyle.SelectionForeColor = Color.FromArgb(37, 99, 235);
            dataGridViewRooms.DefaultCellStyle.Padding = new Padding(8);
            
            dataGridViewRooms.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 251);

            dataGridViewRooms.AutoGenerateColumns = false;
            dataGridViewRooms.Columns.Clear();
            dataGridViewRooms.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            dataGridViewRooms.AllowUserToResizeColumns = false;
            dataGridViewRooms.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;

            // Tính toán width để giãn đều các cột
            int totalWidth = dataGridViewRooms.Width - SystemInformation.VerticalScrollBarWidth - 2;
            int colCodeWidth = (int)(totalWidth * 0.18); // 18%
            int colFloorWidth = (int)(totalWidth * 0.12); // 12%
            int colAreaWidth = (int)(totalWidth * 0.15); // 15%
            int colRentWidth = (int)(totalWidth * 0.20); // 20%
            int colStatusWidth = (int)(totalWidth * 0.18); // 18%
            int colActionWidth = totalWidth - colCodeWidth - colFloorWidth - colAreaWidth - colRentWidth - colStatusWidth; // Phần còn lại

            dataGridViewRooms.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colCode",
                HeaderText = "Mã phòng",
                DataPropertyName = nameof(Room.Code),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = 18F,
                MinimumWidth = 120,
                Resizable = DataGridViewTriState.False
            });

            dataGridViewRooms.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colFloor",
                HeaderText = "Tầng",
                DataPropertyName = nameof(Room.Floor),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = 12F,
                MinimumWidth = 80,
                Resizable = DataGridViewTriState.False,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            });

            dataGridViewRooms.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colArea",
                HeaderText = "Diện tích (m²)",
                DataPropertyName = nameof(Room.Area),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = 15F,
                MinimumWidth = 120,
                Resizable = DataGridViewTriState.False,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "0.##" }
            });

            dataGridViewRooms.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colRent",
                HeaderText = "Giá thuê (VNĐ)",
                DataPropertyName = nameof(Room.RentPrice),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = 20F,
                MinimumWidth = 150,
                Resizable = DataGridViewTriState.False,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Format = "N0",
                    Alignment = DataGridViewContentAlignment.MiddleRight
                }
            });

            dataGridViewRooms.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colStatus",
                HeaderText = "Trạng thái",
                DataPropertyName = nameof(Room.Status),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = 18F,
                MinimumWidth = 120,
                Resizable = DataGridViewTriState.False
            });

            DataGridViewButtonColumn actionColumn = new DataGridViewButtonColumn
            {
                Name = "colAction",
                HeaderText = "Thao tác",
                Text = "Xem chi tiết",
                UseColumnTextForButtonValue = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = 17F,
                MinimumWidth = 120,
                Resizable = DataGridViewTriState.False
            };
            dataGridViewRooms.Columns.Add(actionColumn);

            dataGridViewRooms.DataSource = roomBindingSource;
        }

        private void HookEvents()
        {
            btnAddRoom.Click += BtnAddRoom_Click;
            btnBack.Click += BtnBack_Click;
            dataGridViewRooms.CellFormatting += DataGridViewRooms_CellFormatting;
        }

        private void LoadRoomData()
        {
            try
            {
                rooms = new List<Room>(roomService.GetRoomsByHouse(house.Id));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể tải danh sách phòng.{Environment.NewLine}Chi tiết: {ex.Message}",
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            roomBindingSource.DataSource = rooms;
            roomBindingSource.ResetBindings(false);
        }

        private void DataGridViewRooms_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dataGridViewRooms.Columns[e.ColumnIndex].Name != "colStatus")
            {
                return;
            }

            if (e.Value is RoomStatus status)
            {
                switch (status)
                {
                    case RoomStatus.Occupied:
                        e.Value = "Đang thuê";
                        e.CellStyle.ForeColor = Color.FromArgb(231, 76, 60);
                        break;
                    case RoomStatus.Reserved:
                        e.Value = "Dự kiến";
                        e.CellStyle.ForeColor = Color.FromArgb(243, 156, 18);
                        break;
                    case RoomStatus.UnderRepair:
                        e.Value = "Đang sửa";
                        e.CellStyle.ForeColor = Color.FromArgb(155, 89, 182);
                        break;
                    case RoomStatus.Maintenance:
                        e.Value = "Bảo trì";
                        e.CellStyle.ForeColor = Color.FromArgb(230, 126, 34);
                        break;
                    default:
                        e.Value = "Trống";
                        e.CellStyle.ForeColor = Color.FromArgb(46, 204, 113);
                        break;
                }
            }
        }

        private void BtnAddRoom_Click(object sender, EventArgs e)
        {
            using (FormAddRoom addRoom = new FormAddRoom(house))
            {
                if (addRoom.ShowDialog(this) == DialogResult.OK)
                {
                    LoadRoomData();
                }
            }
        }

        private void BtnBack_Click(object sender, EventArgs e)
        {
            FormMainSystem mainForm = Application.OpenForms.OfType<FormMainSystem>().FirstOrDefault();
            if (mainForm == null)
            {
                return;
            }

            FormHouseManagement formHouseManagement = new FormHouseManagement
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };

            mainForm.LoadFormIntoMainPanel(formHouseManagement);
        }

        private void BtnExportRooms_Click(object sender, EventArgs e)
        {
            if (rooms.Count == 0)
            {
                MessageBox.Show("Không có phòng nào để xuất.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                string houseName = string.IsNullOrWhiteSpace(house.Name) ? "Nha" : house.Name;
                sfd.Filter = "Tệp CSV (*.csv)|*.csv|Tệp Excel (*.xlsx)|*.xlsx";
                sfd.FileName = $"Phong_{houseName}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                sfd.Title = $"Xuất danh sách phòng của {houseName}";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        ExportRoomsToCSV(sfd.FileName);
                        MessageBox.Show($"Đã xuất {rooms.Count} phòng của {houseName} thành công!",
                            "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Lỗi khi xuất file: {ex.Message}",
                            "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ExportRoomsToCSV(string filePath)
        {
            StringBuilder csv = new StringBuilder();
            csv.AppendLine($"Danh sách phòng - {house.Name}");
            csv.AppendLine($"Địa chỉ: {house.Address}");
            csv.AppendLine();
            csv.AppendLine("Mã phòng,Tầng,Diện tích (m²),Giá thuê (VNĐ),Trạng thái");

            foreach (var room in rooms)
            {
                string status;
                switch (room.Status)
                {
                    case RoomStatus.Occupied:
                        status = "Đang thuê";
                        break;
                    case RoomStatus.Reserved:
                        status = "Dự kiến";
                        break;
                    case RoomStatus.UnderRepair:
                        status = "Đang sửa";
                        break;
                    case RoomStatus.Maintenance:
                        status = "Bảo trì";
                        break;
                    default:
                        status = "Trống";
                        break;
                }

                csv.AppendLine($"\"{room.Code}\",\"{room.Floor}\"," +
                    $"\"{room.Area:0.##}\",\"{room.RentPrice:N0}\",\"{status}\"");
            }

            File.WriteAllText(filePath, csv.ToString(), Encoding.UTF8);
        }

        private void DataGridViewRooms_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dataGridViewRooms.Columns[e.ColumnIndex].Name != "colAction")
            {
                return;
            }

            Room room = roomBindingSource[e.RowIndex] as Room;
            if (room == null)
            {
                return;
            }

            using (FormInfRoom roomDetail = new FormInfRoom(room))
            {
                if (roomDetail.ShowDialog(this) == DialogResult.OK)
                {
                    LoadRoomData();
                }
            }
        }
    }
}
