/*
    Sample dataset cho QLT Ver.0 (House Plumeria).
    Vui lòng chạy sau khi áp dụng các bản vá schema mới nhất, đặc biệt:
        - Database/patch_2025-11-11_hopdong_status.sql (chuẩn hóa trạng thái hợp đồng).
    Mục tiêu: tạo nhanh 1 căn nhà, 10 phòng, 9 khách thuê và 5 hợp đồng mẫu để test UI.
*/
SET NOCOUNT ON;

DECLARE @Now DATETIME = GETDATE();

/* Ensure House Plumeria exists */
DECLARE @HouseId INT;
SELECT @HouseId = id FROM cannha WHERE maNha = 'HOUSE_PLUMERIA';
IF @HouseId IS NULL
BEGIN
    INSERT INTO cannha (diaChi, tongSoPhong, ghiChu, ngayTao, ngayCapNhat, maNha, tenNha, dienTich, soTang, streetAddress)
    VALUES (N'123 Hoa Sứ, Quận Phú Nhuận, TP.HCM', 10, N'Dữ liệu mẫu cho QLT Ver.0', @Now, @Now, 'HOUSE_PLUMERIA', N'House Plumeria', 350, 4, N'123 Hoa Sứ');
    SET @HouseId = SCOPE_IDENTITY();
END
ELSE
BEGIN
    UPDATE cannha
    SET tenNha = N'House Plumeria',
        tongSoPhong = 10,
        ngayCapNhat = @Now
    WHERE id = @HouseId;
END

/* Ensure room types exist */
DECLARE @RoomTypeBasic INT;
SELECT @RoomTypeBasic = id FROM loaiphong WHERE tenLoai = N'Phòng cơ bản';
IF @RoomTypeBasic IS NULL
BEGIN
    INSERT INTO loaiphong (tenLoai, moTa, ngayTao, ngayCapNhat)
    VALUES (N'Phòng cơ bản', N'Phòng chưa trang bị đồ nội thất tiêu chuẩn', @Now, @Now);
    SET @RoomTypeBasic = SCOPE_IDENTITY();
END

DECLARE @RoomTypeFurnished INT;
SELECT @RoomTypeFurnished = id FROM loaiphong WHERE tenLoai = N'Phòng có nội thất';
IF @RoomTypeFurnished IS NULL
BEGIN
    INSERT INTO loaiphong (tenLoai, moTa, ngayTao, ngayCapNhat)
    VALUES (N'Phòng có nội thất', N'Phòng đã trang bị nội thất cơ bản (bàn ghế, tủ lạnh, giường...)', @Now, @Now);
    SET @RoomTypeFurnished = SCOPE_IDENTITY();
END

/* Helper to insert rooms */
DECLARE @Rooms TABLE(RoomCode NVARCHAR(50), Area FLOAT, Rent DECIMAL(15,0), Status NVARCHAR(20), Notes NVARCHAR(MAX), Floor INT, Furnished NVARCHAR(MAX), RoomType INT);
INSERT INTO @Rooms(RoomCode, Area, Rent, Status, Notes, Floor, Furnished, RoomType)
VALUES
('COCONUT', 24, 3000000, N'Dang thue', N'Khách 1 đang ở; miễn phí 1 xe máy, thu thêm 100k cho xe thứ 2.', 1, N'Cơ bản', @RoomTypeBasic),
('APPLE', 24, 3000000, N'Dang thue', N'Khách 2 & Khách 3 cùng thuê; 2 xe máy.', 2, N'Cơ bản', @RoomTypeBasic),
('BANANA', 32, 3500000, N'Dang thue', N'Khách 4 và Khách 5 đang ở, Khách 6 dự kiến dọn ra; có 1 con mèo và 3 xe máy.', 2, N'Nội thất cơ bản', @RoomTypeFurnished),
('PAPAYA', 30, 4000000, N'Dang thue', N'Khách 7 ở lại, Khách 8 chuẩn bị trả phòng; có 2 chó và 1 xe máy.', 3, N'Nội thất cơ bản', @RoomTypeFurnished),
('STRAWBERRY', 28, 4000000, N'Dang thue', N'Khách 9 đang thuê, không có xe máy.', 3, N'Nội thất cơ bản', @RoomTypeFurnished),
('NONAME1', 25, 3000000, N'Trong', N'Phòng dự phòng cho khách mới.', 1, N'Cơ bản', @RoomTypeBasic),
('NONAME2', 25, 3000000, N'Trong', N'Sẵn sàng khai thác.', 1, N'Cơ bản', @RoomTypeBasic),
('NONAME3', 28, 4000000, N'Trong', N'Phòng hướng vườn, ưu tiên khách ở dài hạn.', 2, N'Nội thất cơ bản', @RoomTypeFurnished),
('NONAME4', 28, 4000000, N'Trong', N'Chưa có kế hoạch khai thác.', 3, N'Nội thất cơ bản', @RoomTypeFurnished),
('NONAME5', 30, 4500000, N'Du kien', N'Phòng cao cấp sẽ khai thác trong quý tới.', 4, N'Nội thất cao cấp', @RoomTypeFurnished);

DECLARE @RoomCode NVARCHAR(50);
DECLARE room_cursor CURSOR FOR SELECT RoomCode, Area, Rent, Status, Notes, Floor, Furnished, RoomType FROM @Rooms;
DECLARE @Area FLOAT, @Rent DECIMAL(15,0), @Status NVARCHAR(20), @Notes NVARCHAR(MAX), @Floor INT, @Furnished NVARCHAR(MAX), @TypeId INT;
OPEN room_cursor;
FETCH NEXT FROM room_cursor INTO @RoomCode, @Area, @Rent, @Status, @Notes, @Floor, @Furnished, @TypeId;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (SELECT 1 FROM phong WHERE maPhong = @RoomCode)
    BEGIN
        INSERT INTO phong (maPhong, idCanNha, idLoaiPhong, dienTich, giaThue, trangThai, ghiChu, tang, noiThat, ngayTao, ngayCapNhat, soNguoiToiDa, soNguoiTieuChuan)
        VALUES (@RoomCode, @HouseId, @TypeId, @Area, @Rent, @Status, @Notes, @Floor, @Furnished, @Now, @Now, 4, 3);
    END
    ELSE
    BEGIN
        UPDATE phong
        SET idCanNha = @HouseId,
            idLoaiPhong = @TypeId,
            dienTich = @Area,
            giaThue = @Rent,
            trangThai = @Status,
            ghiChu = @Notes,
            tang = @Floor,
            noiThat = @Furnished,
            ngayCapNhat = @Now
        WHERE maPhong = @RoomCode;
    END

    FETCH NEXT FROM room_cursor INTO @RoomCode, @Area, @Rent, @Status, @Notes, @Floor, @Furnished, @TypeId;
END
CLOSE room_cursor;
DEALLOCATE room_cursor;

/* Insert tenant profiles */
DECLARE @Tenant TABLE(Name NVARCHAR(100), Phone NVARCHAR(20), Citizen NVARCHAR(20), Email NVARCHAR(100), Notes NVARCHAR(MAX));
INSERT INTO @Tenant(Name, Phone, Citizen, Email, Notes)
VALUES
(N'Khách 1', '0901000001', '012345670001', 'khach1@example.com', N'Đang thuê phòng COCONUT'),
(N'Khách 2', '0901000002', '012345670002', 'khach2@example.com', N'Đại diện phòng APPLE'),
(N'Khách 3', '0901000003', '012345670003', 'khach3@example.com', N'Ở ghép cùng phòng APPLE'),
(N'Khách 4', '0901000004', '012345670004', 'khach4@example.com', N'Đại diện phòng BANANA'),
(N'Khách 5', '0901000005', '012345670005', 'khach5@example.com', N'Ở ghép phòng BANANA'),
(N'Khách 6', '0901000006', '012345670006', 'khach6@example.com', N'Dự kiến rời phòng BANANA'),
(N'Khách 7', '0901000007', '012345670007', 'khach7@example.com', N'Đại diện phòng PAPAYA'),
(N'Khách 8', '0901000008', '012345670008', 'khach8@example.com', N'Dự kiến trả phòng PAPAYA'),
(N'Khách 9', '0901000009', '012345670009', 'khach9@example.com', N'Đang thuê phòng STRAWBERRY');

DECLARE tenant_cursor CURSOR FOR SELECT Name, Phone, Citizen, Email, Notes FROM @Tenant;
DECLARE @Ten NVARCHAR(100), @Phone NVARCHAR(20), @CCCD NVARCHAR(20), @Email NVARCHAR(100), @TenantNote NVARCHAR(MAX);
OPEN tenant_cursor;
FETCH NEXT FROM tenant_cursor INTO @Ten, @Phone, @CCCD, @Email, @TenantNote;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (SELECT 1 FROM nguoithue WHERE hoTen = @Ten AND soDienThoai = @Phone)
    BEGIN
        INSERT INTO nguoithue (hoTen, soDienThoai, soCCCD, email, diaChiThuongTru, ghiChu, ngayTao, ngayCapNhat)
        VALUES (@Ten, @Phone, @CCCD, @Email, N'123 Hoa Sứ, TP.HCM', @TenantNote, @Now, @Now);
    END
    ELSE
    BEGIN
        UPDATE nguoithue
        SET ghiChu = @TenantNote,
            ngayCapNhat = @Now
        WHERE hoTen = @Ten AND soDienThoai = @Phone;
    END

    FETCH NEXT FROM tenant_cursor INTO @Ten, @Phone, @CCCD, @Email, @TenantNote;
END
CLOSE tenant_cursor;
DEALLOCATE tenant_cursor;

/* Helper to insert contracts */
DECLARE @RoomId_COCONUT INT = (SELECT id FROM phong WHERE maPhong = 'COCONUT');
DECLARE @RoomId_APPLE INT = (SELECT id FROM phong WHERE maPhong = 'APPLE');
DECLARE @RoomId_BANANA INT = (SELECT id FROM phong WHERE maPhong = 'BANANA');
DECLARE @RoomId_PAPAYA INT = (SELECT id FROM phong WHERE maPhong = 'PAPAYA');
DECLARE @RoomId_STRAWBERRY INT = (SELECT id FROM phong WHERE maPhong = 'STRAWBERRY');

DECLARE @Tenant1 INT = (SELECT id FROM nguoithue WHERE hoTen = N'Khách 1');
DECLARE @Tenant2 INT = (SELECT id FROM nguoithue WHERE hoTen = N'Khách 2');
DECLARE @Tenant4 INT = (SELECT id FROM nguoithue WHERE hoTen = N'Khách 4');
DECLARE @Tenant7 INT = (SELECT id FROM nguoithue WHERE hoTen = N'Khách 7');
DECLARE @Tenant9 INT = (SELECT id FROM nguoithue WHERE hoTen = N'Khách 9');

IF @RoomId_COCONUT IS NOT NULL AND @Tenant1 IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM hopdong WHERE idPhong = @RoomId_COCONUT AND trangThai = N'Dang hieu luc')
    BEGIN
        INSERT INTO hopdong (idPhong, idNguoiDaiDien, soHopDong, ngayBatDau, ngayKetThuc, tienCoc, ghiChu, trangThai, ngayTao, ngayCapNhat)
        VALUES (@RoomId_COCONUT, @Tenant1, 'HD-COCONUT-2025', '2025-01-01', '2025-12-31', 3000000, N'Khách 1 đại diện; 1 xe máy miễn phí, xe thứ 2 thu 100k.', N'Dang hieu luc', @Now, @Now);
    END
END

IF @RoomId_APPLE IS NOT NULL AND @Tenant2 IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM hopdong WHERE idPhong = @RoomId_APPLE AND trangThai = N'Dang hieu luc')
    BEGIN
        INSERT INTO hopdong (idPhong, idNguoiDaiDien, soHopDong, ngayBatDau, ngayKetThuc, tienCoc, ghiChu, trangThai, ngayTao, ngayCapNhat)
        VALUES (@RoomId_APPLE, @Tenant2, 'HD-APPLE-2025', '2025-02-01', '2026-01-31', 3000000, N'Khách 2 đại diện, Khách 3 phụ ở ghép với 2 xe máy.', N'Dang hieu luc', @Now, @Now);
    END
END

IF @RoomId_BANANA IS NOT NULL AND @Tenant4 IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM hopdong WHERE idPhong = @RoomId_BANANA AND trangThai = N'Dang hieu luc')
    BEGIN
        INSERT INTO hopdong (idPhong, idNguoiDaiDien, soHopDong, ngayBatDau, ngayKetThuc, tienCoc, ghiChu, trangThai, ngayTao, ngayCapNhat)
        VALUES (@RoomId_BANANA, @Tenant4, 'HD-BANANA-2025', '2024-12-15', '2025-12-14', 3500000, N'Khách 4 đại diện, Khách 5 ở cùng, Khách 6 chuẩn bị trả phòng; có 1 mèo & 3 xe máy.', N'Dang hieu luc', @Now, @Now);
    END
END

IF @RoomId_PAPAYA IS NOT NULL AND @Tenant7 IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM hopdong WHERE idPhong = @RoomId_PAPAYA AND trangThai = N'Dang hieu luc')
    BEGIN
        INSERT INTO hopdong (idPhong, idNguoiDaiDien, soHopDong, ngayBatDau, ngayKetThuc, tienCoc, ghiChu, trangThai, ngayTao, ngayCapNhat)
        VALUES (@RoomId_PAPAYA, @Tenant7, 'HD-PAPAYA-2025', '2025-03-01', '2026-02-28', 4000000, N'Khách 7 đại diện; Khách 8 dự kiến rời đi tháng tới; có 2 chó.', N'Dang hieu luc', @Now, @Now);
    END
END

IF @RoomId_STRAWBERRY IS NOT NULL AND @Tenant9 IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM hopdong WHERE idPhong = @RoomId_STRAWBERRY AND trangThai = N'Dang hieu luc')
    BEGIN
        INSERT INTO hopdong (idPhong, idNguoiDaiDien, soHopDong, ngayBatDau, ngayKetThuc, tienCoc, ghiChu, trangThai, ngayTao, ngayCapNhat)
        VALUES (@RoomId_STRAWBERRY, @Tenant9, 'HD-STRAWBERRY-2025', '2025-04-01', '2026-03-31', 4000000, N'Khách 9 ở một mình, không có xe.', N'Dang hieu luc', @Now, @Now);
    END
END

PRINT N'Dữ liệu mẫu House Plumeria đã được cập nhật.';
