/* ===== 1. Nhân viên kinh doanh phụ trách đơn hàng =====
   NhanVienId  = nhân viên kinh doanh đã xác nhận đơn (hoặc lên đơn cho khách)
   NgayXacNhan = thời điểm xác nhận. Doanh thu theo nhân viên tính theo cột này. */
IF COL_LENGTH(N'dbo.DonHang', N'NhanVienId') IS NULL
    ALTER TABLE dbo.DonHang ADD NhanVienId NVARCHAR(450) NULL;
IF COL_LENGTH(N'dbo.DonHang', N'NgayXacNhan') IS NULL
    ALTER TABLE dbo.DonHang ADD NgayXacNhan DATETIME2 NULL;
GO

/* Điền ngược cho các đơn đã xác nhận trước đây, lấy người xác nhận từ nhật ký thao tác */
UPDATE d
SET d.NhanVienId = x.NguoiDungId, d.NgayXacNhan = x.ThoiGian
FROM dbo.DonHang AS d
CROSS APPLY (SELECT TOP (1) n.NguoiDungId, n.ThoiGian
             FROM dbo.NhatKyThaoTac AS n
             WHERE n.HanhDong = N'DoiTrangThaiDon' AND n.KhoaBanGhi = d.MaDon AND n.GiaTriMoi = N'DaXacNhan'
             ORDER BY n.ThoiGian) AS x
WHERE d.NhanVienId IS NULL AND x.NguoiDungId IS NOT NULL;
GO

/* ===== 2. KPI doanh thu theo tháng =====
   NhanVienId = NULL là KPI toàn cửa hàng; có giá trị là KPI của một nhân viên. */
IF OBJECT_ID(N'dbo.KpiThang', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.KpiThang
    (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_KpiThang PRIMARY KEY,
        Nam             INT           NOT NULL,
        Thang           INT           NOT NULL,
        NhanVienId      NVARCHAR(450) NULL,
        MucTieuDoanhThu DECIMAL(18,0) NOT NULL,
        NguoiCapNhatId  NVARCHAR(450) NULL,
        NgayCapNhat     DATETIME2     NOT NULL CONSTRAINT DF_KpiThang_NgayCapNhat DEFAULT (GETDATE()),
        CONSTRAINT CK_KpiThang_Thang  CHECK (Thang BETWEEN 1 AND 12),
        CONSTRAINT CK_KpiThang_MucTieu CHECK (MucTieuDoanhThu >= 0)
    );
    CREATE UNIQUE INDEX UX_KpiThang ON dbo.KpiThang (Nam, Thang, NhanVienId);
END
GO

/* ===== 3. Số hóa đơn liên tục =====
   Mỗi năm một dòng bộ đếm. Thủ tục sp_XuatHoaDon khóa dòng này và tăng số TRONG CÙNG transaction
   với việc ghi số vào hóa đơn: nếu lỗi thì rollback cả hai, số không bị mất nên không có "lỗ hổng". */
IF OBJECT_ID(N'dbo.SoHoaDonCounter', N'U') IS NULL
    CREATE TABLE dbo.SoHoaDonCounter
    (
        Nam    INT NOT NULL CONSTRAINT PK_SoHoaDonCounter PRIMARY KEY,
        SoCuoi INT NOT NULL
    );
GO

/* Giữ nguyên các số hóa đơn đã cấp trước đây (nếu có) */
INSERT INTO dbo.SoHoaDonCounter (Nam, SoCuoi)
SELECT x.Nam, x.SoCuoi
FROM (SELECT CAST(SUBSTRING(SoHoaDon, 3, 4) AS INT) AS Nam,
             MAX(CAST(SUBSTRING(SoHoaDon, 7, 6) AS INT)) AS SoCuoi
      FROM dbo.HoaDon
      WHERE SoHoaDon IS NOT NULL AND SoHoaDon LIKE N'HD%' AND LEN(SoHoaDon) = 12
      GROUP BY CAST(SUBSTRING(SoHoaDon, 3, 4) AS INT)) AS x
WHERE NOT EXISTS (SELECT 1 FROM dbo.SoHoaDonCounter AS c WHERE c.Nam = x.Nam);
GO

/* Không dùng SEQUENCE nữa (SEQUENCE có thể nhảy số khi lỗi) */
DROP SEQUENCE IF EXISTS dbo.SeqSoHoaDon;
GO

/* ===== 4. Doanh thu theo nhân viên ===== */
CREATE OR ALTER VIEW dbo.vw_DoanhThuNhanVienTheoNgay
AS
SELECT CAST(d.NgayDat AS DATE) AS Ngay,
       d.NhanVienId,
       COUNT(*)                AS SoDon,
       SUM(d.TongTien)         AS DoanhThu
FROM dbo.DonHang AS d
WHERE d.TrangThai = N'HoanThanh' AND d.NhanVienId IS NOT NULL
GROUP BY CAST(d.NgayDat AS DATE), d.NhanVienId;
GO

/* ===== 5. Xuất hóa đơn có số liên tục =====
   MaLoi: 0 thành công | 1 không tìm thấy đơn | 2 đơn chưa hoàn thành | 3 chưa có yêu cầu hóa đơn
          4 hóa đơn đã xuất | 5 lỗi khác */
CREATE OR ALTER PROCEDURE dbo.sp_XuatHoaDon
    @DonHangId   INT,
    @NguoiXuatId NVARCHAR(450),
    @SoHoaDon    NVARCHAR(20)  OUTPUT,
    @MaLoi       INT           OUTPUT,
    @ThongBao    NVARCHAR(300) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @SoHoaDon = NULL;
    SET @MaLoi    = 0;
    SET @ThongBao = N'';

    DECLARE @TrangThai NVARCHAR(30), @HdId INT, @DaXuat NVARCHAR(20),
            @Nam INT = YEAR(GETDATE()), @So INT;

    BEGIN TRY
        BEGIN TRAN;

        -- Thứ tự khóa cố định: DonHang -> HoaDon -> bộ đếm (tránh deadlock)
        SELECT @TrangThai = TrangThai
        FROM dbo.DonHang WITH (UPDLOCK, ROWLOCK) WHERE Id = @DonHangId;

        IF @TrangThai IS NULL
        BEGIN
            ROLLBACK; SET @MaLoi = 1; SET @ThongBao = N'Không tìm thấy đơn hàng.'; RETURN;
        END
        IF @TrangThai <> N'HoanThanh'
        BEGIN
            ROLLBACK; SET @MaLoi = 2; SET @ThongBao = N'Chỉ xuất hóa đơn cho đơn hàng đã hoàn thành.'; RETURN;
        END

        SELECT @HdId = Id, @DaXuat = SoHoaDon
        FROM dbo.HoaDon WITH (UPDLOCK, ROWLOCK) WHERE DonHangId = @DonHangId;

        IF @HdId IS NULL
        BEGIN
            ROLLBACK; SET @MaLoi = 3; SET @ThongBao = N'Đơn hàng này chưa có thông tin yêu cầu xuất hóa đơn.'; RETURN;
        END
        IF @DaXuat IS NOT NULL
        BEGIN
            ROLLBACK; SET @SoHoaDon = @DaXuat; SET @MaLoi = 4; SET @ThongBao = N'Hóa đơn đã được xuất (số ' + @DaXuat + N').'; RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.SoHoaDonCounter WITH (UPDLOCK, HOLDLOCK) WHERE Nam = @Nam)
            INSERT INTO dbo.SoHoaDonCounter (Nam, SoCuoi) VALUES (@Nam, 0);

        UPDATE dbo.SoHoaDonCounter SET @So = SoCuoi = SoCuoi + 1 WHERE Nam = @Nam;

        SET @SoHoaDon = N'HD' + CAST(@Nam AS NVARCHAR(4)) + RIGHT(N'000000' + CAST(@So AS NVARCHAR(10)), 6);

        UPDATE dbo.HoaDon
        SET SoHoaDon = @SoHoaDon, NgayXuat = GETDATE(), NguoiXuatId = @NguoiXuatId
        WHERE Id = @HdId AND SoHoaDon IS NULL;

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @SoHoaDon = NULL;
        SET @MaLoi    = 5;
        SET @ThongBao = LEFT(ERROR_MESSAGE(), 300);
    END CATCH
END
GO
