-- Script cập nhật thông tin tài khoản VietQR
-- Tên tài khoản: PHAM HOAI THUONG
-- Số tài khoản: 1031939610

-- Cập nhật hoặc thêm cấu hình AccountName
IF EXISTS (SELECT 1 FROM VietQRConfig WHERE ConfigKey = 'VietQR_AccountName' AND IsActive = 1)
BEGIN
    UPDATE VietQRConfig 
    SET ConfigValue = N'PHAM HOAI THUONG',
        UpdatedAt = GETDATE()
    WHERE ConfigKey = 'VietQR_AccountName' AND IsActive = 1;
END
ELSE
BEGIN
    INSERT INTO VietQRConfig (ConfigKey, ConfigValue, IsActive, CreatedAt, UpdatedAt)
    VALUES ('VietQR_AccountName', N'PHAM HOAI THUONG', 1, GETDATE(), GETDATE());
END

-- Cập nhật hoặc thêm cấu hình AccountNo
IF EXISTS (SELECT 1 FROM VietQRConfig WHERE ConfigKey = 'VietQR_AccountNo' AND IsActive = 1)
BEGIN
    UPDATE VietQRConfig 
    SET ConfigValue = '1031939610',
        UpdatedAt = GETDATE()
    WHERE ConfigKey = 'VietQR_AccountNo' AND IsActive = 1;
END
ELSE
BEGIN
    INSERT INTO VietQRConfig (ConfigKey, ConfigValue, IsActive, CreatedAt, UpdatedAt)
    VALUES ('VietQR_AccountNo', '1031939610', 1, GETDATE(), GETDATE());
END

-- Kiểm tra kết quả
SELECT ConfigKey, ConfigValue, IsActive, UpdatedAt
FROM VietQRConfig
WHERE ConfigKey IN ('VietQR_AccountName', 'VietQR_AccountNo')
ORDER BY ConfigKey;

PRINT 'Đã cập nhật thông tin tài khoản VietQR thành công!';
PRINT 'Tên tài khoản: PHAM HOAI THUONG';
PRINT 'Số tài khoản: 1031939610';

