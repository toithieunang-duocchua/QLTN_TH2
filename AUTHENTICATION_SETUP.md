# Hướng Dẫn Setup Hệ Thống Authentication QLTN

## Tổng Quan
Hệ thống authentication đã được hoàn thiện với đầy đủ các tính năng:
- ✅ Login với validation đầy đủ
- ✅ Register với kiểm tra độ mạnh mật khẩu
- ✅ Forgot Password với email verification
- ✅ Show/Hide Password
- ✅ Caps Lock warning
- ✅ Countdown timer 5:00 -> 0:00
- ✅ Rate limiting (3 lần/30 phút)
- ✅ Session management (auto-logout sau 1 phút)
- ✅ N8n workflow integration

## Flow Hoàn Chỉnh

```
1. START
   ↓
2. Login Page
   ├─→ Đăng nhập thành công → Main System
   ├─→ Quên mật khẩu → Forgot Password Flow
   └─→ Đăng ký → Register Page
       ↓
3. Register Page
   ├─→ Đăng ký thành công → Quay lại Login
   └─→ Quay lại Login
       ↓
4. Forgot Password Flow
   ├─→ Nhập email → Gửi mã xác minh
   ├─→ Nhập mã 6 số (có countdown 5:00)
   ├─→ Xác minh thành công → Reset Password
   └─→ Đặt mật khẩu mới → Quay lại Login
       ↓
5. Main System
   ├─→ Account → Xem thông tin tài khoản
   ├─→ Sign Out → Logout → Quay lại Login
   └─→ Auto-logout sau 1 phút không hoạt động
```

## Setup N8n Workflow

### 1. Import Workflow
Import file `n8n/QLTN - Email Verification (Enhanced).json` vào n8n của bạn.

### 2. Cấu Hình Gmail OAuth2
1. Vào Google Cloud Console
2. Tạo OAuth 2.0 credentials
3. Thêm scope: `https://www.googleapis.com/auth/gmail.send`
4. Cấu hình trong n8n:
   - Mở node "Send Verification Email"
   - Chọn Gmail OAuth2 credential
   - Authorize account

### 3. Cấu Hình App.config

```xml
<appSettings>
  <!-- N8n Configuration -->
  <add key="N8nBaseUrl" value="https://your-n8n-instance.com/" />
  <add key="N8nRequestVerificationPath" value="webhook/email/request-code" />
  <add key="N8nVerifyCodePath" value="webhook/email/verify-code" />
  <add key="N8nApiKey" value="your-api-key" /> <!-- Optional -->
  
  <!-- Email Settings -->
  <add key="GMAIL_FROM_EMAIL" value="your-email@gmail.com" />
  <add key="EMAIL_CODE_TTL_MINUTES" value="5" />
</appSettings>
```

### 4. Activate Workflow
1. Mở workflow trong n8n
2. Click "Active" để bật workflow
3. Webhook URLs sẽ được tạo tự động:
   - Request Code: `https://your-n8n.com/webhook/email/request-code`
   - Verify Code: `https://your-n8n.com/webhook/email/verify-code`

## Tính Năng Chi Tiết

### 1. Login Page
- **Show/Hide Password**: Click icon con mắt bên cạnh password field
- **Caps Lock Warning**: Tự động hiện cảnh báo khi Caps Lock bật
- **Validation**: 
  - Số điện thoại: Đúng 10 chữ số, bắt đầu bằng 0
  - Password: Không được để trống
- **Error Display**: Hiển thị lỗi rõ ràng, highlight field lỗi

### 2. Register Page
- **Show/Hide Password**: Click icon con mắt
- **Caps Lock Warning**: Tự động detect
- **Password Strength Meter**:
  - 🔴 Yếu: < 8 ký tự hoặc thiếu điều kiện
  - 🟡 Trung bình: 8-11 ký tự với 3-4 điều kiện
  - 🟢 Mạnh: ≥12 ký tự với đầy đủ chữ hoa, thường, số, ký tự đặc biệt
- **Validation**:
  - Họ tên: Không được trống
  - Số điện thoại: 10 chữ số, bắt đầu bằng 0, chưa tồn tại
  - Email: Format hợp lệ, chưa tồn tại (optional)
  - Password: Độ mạnh ≥ Trung bình
  - Terms: Phải đồng ý điều khoản

### 3. Forgot Password Flow

#### 3.1 Nhập Email (FormForgotPassword)
- Validation email format
- Kiểm tra email tồn tại trong hệ thống
- Gửi mã xác minh qua n8n workflow

#### 3.2 Xác Minh Mã (FormVerification)
**Countdown Timer:**
- Hiển thị 5:00 khi bắt đầu
- Đếm ngược 4:59 → 4:58 → ... → 0:00
- Đổi màu theo thời gian:
  - 🔵 Xanh dương: > 2 phút
  - 🟡 Cam: 1-2 phút
  - 🔴 Đỏ: < 1 phút
- Disable nút "Xác minh" khi hết giờ

**Rate Limiting:**
- Chỉ cho phép gửi lại 3 lần/30 phút
- Hiển thị số lần còn lại: "📊 Số lần gửi lại còn: 2/3"
- Khi hết lượt: "⚠ Bạn đã hết lượt gửi lại. Vui lòng thử lại sau X phút"
- Hiển thị thời gian đếm ngược reset: "⏱ Giới hạn gửi lại: còn 25 phút"

**Brute Force Protection:**
- Tối đa 5 lần nhập sai
- Hiển thị số lần còn: "Mã xác minh không chính xác. Còn 3 lần thử"
- Sau 5 lần sai: Phải request mã mới

#### 3.3 Đặt Lại Mật Khẩu (FormResetPassword)
- Password strength meter
- Confirm password matching
- Validation đầy đủ

### 4. Session Management
- **Auto-logout**: Tự động đăng xuất sau 1 phút không hoạt động
- **Activity Detection**: 
  - Mouse movement
  - Keyboard input
  - Mouse clicks
- **Idle Timer**: Check mỗi 5 giây
- **Warning**: Hiển thị thông báo trước khi logout
- **Manual Logout**: Click "Sign Out" trong sidebar

## N8n Workflow Details

### Rate Limiting Logic
```javascript
// 3 requests per 30 minutes
const RATE_LIMIT_WINDOW = 30 * 60 * 1000; // 30 phút
const MAX_REQUESTS = 3; // 3 lần request
const COOLDOWN = 60 * 1000; // 60 giây cooldown giữa các request

// Response khi rate limited:
{
  "success": false,
  "rateLimited": true,
  "message": "Bạn đã vượt quá giới hạn yêu cầu...",
  "remainingMinutes": 25,
  "attemptsRemaining": 0,
  "windowResetAt": "2025-11-04T10:30:00Z"
}
```

### Verification Code Logic
```javascript
// Code: 6 chữ số ngẫu nhiên
// TTL: 5 phút (configurable)
// Brute force protection: Max 5 verify attempts

// Response structure:
{
  "success": true,
  "status": "success|expired|incorrect|not_requested",
  "message": "...",
  "remainingSeconds": 287,
  "attemptsRemaining": 2
}
```

### Email Template
Email gửi đi bao gồm:
- Mã xác minh 6 số với font lớn, dễ đọc
- Thời hạn hiệu lực (5 phút)
- Cảnh báo bảo mật
- Số lần request còn lại (nếu < 3)
- Design responsive, đẹp mắt

## Testing Checklist

### ✅ Login Flow
- [ ] Đăng nhập thành công với credentials hợp lệ
- [ ] Show/hide password hoạt động
- [ ] Caps Lock warning hiển thị đúng
- [ ] Validation lỗi hiển thị rõ ràng
- [ ] Chuyển sang Main System sau khi login

### ✅ Register Flow
- [ ] Đăng ký tài khoản mới thành công
- [ ] Password strength meter chính xác
- [ ] Show/hide password hoạt động
- [ ] Caps Lock warning hiển thị
- [ ] Validation đầy đủ (phone, email, password)
- [ ] Kiểm tra duplicate phone/email
- [ ] Terms checkbox bắt buộc
- [ ] Quay lại Login sau khi đăng ký

### ✅ Forgot Password Flow
- [ ] Nhập email, gửi mã thành công
- [ ] Countdown timer chạy đúng 5:00 -> 0:00
- [ ] Màu sắc timer đổi theo thời gian
- [ ] Nhập mã đúng → chuyển Reset Password
- [ ] Nhập mã sai → hiển thị lỗi + số lần còn
- [ ] Sau 5 lần sai → yêu cầu mã mới
- [ ] Rate limiting: 3 lần request/30 phút
- [ ] Hiển thị số lần request còn lại
- [ ] Gửi lại mã → reset countdown
- [ ] Đặt mật khẩu mới thành công
- [ ] Quay lại Login sau reset password

### ✅ Session Management
- [ ] Idle timeout hoạt động (1 phút)
- [ ] Activity detection (mouse, keyboard)
- [ ] Auto-logout với notification
- [ ] Manual logout hoạt động
- [ ] Quay lại Login sau logout

### ✅ Main System
- [ ] Hiển thị đúng sau login
- [ ] Account info hiển thị
- [ ] Sign Out button hoạt động
- [ ] Auto-logout sau 1 phút idle

## Troubleshooting

### N8n Workflow không hoạt động
1. Kiểm tra workflow đã Active chưa
2. Kiểm tra Gmail OAuth2 credentials
3. Kiểm tra webhook URLs trong App.config
4. Xem execution history trong n8n để debug

### Email không gửi được
1. Kiểm tra Gmail OAuth2 authorized
2. Kiểm tra email từ còn quota không
3. Kiểm tra spam folder
4. Verify GMAIL_FROM_EMAIL trong App.config

### Countdown timer không chạy
1. Kiểm tra Timer đã Start chưa
2. Xem console log để debug
3. Kiểm tra form chưa bị dispose

### Auto-logout không hoạt động
1. Kiểm tra IdleTimeoutManager được khởi tạo
2. Verify timeout setting (1 phút)
3. Kiểm tra events được hook đúng
4. Test với mouse/keyboard activity

## Best Practices

### Security
- ✅ Password hashing với BCrypt
- ✅ Rate limiting để chống brute force
- ✅ Email verification cho forgot password
- ✅ Session timeout
- ✅ Input validation và sanitization

### UX
- ✅ Show/hide password
- ✅ Password strength indicator
- ✅ Caps Lock warning
- ✅ Clear error messages
- ✅ Loading states
- ✅ Countdown timer
- ✅ Rate limit feedback

### Performance
- ✅ Async operations
- ✅ Efficient timer intervals
- ✅ Proper dispose patterns
- ✅ Memory leak prevention

## Maintenance

### Logs
- Check n8n execution history
- Monitor email sending success rate
- Track rate limiting hits
- Review session timeout frequency

### Updates
- Update email templates theo branding
- Điều chỉnh timeout nếu cần (hiện tại 1 phút)
- Thay đổi rate limit nếu user phản hồi

## Liên Hệ Support

Nếu gặp vấn đề, vui lòng:
1. Kiểm tra execution history trong n8n
2. Xem Application logs
3. Test từng component riêng lẻ
4. Verify configuration trong App.config

---

**Version**: 1.0.0  
**Last Updated**: 2025-11-04  
**Author**: QLTN Development Team

