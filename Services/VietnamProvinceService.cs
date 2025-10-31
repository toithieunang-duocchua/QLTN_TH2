using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QLTN.Models;

namespace QLTN.Services
{
    /// <summary>
    /// Service để gọi API danh mục hành chính Việt Nam từ provinces.open-api.vn
    /// </summary>
    public class VietnamProvinceService
    {
        private readonly HttpClient httpClient = new HttpClient();
        private const string BaseUrl = "https://provinces.open-api.vn/api/";
        private static readonly Dictionary<int, List<District>> districtCache = new Dictionary<int, List<District>>();
        private static readonly Dictionary<int, List<Ward>> wardCache = new Dictionary<int, List<Ward>>();

        /// <summary>
        /// Lấy danh sách tất cả tỉnh/thành phố
        /// </summary>
        public async Task<List<Province>> GetAllProvincesAsync()
        {
            try
            {
                string url = BaseUrl + "p/";
                string response = await httpClient.GetStringAsync(url);
                List<Province> provinces = JsonConvert.DeserializeObject<List<Province>>(response);
                return provinces ?? new List<Province>();
            }
            catch (Exception ex)
            {
                throw new Exception($"Không thể tải danh sách tỉnh/thành phố: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Lấy 1 tỉnh và toàn bộ quận/huyện bên trong
        /// </summary>
        public async Task<Province> GetProvinceWithDistrictsAsync(int provinceCode)
        {
            try
            {
                string url = $"{BaseUrl}p/{provinceCode}?depth=2";
                string response = await httpClient.GetStringAsync(url);
                Province province = JsonConvert.DeserializeObject<Province>(response);
                return province;
            }
            catch (Exception ex)
            {
                throw new Exception($"Không thể tải thông tin tỉnh {provinceCode}: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Lấy danh sách quận/huyện theo mã tỉnh
        /// </summary>
        public async Task<List<District>> GetDistrictsByProvinceAsync(int provinceCode)
        {
            if (districtCache.ContainsKey(provinceCode))
            {
                return districtCache[provinceCode];
            }

            try
            {
                Province province = await GetProvinceWithDistrictsAsync(provinceCode);
                
                if (province.Districts == null || province.Districts.Count == 0)
                {
                    return new List<District>();
                }

                // Thêm mã tỉnh vào mỗi quận/huyện
                foreach (District district in province.Districts)
                {
                    district.ProvinceCode = provinceCode;
                }

                districtCache[provinceCode] = province.Districts;
                return province.Districts;
            }
            catch (Exception ex)
            {
                throw new Exception($"Không thể tải danh sách quận/huyện: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Lấy 1 quận/huyện và toàn bộ phường/xã bên trong
        /// </summary>
        public async Task<District> GetDistrictWithWardsAsync(int districtCode)
        {
            try
            {
                string url = $"{BaseUrl}d/{districtCode}?depth=2";
                string response = await httpClient.GetStringAsync(url);
                District district = JsonConvert.DeserializeObject<District>(response);
                return district;
            }
            catch (Exception ex)
            {
                throw new Exception($"Không thể tải thông tin quận/huyện {districtCode}: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Lấy danh sách phường/xã theo mã quận/huyện
        /// </summary>
        public async Task<List<Ward>> GetWardsByDistrictAsync(int districtCode)
        {
            if (wardCache.ContainsKey(districtCode))
            {
                return wardCache[districtCode];
            }

            try
            {
                District district = await GetDistrictWithWardsAsync(districtCode);
                
                if (district.Wards == null || district.Wards.Count == 0)
                {
                    return new List<Ward>();
                }

                // Thêm mã quận/huyện vào mỗi phường/xã
                foreach (Ward ward in district.Wards)
                {
                    ward.DistrictCode = districtCode;
                }

                wardCache[districtCode] = district.Wards;
                return district.Wards;
            }
            catch (Exception ex)
            {
                throw new Exception($"Không thể tải danh sách phường/xã: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Lấy thông tin chi tiết của 1 phường/xã theo mã
        /// </summary>
        public async Task<Ward> GetWardByCodeAsync(int wardCode)
        {
            try
            {
                string url = $"{BaseUrl}w/{wardCode}";
                string response = await httpClient.GetStringAsync(url);
                JObject json = JObject.Parse(response);

                Ward ward = new Ward
                {
                    Code = json["code"]?.Value<int>() ?? 0,
                    Name = json["name"]?.Value<string>() ?? string.Empty,
                    DivisionType = json["division_type"]?.Value<string>() ?? string.Empty,
                    Codename = json["codename"]?.Value<string>() ?? string.Empty,
                    DistrictCode = json["district_code"]?.Value<int>() ?? 0
                };

                return ward;
            }
            catch (Exception ex)
            {
                throw new Exception($"Không thể tải thông tin phường/xã {wardCode}: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Tìm kiếm tỉnh theo tên
        /// </summary>
        public async Task<Province> FindProvinceByNameAsync(string provinceName)
        {
            List<Province> provinces = await GetAllProvincesAsync();
            return provinces.FirstOrDefault(p => p.Name.Equals(provinceName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Tìm kiếm quận/huyện theo tên và mã tỉnh
        /// </summary>
        public async Task<District> FindDistrictByNameAsync(int provinceCode, string districtName)
        {
            List<District> districts = await GetDistrictsByProvinceAsync(provinceCode);
            return districts.FirstOrDefault(d => d.Name.Equals(districtName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Tìm kiếm phường/xã theo tên và mã quận/huyện
        /// </summary>
        public async Task<Ward> FindWardByNameAsync(int districtCode, string wardName)
        {
            List<Ward> wards = await GetWardsByDistrictAsync(districtCode);
            return wards.FirstOrDefault(w => w.Name.Equals(wardName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Định dạng địa chỉ đầy đủ từ các mã hành chính
        /// </summary>
        public async Task<string> FormatFullAddressAsync(int? provinceCode, int? districtCode, int? wardCode, string streetAddress)
        {
            List<string> addressParts = new List<string>();

            if (!string.IsNullOrWhiteSpace(streetAddress))
            {
                addressParts.Add(streetAddress);
            }

            if (wardCode.HasValue)
            {
                try
                {
                    Ward ward = await GetWardByCodeAsync(wardCode.Value);
                    if (!string.IsNullOrWhiteSpace(ward.Name))
                    {
                        addressParts.Add(ward.Name);
                    }
                }
                catch
                {
                    // Ignore error
                }
            }

            if (districtCode.HasValue && provinceCode.HasValue)
            {
                try
                {
                    List<District> districts = await GetDistrictsByProvinceAsync(provinceCode.Value);
                    District district = districts.FirstOrDefault(d => d.Code == districtCode.Value);
                    if (district != null && !string.IsNullOrWhiteSpace(district.Name))
                    {
                        addressParts.Add(district.Name);
                    }
                }
                catch
                {
                    // Ignore error
                }
            }

            if (provinceCode.HasValue)
            {
                try
                {
                    List<Province> provinces = await GetAllProvincesAsync();
                    Province province = provinces.FirstOrDefault(p => p.Code == provinceCode.Value);
                    if (province != null && !string.IsNullOrWhiteSpace(province.Name))
                    {
                        addressParts.Add(province.Name);
                    }
                }
                catch
                {
                    // Ignore error
                }
            }

            return string.Join(", ", addressParts);
        }

        /// <summary>
        /// Xóa cache
        /// </summary>
        public void ClearCache()
        {
            districtCache.Clear();
            wardCache.Clear();
        }
    }
}

