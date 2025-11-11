# Trang Vân Tay (Plumeria)

## 1. Kiến trúc tổng quan
- Mục tiêu: mời khách thuê lấy vân tay qua Google Form, cập nhật trạng thái trong WinForms, đồng bộ n8n (tùy chọn).
- Dòng dữ liệu: WinForms → Apps Script Web App → Email + Google Form/Sheet → Sheet ghi tab `QLTN_Fingerprint_Appointments` → (tùy chọn) n8n Webhook → về lại WinForms qua bảng `fingerprint_enrollments`.

### Các thành phần chính
| Thành phần | File / vị trí |
| ---------- | ------------- |
| UI Admin | `Forms/UcFingerprint.cs`, host bởi `Forms/FormFingerprint.cs` |
| Service DB | `Services/FingerprintEnrollmentService.cs` |
| HTTP Apps Script | `Services/FingerprintInviteService.cs` |
| Config | `App.config` (các key `GOOGLE_*`, `HOUSE_NAME`, `N8N_WEBHOOK_URL`) |
| SQL schema | `Database/patch_2025-11-10_fingerprint.sql` |
| Google Apps Script | `Scripts/google_fingerprint_app.gs` |
| n8n Flow mẫu | `n8n_workflows.json` (workflow `Plumeria Fingerprint Webhook`) |

## 2. Database
1. Chạy script `Database/patch_2025-11-10_fingerprint.sql` trên SQL Server `qltn`.
2. Đẩy danh sách phòng/khách đang thuê từ Sheet “apple” về bảng:
   - `dbo.rooms`: chỉ cần `roomCode` và `house='Plumeria'`.
   - `dbo.tenants`: map sang `roomId`.
3. Bảng `dbo.fingerprint_enrollments` chứa trạng thái (NOT_SET/INVITED/ENROLLED/CONFLICT). Các nút trong UI chỉ cập nhật bảng này.

## 3. WinForms – UcFingerprint
### Điều hướng
- `FormMainSystem` có thêm nút sidebar **Vân tay** → `FormFingerprint`.
- `FormFingerprint` chỉ là vỏ chứa `UcFingerprint`.

### Layout & hành vi
- Bộ lọc (`cboRoom`, `txtTenant`, `btnRefresh`).
- Các nút hành động: `btnSendInvite`, `btnMarkInvited`, `btnMarkEnrolled`, `btnMarkNotEnrolled`.
- Lưới `dgvFingerprint`: Room, TenantName, Email, Phone, Status, LastInviteAt, LastUpdateAt.
- Chỉ show/ghi cho `HOUSE_NAME` từ `App.config` (mặc định Plumeria).

### Luồng gửi form
1. Chọn dòng → **Gửi form**.
2. `FingerprintInviteService` POST JSON tới Apps Script Web App.
3. Nếu `{ ok: true, prefillUrl }` → cập nhật DB: `status=INVITED`, `lastInviteAt=GETDATE()`.
4. Pop-up hiển thị prefill URL để admin có thể gửi lại thủ công nếu cần.

### Thiết lập
- Update `App.config`:
  ```xml
  <add key="GOOGLE_APPS_SCRIPT_INVITE_URL" value="https://script.google.com/macros/s/.../exec" />
  <add key="GOOGLE_FORM_PUBLIC_URL" value="https://docs.google.com/forms/d/.../viewform" />
  <add key="HOUSE_NAME" value="Plumeria" />
  <add key="N8N_WEBHOOK_URL" value="https://example.n8n.cloud/webhook/fingerprint" />
  ```
- Không bỏ trống `GOOGLE_APPS_SCRIPT_INVITE_URL`, nếu không nút gửi form sẽ báo lỗi.

## 4. Google Apps Script
File mẫu: `Scripts/google_fingerprint_app.gs`.

### Chuẩn bị Google Sheet
1. Sheet `apple`: cột A=room, B=fullName, C=email, D=phone.
2. Sheet `QLTN_Fingerprint_Appointments` với các cột:
   ```
   timestamp | house | room | slotLabel | slotStart | slotEnd |
   date | fullName | email | phone | note | status | adminRemark | conflictWith
   ```

### Google Form
- Tạo các câu hỏi: Họ và tên, Email, Số điện thoại, Phòng (dropdown – gọi `refreshRoomChoicesFromApple()`), Ngày hẹn, Khung giờ (4 lựa chọn), Ghi chú.
- Destination: chính spreadsheet.
- Prefill URL sinh từ điểm `doPost`.

### Apps Script functions
- `setupPlumeria()`: gọi một lần để tạo form/sheet mặc định.
- `refreshRoomChoicesFromApple()`: đọc sheet `apple` để cập nhật dropdown phòng.
- `doPost(e)`: nhận JSON từ WinForms, tạo prefill URL, gửi email mời (từ Gmail API), trả `{ ok, prefillUrl }`.
- `onSubmit(e)`: chạy khi Form submit → ghi sheet `QLTN_Fingerprint_Appointments`, chuẩn hóa slot (start/end), chống trùng (room + date + slot → status=CONFLICT + email admin), POST sang `N8N_WEBHOOK_URL` nếu có.

Triển khai:
1. Dán code vào Apps Script IDE.
2. Deploy Web App (Execute as: Me, Access: Anyone with link) → copy URL cập nhật vào `App.config`.
3. Chạy `setupPlumeria()` và `refreshRoomChoicesFromApple()` lần đầu.

## 5. n8n Webhook (tùy chọn)
- Workflow mẫu `Plumeria Fingerprint Webhook` trong `n8n_workflows.json`.
- Payload đầu vào đúng định dạng:
  ```json
  {
    "house":"Plumeria",
    "room":"P203",
    "date":"2025-11-20T00:00:00.000Z",
    "slotLabel":"Sáng (06:00–09:00)",
    "start":"06:00",
    "end":"09:00",
    "fullName":"Nguyễn Văn A",
    "email":"a@example.com",
    "phone":"090...",
    "note":"",
    "status":"Pending|Conflict",
    "timestamp":"2025-11-10T02:12:34.000Z"
  }
  ```
- Có thể thêm node gửi email/SMS khi nhận webhook.

## 6. Checklist nghiệm thu
- [ ] Form Google đúng trường, dropdown phòng lấy từ `apple`.
- [ ] WinForms gửi mời thành công, email chứa link prefill.
- [ ] Submit → ghi sheet tab `QLTN_Fingerprint_Appointments` + slot chuẩn hóa.
- [ ] Trùng room+date+slot → status CONFLICT + email admin.
- [ ] Từ WinForms đổi trạng thái được: `NOT_SET`, `INVITED`, `ENROLLED`.
- [ ] (Tuỳ chọn) n8n nhận payload sau mỗi submit.

