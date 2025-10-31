# 🔄 Kế Hoạch Chuẩn Hoá Cấu Trúc QLTN_TH2

## 📊 Phân Tích Hiện Trạng

### 1. Forms Hiện Tại
```
Forms/
├── Auth/ (cần tạo)
│   ├── LoginForm.cs
│   ├── RegisterForm.cs
│   ├── ForgotPasswordForm.cs
│   └── ResetPasswordForm.cs
├── Dashboard/ (cần tạo)
│   └── DashboardPage.cs (UserControl)
├── Tenants/ (cần tạo)
│   ├── TenantsPage.cs (UserControl)
│   ├── TenantListControl.cs
│   └── AddEditTenantForm.cs
├── Contracts/ (cần tạo)
│   └── ContractsPage.cs (UserControl)
├── Payments/ (cần tạo)
│   └── PaymentsPage.cs (UserControl)
├── Reports/ (cần tạo)
│   └── ReportsPage.cs (UserControl)
├── Settings/ (cần tạo)
│   └── SettingsPage.cs (UserControl)
└── Houses/ (cần tạo)
    ├── HousesPage.cs (UserControl)
    └── AddEditHouseForm.cs
```

### 2. Models Hiện Tại → Chuẩn Hoá

**Entities** (Models/Entities/)
```
- House.cs → HouseEntity.cs
- Tenant.cs → TenantEntity.cs
- Room.cs → RoomEntity.cs
- User.cs → UserEntity.cs
```

**DTOs** (Models/Dto/)
```
- LoginRequest.cs ✓
- RegisterRequest.cs ✓
- ForgotPasswordRequest.cs ✓
- ResetPasswordRequest.cs ✓
- VerificationRequest.cs ✓
- VietQRModels.cs → VietQRDto.cs
```

**External** (Models/External/)
```
- ProvinceModels.cs (API hành chính)
```

### 3. Services Hiện Tại → Chuẩn Hoá

**Services/Tenants/**
```
- ITenantService.cs (mới)
- TenantService.cs (refactor)
- ITenantRepository.cs (mới)
- TenantRepository.cs (mới)
```

**Services/Contracts/**
```
- IContractService.cs (mới)
- ContractService.cs (mới)
```

**Services/Payments/**
```
- IPaymentService.cs (mới) 
- PaymentService.cs (refactor từ PaymentService.cs hiện tại)
```

**Services/Integration/** (API + External Services)
```
- VietnamProvinceService.cs ✓
- EmailVerificationService.cs ✓
- IVietQRBankService.cs (mới)
- VietQRBankService.cs ✓
- HttpImageLoader.cs ✓
```

**Services/Infrastructure/**
```
- IDatabaseConnection.cs (mới)
- DatabaseConnection.cs (refactor)
- IAuditLogger.cs (mới)
- AuditLogger.cs ✓
- SessionManager.cs ✓
- ApplicationManager.cs ✓
```

### 4. Controls Hiện Tại → Chuẩn Hoá

**Controls/Common/**
```
- LargeRadioButton.cs → RadioButtonControl.cs
- StyledTextBox.cs → TextBoxControl.cs  
- TransitionHostPanel.cs → TransitionPanel.cs
- AdministrativeAddressSelector.cs ✓
```

**Controls/Navigation/**
```
- SidebarControl.cs (mới)
- HeaderControl.cs (mới)
```

**Controls/Tenants/**
```
- TenantGridControl.cs (mới)
- PaginationControl.cs (mới)
```

### 5. Database → Chuẩn Hoá

**Database/**
```
├── 01_Schema.sql (refactor từ mainqltn.sql)
├── 02_Seed.sql (mới)
├── 99_Views.sql (mới)
├── Migrations/ (mới)
│   ├── 001_AddAdministrativeColumns.sql ✓
│   └── README.md
└── README.md (mới)
```

## 🎯 Danh Sách Thay Đổi Tên File

### A. Models

| File Cũ | File Mới | Loại |
|---------|----------|------|
| `Models/House.cs` | `Models/Entities/HouseEntity.cs` | Entity |
| `Models/Tenant.cs` | `Models/Entities/TenantEntity.cs` | Entity |
| `Models/Room.cs` | `Models/Entities/RoomEntity.cs` | Entity |
| `Models/User.cs` | `Models/Entities/UserEntity.cs` | Entity |
| `Models/VietQRModels.cs` | `Models/Dto/VietQRDto.cs` | DTO |
| `Models/ProvinceModels.cs` | `Models/External/ProvinceModels.cs` | External |

### B. Services

| File Cũ | File Mới | Ghi Chú |
|---------|----------|---------|
| `Services/TenantService.cs` | `Services/Tenants/TenantService.cs` | Thêm Interface |
| - | `Services/Tenants/ITenantService.cs` | Mới |
| `Services/HouseService.cs` | `Services/Houses/HouseService.cs` | Thêm Interface |
| - | `Services/Houses/IHouseService.cs` | Mới |
| `Services/RoomService.cs` | `Services/Rooms/RoomService.cs` | Thêm Interface |
| - | `Services/Rooms/IRoomService.cs` | Mới |
| `Services/PaymentService.cs` | `Services/Payments/PaymentService.cs` | Thêm Interface |
| - | `Services/Payments/IPaymentService.cs` | Mới |
| `Services/UserService.cs` | `Services/Users/UserService.cs` | Thêm Interface |
| - | `Services/Users/IUserService.cs` | Mới |
| `Services/VietnamProvinceService.cs` | `Services/Integration/VietnamProvinceService.cs` | ✓ |
| `Services/VietQRBankService.cs` | `Services/Integration/VietQRBankService.cs` | Thêm Interface |
| `Services/DatabaseConnection.cs` | `Services/Infrastructure/DatabaseConnection.cs` | Thêm Interface |

### C. Forms - Chuyển sang UserControl cho Pages

| File Cũ | File Mới | Loại |
|---------|----------|------|
| `Forms/MainDashboardForm.cs` | `Forms/Dashboard/DashboardPage.cs` | UserControl |
| `Forms/MainTenantsForm.cs` | `Forms/Tenants/TenantsPage.cs` | UserControl |
| `Forms/MainContractsForm.cs` | `Forms/Contracts/ContractsPage.cs` | UserControl |
| `Forms/MainPaymentsForm.cs` | `Forms/Payments/PaymentsPage.cs` | UserControl |
| `Forms/MainReportsForm.cs` | `Forms/Reports/ReportsPage.cs` | UserControl |
| `Forms/MainStatisticsForm.cs` | `Forms/Reports/StatisticsPage.cs` | UserControl |
| `Forms/MainAccountForm.cs` | `Forms/Settings/AccountPage.cs` | UserControl |
| `Forms/MainIssueManagementForm.cs` | `Forms/Reports/IssuesPage.cs` | UserControl |

### D. Forms - Tạo Folder theo Module

**Forms/Auth/** (đã có, cần di chuyển)
```
LoginForm.cs ✓
RegisterForm.cs → FormRegister.cs cần rename
ForgotPasswordForm.cs → FormForgotPassword.cs cần rename
ResetPasswordForm.cs → FormResetPassword.cs cần rename
FormVerification.cs → VerificationForm.cs
```

**Forms/Houses/** (mới)
```
- FormHouseManagement.cs → HousesPage.cs (UserControl)
- FormListHouse.cs → HouseListControl.cs
- FormAddHouse.cs ✓ (rename AddHouseForm.cs)
- FormEditHouse.cs → EditHouseForm.cs
- FormRoom.cs → RoomsPage.cs (UserControl)
- FormAddRoom.cs → AddRoomForm.cs
- FormInfRoom.cs → RoomDetailsForm.cs
```

**Forms/Tenants/** (mới)
```
- FormTenant.cs → TenantsPage.cs (UserControl)
- FormAddTenant.cs → AddTenantForm.cs
- FormListRoom.cs → TenantListControl.cs (đang ở sai chỗ)
```

**Forms/Contracts/** (mới)
```
- VietQRConfigForm.cs → VietQRConfigForm.cs (giữ nguyên)
```

### E. Controls

| File Cũ | File Mới |
|---------|----------|
| `Controls/LargeRadioButton.cs` | `Controls/Common/RadioButtonControl.cs` |
| `Controls/StyledTextBox.cs` | `Controls/Common/TextBoxControl.cs` |
| `Controls/TransitionHostPanel.cs` | `Controls/Common/TransitionPanel.cs` |
| - | `Controls/Navigation/SidebarControl.cs` (mới) |
| - | `Controls/Navigation/HeaderControl.cs` (mới) |
| - | `Controls/Common/PaginationControl.cs` (mới) |

## 📐 Cấu Trúc Thư Mục Mới

```
QLTN_TH2/
├── API/
│   ├── Clients/
│   │   ├── IN8nClient.cs
│   │   ├── N8nClient.cs
│   │   ├── IGmailClient.cs
│   │   └── GmailClient.cs
│   └── Contracts/
│       ├── EmailVerificationRequest.cs
│       └── EmailVerificationResponse.cs
├── Assets/
│   ├── Images/
│   ├── Icons/
│   └── Fonts/
├── Controls/
│   ├── Common/
│   │   ├── AdministrativeAddressSelector.cs
│   │   ├── RadioButtonControl.cs
│   │   ├── TextBoxControl.cs
│   │   ├── TransitionPanel.cs
│   │   └── PaginationControl.cs
│   ├── Navigation/
│   │   ├── SidebarControl.cs
│   │   └── HeaderControl.cs
│   └── Tenants/
│       └── TenantGridControl.cs
├── Database/
│   ├── 01_Schema.sql
│   ├── 02_Seed.sql
│   ├── 99_Views.sql
│   ├── Migrations/
│   │   ├── 001_AddAdministrativeColumns.sql
│   │   └── README.md
│   └── README.md
├── Forms/
│   ├── Auth/
│   │   ├── LoginForm.cs
│   │   ├── RegisterForm.cs
│   │   ├── ForgotPasswordForm.cs
│   │   └── ResetPasswordForm.cs
│   ├── Dashboard/
│   │   └── DashboardPage.cs
│   ├── Tenants/
│   │   ├── TenantsPage.cs
│   │   ├── TenantListControl.cs
│   │   └── AddEditTenantForm.cs
│   ├── Contracts/
│   │   └── ContractsPage.cs
│   ├── Payments/
│   │   └── PaymentsPage.cs
│   ├── Reports/
│   │   ├── ReportsPage.cs
│   │   ├── StatisticsPage.cs
│   │   └── IssuesPage.cs
│   ├── Settings/
│   │   ├── SettingsPage.cs
│   │   └── AccountPage.cs
│   ├── Houses/
│   │   ├── HousesPage.cs
│   │   ├── HouseListControl.cs
│   │   ├── AddHouseForm.cs
│   │   ├── EditHouseForm.cs
│   │   └── RoomsPage.cs
│   └── MainSystemForm.cs
├── Models/
│   ├── Entities/
│   │   ├── HouseEntity.cs
│   │   ├── TenantEntity.cs
│   │   ├── RoomEntity.cs
│   │   └── UserEntity.cs
│   ├── Dto/
│   │   ├── LoginRequest.cs
│   │   ├── RegisterRequest.cs
│   │   ├── ForgotPasswordRequest.cs
│   │   ├── ResetPasswordRequest.cs
│   │   ├── VerificationRequest.cs
│   │   └── VietQRDto.cs
│   └── External/
│       └── ProvinceModels.cs
├── Services/
│   ├── Tenants/
│   │   ├── ITenantService.cs
│   │   ├── TenantService.cs
│   │   ├── ITenantRepository.cs
│   │   └── TenantRepository.cs
│   ├── Houses/
│   │   ├── IHouseService.cs
│   │   └── HouseService.cs
│   ├── Rooms/
│   │   ├── IRoomService.cs
│   │   └── RoomService.cs
│   ├── Contracts/
│   │   ├── IContractService.cs
│   │   └── ContractService.cs
│   ├── Payments/
│   │   ├── IPaymentService.cs
│   │   └── PaymentService.cs
│   ├── Users/
│   │   ├── IUserService.cs
│   │   └── UserService.cs
│   ├── Integration/
│   │   ├── VietnamProvinceService.cs
│   │   ├── EmailVerificationService.cs
│   │   ├── IVietQRBankService.cs
│   │   └── VietQRBankService.cs
│   └── Infrastructure/
│       ├── IDatabaseConnection.cs
│       ├── DatabaseConnection.cs
│       ├── IAuditLogger.cs
│       ├── AuditLogger.cs
│       ├── SessionManager.cs
│       └── ApplicationManager.cs
└── Utilities/
```

## 🚀 Kế Hoạch Thực Hiện (Từng Bước)

### Phase 1: Models Chuẩn Hoá ✓ (ĐÃ HOÀN THÀNH)
- [x] Tạo `Models/External/ProvinceModels.cs`
- [ ] Di chuyển Models sang Entities và DTO

### Phase 2: Services Module Hoá
- [ ] Tạo folder theo module trong Services/
- [ ] Di chuyển và refactor Services
- [ ] Tạo Interface cho mỗi Service

### Phase 3: Forms Tổ Chức Lại
- [ ] Di chuyển Forms theo module
- [ ] Chuyển MainXXXForm → XXXPage (UserControl)
- [ ] Tạo IPage interface

### Phase 4: Controls Chuẩn Hoá
- [ ] Di chuyển Controls vào Common/
- [ ] Tạo SidebarControl và HeaderControl
- [ ] Tạo PaginationControl

### Phase 5: Database Refactor
- [ ] Tách Schema, Seed, Views
- [ ] Thêm Migration folder

## 📝 Ví Dụ Code Mẫu

### IPage Interface

```csharp
// Forms/Common/IPage.cs
namespace QLTN.Forms.Common
{
    public interface IPage
    {
        string Title { get; }
        void LoadData();
        void RefreshData();
    }
}
```

### MainSystemForm với Sidebar

```csharp
// Forms/MainSystemForm.cs
namespace QLTN.Forms
{
    public partial class MainSystemForm : Form
    {
        private Panel _contentPanel;
        private SidebarControl _sidebarControl;
        
        public MainSystemForm()
        {
            InitializeComponent();
            InitializeLayout();
        }
        
        private void InitializeLayout()
        {
            _sidebarControl = new SidebarControl();
            _sidebarControl.Dock = DockStyle.Left;
            _sidebarControl.Width = 250;
            _sidebarControl.OnPageChanged += HandlePageChanged;
            Controls.Add(_sidebarControl);
            
            _contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10)
            };
            Controls.Add(_contentPanel);
        }
        
        private void HandlePageChanged(object sender, string pageName)
        {
            IPage page = pageName switch
            {
                "Dashboard" => new Dashboard.DashboardPage(),
                "Tenants" => new Tenants.TenantsPage(),
                "Contracts" => new Contracts.ContractsPage(),
                "Payments" => new Payments.PaymentsPage(),
                "Reports" => new Reports.ReportsPage(),
                "Settings" => new Settings.SettingsPage(),
                _ => null
            };
            
            if (page != null)
            {
                _contentPanel.Controls.Clear();
                page.LoadData();
                _contentPanel.Controls.Add((UserControl)page);
            }
        }
    }
}
```

### TenantService với Interface

```csharp
// Services/Tenants/ITenantService.cs
namespace QLTN.Services.Tenants
{
    public interface ITenantService
    {
        Task<PagedResult<TenantDto>> GetPagedAsync(TenantFilter filter, int page, int pageSize);
        Task<TenantDto> GetByIdAsync(int id);
        Task<int> CreateAsync(CreateTenantDto dto);
        Task UpdateAsync(int id, UpdateTenantDto dto);
        Task DeleteAsync(int id);
    }
}
```

### Migration Script

```sql
-- Database/Migrations/001_AddAdministrativeColumns.sql
USE [qltn]
GO

-- Add administrative columns to Houses
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('cannha') AND name = 'provinceCode')
BEGIN
    ALTER TABLE cannha ADD provinceCode INT NULL;
END
GO

-- ... (đã có trong add_administrative_columns.sql)
```

## ⚠️ Lưu Ý

1. **Tương thích ngược**: Giữ lại các field cũ (`diaChi`) để không break dữ liệu hiện tại
2. **Test kỹ lưỡng**: Mỗi phase cần test đầy đủ trước khi chuyển sang phase tiếp theo
3. **Commit từng phase**: Tách nhỏ commits để dễ rollback nếu cần
4. **Documentation**: Cập nhật README sau mỗi phase

## 📌 Bước Tiếp Theo

1. Bắt đầu với Phase 1: Chuẩn hoá Models
2. Test các thay đổi
3. Tiến hành Phase 2: Services
4. Cứ tiếp tục cho đến khi hoàn thành


