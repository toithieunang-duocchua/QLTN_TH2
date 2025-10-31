using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using QLTN.Models;
using QLTN.Services;

namespace QLTN.Controls
{
    /// <summary>
    /// UserControl ????? ch???n ?????a ch??? h??nh ch??nh Vi???t Nam (T???nh ??? Qu???n ??? Ph?????ng)
    /// </summary>
    public partial class AdministrativeAddressSelector : UserControl
    {
        private readonly VietnamProvinceService provinceService = new VietnamProvinceService();
        private List<Province> provinces = new List<Province>();
        private List<District> districts = new List<District>();
        private List<Ward> wards = new List<Ward>();

        public AdministrativeAddressSelector()
        {
            InitializeComponent();
            HookEvents();
            _ = LoadProvincesAsync();
        }

        private void InitializeComponent()
        {
            SuspendLayout();

            lblProvince = new Label
            {
                Text = "Tinh/Thanh pho",
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                Location = new Point(0, 0)
            };

            cmbProvince = new Guna2ComboBox
            {
                FormattingEnabled = true,
                Items = { "(Chua chon)" },
                Font = new Font("Segoe UI", 9F),
                Location = new Point(0, 22),
                Size = new Size(260, 34),
                
                AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                AutoCompleteSource = AutoCompleteSource.ListItems,
                IntegralHeight = false,
                ItemHeight = 28,
                MaxDropDownItems = 20
            };

            lblDistrict = new Label
            {
                Text = "Quan/Huyen",
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                Location = new Point(0, 64)
            };

            cmbDistrict = new Guna2ComboBox
            {
                FormattingEnabled = true,
                Items = { "(Chon tinh truoc)" },
                Enabled = false,
                Font = new Font("Segoe UI", 9F),
                Location = new Point(0, 86),
                Size = new Size(260, 34),
                
                AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                AutoCompleteSource = AutoCompleteSource.ListItems,
                IntegralHeight = false,
                ItemHeight = 28,
                MaxDropDownItems = 20
            };

            lblWard = new Label
            {
                Text = "Phuong/Xa",
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                Location = new Point(0, 128)
            };

            cmbWard = new Guna2ComboBox
            {
                FormattingEnabled = true,
                Items = { "(Chon quan truoc)" },
                Enabled = false,
                Font = new Font("Segoe UI", 9F),
                Location = new Point(0, 150),
                Size = new Size(260, 34),
                
                AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                AutoCompleteSource = AutoCompleteSource.ListItems,
                IntegralHeight = false,
                ItemHeight = 28,
                MaxDropDownItems = 20
            };

            lblStreetAddress = new Label
            {
                Text = "So nha, ten duong",
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                Location = new Point(0, 192)
            };

            txtStreetAddress = new Guna2TextBox
            {
                Font = new Font("Segoe UI", 9F),
                Location = new Point(0, 214),
                Size = new Size(260, 34),
                PlaceholderText = "Vi du: 123 Nguyen Trai"
            };

            Size = new Size(260, 260);

            Controls.Add(lblProvince);
            Controls.Add(cmbProvince);
            Controls.Add(lblDistrict);
            Controls.Add(cmbDistrict);
            Controls.Add(lblWard);
            Controls.Add(cmbWard);
            Controls.Add(lblStreetAddress);
            Controls.Add(txtStreetAddress);

            ResumeLayout(false);ResumeLayout(false);
        }

        private Label lblProvince;
        private Guna2ComboBox cmbProvince;
        private Label lblDistrict;
        private Guna2ComboBox cmbDistrict;
        private Label lblWard;
        private Guna2ComboBox cmbWard;
        private Label lblStreetAddress;
        private Guna2TextBox txtStreetAddress;

        private void HookEvents()
        {
            cmbProvince.SelectedIndexChanged += CmbProvince_SelectedIndexChanged;
            cmbDistrict.SelectedIndexChanged += CmbDistrict_SelectedIndexChanged;
        }

        private async void CmbProvince_SelectedIndexChanged(object sender, EventArgs e)
        {
            await LoadDistrictsAsync();
        }

        private async void CmbDistrict_SelectedIndexChanged(object sender, EventArgs e)
        {
            await LoadWardsAsync();
        }

        private async Task LoadProvincesAsync()
        {
            try
            {
                provinces = await provinceService.GetAllProvincesAsync();
                cmbProvince.Items.Clear();
                cmbProvince.Items.Add(new ComboItem("(Chon tinh/thanh pho)", 0));
                cmbProvince.DisplayMember = "Text";
                cmbProvince.ValueMember = "Code";

                foreach (Province province in provinces)
                {
                    cmbProvince.Items.Add(new ComboItem(province.Name, province.Code));
                }

                cmbProvince.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể tải danh sách tỉnh/thành phố: {ex.Message}",
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadDistrictsAsync()
        {
            cmbDistrict.Items.Clear();
            cmbDistrict.Enabled = false;

            ComboItem selectedProvince = cmbProvince.SelectedItem as ComboItem;
            if (selectedProvince == null || selectedProvince.Code == 0)
            {
                cmbDistrict.Items.Add(new ComboItem("(Chon tinh truoc)", 0));
                cmbDistrict.SelectedIndex = 0;
                return;
            }

            try
            {
                districts = await provinceService.GetDistrictsByProvinceAsync(selectedProvince.Code);
                cmbDistrict.DisplayMember = "Text";
                cmbDistrict.ValueMember = "Code";
                cmbDistrict.Items.Add(new ComboItem("(Chon quan/huyen)", 0));

                foreach (District district in districts)
                {
                    cmbDistrict.Items.Add(new ComboItem(district.Name, district.Code));
                }

                cmbDistrict.Enabled = true;
                cmbDistrict.SelectedIndex = 0;

                // Clear wards
                cmbWard.Items.Clear();
                cmbWard.Items.Add(new ComboItem("(Chon quan truoc)", 0));
                cmbWard.Enabled = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể tải danh sách quận/huyện: {ex.Message}",
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadWardsAsync()
        {
            cmbWard.Items.Clear();
            cmbWard.Enabled = false;

            ComboItem selectedDistrict = cmbDistrict.SelectedItem as ComboItem;
            if (selectedDistrict == null || selectedDistrict.Code == 0)
            {
                cmbWard.Items.Add(new ComboItem("(Ch???n qu???n tr?????c)", 0));
                cmbWard.SelectedIndex = 0;
                return;
            }

            try
            {
                wards = await provinceService.GetWardsByDistrictAsync(selectedDistrict.Code);
                cmbWard.DisplayMember = "Text";
                cmbWard.ValueMember = "Code";
                cmbWard.Items.Add(new ComboItem("(Chon phuong/xa)", 0));

                foreach (Ward ward in wards)
                {
                    cmbWard.Items.Add(new ComboItem(ward.Name, ward.Code));
                }

                cmbWard.Enabled = true;
                cmbWard.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể tải danh sách phường/xã: {ex.Message}",
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #region Properties

        /// <summary>
        /// M?? t???nh/th??nh ph??? ???????c ch???n
        /// </summary>
        [Browsable(false)]
        public int? ProvinceCode
        {
            get
            {
                ComboItem selected = cmbProvince.SelectedItem as ComboItem;
                if (selected == null || selected.Code == 0) return null;
                return selected.Code;
            }
            set
            {
                if (!value.HasValue) return;
                
                for (int i = 0; i < cmbProvince.Items.Count; i++)
                {
                    ComboItem item = cmbProvince.Items[i] as ComboItem;
                    if (item != null && item.Code == value.Value)
                    {
                        cmbProvince.SelectedIndex = i;
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// M?? qu???n/huy???n ???????c ch???n
        /// </summary>
        [Browsable(false)]
        public int? DistrictCode
        {
            get
            {
                ComboItem selected = cmbDistrict.SelectedItem as ComboItem;
                if (selected == null || selected.Code == 0) return null;
                return selected.Code;
            }
            set
            {
                if (!value.HasValue || cmbDistrict.Enabled == false) return;

                for (int i = 0; i < cmbDistrict.Items.Count; i++)
                {
                    ComboItem item = cmbDistrict.Items[i] as ComboItem;
                    if (item != null && item.Code == value.Value)
                    {
                        cmbDistrict.SelectedIndex = i;
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// M?? ph?????ng/x?? ???????c ch???n
        /// </summary>
        [Browsable(false)]
        public int? WardCode
        {
            get
            {
                ComboItem selected = cmbWard.SelectedItem as ComboItem;
                if (selected == null || selected.Code == 0) return null;
                return selected.Code;
            }
            set
            {
                if (!value.HasValue || cmbWard.Enabled == false) return;

                for (int i = 0; i < cmbWard.Items.Count; i++)
                {
                    ComboItem item = cmbWard.Items[i] as ComboItem;
                    if (item != null && item.Code == value.Value)
                    {
                        cmbWard.SelectedIndex = i;
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// ?????a ch??? chi ti???t (s??? nh??, t??n ???????ng)
        /// </summary>
        [Browsable(false)]
        public string StreetAddress
        {
            get => txtStreetAddress.Text.Trim();
            set => txtStreetAddress.Text = value ?? string.Empty;
        }

        /// <summary>
        /// ?????a ch??? ?????y ????? (Street + Ward + District + Province)
        /// </summary>
        [Browsable(false)]
        public string FullAddress
        {
            get
            {
                List<string> parts = new List<string>();

                if (!string.IsNullOrWhiteSpace(StreetAddress))
                {
                    parts.Add(StreetAddress);
                }

                string wardName = GetSelectedWardName();
                if (!string.IsNullOrWhiteSpace(wardName))
                {
                    parts.Add(wardName);
                }

                string districtName = GetSelectedDistrictName();
                if (!string.IsNullOrWhiteSpace(districtName))
                {
                    parts.Add(districtName);
                }

                string provinceName = GetSelectedProvinceName();
                if (!string.IsNullOrWhiteSpace(provinceName))
                {
                    parts.Add(provinceName);
                }

                return string.Join(", ", parts);
            }
        }

        #endregion

        #region Helper Methods

        private string GetSelectedProvinceName()
        {
            ComboItem selected = cmbProvince.SelectedItem as ComboItem;
            if (selected == null || selected.Code == 0) return string.Empty;
            return selected.Text;
        }

        private string GetSelectedDistrictName()
        {
            ComboItem selected = cmbDistrict.SelectedItem as ComboItem;
            if (selected == null || selected.Code == 0) return string.Empty;
            return selected.Text;
        }

        private string GetSelectedWardName()
        {
            ComboItem selected = cmbWard.SelectedItem as ComboItem;
            if (selected == null || selected.Code == 0) return string.Empty;
            return selected.Text;
        }

        /// <summary>
        /// Reset t???t c??? c??c ch???n v??? tr???ng th??i ban ?????u
        /// </summary>
        public void Reset()
        {
            cmbProvince.SelectedIndex = 0;
            cmbDistrict.Items.Clear();
            cmbDistrict.Items.Add(new ComboItem("(Chon tinh truoc)", 0));
            cmbDistrict.SelectedIndex = 0;
            cmbDistrict.Enabled = false;

            cmbWard.Items.Clear();
            cmbWard.Items.Add(new ComboItem("(Chon quan truoc)", 0));
            cmbWard.SelectedIndex = 0;
            cmbWard.Enabled = false;

            txtStreetAddress.Text = string.Empty;
        }

        /// <summary>
        /// Validate xem ???? ch???n ?????y ????? ?????a ch??? ch??a
        /// </summary>
        public bool IsValid()
        {
            return ProvinceCode.HasValue && !string.IsNullOrWhiteSpace(StreetAddress);
        }

        #endregion

        private class ComboItem
        {
            public string Text { get; set; }
            public int Code { get; set; }

            public ComboItem(string text, int code)
            {
                Text = text;
                Code = code;
            }

            public override string ToString() => Text;
        }
    }
}

