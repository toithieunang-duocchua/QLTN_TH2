/*
    Patch: 2025-11-11 HopDong status normalization.
    Purpose:
        - Làm sạch dữ liệu trạng thái hợp đồng bị lỗi encoding (Da h?y, Dang hi?u l?c, ...).
        - Cho phép đồng thời dạng không dấu (Da huy) và có dấu chuẩn (Đã hủy) để tránh lỗi Check Constraint.
    Cách dùng:
        1. Chạy script này sau khi restore schema gốc (cnpm_main_qltn.sql).
        2. Sau đó có thể import dữ liệu mẫu sample_data_plumeria.sql mà không còn văng lỗi CK__hopdong__trangTh__06CD04F7.
*/
SET NOCOUNT ON;

DECLARE @oldConstraint NVARCHAR(128) = N'CK__hopdong__trangTh__06CD04F7';
DECLARE @newConstraint NVARCHAR(128) = N'CK_hopdong_trangThai_clean';

IF EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = @oldConstraint
      AND parent_object_id = OBJECT_ID(N'dbo.hopdong')
)
BEGIN
    PRINT N'Dang chuẩn hóa dữ liệu trạng thái hopdong trước khi thay constraint...';

    UPDATE dbo.hopdong
    SET trangThai =
        CASE
            WHEN trangThai IN (N'Da h?y', N'Đã hủy') THEN N'Da huy'
            WHEN trangThai IN (N'Da k?t th?c', N'Đã kết thúc') THEN N'Da ket thuc'
            WHEN trangThai IN (N'Dang hi?u l?c', N'Đang hiệu lực') THEN N'Dang hieu luc'
            ELSE trangThai
        END
    WHERE trangThai IN (N'Da h?y', N'Đã hủy', N'Da k?t th?c', N'Đã kết thúc', N'Dang hi?u l?c', N'Đang hiệu lực');

    DECLARE @sql NVARCHAR(MAX) = N'ALTER TABLE dbo.hopdong DROP CONSTRAINT ' + QUOTENAME(@oldConstraint) + N';';
    EXEC sp_executesql @sql;
    PRINT N'Đã gỡ constraint cũ ' + @oldConstraint + N'.';
END

IF EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = @newConstraint
      AND parent_object_id = OBJECT_ID(N'dbo.hopdong')
)
BEGIN
    DECLARE @dropNew NVARCHAR(MAX) = N'ALTER TABLE dbo.hopdong DROP CONSTRAINT ' + QUOTENAME(@newConstraint) + N';';
    EXEC sp_executesql @dropNew;
    PRINT N'Drop constraint tạm ' + @newConstraint + N' để tạo lại.';
END

PRINT N'Tạo mới constraint trạng thái hopdong (chấp nhận cả có dấu & không dấu)...';
DECLARE @createSql NVARCHAR(MAX) = N'
ALTER TABLE dbo.hopdong WITH CHECK
ADD CONSTRAINT ' + QUOTENAME(@newConstraint) + N' CHECK (
    trangThai IN (
        N''Da huy'', N''Da ket thuc'', N''Dang hieu luc'',
        N''Đã hủy'', N''Đã kết thúc'', N''Đang hiệu lực''
    )
);
';
EXEC sp_executesql @createSql;

DECLARE @enableSql NVARCHAR(MAX) = N'ALTER TABLE dbo.hopdong CHECK CONSTRAINT ' + QUOTENAME(@newConstraint) + N';';
EXEC sp_executesql @enableSql;
PRINT N'Hoàn tất chuẩn hóa constraint hopdong.';
