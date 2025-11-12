using System;
using System.Collections.Generic;
using System.Globalization;
using System.Drawing;
using System.Drawing.Drawing2D;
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
                MinimumSize = new Size(0, 200),
                BorderRadius = 12,
                FillColor = Color.White,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(229, 231, 235),
                Margin = new Padding(0, 0, ColumnSpacing, ColumnSpacing),
                Tag = house,
                AutoSize = false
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

            // Main layout: 3 cột - [Ảnh | Thông tin | Buttons]
            TableLayoutPanel mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(18, 16, 18, 16),
                AutoSize = false
            };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F)); // Avatar column - giảm xuống
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F)); // Thông tin column - chiếm phần còn lại
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F)); // Buttons column - giảm xuống

            // ========== CỘT 1: AVATAR ==========
            Panel avatarPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 12, 0)
            };
            
            Guna2Panel avatarContainer = new Guna2Panel
            {
                Size = new Size(110, 110),
                Location = new Point(0, 0),
                BorderRadius = 8,
                BorderThickness = 2,
                BorderColor = Color.FromArgb(229, 231, 235),
                FillColor = Color.FromArgb(243, 244, 246),
                Tag = house,
                Cursor = Cursors.Hand
            };
            
            PictureBox avatar = new PictureBox
            {
                Size = new Size(106, 106),
                Location = new Point(2, 2),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                Tag = house,
                Cursor = Cursors.Hand
            };
            
            // Icon mặc định và icon upload
            Image defaultImageIcon = CreateImageIcon();
            Image uploadIcon = CreateUploadIcon();
            bool isDragging = false;
            bool isHovering = false;
            
            // Load avatar nếu có
            LoadHouseAvatar(avatar, house, defaultImageIcon);
            
            // Hàm kiểm tra xem có ảnh thật không
            Func<bool> hasRealImage = () =>
            {
                return avatar.Image != null && avatar.Image != defaultImageIcon && avatar.Image != uploadIcon;
            };
            
            // Custom paint để vẽ hình vuông với góc bo tròn
            avatar.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                
                Rectangle rect = new Rectangle(0, 0, avatar.Width, avatar.Height);
                
                if (hasRealImage())
                {
                    // Vẽ ảnh thật
                    using (GraphicsPath path = new GraphicsPath())
                    {
                        int radius = 6;
                        path.AddArc(rect.X, rect.Y, radius * 2, radius * 2, 180, 90);
                        path.AddArc(rect.Right - radius * 2, rect.Y, radius * 2, radius * 2, 270, 90);
                        path.AddArc(rect.Right - radius * 2, rect.Bottom - radius * 2, radius * 2, radius * 2, 0, 90);
                        path.AddArc(rect.X, rect.Bottom - radius * 2, radius * 2, radius * 2, 90, 90);
                        path.CloseAllFigures();
                        
                        e.Graphics.SetClip(path);
                        e.Graphics.DrawImage(avatar.Image, rect);
                        e.Graphics.ResetClip();
                    }
                }
                else
                {
                    // Vẽ icon
                    Image iconToDraw = (isDragging || isHovering) ? uploadIcon : defaultImageIcon;
                    
                    if (iconToDraw != null)
                    {
                        int iconSize = 64;
                        int x = (rect.Width - iconSize) / 2;
                        int y = (rect.Height - iconSize) / 2;
                        e.Graphics.DrawImage(iconToDraw, x, y, iconSize, iconSize);
                    }
                }
            };
            
            // Hover effect
            EventHandler handleMouseEnter = (s, e) =>
            {
                if (!hasRealImage())
                {
                    isHovering = true;
                    avatar.Invalidate();
                }
            };

            EventHandler handleMouseLeave = (s, e) =>
            {
                if (!hasRealImage())
                {
                    isHovering = false;
                    avatar.Invalidate();
                }
            };

            avatarContainer.MouseEnter += handleMouseEnter;
            avatarContainer.MouseLeave += handleMouseLeave;
            avatar.MouseEnter += handleMouseEnter;
            avatar.MouseLeave += handleMouseLeave;
            
            // Click để upload
            avatar.Click += (s, e) => UploadHouseAvatar(avatar, house, defaultImageIcon);
            avatarContainer.Click += (s, e) => UploadHouseAvatar(avatar, house, defaultImageIcon);
            
            // Drag & Drop
            avatar.AllowDrop = true;
            avatarContainer.AllowDrop = true;
            
            DragEventHandler handleDragEnter = (s, e) =>
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    e.Effect = DragDropEffects.Copy;
                    isDragging = true;
                    avatar.Invalidate();
                }
            };
            
            EventHandler handleDragLeave = (s, e) =>
            {
                isDragging = false;
                avatar.Invalidate();
            };
            
            DragEventHandler handleDragDrop = (s, e) =>
            {
                isDragging = false;
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                    if (files.Length > 0)
                    {
                        string filePath = files[0];
                        if (IsImageFile(filePath))
                        {
                            SaveHouseAvatar(avatar, house, filePath, defaultImageIcon);
                        }
                    }
                }
                avatar.Invalidate();
            };
            
            avatar.DragEnter += handleDragEnter;
            avatar.DragLeave += handleDragLeave;
            avatar.DragDrop += handleDragDrop;

            avatarContainer.DragEnter += handleDragEnter;
            avatarContainer.DragLeave += handleDragLeave;
            avatarContainer.DragDrop += handleDragDrop;
            
            avatarContainer.Controls.Add(avatar);
            avatarPanel.Controls.Add(avatarContainer);

            // ========== CỘT 2: THÔNG TIN ==========
            TableLayoutPanel contentLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                AutoSize = false,
                Margin = new Padding(0, 0, 12, 0)
            };
            contentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Tên nhà
            contentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Địa chỉ
            contentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Thông số
            contentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Ngày tạo/cập nhật
            contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // Spacer để kéo giãn

            int row = 0;

            // Tên nhà - có thể wrap text
            Label lblName = new Label
            {
                Text = string.IsNullOrWhiteSpace(house.Name) ? "(Chưa đặt tên)" : house.Name,
                Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 55),
                AutoSize = false,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 8),
                TextAlign = ContentAlignment.TopLeft,
                MaximumSize = new Size(0, 0) // Không giới hạn chiều cao để wrap
            };
            contentLayout.Controls.Add(lblName, 0, row++);

            // Địa chỉ với label - có thể wrap
            TableLayoutPanel addressPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 8)
            };
            addressPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // Label "Địa chỉ:"
            addressPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F)); // Địa chỉ text
            
            Label lblAddressLabel = new Label
            {
                Text = "Địa chỉ:",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(75, 85, 99),
                AutoSize = true,
                Margin = new Padding(0, 0, 5, 0),
                TextAlign = ContentAlignment.TopLeft
            };
            Label lblAddress = new Label
            {
                Text = string.IsNullOrWhiteSpace(house.Address) ? "Chưa cập nhật địa chỉ" : house.Address,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(107, 114, 128),
                AutoSize = false,
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                TextAlign = ContentAlignment.TopLeft,
                MaximumSize = new Size(0, 0) // Không giới hạn chiều cao để wrap
            };
            addressPanel.Controls.Add(lblAddressLabel, 0, 0);
            addressPanel.Controls.Add(lblAddress, 1, 0);
            contentLayout.Controls.Add(addressPanel, 0, row++);

            // Thông số: Diện tích, Tầng, Phòng - có thể wrap
            string areaPart = house.Area.HasValue ? $"{house.Area:#,##0.##} m²" : "Chưa rõ";
            string floorPart = house.FloorCount.HasValue ? $"{house.FloorCount} tầng" : "Chưa rõ";
            string roomPart = house.RoomCount > 0 ? $"{house.RoomCount} phòng" : "Chưa có phòng";
            
            Label lblSpecs = new Label
            {
                Text = $"Diện tích: {areaPart} | Tầng: {floorPart} | Phòng: {roomPart}",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = false,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 8),
                TextAlign = ContentAlignment.TopLeft,
                MaximumSize = new Size(0, 0) // Không giới hạn chiều cao để wrap
            };
            contentLayout.Controls.Add(lblSpecs, 0, row++);

            // Ngày tạo/cập nhật - có thể wrap
            string createdDate = house.CreatedAt != DateTime.MinValue 
                ? house.CreatedAt.ToString("dd/MM/yyyy") 
                : "Chưa có";
            string updatedDate = house.UpdatedAt.HasValue 
                ? house.UpdatedAt.Value.ToString("dd/MM/yyyy") 
                : "Chưa cập nhật";
            
            Label lblDates = new Label
            {
                Text = $"Ngày tạo: {createdDate} | Cập nhật: {updatedDate}",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(156, 163, 175),
                AutoSize = false,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 0),
                TextAlign = ContentAlignment.TopLeft,
                MaximumSize = new Size(0, 0) // Không giới hạn chiều cao để wrap
            };
            contentLayout.Controls.Add(lblDates, 0, row++);
            
            // Spacer để kéo giãn
            Panel spacer = new Panel { Dock = DockStyle.Fill };
            contentLayout.Controls.Add(spacer, 0, row++);

            // ========== CỘT 3: BUTTONS (xếp dọc) ==========
            FlowLayoutPanel buttonPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Dock = DockStyle.Top,
                Margin = new Padding(0)
            };

            Guna2Button btnRooms = CreatePrimaryButton("Xem phòng");
            btnRooms.Tag = house;
            btnRooms.Click += (_, __) => NavigateToRooms(house);
            btnRooms.Size = new Size(110, 36);
            btnRooms.Margin = new Padding(0, 0, 0, 8);

            Guna2Button btnEdit = CreateOutlineButton("Chỉnh sửa");
            btnEdit.Tag = house;
            btnEdit.Click += (_, __) => OpenEditPopup(house);
            btnEdit.Size = new Size(110, 36);
            btnEdit.Margin = new Padding(0, 0, 0, 8);

            Guna2Button btnDelete = CreateSecondaryButton("Xóa", Color.FromArgb(239, 68, 68), Color.White);
            btnDelete.Tag = house;
            btnDelete.Click += (_, __) => DeleteHouse(house);
            btnDelete.Size = new Size(110, 36);

            buttonPanel.Controls.Add(btnRooms);
            buttonPanel.Controls.Add(btnEdit);
            buttonPanel.Controls.Add(btnDelete);

            // Thêm vào mainLayout
            mainLayout.Controls.Add(avatarPanel, 0, 0);
            mainLayout.Controls.Add(contentLayout, 1, 0);
            mainLayout.Controls.Add(buttonPanel, 2, 0);

            card.Controls.Add(mainLayout);
            
            // Tính toán chiều cao tự động sau khi layout xong
            void UpdateCardHeight()
            {
                try
                {
                    if (card.IsDisposed || card.Width <= 0) return;
                    
                    mainLayout.PerformLayout();
                    Application.DoEvents();
                    
                    int minHeight = Math.Max(160, avatarContainer.Height + 36);
                    int contentHeight = contentLayout.Height > 0 ? contentLayout.Height : minHeight;
                    int buttonHeight = buttonPanel.Height > 0 ? buttonPanel.Height : minHeight;
                    int calculatedHeight = Math.Max(minHeight, Math.Max(contentHeight, buttonHeight) + 36);
                    
                    if (card.Height != calculatedHeight && calculatedHeight > 0)
                    {
                        card.Height = calculatedHeight;
                    }
                }
                catch
                {
                    // Bỏ qua lỗi để tránh throw exception
                }
            }
            
            // Tính toán chiều cao khi card được resize (chỉ khi width thay đổi)
            int lastWidth = 0;
            card.SizeChanged += (s, e) =>
            {
                try
                {
                    if (card.Width != lastWidth && card.Width > 0 && !card.IsDisposed)
                    {
                        lastWidth = card.Width;
                        UpdateCardHeight();
                    }
                }
                catch
                {
                    // Bỏ qua lỗi
                }
            };

            // Tính toán chiều cao ban đầu ngay khi control sẵn sàng
            void EnsureInitialHeight()
            {
                if (!card.IsDisposed)
                {
                    UpdateCardHeight();
                }
            }

            if (card.IsHandleCreated)
            {
                EnsureInitialHeight();
            }
            else
            {
                card.HandleCreated += (_, __) => EnsureInitialHeight();
            }

            return card;
        }

        private void LoadHouseAvatar(PictureBox avatar, House house, Image defaultIcon)
        {
            try
            {
                // Tìm ảnh trong thư mục Images/Houses/{houseId}.jpg hoặc .png
                string imageDir = Path.Combine(Application.StartupPath, "Images", "Houses");
                if (!Directory.Exists(imageDir))
                {
                    Directory.CreateDirectory(imageDir);
                }

                string[] extensions = { ".jpg", ".jpeg", ".png", ".bmp" };
                string imagePath = null;

                foreach (string ext in extensions)
                {
                    string path = Path.Combine(imageDir, $"{house.Id}{ext}");
                    if (File.Exists(path))
                    {
                        imagePath = path;
                        break;
                    }
                }

                if (imagePath != null && File.Exists(imagePath))
                {
                    avatar.Image?.Dispose();
                    avatar.Image = Image.FromFile(imagePath);
                }
                else
                {
                    // Hiển thị icon mặc định
                    avatar.Image = defaultIcon;
                }
            }
            catch
            {
                avatar.Image = defaultIcon;
            }
        }

        private Image CreateImageIcon()
        {
            // Icon hình ảnh mặc định
            Bitmap bmp = new Bitmap(64, 64);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                
                // Vẽ hình chữ nhật (khung ảnh)
                using (Pen pen = new Pen(Color.FromArgb(148, 163, 184), 2))
                {
                    Rectangle rect = new Rectangle(8, 12, 48, 36);
                    g.DrawRectangle(pen, rect);
                    
                    // Vẽ tam giác nhỏ (góc trên trái - như ảnh được gấp)
                    Point[] triangle = new Point[]
                    {
                        new Point(8, 12),
                        new Point(20, 12),
                        new Point(8, 24)
                    };
                    g.FillPolygon(new SolidBrush(Color.FromArgb(148, 163, 184)), triangle);
                }
                
                // Vẽ đường kẻ ngang (như ảnh)
                using (Pen pen = new Pen(Color.FromArgb(148, 163, 184), 1.5f))
                {
                    g.DrawLine(pen, 16, 28, 48, 28);
                    g.DrawLine(pen, 16, 34, 40, 34);
                }
            }
            return bmp;
        }

        private Image CreateUploadIcon()
        {
            // Icon upload (mũi tên lên trong khung)
            Bitmap bmp = new Bitmap(64, 64);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                
                // Vẽ khung
                using (Pen pen = new Pen(Color.FromArgb(59, 130, 246), 2))
                {
                    Rectangle rect = new Rectangle(12, 8, 40, 30);
                    g.DrawRectangle(pen, rect);
                }
                
                // Vẽ mũi tên lên
                using (Pen pen = new Pen(Color.FromArgb(59, 130, 246), 3))
                using (Brush brush = new SolidBrush(Color.FromArgb(59, 130, 246)))
                {
                    // Thân mũi tên
                    g.DrawLine(pen, 32, 20, 32, 38);
                    
                    // Đầu mũi tên (tam giác)
                    Point[] arrowHead = new Point[]
                    {
                        new Point(32, 12),
                        new Point(26, 20),
                        new Point(38, 20)
                    };
                    g.FillPolygon(brush, arrowHead);
                }
            }
            return bmp;
        }

        private bool IsImageFile(string filePath)
        {
            string ext = Path.GetExtension(filePath).ToLower();
            return ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".bmp" || ext == ".gif";
        }

        private void SaveHouseAvatar(PictureBox avatar, House house, string sourcePath, Image defaultIcon)
        {
            try
            {
                string imageDir = Path.Combine(Application.StartupPath, "Images", "Houses");
                if (!Directory.Exists(imageDir))
                {
                    Directory.CreateDirectory(imageDir);
                }

                string extension = Path.GetExtension(sourcePath).ToLower();
                string destPath = Path.Combine(imageDir, $"{house.Id}{extension}");

                // Xóa ảnh cũ nếu có
                string[] oldExtensions = { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
                foreach (string ext in oldExtensions)
                {
                    string oldPath = Path.Combine(imageDir, $"{house.Id}{ext}");
                    if (File.Exists(oldPath) && oldPath != destPath)
                    {
                        File.Delete(oldPath);
                    }
                }

                // Copy ảnh mới
                File.Copy(sourcePath, destPath, true);
                
                // Load ảnh mới
                avatar.Image?.Dispose();
                avatar.Image = Image.FromFile(destPath);
                avatar.Invalidate();
                
                MessageBox.Show("Đã cập nhật ảnh nhà thành công!", "Thành công", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể cập nhật ảnh.\nChi tiết: {ex.Message}", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UploadHouseAvatar(PictureBox avatar, House house, Image defaultIcon)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.gif";
                ofd.Title = "Chọn ảnh cho nhà";
                
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    SaveHouseAvatar(avatar, house, ofd.FileName, defaultIcon);
                }
            }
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

            // Lấy chiều rộng THỰC TẾ của container
            int containerWidth = flowLayoutHouses.ClientSize.Width;
            int paddingTotal = flowLayoutHouses.Padding.Horizontal;
            int availableWidth = containerWidth - paddingTotal;

            // Tính toán width để 2 cards chiếm hết không gian, không để trống
            // targetWidth = (availableWidth - spacing giữa 2 cards) / 2
            int targetWidth = (availableWidth - ColumnSpacing) / Columns;
            
            // Đảm bảo card không quá nhỏ (tối thiểu 380px cho responsive)
            // Nhưng ưu tiên chiếm hết không gian
            targetWidth = Math.Max(380, targetWidth);
            
            // Đảm bảo tổng width của 2 cards + spacing không vượt quá availableWidth
            int totalCardsWidth = (targetWidth * Columns) + ColumnSpacing;
            if (totalCardsWidth > availableWidth && availableWidth > 0)
            {
                // Nếu vượt quá, điều chỉnh lại để vừa khít
                targetWidth = (availableWidth - ColumnSpacing) / Columns;
            }

            flowLayoutHouses.SuspendLayout();
            
            int index = 0;
            foreach (Control control in flowLayoutHouses.Controls)
            {
                if (control is Guna2Panel panel)
                {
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

            // Chỉ ẩn scrollbar ngang, giữ scrollbar dọc để cuộn xuống khi có nhiều house
            ShowScrollBar(flowLayoutHouses.Handle, SB_HORZ, false);
            // Giữ scrollbar dọc để có thể cuộn xuống
            // ShowScrollBar(flowLayoutHouses.Handle, SB_VERT, true);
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
