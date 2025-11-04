# 🧪 Hướng Dẫn Test N8n Webhook

## ✅ Bước 1: Kiểm Tra Setup

### 1.1 Kiểm tra trong n8n:
1. Mở workflow trong n8n: https://terrykoztest1.app.n8n.cloud
2. Kiểm tra workflow **ACTIVE** (có dấu ⚡ xanh)
3. Kiểm tra Gmail OAuth2 credentials đã được cấu hình

### 1.2 Webhook URLs của bạn:
```
✅ Request Code: https://terrykoztest1.app.n8n.cloud/webhook/email/request-code
✅ Verify Code:  https://terrykoztest1.app.n8n.cloud/webhook/email/verify-code
```

### 1.3 App.config đã cập nhật:
```xml
<add key="N8nBaseUrl" value="https://terrykoztest1.app.n8n.cloud/" />
<add key="N8nRequestVerificationPath" value="webhook/email/request-code" />
<add key="N8nVerifyCodePath" value="webhook/email/verify-code" />
<add key="EMAIL_CODE_TTL_MINUTES" value="5" />
<add key="GMAIL_FROM_EMAIL" value="binmin81@gmail.com" />
```

---

## 🚀 Bước 2: Test Webhook

### Option A: Test bằng PowerShell Script (Khuyến nghị)

```powershell
# Chạy trong PowerShell
.\test_n8n_webhooks.ps1
```

Script sẽ tự động:
- ✅ Test request verification code
- ✅ Hiển thị response
- ✅ Cho phép test verify code ngay lập tức
- ✅ Test các scenario: code đúng, code sai, rate limiting

### Option B: Test bằng cURL

#### Test Request Code:
```bash
curl -X POST https://terrykoztest1.app.n8n.cloud/webhook/email/request-code \
  -H "Content-Type: application/json" \
  -d '{
    "email": "test@example.com"
  }'
```

**Expected Response (Success):**
```json
{
  "success": true,
  "message": "Mã xác minh đã được gửi đến email của bạn",
  "expiresAtUtc": "2025-11-04T11:05:00.000Z",
  "expiresInSeconds": 300,
  "attemptsRemaining": 2
}
```

**Expected Response (Rate Limited):**
```json
{
  "success": false,
  "rateLimited": true,
  "message": "Bạn đã vượt quá giới hạn yêu cầu. Vui lòng thử lại sau 25 phút.",
  "remainingMinutes": 25,
  "attemptsRemaining": 0,
  "windowResetAt": "2025-11-04T11:30:00.000Z"
}
```

#### Test Verify Code:
```bash
curl -X POST https://terrykoztest1.app.n8n.cloud/webhook/email/verify-code \
  -H "Content-Type: application/json" \
  -d '{
    "email": "test@example.com",
    "code": "123456"
  }'
```

**Expected Response (Success):**
```json
{
  "success": true,
  "status": "success",
  "message": "Xác minh thành công!",
  "remainingSeconds": 287,
  "totalAttempts": 1
}
```

**Expected Response (Incorrect):**
```json
{
  "success": false,
  "status": "incorrect",
  "message": "Mã xác minh không chính xác.\nCòn 4 lần thử.",
  "attemptsRemaining": 4,
  "totalAttempts": 1
}
```

### Option C: Test bằng Postman

1. **Request Code Endpoint:**
   - Method: `POST`
   - URL: `https://terrykoztest1.app.n8n.cloud/webhook/email/request-code`
   - Headers: `Content-Type: application/json`
   - Body (raw JSON):
     ```json
     {
       "email": "your-email@gmail.com"
     }
     ```

2. **Verify Code Endpoint:**
   - Method: `POST`
   - URL: `https://terrykoztest1.app.n8n.cloud/webhook/email/verify-code`
   - Headers: `Content-Type: application/json`
   - Body (raw JSON):
     ```json
     {
       "email": "your-email@gmail.com",
       "code": "123456"
     }
     ```

---

## 🧪 Bước 3: Test Scenarios

### Test Case 1: Request Code Lần Đầu ✅
**Action:** Gửi request với email mới
**Expected:** 
- ✅ Response success = true
- ✅ Nhận được email với mã 6 số
- ✅ attemptsRemaining = 2/3

### Test Case 2: Request Code Lần 2 (Cooldown) ⏳
**Action:** Gửi request ngay sau lần 1
**Expected:**
- ⚠️ Response success = false
- ⚠️ Message: "Vui lòng đợi X giây..."
- ⚠️ cooldownSeconds > 0

### Test Case 3: Request Code Lần 3 ✅
**Action:** Đợi 60 giây, gửi request lại
**Expected:**
- ✅ Response success = true
- ✅ attemptsRemaining = 1/3

### Test Case 4: Request Code Lần 4 (Rate Limited) 🚫
**Action:** Gửi request lần 4
**Expected:**
- ❌ Response success = false
- ❌ rateLimited = true
- ❌ remainingMinutes ~ 30

### Test Case 5: Verify Code Đúng ✅
**Action:** Nhập mã đúng từ email
**Expected:**
- ✅ success = true
- ✅ status = "success"
- ✅ Message: "Xác minh thành công!"

### Test Case 6: Verify Code Sai ❌
**Action:** Nhập mã sai
**Expected:**
- ❌ success = false
- ❌ status = "incorrect"
- ❌ attemptsRemaining giảm dần (5 → 4 → 3...)

### Test Case 7: Verify Code Hết Hạn ⏱
**Action:** Đợi > 5 phút, verify code
**Expected:**
- ❌ success = false
- ❌ status = "expired"
- ❌ Message: "Mã xác minh đã hết hạn..."

### Test Case 8: Verify Code Quá Nhiều Lần ⚠️
**Action:** Nhập sai 5 lần
**Expected:**
- ❌ success = false
- ❌ status = "too_many_attempts"
- ❌ Message: "Bạn đã nhập sai quá nhiều lần..."

---

## 🔍 Bước 4: Debug Khi Có Lỗi

### Lỗi 1: "Workflow not found" / 404
**Nguyên nhân:** Workflow chưa Active hoặc URL sai
**Giải pháp:**
1. Vào n8n workflow
2. Click nút "Active" (phải thấy ⚡ xanh)
3. Verify webhook URLs trong workflow settings

### Lỗi 2: "Gmail send failed"
**Nguyên nhân:** Gmail OAuth2 chưa cấu hình
**Giải pháp:**
1. Vào node "Send Verification Email"
2. Click "Credentials" → Select/Create Gmail OAuth2
3. Authorize Google account
4. Test lại

### Lỗi 3: Email không nhận được
**Nguyên nhân:** Có thể trong spam hoặc email sai
**Giải pháp:**
1. Check spam folder
2. Verify email address đúng format
3. Check n8n execution history:
   - Vào "Executions" bên trái
   - Xem execution vừa chạy
   - Check node "Send Verification Email" có error không

### Lỗi 4: "Static data not accessible"
**Nguyên nhân:** Workflow settings chưa enable static data
**Giải pháp:**
1. Vào Workflow Settings
2. Enable "Static Data"
3. Save và test lại

### Lỗi 5: Code không match
**Nguyên nhân:** Đang test với code cũ hoặc sai email
**Giải pháp:**
1. Request code mới
2. Dùng đúng email đã request
3. Nhập đúng 6 chữ số từ email

---

## 📊 Bước 5: Monitor & Verify

### Trong n8n:
1. Mở "Executions" (bên trái)
2. Xem list executions:
   - ✅ Xanh = Success
   - ❌ Đỏ = Error
3. Click vào execution để xem chi tiết từng node
4. Check data flow qua mỗi node

### Trong App C#:
1. Build solution
2. Run app
3. Test forgot password flow:
   - Nhập email
   - Kiểm tra countdown timer
   - Nhập mã xác minh
   - Verify thành công

---

## 🎯 Checklist Hoàn Chỉnh

### Setup n8n:
- [ ] Workflow đã Active (⚡ xanh)
- [ ] Gmail OAuth2 đã authorize
- [ ] Webhook URLs đúng
- [ ] Static Data enabled

### Test Webhooks:
- [ ] Request code thành công
- [ ] Nhận được email với mã 6 số
- [ ] Countdown timer chạy đúng
- [ ] Verify code đúng → success
- [ ] Verify code sai → show error + attempts remaining
- [ ] Rate limiting hoạt động (3 lần/30p)
- [ ] Cooldown hoạt động (60s)

### Test trong App:
- [ ] FormForgotPassword gửi request thành công
- [ ] FormVerification hiển thị countdown
- [ ] FormVerification hiển thị rate limit info
- [ ] Verify thành công → chuyển FormResetPassword
- [ ] Reset password thành công → quay Login

---

## 🆘 Support

Nếu gặp vấn đề:

1. **Check n8n execution history** - Xem node nào bị lỗi
2. **Test bằng PowerShell script** - Script hiển thị chi tiết response
3. **Check Gmail quotas** - Google có giới hạn số email/ngày
4. **Verify credentials** - OAuth2 token có thể expire

---

## 📞 Quick Commands

```powershell
# Test webhook
.\test_n8n_webhooks.ps1

# Build app
msbuild QLTN.sln

# Run app
.\bin\Debug\QLTN.exe
```

---

**✨ Tất cả đã sẵn sàng!**

Bắt đầu test từ PowerShell script, sau đó test trong app C# để verify toàn bộ flow hoạt động! 🚀

