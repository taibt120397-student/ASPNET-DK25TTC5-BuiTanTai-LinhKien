using LinhKien.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinhKien.Migrations
{
    /// <summary>
    /// Tuần 5: kế hoạch nhập hàng (YeuCauNhapHang, vw_TonKho, sp_TaoYeuCauNhapHang, sp_XacNhanNhapKho), view báo cáo, trigger nhật ký sản phẩm, bảng HoaDon, cột nhân viên phụ trách của DonHang,
    /// bảng KPI, bộ đếm số hóa đơn liên tục và thủ tục sp_XuatHoaDon.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261130100000_ThemBaoCaoNhatKyHoaDon")]
    public partial class ThemBaoCaoNhatKyHoaDon : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(Sql1);
            migrationBuilder.Sql(Sql2);
            migrationBuilder.Sql(Sql3);
            migrationBuilder.Sql(Sql4);
            migrationBuilder.Sql(Sql5);
            migrationBuilder.Sql(Sql6);
            migrationBuilder.Sql(Sql7);
            migrationBuilder.Sql(Sql8);
            migrationBuilder.Sql(Sql9);
            migrationBuilder.Sql(Sql10);
            migrationBuilder.Sql(Sql11);
            migrationBuilder.Sql(Sql12);
            migrationBuilder.Sql(Sql13);
            migrationBuilder.Sql(Sql14);
            migrationBuilder.Sql(Sql15);
            migrationBuilder.Sql(Sql16);
            migrationBuilder.Sql(Sql17);
            migrationBuilder.Sql(Sql18);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_XacNhanNhapKho;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_TaoYeuCauNhapHang;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.vw_TonKho;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.vw_YeuCauNhapHang;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS dbo.YeuCauNhapHang;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_XuatHoaDon;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.vw_DoanhThuNhanVienTheoNgay;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS dbo.SoHoaDonCounter;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS dbo.KpiThang;");
            migrationBuilder.Sql("IF COL_LENGTH(N'dbo.DonHang', N'NgayXacNhan') IS NOT NULL ALTER TABLE dbo.DonHang DROP COLUMN NgayXacNhan;");
            migrationBuilder.Sql("IF COL_LENGTH(N'dbo.DonHang', N'NhanVienId') IS NOT NULL ALTER TABLE dbo.DonHang DROP COLUMN NhanVienId;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS dbo.HoaDon;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS dbo.trg_NhatKy_SanPham;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.vw_SanPhamTonThap;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.vw_SanPhamBanChay;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.vw_DoanhThuTheoNgay;");
        }

        private const string Sql1 = """
            /* Ba view phục vụ báo cáo và dashboard.
               Chỉ tính đơn đã Hoàn thành. Ngày tính theo ngày đặt (DonHang chưa có cột ngày hoàn thành). */

            CREATE OR ALTER VIEW dbo.vw_DoanhThuTheoNgay
            AS
            SELECT CAST(d.NgayDat AS DATE) AS Ngay,
                   COUNT(*)                AS SoDon,
                   SUM(d.TongTien)         AS DoanhThu
            FROM dbo.DonHang AS d
            WHERE d.TrangThai = N'HoanThanh'
            GROUP BY CAST(d.NgayDat AS DATE);
            """;

        private const string Sql2 = """
            CREATE OR ALTER VIEW dbo.vw_SanPhamBanChay
            AS
            SELECT s.Id                              AS SanPhamId,
                   s.MaSP,
                   s.TenSP,
                   SUM(c.SoLuong)                    AS SoLuongBan,
                   SUM(c.SoLuong * c.DonGia)         AS DoanhSo,
                   DENSE_RANK() OVER (ORDER BY SUM(c.SoLuong) DESC) AS XepHang
            FROM dbo.ChiTietDonHang AS c
            JOIN dbo.DonHang AS d ON d.Id = c.DonHangId
            JOIN dbo.SanPham AS s ON s.Id = c.SanPhamId
            WHERE d.TrangThai = N'HoanThanh'
            GROUP BY s.Id, s.MaSP, s.TenSP;
            """;

        private const string Sql3 = """
            CREATE OR ALTER VIEW dbo.vw_SanPhamTonThap
            AS
            SELECT s.Id AS SanPhamId,
                   s.MaSP,
                   s.TenSP,
                   dm.TenDanhMuc,
                   s.SoLuongTon,
                   s.MucTonToiThieu,
                   s.NgungBan
            FROM dbo.SanPham AS s
            JOIN dbo.DanhMuc AS dm ON dm.Id = s.DanhMucId
            WHERE s.SoLuongTon <= s.MucTonToiThieu;
            """;

        private const string Sql4 = """
            /* trg_NhatKy_SanPham: ghi nhật ký khi Gia hoặc SoLuongTon của sản phẩm thay đổi.
               Người thực hiện lấy từ SESSION_CONTEXT('NguoiDungId') do ứng dụng gán khi mở kết nối
               (NULL nếu thay đổi không đi qua ứng dụng, ví dụ chạy trực tiếp trong SSMS). */
            CREATE OR ALTER TRIGGER dbo.trg_NhatKy_SanPham
            ON dbo.SanPham
            AFTER UPDATE
            AS
            BEGIN
                SET NOCOUNT ON;

                DECLARE @NguoiDung NVARCHAR(450) = CONVERT(NVARCHAR(450), SESSION_CONTEXT(N'NguoiDungId'));

                IF UPDATE(Gia)
                    INSERT INTO dbo.NhatKyThaoTac (ThoiGian, NguoiDungId, HanhDong, BangTacDong, KhoaBanGhi, GiaTriCu, GiaTriMoi)
                    SELECT GETDATE(), @NguoiDung, N'CapNhatGia', N'SanPham', i.MaSP,
                           CONVERT(NVARCHAR(50), d.Gia), CONVERT(NVARCHAR(50), i.Gia)
                    FROM inserted AS i
                    JOIN deleted  AS d ON d.Id = i.Id
                    WHERE i.Gia <> d.Gia;

                IF UPDATE(SoLuongTon)
                    INSERT INTO dbo.NhatKyThaoTac (ThoiGian, NguoiDungId, HanhDong, BangTacDong, KhoaBanGhi, GiaTriCu, GiaTriMoi)
                    SELECT GETDATE(), @NguoiDung, N'CapNhatTon', N'SanPham', i.MaSP,
                           CONVERT(NVARCHAR(50), d.SoLuongTon), CONVERT(NVARCHAR(50), i.SoLuongTon)
                    FROM inserted AS i
                    JOIN deleted  AS d ON d.Id = i.Id
                    WHERE i.SoLuongTon <> d.SoLuongTon;
            END
            """;

        private const string Sql5 = """
            /* Bảng HoaDon: thông tin yêu cầu xuất hóa đơn của đơn hàng và kết quả xuất hóa đơn.
               Mỗi đơn có tối đa một dòng. SoHoaDon = NULL nghĩa là mới ghi nhận yêu cầu, chưa xuất.
               Hóa đơn đã xuất (SoHoaDon có giá trị) không được sửa. */
            IF OBJECT_ID(N'dbo.HoaDon', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.HoaDon
                (
                    Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HoaDon PRIMARY KEY,
                    DonHangId   INT           NOT NULL,
                    TenDonVi    NVARCHAR(200) NOT NULL,
                    MaSoThue    NVARCHAR(14)  NOT NULL,
                    DiaChiDonVi NVARCHAR(300) NOT NULL,
                    EmailNhan   NVARCHAR(150) NOT NULL,
                    NgayYeuCau  DATETIME2     NOT NULL CONSTRAINT DF_HoaDon_NgayYeuCau DEFAULT (GETDATE()),
                    SoHoaDon    NVARCHAR(20)  NULL,
                    NgayXuat    DATETIME2     NULL,
                    NguoiXuatId NVARCHAR(450) NULL,
                    CONSTRAINT FK_HoaDon_DonHang FOREIGN KEY (DonHangId) REFERENCES dbo.DonHang (Id),
                    CONSTRAINT UQ_HoaDon_DonHang UNIQUE (DonHangId)
                );

                -- Số hóa đơn không được trùng (bỏ qua các dòng chưa xuất)
                CREATE UNIQUE INDEX UX_HoaDon_SoHoaDon ON dbo.HoaDon (SoHoaDon) WHERE SoHoaDon IS NOT NULL;
            END
            """;

        private const string Sql6 = """
            /* ===== 1. Nhân viên kinh doanh phụ trách đơn hàng =====
               NhanVienId  = nhân viên kinh doanh đã xác nhận đơn (hoặc lên đơn cho khách)
               NgayXacNhan = thời điểm xác nhận. Doanh thu theo nhân viên tính theo cột này. */
            IF COL_LENGTH(N'dbo.DonHang', N'NhanVienId') IS NULL
                ALTER TABLE dbo.DonHang ADD NhanVienId NVARCHAR(450) NULL;
            IF COL_LENGTH(N'dbo.DonHang', N'NgayXacNhan') IS NULL
                ALTER TABLE dbo.DonHang ADD NgayXacNhan DATETIME2 NULL;
            """;

        private const string Sql7 = """
            /* Điền ngược cho các đơn đã xác nhận trước đây, lấy người xác nhận từ nhật ký thao tác */
            UPDATE d
            SET d.NhanVienId = x.NguoiDungId, d.NgayXacNhan = x.ThoiGian
            FROM dbo.DonHang AS d
            CROSS APPLY (SELECT TOP (1) n.NguoiDungId, n.ThoiGian
                         FROM dbo.NhatKyThaoTac AS n
                         WHERE n.HanhDong = N'DoiTrangThaiDon' AND n.KhoaBanGhi = d.MaDon AND n.GiaTriMoi = N'DaXacNhan'
                         ORDER BY n.ThoiGian) AS x
            WHERE d.NhanVienId IS NULL AND x.NguoiDungId IS NOT NULL;
            """;

        private const string Sql8 = """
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
            """;

        private const string Sql9 = """
            /* ===== 3. Số hóa đơn liên tục =====
               Mỗi năm một dòng bộ đếm. Thủ tục sp_XuatHoaDon khóa dòng này và tăng số TRONG CÙNG transaction
               với việc ghi số vào hóa đơn: nếu lỗi thì rollback cả hai, số không bị mất nên không có "lỗ hổng". */
            IF OBJECT_ID(N'dbo.SoHoaDonCounter', N'U') IS NULL
                CREATE TABLE dbo.SoHoaDonCounter
                (
                    Nam    INT NOT NULL CONSTRAINT PK_SoHoaDonCounter PRIMARY KEY,
                    SoCuoi INT NOT NULL
                );
            """;

        private const string Sql10 = """
            /* Giữ nguyên các số hóa đơn đã cấp trước đây (nếu có) */
            INSERT INTO dbo.SoHoaDonCounter (Nam, SoCuoi)
            SELECT x.Nam, x.SoCuoi
            FROM (SELECT CAST(SUBSTRING(SoHoaDon, 3, 4) AS INT) AS Nam,
                         MAX(CAST(SUBSTRING(SoHoaDon, 7, 6) AS INT)) AS SoCuoi
                  FROM dbo.HoaDon
                  WHERE SoHoaDon IS NOT NULL AND SoHoaDon LIKE N'HD%' AND LEN(SoHoaDon) = 12
                  GROUP BY CAST(SUBSTRING(SoHoaDon, 3, 4) AS INT)) AS x
            WHERE NOT EXISTS (SELECT 1 FROM dbo.SoHoaDonCounter AS c WHERE c.Nam = x.Nam);
            """;

        private const string Sql11 = """
            /* Không dùng SEQUENCE nữa (SEQUENCE có thể nhảy số khi lỗi) */
            DROP SEQUENCE IF EXISTS dbo.SeqSoHoaDon;
            """;

        private const string Sql12 = """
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
            """;

        private const string Sql13 = """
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
            """;

        private const string Sql14 = """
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
            """;

        private const string Sql15 = """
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
            """;

        private const string Sql16 = """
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
            """;

        private const string Sql17 = """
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
            """;

        private const string Sql18 = """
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
            """;
    }
}
