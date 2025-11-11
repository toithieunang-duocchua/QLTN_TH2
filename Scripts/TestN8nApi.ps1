param(
    [string]$Email = "terrykote.test.api@gmail.com"
)

$baseUrl = "https://terrykoztest1.app.n8n.cloud"
$requestUrl = "$baseUrl/webhook/email/request-code"
$verifyUrl = "$baseUrl/webhook/email/verify-code"

Write-Host "Kiểm tra API request-code với email: $Email" -ForegroundColor Cyan

try {
    $requestBody = @{ email = $Email } | ConvertTo-Json
    $requestResponse = Invoke-WebRequest -Method Post -Uri $requestUrl -ContentType "application/json" -Body $requestBody -UseBasicParsing

    Write-Host "Status request-code: $($requestResponse.StatusCode)" -ForegroundColor Green
    Write-Host "Response request-code (Content-Length: $($requestResponse.Headers['Content-Length']))" -ForegroundColor Yellow
    if ([string]::IsNullOrWhiteSpace($requestResponse.Content)) {
        Write-Host "(Body rỗng)" -ForegroundColor DarkGray
        Write-Host "RawContent:" -ForegroundColor Yellow
        Write-Host $requestResponse.RawContent
    } else {
        Write-Host $requestResponse.Content
    }

    $requestJson = $null
    try {
        $requestJson = $requestResponse.Content | ConvertFrom-Json
    } catch {
        Write-Host "Không parse được JSON từ response request-code" -ForegroundColor Red
    }

    if ($requestJson -and $requestJson.success -and $requestJson.code) {
        $code = $requestJson.code
        Write-Host "Mã xác minh nhận được: $code" -ForegroundColor Magenta

        $verifyBody = @{ email = $Email; code = $code } | ConvertTo-Json
        try {
            $verifyResponse = Invoke-WebRequest -Method Post -Uri $verifyUrl -ContentType "application/json" -Body $verifyBody -UseBasicParsing
            Write-Host "Status verify-code: $($verifyResponse.StatusCode)" -ForegroundColor Green
            Write-Host "Response verify-code (Content-Length: $($verifyResponse.Headers['Content-Length']))" -ForegroundColor Yellow
            if ([string]::IsNullOrWhiteSpace($verifyResponse.Content)) {
                Write-Host "(Body rỗng)" -ForegroundColor DarkGray
                Write-Host "RawContent:" -ForegroundColor Yellow
                Write-Host $verifyResponse.RawContent
            } else {
                Write-Host $verifyResponse.Content
            }
        } catch {
            Write-Host "Verify code thất bại: $($_.Exception.Message)" -ForegroundColor Red
            if ($_.Exception.Response) {
                $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
                $errorContent = $reader.ReadToEnd()
                $reader.Close()
                Write-Host "Response lỗi verify:" -ForegroundColor Red
                Write-Host $errorContent
            }
        }
    }
    elseif ($requestJson) {
        Write-Host "Request-code trả về nhưng không có mã trực tiếp." -ForegroundColor Yellow
        if ($requestJson.message) {
            Write-Host "Thông báo: $($requestJson.message)" -ForegroundColor Yellow
        }
        if ($requestJson.cooldownSeconds) {
            Write-Host "Cooldown: $($requestJson.cooldownSeconds) giây" -ForegroundColor Yellow
        }
        if ($requestJson.remainingMinutes) {
            Write-Host "Còn $($requestJson.remainingMinutes) phút tới khi reset giới hạn." -ForegroundColor Yellow
        }
    }
    else {
        Write-Host "Không nhận được JSON từ API request-code." -ForegroundColor Yellow
    }

    # Kiểm tra verify-code với mã sai để đảm bảo API phản hồi lỗi đúng
    $dummyVerifyBody = @{ email = $Email; code = '000000' } | ConvertTo-Json
    Write-Host "\nTest verify-code với mã sai (000000)" -ForegroundColor Cyan
    try {
        $dummyVerifyResponse = Invoke-WebRequest -Method Post -Uri $verifyUrl -ContentType "application/json" -Body $dummyVerifyBody -UseBasicParsing
        Write-Host "Status verify-code (mã sai): $($dummyVerifyResponse.StatusCode)" -ForegroundColor Green
        Write-Host "Response verify-code (mã sai):" -ForegroundColor Yellow
        if ([string]::IsNullOrWhiteSpace($dummyVerifyResponse.Content)) {
            Write-Host "(Body rỗng)" -ForegroundColor DarkGray
            Write-Host $dummyVerifyResponse.RawContent
        } else {
            Write-Host $dummyVerifyResponse.Content
        }
    } catch {
        Write-Host "Verify-code (mã sai) phản hồi lỗi mong đợi: $($_.Exception.Message)" -ForegroundColor Green
        if ($_.Exception.Response) {
            $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
            $errorContent = $reader.ReadToEnd()
            $reader.Close()
            Write-Host "Response verify-code (mã sai):" -ForegroundColor Yellow
            Write-Host $errorContent
        }
    }

} catch {
    Write-Host "Request-code lỗi: $($_.Exception.Message)" -ForegroundColor Red
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        $errorContent = $reader.ReadToEnd()
        $reader.Close()
        Write-Host "Response lỗi:" -ForegroundColor Red
        Write-Host $errorContent
    }
}

