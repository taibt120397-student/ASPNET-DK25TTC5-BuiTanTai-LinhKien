/* ===== Kế hoạch nhập hàng =====
   Kiểm kho tạo yêu cầu -> Thu mua xác nhận -> Thu mua mua xong và cập nhật -> Kiểm kho xác nhận nhận hàng (tồn kho tăng).
   TrangThai: ChoThuMua | ThuMuaXacNhan | DaMua | CanDieuChinh | DaNhapKho | TuChoi | DaHuy */
IF OBJECT_ID(N'dbo.YeuCauNhapHang', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.YeuCauNhapHang
    (
        Id                INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_YeuCauNhapHang PRIMARY KEY,
        MaYeuCau          NVARCHAR(20)  NOT NULL,
        SanPhamId         INT           NOT NULL,
        SoLuongMuon       INT           NOT NULL,
        ThoiGianDat       DATETIME2     NOT NULL CONSTRAINT DF_YCNH_ThoiGianDat DEFAULT (GETDATE()),
        NgayCanCoHang     DATE          NOT NULL,
        NguoiDatId        NVARCHAR(450) NOT NULL,
        GhiChu            NVARCHAR(500) NULL,
        TrangThai         NVARCHAR(20)  NOT NULL CONSTRAINT DF_YCNH_TrangThai DEFAULT (N'ChoThuMua'),
        -- Thu mua
        ThuMuaId          NVARCHAR(450) NULL,
        NgayThuMuaXacNhan DATETIME2     NULL,
        LyDoTuChoi        NVARCHAR(500) NULL,
        SoHoaDonMua       NVARCHAR(50)  NULL,
        NgayMua           DATE          NULL,
        NhaCungCap        NVARCHAR(200) NULL,
        SoLuongDaMua      INT           NULL,
        NgayCapNhatMua    DATETIME2     NULL,
        -- Kiểm kho nhận hàng
        SoLuongNhan       INT           NULL,
        NguoiNhanId       NVARCHAR(450) NULL,
        NgayNhan          DATETIME2     NULL,
        GhiChuNhan        NVARCHAR(500) NULL,
        NgayCapNhat       DATETIME2     NOT NULL CONSTRAINT DF_YCNH_NgayCapNhat DEFAULT (GETDATE()),
        CONSTRAINT UQ_YCNH_MaYeuCau UNIQUE (MaYeuCau),
        CONSTRAINT FK_YCNH_SanPham FOREIGN KEY (SanPhamId) REFERENCES dbo.SanPham (Id),
        CONSTRAINT CK_YCNH_SoLuongMuon CHECK (SoLuongMuon > 0),
        CONSTRAINT CK_YCNH_TrangThai CHECK (TrangThai IN (N'ChoThuMua', N'ThuMuaXacNhan', N'DaMua', N'CanDieuChinh', N'DaNhapKho', N'TuChoi', N'DaHuy'))
    );
    CREATE INDEX IX_YCNH_TrangThai ON dbo.YeuCauNhapHang (TrangThai, NgayCapNhat);
    CREATE INDEX IX_YCNH_NgayCanCoHang ON dbo.YeuCauNhapHang (NgayCanCoHang);
    CREATE INDEX IX_YCNH_SanPham ON dbo.YeuCauNhapHang (SanPhamId);
END
GO

/* Yêu cầu kèm thông tin sản phẩm và tên người xử lý (để hiển thị) */
CREATE OR ALTER VIEW dbo.vw_YeuCauNhapHang
AS
SELECT y.Id, y.MaYeuCau, y.SanPhamId, y.SoLuongMuon, y.ThoiGianDat, y.NgayCanCoHang, y.NguoiDatId, y.GhiChu, y.TrangThai,
       y.ThuMuaId, y.NgayThuMuaXacNhan, y.LyDoTuChoi, y.SoHoaDonMua, y.NgayMua, y.NhaCungCap, y.SoLuongDaMua, y.NgayCapNhatMua,
       y.SoLuongNhan, y.NguoiNhanId, y.NgayNhan, y.GhiChuNhan, y.NgayCapNhat,
       s.MaSP, s.TenSP, s.SoLuongTon, s.MucTonToiThieu,
       COALESCE(u1.HoTen, u1.Email) AS NguoiDat,
       COALESCE(u2.HoTen, u2.Email) AS ThuMua,
       COALESCE(u3.HoTen, u3.Email) AS NguoiNhan
FROM dbo.YeuCauNhapHang AS y
JOIN dbo.SanPham AS s ON s.Id = y.SanPhamId
LEFT JOIN dbo.AspNetUsers AS u1 ON u1.Id = y.NguoiDatId
LEFT JOIN dbo.AspNetUsers AS u2 ON u2.Id = y.ThuMuaId
LEFT JOIN dbo.AspNetUsers AS u3 ON u3.Id = y.NguoiNhanId;
GO

/* Tồn kho từng sản phẩm kèm số yêu cầu nhập đang xử lý (dấu đỏ trên trang Tồn kho) */
CREATE OR ALTER VIEW dbo.vw_TonKho
AS
SELECT s.Id AS SanPhamId, s.MaSP, s.TenSP, s.DanhMucId, dm.TenDanhMuc, s.SoLuongTon, s.MucTonToiThieu, s.NgungBan,
       (SELECT COUNT(*) FROM dbo.YeuCauNhapHang AS y
        WHERE y.SanPhamId = s.Id AND y.TrangThai IN (N'ChoThuMua', N'ThuMuaXacNhan', N'DaMua', N'CanDieuChinh')) AS SoYeuCauDangXuLy,
       ISNULL((SELECT SUM(y.SoLuongMuon) FROM dbo.YeuCauNhapHang AS y
               WHERE y.SanPhamId = s.Id AND y.TrangThai IN (N'ChoThuMua', N'ThuMuaXacNhan', N'DaMua', N'CanDieuChinh')), 0) AS SoLuongDangDat
FROM dbo.SanPham AS s
JOIN dbo.DanhMuc AS dm ON dm.Id = s.DanhMucId;
GO

/* sp_TaoYeuCauNhapHang. MaLoi: 0 thành công | 1 sản phẩm không tồn tại | 2 số lượng sai | 3 ngày cần hàng sai | 5 lỗi khác */
CREATE OR ALTER PROCEDURE dbo.sp_TaoYeuCauNhapHang
    @SanPhamId     INT,
    @SoLuongMuon   INT,
    @NgayCanCoHang DATE,
    @GhiChu        NVARCHAR(500) = NULL,
    @NguoiDatId    NVARCHAR(450),
    @Id            INT           OUTPUT,
    @MaYeuCau      NVARCHAR(20)  OUTPUT,
    @MaLoi         INT           OUTPUT,
    @ThongBao      NVARCHAR(300) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Id = NULL; SET @MaYeuCau = NULL; SET @MaLoi = 0; SET @ThongBao = N'';

    DECLARE @HomNay DATE = CAST(GETDATE() AS DATE), @Stt INT;

    IF NOT EXISTS (SELECT 1 FROM dbo.SanPham WHERE Id = @SanPhamId)
    BEGIN SET @MaLoi = 1; SET @ThongBao = N'Sản phẩm không tồn tại.'; RETURN; END

    IF @SoLuongMuon IS NULL OR @SoLuongMuon < 1 OR @SoLuongMuon > 1000000
    BEGIN SET @MaLoi = 2; SET @ThongBao = N'Số lượng mong muốn phải từ 1 đến 1.000.000.'; RETURN; END

    IF @NgayCanCoHang < @HomNay OR @NgayCanCoHang > DATEADD(DAY, 365, @HomNay)
    BEGIN SET @MaLoi = 3; SET @ThongBao = N'Ngày cần có hàng phải từ hôm nay đến tối đa 365 ngày tới.'; RETURN; END

    BEGIN TRY
        BEGIN TRAN;

        SELECT @Stt = COUNT(*) + 1
        FROM dbo.YeuCauNhapHang WITH (UPDLOCK, HOLDLOCK)
        WHERE ThoiGianDat >= CAST(@HomNay AS DATETIME2) AND ThoiGianDat < DATEADD(DAY, 1, CAST(@HomNay AS DATETIME2));

        SET @MaYeuCau = N'YC' + CONVERT(NVARCHAR(8), GETDATE(), 112)
                      + CASE WHEN @Stt < 1000 THEN RIGHT(N'000' + CAST(@Stt AS NVARCHAR(10)), 3) ELSE CAST(@Stt AS NVARCHAR(10)) END;

        INSERT INTO dbo.YeuCauNhapHang (MaYeuCau, SanPhamId, SoLuongMuon, NgayCanCoHang, NguoiDatId, GhiChu)
        VALUES (@MaYeuCau, @SanPhamId, @SoLuongMuon, @NgayCanCoHang, @NguoiDatId, @GhiChu);

        SET @Id = SCOPE_IDENTITY();
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Id = NULL; SET @MaYeuCau = NULL; SET @MaLoi = 5; SET @ThongBao = LEFT(ERROR_MESSAGE(), 300);
    END CATCH
END
GO

/* sp_XacNhanNhapKho: Kiểm kho xác nhận đã nhận hàng; cộng tồn kho và đóng yêu cầu trong MỘT transaction.
   MaLoi: 0 thành công | 1 không tìm thấy | 2 sai trạng thái | 3 số lượng nhận sai | 4 thiếu lý do nhận thiếu | 5 lỗi khác */
CREATE OR ALTER PROCEDURE dbo.sp_XacNhanNhapKho
    @YeuCauId    INT,
    @NguoiId     NVARCHAR(450),
    @SoLuongNhan INT,
    @GhiChu      NVARCHAR(500) = NULL,
    @MaLoi       INT           OUTPUT,
    @ThongBao    NVARCHAR(300) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @MaLoi = 0; SET @ThongBao = N'';

    DECLARE @TrangThai NVARCHAR(20), @SanPhamId INT, @DaMua INT;

    BEGIN TRY
        BEGIN TRAN;

        SELECT @TrangThai = TrangThai, @SanPhamId = SanPhamId, @DaMua = SoLuongDaMua
        FROM dbo.YeuCauNhapHang WITH (UPDLOCK, ROWLOCK) WHERE Id = @YeuCauId;

        IF @TrangThai IS NULL
        BEGIN ROLLBACK; SET @MaLoi = 1; SET @ThongBao = N'Không tìm thấy yêu cầu nhập hàng.'; RETURN; END

        IF @TrangThai <> N'DaMua'
        BEGIN ROLLBACK; SET @MaLoi = 2; SET @ThongBao = N'Yêu cầu không ở trạng thái chờ xác nhận nhận hàng (có thể đã được xử lý).'; RETURN; END

        IF @SoLuongNhan IS NULL OR @SoLuongNhan < 1 OR @SoLuongNhan > @DaMua
        BEGIN ROLLBACK; SET @MaLoi = 3; SET @ThongBao = N'Số lượng nhận phải từ 1 đến số lượng thu mua đã mua (' + CAST(@DaMua AS NVARCHAR(10)) + N').'; RETURN; END

        IF @SoLuongNhan < @DaMua AND LTRIM(RTRIM(ISNULL(@GhiChu, N''))) = N''
        BEGIN ROLLBACK; SET @MaLoi = 4; SET @ThongBao = N'Nhận thiếu hàng so với số lượng đã mua, vui lòng ghi rõ lý do.'; RETURN; END

        UPDATE dbo.SanPham SET SoLuongTon = SoLuongTon + @SoLuongNhan WHERE Id = @SanPhamId;   -- trigger tự ghi nhật ký đổi tồn

        UPDATE dbo.YeuCauNhapHang
        SET TrangThai = N'DaNhapKho', SoLuongNhan = @SoLuongNhan, NguoiNhanId = @NguoiId,
            NgayNhan = GETDATE(), GhiChuNhan = @GhiChu, NgayCapNhat = GETDATE()
        WHERE Id = @YeuCauId;

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @MaLoi = 5; SET @ThongBao = LEFT(ERROR_MESSAGE(), 300);
    END CATCH
END
GO
