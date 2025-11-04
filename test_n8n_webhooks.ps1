# Script test N8n Email Verification Webhooks
# Chạy bằng PowerShell

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "TEST N8N EMAIL VERIFICATION WEBHOOKS" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

$baseUrl = "https://terrykoztest1.app.n8n.cloud"
$requestCodeUrl = "$baseUrl/webhook/email/request-code"
$verifyCodeUrl = "$baseUrl/webhook/email/verify-code"

# Test email - Thay đổi thành email thật của bạn
$testEmail = Read-Host "Nhập email để test (ví dụ: test@example.com)"

Write-Host ""
Write-Host "URLs đang test:" -ForegroundColor Yellow
Write-Host "  Request Code: $requestCodeUrl"
Write-Host "  Verify Code:  $verifyCodeUrl"
Write-Host ""

# Test 1: Request Verification Code
Write-Host "TEST 1: Request Verification Code" -ForegroundColor Green
Write-Host "Payload: { email: '$testEmail' }" -ForegroundColor Gray
Write-Host ""

try {
    $requestBody = @{
        email = $testEmail
    } | ConvertTo-Json

    Write-Host "Đang gửi request..." -ForegroundColor Yellow
    
    $response = Invoke-WebRequest -Uri $requestCodeUrl -Method POST -ContentType "application/json" -Body $requestBody -UseBasicParsing

    Write-Host "[THÀNH CÔNG] Status Code: $($response.StatusCode)" -ForegroundColor Green
    Write-Host ""
    Write-Host "Response:" -ForegroundColor Cyan
    Write-Host $response.Content -ForegroundColor White
    Write-Host ""
    
    # Parse response
    $responseJson = $response.Content | ConvertFrom-Json
    
    if ($responseJson.success) {
        Write-Host "[OK] Mã đã được tạo!" -ForegroundColor Green
        
        if ($responseJson.code) {
            $verificationCode = $responseJson.code
            Write-Host ""
            Write-Host "Mã xác minh: $verificationCode" -ForegroundColor Yellow
            Write-Host "Hết hạn sau: $($responseJson.expiresInSeconds) giây" -ForegroundColor Gray
            Write-Host "Số lần còn lại: $($responseJson.attemptsRemaining)/3" -ForegroundColor Gray
            Write-Host ""
            
            # Hỏi user
            $testVerify = Read-Host "Bạn có muốn test verify code không? (Y/N)"
            
            if ($testVerify -eq "Y" -or $testVerify -eq "y") {
                Write-Host ""
                Write-Host "TEST 2: Verify Code" -ForegroundColor Green
                Write-Host ""
                
                Write-Host "Chọn option:" -ForegroundColor Yellow
                Write-Host "  1. Dùng code từ response: $verificationCode"
                Write-Host "  2. Nhập code từ email"
                Write-Host "  3. Test code sai"
                Write-Host ""
                
                $option = Read-Host "Chọn option (1/2/3)"
                
                $codeToTest = $verificationCode
                
                if ($option -eq "1") {
                    $codeToTest = $verificationCode
                } elseif ($option -eq "2") {
                    $codeToTest = Read-Host "Nhập code từ email"
                } elseif ($option -eq "3") {
                    $codeToTest = "000000"
                }
                
                $verifyBody = @{
                    email = $testEmail
                    code = $codeToTest
                } | ConvertTo-Json

                Write-Host ""
                Write-Host "Đang verify code: $codeToTest..." -ForegroundColor Yellow
                
                try {
                    $verifyResponse = Invoke-WebRequest -Uri $verifyCodeUrl -Method POST -ContentType "application/json" -Body $verifyBody -UseBasicParsing

                    Write-Host "[THÀNH CÔNG] Đã nhận response!" -ForegroundColor Green
                    Write-Host ""
                    Write-Host "Response:" -ForegroundColor Cyan
                    Write-Host $verifyResponse.Content -ForegroundColor White
                    Write-Host ""
                    
                    $verifyJson = $verifyResponse.Content | ConvertFrom-Json
                    
                    if ($verifyJson.success) {
                        Write-Host "[THÀNH CÔNG] XÁC MINH THÀNH CÔNG!" -ForegroundColor Green
                        Write-Host "Trạng thái: $($verifyJson.status)" -ForegroundColor Cyan
                        Write-Host "Thông báo: $($verifyJson.message)" -ForegroundColor White
                    } else {
                        Write-Host "[THẤT BẠI] XÁC MINH THẤT BẠI" -ForegroundColor Red
                        Write-Host "Trạng thái: $($verifyJson.status)" -ForegroundColor Yellow
                        Write-Host "Thông báo: $($verifyJson.message)" -ForegroundColor White
                        if ($verifyJson.attemptsRemaining) {
                            Write-Host "Lần thử còn lại: $($verifyJson.attemptsRemaining)/5" -ForegroundColor Yellow
                        }
                    }
                    
                } catch {
                    Write-Host ""
                    Write-Host "[LỖI] VERIFY THẤT BẠI!" -ForegroundColor Red
                    Write-Host "Lỗi: $($_.Exception.Message)" -ForegroundColor Red
                    
                    if ($_.Exception.Response) {
                        try {
                            $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
                            $responseBody = $reader.ReadToEnd()
                            Write-Host "Response: $responseBody" -ForegroundColor Yellow
                            $reader.Close()
                        } catch {
                            Write-Host "Không đọc được error response" -ForegroundColor Gray
                        }
                    }
                }
            }
        } else {
            Write-Host ""
            Write-Host "[THÔNG TIN] Mã không có trong response (đã được gửi qua email)" -ForegroundColor Yellow
            Write-Host "Kiểm tra email: $testEmail" -ForegroundColor Cyan
        }
    } else {
        Write-Host ""
        Write-Host "[THẤT BẠI] Request không thành công" -ForegroundColor Yellow
        Write-Host "Thông báo: $($responseJson.message)" -ForegroundColor White
        
        if ($responseJson.rateLimited) {
            Write-Host ""
            Write-Host "[GIỚI HẠN TỐC ĐỘ]" -ForegroundColor Red
            Write-Host "Số phút còn lại: $($responseJson.remainingMinutes)" -ForegroundColor Yellow
        }
        
        if ($responseJson.cooldownSeconds) {
            Write-Host ""
            Write-Host "[THỜI GIAN CHỜ]" -ForegroundColor Yellow
            Write-Host "Đợi $($responseJson.cooldownSeconds) giây" -ForegroundColor White
        }
    }
    
} catch {
    Write-Host ""
    Write-Host "[LỖI] REQUEST THẤT BẠI!" -ForegroundColor Red
    Write-Host "Thông báo lỗi: $($_.Exception.Message)" -ForegroundColor Red
    
    if ($_.Exception.Response) {
        $statusCode = $_.Exception.Response.StatusCode.value__
        Write-Host "Mã trạng thái: $statusCode" -ForegroundColor Yellow
        
        try {
            $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
            $responseBody = $reader.ReadToEnd()
            Write-Host "Response Body: $responseBody" -ForegroundColor White
            $reader.Close()
        } catch {
            Write-Host "Không đọc được error response body" -ForegroundColor Gray
        }
    }
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "KIỂM TRA TRONG N8N:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "1. Mở n8n workflow" -ForegroundColor White
Write-Host "2. Vào 'Executions' (bên trái)" -ForegroundColor White
Write-Host "3. Xem execution history vừa chạy" -ForegroundColor White
Write-Host "4. Kiểm tra từng node để debug nếu có lỗi" -ForegroundColor White
Write-Host ""

Write-Host "Nhấn Enter để thoát..."
Read-Host
