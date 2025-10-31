using System;
using System.Collections.Generic;

namespace QLTN.Models
{
    /// <summary>
    /// Mô hình tỉnh/thành phố
    /// </summary>
    public class Province
    {
        public string Name { get; set; } = string.Empty;
        public int Code { get; set; }
        public string DivisionType { get; set; } = string.Empty;
        public string Codename { get; set; } = string.Empty;
        public string PhoneCode { get; set; } = string.Empty;
        public List<District> Districts { get; set; } = new List<District>();
    }

    /// <summary>
    /// Mô hình quận/huyện
    /// </summary>
    public class District
    {
        public string Name { get; set; } = string.Empty;
        public int Code { get; set; }
        public string DivisionType { get; set; } = string.Empty;
        public string Codename { get; set; } = string.Empty;
        public int ProvinceCode { get; set; }
        public List<Ward> Wards { get; set; } = new List<Ward>();
    }

    /// <summary>
    /// Mô hình phường/xã
    /// </summary>
    public class Ward
    {
        public string Name { get; set; } = string.Empty;
        public int Code { get; set; }
        public string DivisionType { get; set; } = string.Empty;
        public string Codename { get; set; } = string.Empty;
        public int DistrictCode { get; set; }
    }
}

