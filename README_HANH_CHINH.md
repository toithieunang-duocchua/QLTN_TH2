# 🇻🇳 Tích Hợp API Hành Chính Việt Nam

## 📋 Tổng Quan

Hệ thống đã được tích hợp với API **provinces.open-api.vn** để cung cấp danh mục hành chính chuẩn của Việt Nam:
- 63 tỉnh/thành phố
- Hơn 700 quận/huyện  
- Hơn 11.000 phường/xã

## 🎯 Mục Đích Sử Dụng

API này được sử dụng để:
- Tạo dropdown chọn địa chỉ trong các form thêm/sửa nhà
- Tự động điền thông tin địa lý khi người dùng chọn
- Lưu vào Database theo cấu trúc chuẩn
- Dễ dàng filter và tìm kiếm theo địa điểm

## 📁 Các File Đã Tạo/Cập Nhật

### 1. Models (Mô Hình Dữ Liệu)

**`Models/ProvinceModels.cs`**
- `Province`: Mô hình tỉnh/thành phố
- `District`: Mô hình quận/huyện
- `Ward`: Mô hình phường/xã

**Cập nhật:**
- `Models/House.cs`: Thêm các thuộc tính `ProvinceCode`, `DistrictCode`, `WardCode`, `StreetAddress`
- `Models/Tenant.cs`: Thêm các thuộc tính `PermanentProvinceCode`, `PermanentDistrictCode`, `PermanentWardCode`, `PermanentStreetAddress`

### 2. Services (Dịch Vụ)

**`Services/VietnamProvinceService.cs`**
Service mới để gọi API hành chính với các phương thức:
- `GetAllProvincesAsync()`: Lấy tất cả tỉnh/thành phố
- `GetDistrictsByProvinceAsync(provinceCode)`: Lấy quận/huyện theo tỉnh
- `GetWardsByDistrictAsync(districtCode)`: Lấy phường/xã theo quận
- `GetWardByCodeAsync(wardCode)`: Lấy chi tiết phường/xã
- `FormatFullAddressAsync()`: Định dạng địa chỉ đầy đủ

**Cập nhật:**
- `Services/HouseService.cs`: Thêm hỗ trợ các trường mã hành chính mới

### 3. Controls (Điều Khiển UI)

**`Controls/AdministrativeAddressSelector.cs`**
UserControl mới với 3 dropdown cascade (Tỉnh → Quận → Phường)

**Properties:**
- `ProvinceCode` (int?): Mã tỉnh được chọn
- `DistrictCode` (int?): Mã quận được chọn  
- `WardCode` (int?): Mã phường được chọn
- `StreetAddress` (string): Số nhà, tên đường
- `FullAddress` (string): Địa chỉ đầy đủ đã ghép

### 4. Database (Cơ Sở Dữ Liệu)

**`Database/add_administrative_columns.sql`**
Script SQL để thêm các cột vào database:

**Bảng `cannha`:**
```sql
ADD provinceCode INT NULL
ADD districtCode INT NULL
ADD wardCode INT NULL
ADD streetAddress NVARCHAR(500) NULL
```

**Bảng `nguoithue`:**
```sql
ADD permanentProvinceCode INT NULL
ADD permanentDistrictCode INT NULL
ADD permanentWardCode INT NULL
ADD permanentStreetAddress NVARCHAR(500) NULL
```

## 🚀 Cách Sử Dụng

### Bước 1: Chạy Script SQL

```sql
-- Chạy file Database/add_administrative_columns.sql
-- để thêm các cột mới vào database
```

### Bước 2: Cập Nhật Form Thêm/Sửa Nhà

**Trong `FormAddHouse.Designer.cs` hoặc `FormEditHouse`:**

```csharp
// Thêm AdministrativeAddressSelector vào form
private AdministrativeAddressSelector addressSelector;

// Trong constructor:
addressSelector = new AdministrativeAddressSelector();
addressSelector.Location = new Point(x, y);
Controls.Add(addressSelector);

// Khi lưu:
House house = new House
{
    // ... các thuộc tính khác
    ProvinceCode = addressSelector.ProvinceCode,
    DistrictCode = addressSelector.DistrictCode,
    WardCode = addressSelector.WardCode,
    StreetAddress = addressSelector.StreetAddress,
    Address = addressSelector.FullAddress // Địa chỉ đầy đủ
};
```

### Bước 3: Load Dữ Liệu Khi Sửa

```csharp
// Khi mở form sửa nhà
House existingHouse = houseService.GetHouseById(houseId);
if (existingHouse != null)
{
    addressSelector.ProvinceCode = existingHouse.ProvinceCode;
    addressSelector.DistrictCode = existingHouse.DistrictCode;
    addressSelector.WardCode = existingHouse.WardCode;
    addressSelector.StreetAddress = existingHouse.StreetAddress;
}
```

## 📝 Ví Dụ Sử Dụng Service Trực Tiếp

```csharp
using QLTN.Services;
using QLTN.Models;

VietnamProvinceService service = new VietnamProvinceService();

// Lấy tất cả tỉnh
List<Province> provinces = await service.GetAllProvincesAsync();

// Lấy quận theo tỉnh (ví dụ: TP.HCM code = 79)
List<District> districts = await service.GetDistrictsByProvinceAsync(79);

// Lấy phường theo quận (ví dụ: Quận 1 code = 760)
List<Ward> wards = await service.GetWardsByDistrictAsync(760);

// Định dạng địa chỉ đầy đủ
string fullAddress = await service.FormatFullAddressAsync(
    provinceCode: 79,
    districtCode: 760,
    wardCode: 26734,
    streetAddress: "123 Đường Lê Lợi"
);
// Kết quả: "123 Đường Lê Lợi, Phường Bến Nghé, Quận 1, Thành phố Hồ Chí Minh"
```

## 🔗 Tài Liệu API

- **Base URL:** `https://provinces.open-api.vn/api/`
- **Tài liệu:** https://github.com/haohuunghia99/provinces-viet-nam-api

### Endpoints Chính

| Endpoint | Mô Tả | Ví Dụ |
|----------|-------|-------|
| `/p/` | Danh sách tỉnh/thành | `GET /p/` |
| `/p/{code}?depth=2` | Tỉnh + quận | `GET /p/79?depth=2` |
| `/d/{code}?depth=2` | Quận + phường | `GET /d/760?depth=2` |
| `/w/{code}` | Chi tiết phường | `GET /w/26734` |

## 🎨 UI Component

`AdministrativeAddressSelector` tự động:
- Load danh sách tỉnh khi khởi tạo
- Load quận khi chọn tỉnh
- Load phường khi chọn quận
- Hiển thị "(Chưa chọn)" nếu chưa có dữ liệu
- Cache kết quả để tăng hiệu suất

## ⚠️ Lưu Ý

1. **Cần có kết nối Internet** để gọi API
2. API miễn phí, không cần API key
3. Dữ liệu cập nhật theo bộ dữ liệu hành chính chính thức của Việt Nam
4. Sử dụng cache để tránh gọi API nhiều lần
5. Các trường cũ (`diaChi`, `diaChiThuongTru`) vẫn được giữ lại để tương thích ngược

## 🔄 Migration Dữ Liệu Cũ

Nếu bạn có dữ liệu cũ ở dạng text, có thể parse và điền vào các trường mới:

```csharp
// Ví dụ parse địa chỉ cũ
string oldAddress = "123 Đường Nguyễn Trãi, Phường 1, Quận 1, TP.HCM";

// Tự động parse và điền vào AdministrativeAddressSelector
// (Cần implement logic parse riêng)
```

## 📞 Liên Hệ & Hỗ Trợ

- **GitHub API:** https://github.com/haohuunghia99/provinces-viet-nam-api
- **Website:** https://provinces.open-api.vn/


