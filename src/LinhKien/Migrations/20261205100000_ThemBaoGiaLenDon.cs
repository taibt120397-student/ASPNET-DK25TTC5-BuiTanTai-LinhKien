using LinhKien.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinhKien.Migrations
{
    /// <summary>
    /// Đợt 3: báo giá và lên đơn thay khách (BaoGia, ChiTietBaoGia, vw_BaoGia, sp_LuuBaoGia, sp_TaoDonNhanVien).
    /// Chỉ thêm đối tượng SQL, không đổi model EF nên không cần sửa AppDbContextModelSnapshot.
    /// Nội dung trùng với setup/08_bao_gia_len_don.sql.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261205100000_ThemBaoGiaLenDon")]
    public partial class ThemBaoGiaLenDon : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(Sql1);
            migrationBuilder.Sql(Sql2);
            migrationBuilder.Sql(Sql3);
            migrationBuilder.Sql(Sql4);
            migrationBuilder.Sql(Sql5);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_TaoDonNhanVien;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_LuuBaoGia;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.vw_BaoGia;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS dbo.ChiTietBaoGia;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS dbo.BaoGia;");
        }

        private const string Sql1 = """
            /* ===== Đợt 3: báo giá và lên đơn thay khách (nhân viên kinh doanh) =====
               - BaoGia / ChiTietBaoGia: nhân viên lập báo giá (có hạn hiệu lực), gửi khách, ghi nhận khách chấp nhận hoặc từ chối, rồi chuyển thành đơn.
               - sp_LuuBaoGia: lập hoặc sửa báo giá cùng các dòng sản phẩm trong một transaction.
               - sp_TaoDonNhanVien: tạo đơn thay khách trong MỘT transaction (khóa và trừ tồn như sp_DatHang), dùng cho cả "lên đơn trực tiếp" và "chuyển báo giá thành đơn".
               TrangThai báo giá: Nhap | DaGui | DaChapNhan | TuChoi | DaChuyenDon. "Hết hạn" không lưu mà tính từ HanHieuLuc. */
            IF OBJECT_ID(N'dbo.BaoGia', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.BaoGia
                (
                    Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BaoGia PRIMARY KEY,
                    MaBaoGia      NVARCHAR(20)  NOT NULL,
                    NhanVienId    NVARCHAR(450) NOT NULL,
                    KhachId       NVARCHAR(450) NULL,
                    TenKhach      NVARCHAR(100) NOT NULL,
                    DienThoai     NVARCHAR(20)  NOT NULL,
                    Email         NVARCHAR(150) NULL,
                    DiaChi        NVARCHAR(300) NULL,
                    NgayLap       DATETIME2     NOT NULL CONSTRAINT DF_BaoGia_NgayLap DEFAULT (GETDATE()),
                    HanHieuLuc    DATE          NOT NULL,
                    TrangThai     NVARCHAR(20)  NOT NULL CONSTRAINT DF_BaoGia_TrangThai DEFAULT (N'Nhap'),
                    TienHang      DECIMAL(18,0) NOT NULL CONSTRAINT DF_BaoGia_TienHang DEFAULT (0),
                    GiamGia       DECIMAL(18,0) NOT NULL CONSTRAINT DF_BaoGia_GiamGia DEFAULT (0),
                    PhiVanChuyen  DECIMAL(18,0) NOT NULL CONSTRAINT DF_BaoGia_Phi DEFAULT (0),
                    TongTien      DECIMAL(18,0) NOT NULL CONSTRAINT DF_BaoGia_TongTien DEFAULT (0),
                    GhiChu        NVARCHAR(500) NULL,
                    NgayGui       DATETIME2     NULL,
                    NgayPhanHoi   DATETIME2     NULL,
                    LyDoTuChoi    NVARCHAR(500) NULL,
                    DonHangId     INT           NULL,
                    NgayCapNhat   DATETIME2     NOT NULL CONSTRAINT DF_BaoGia_NgayCapNhat DEFAULT (GETDATE()),
                    CONSTRAINT UQ_BaoGia_MaBaoGia UNIQUE (MaBaoGia),
                    CONSTRAINT FK_BaoGia_NhanVien FOREIGN KEY (NhanVienId) REFERENCES dbo.AspNetUsers (Id),
                    CONSTRAINT FK_BaoGia_Khach FOREIGN KEY (KhachId) REFERENCES dbo.AspNetUsers (Id),
                    CONSTRAINT FK_BaoGia_DonHang FOREIGN KEY (DonHangId) REFERENCES dbo.DonHang (Id),
                    CONSTRAINT CK_BaoGia_TrangThai CHECK (TrangThai IN (N'Nhap', N'DaGui', N'DaChapNhan', N'TuChoi', N'DaChuyenDon')),
                    CONSTRAINT CK_BaoGia_Tien CHECK (TienHang >= 0 AND GiamGia >= 0 AND PhiVanChuyen >= 0 AND GiamGia <= TienHang AND TongTien >= 0)
                );
                CREATE INDEX IX_BaoGia_TrangThai ON dbo.BaoGia (TrangThai, NgayLap);
                CREATE INDEX IX_BaoGia_NhanVien ON dbo.BaoGia (NhanVienId, NgayLap);
                CREATE INDEX IX_BaoGia_DonHang ON dbo.BaoGia (DonHangId);
            END
            """;

        private const string Sql2 = """
            IF OBJECT_ID(N'dbo.ChiTietBaoGia', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.ChiTietBaoGia
                (
                    Id         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ChiTietBaoGia PRIMARY KEY,
                    BaoGiaId   INT           NOT NULL,
                    SanPhamId  INT           NOT NULL,
                    SoLuong    INT           NOT NULL,
                    DonGia     DECIMAL(18,0) NOT NULL,
                    CONSTRAINT FK_CTBG_BaoGia FOREIGN KEY (BaoGiaId) REFERENCES dbo.BaoGia (Id) ON DELETE CASCADE,
                    CONSTRAINT FK_CTBG_SanPham FOREIGN KEY (SanPhamId) REFERENCES dbo.SanPham (Id),
                    CONSTRAINT UQ_CTBG_BaoGia_SanPham UNIQUE (BaoGiaId, SanPhamId),
                    CONSTRAINT CK_CTBG_SoLuong CHECK (SoLuong > 0),
                    CONSTRAINT CK_CTBG_DonGia CHECK (DonGia > 0)
                );
            END
            """;

        private const string Sql3 = """
            /* Báo giá kèm tên nhân viên lập, mã đơn đã chuyển, số dòng và cờ hết hạn (để hiển thị danh sách) */
            CREATE OR ALTER VIEW dbo.vw_BaoGia
            AS
            SELECT b.Id, b.MaBaoGia, b.NhanVienId, b.KhachId, b.TenKhach, b.DienThoai, b.Email, b.DiaChi, b.NgayLap, b.HanHieuLuc,
                   b.TrangThai, b.TienHang, b.GiamGia, b.PhiVanChuyen, b.TongTien, b.GhiChu, b.NgayGui, b.NgayPhanHoi, b.LyDoTuChoi,
                   b.DonHangId, b.NgayCapNhat,
                   COALESCE(u.HoTen, u.Email) AS NhanVien,
                   d.MaDon,
                   (SELECT COUNT(*) FROM dbo.ChiTietBaoGia AS c WHERE c.BaoGiaId = b.Id) AS SoDong,
                   CAST(CASE WHEN b.TrangThai IN (N'DaGui', N'DaChapNhan') AND b.HanHieuLuc < CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END AS BIT) AS HetHan
            FROM dbo.BaoGia AS b
            LEFT JOIN dbo.AspNetUsers AS u ON u.Id = b.NhanVienId
            LEFT JOIN dbo.DonHang AS d ON d.Id = b.DonHangId;
            """;

        private const string Sql4 = """
            /* sp_TaoDonNhanVien: nhân viên kinh doanh tạo đơn thay khách (trực tiếp hoặc từ báo giá).
               @DongJson: [{"sanPhamId":1,"soLuong":2,"donGia":12000}, ...]. Đơn ở trạng thái DaXacNhan, NhanVienId là người tạo (doanh thu tính cho người này).
               Thứ tự khóa cố định: BaoGia -> SanPham -> dải mã đơn của DonHang.
               Thiếu tồn: ROLLBACK và trả về danh sách sản phẩm không đủ hàng (result set đầu tiên).
               MaLoi: 0 thành công | 1 không có dòng hàng | 2 thiếu tồn hoặc ngừng bán | 3 báo giá không hợp lệ (sai trạng thái, hết hạn, đã chuyển)
                      4 dữ liệu không hợp lệ | 5 lỗi khác */
            CREATE OR ALTER PROCEDURE dbo.sp_TaoDonNhanVien
                @NhanVienId          NVARCHAR(450),
                @KhachId             NVARCHAR(450),
                @TenNguoiNhan        NVARCHAR(100),
                @DienThoai           NVARCHAR(20),
                @DiaChiGiao          NVARCHAR(300),
                @PhuongThucThanhToan NVARCHAR(20),
                @DongJson            NVARCHAR(MAX),
                @TienGiam            DECIMAL(18,0) = 0,
                @PhiVanChuyen        DECIMAL(18,0) = 0,
                @GhiChu              NVARCHAR(500) = NULL,
                @BaoGiaId            INT           = NULL,
                @DonHangId           INT           OUTPUT,
                @MaDon               NVARCHAR(30)  OUTPUT,
                @MaLoi               INT           OUTPUT,
                @ThongBao            NVARCHAR(300) OUTPUT
            AS
            BEGIN
                SET NOCOUNT ON;
                SET XACT_ABORT ON;

                SET @DonHangId = NULL;
                SET @MaDon     = NULL;
                SET @MaLoi     = 0;
                SET @ThongBao  = N'';

                IF @PhuongThucThanhToan NOT IN (N'COD', N'ChuyenKhoan')
                   OR ISNULL(@TienGiam, 0) < 0 OR ISNULL(@PhiVanChuyen, 0) < 0
                   OR ISNULL(ISJSON(@DongJson), 0) <> 1
                BEGIN
                    SET @MaLoi = 4; SET @ThongBao = N'Dữ liệu đơn hàng không hợp lệ.';
                    RETURN;
                END

                DECLARE @Dong TABLE (SanPhamId INT, SoLuong INT, DonGia DECIMAL(18,0));
                INSERT INTO @Dong (SanPhamId, SoLuong, DonGia)
                SELECT j.SanPhamId, j.SoLuong, j.DonGia
                FROM OPENJSON(@DongJson)
                     WITH (SanPhamId INT '$.sanPhamId', SoLuong INT '$.soLuong', DonGia DECIMAL(18,0) '$.donGia') AS j;

                IF NOT EXISTS (SELECT 1 FROM @Dong)
                BEGIN
                    SET @MaLoi = 1; SET @ThongBao = N'Đơn hàng chưa có sản phẩm nào.';
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM @Dong WHERE SanPhamId IS NULL OR SoLuong IS NULL OR SoLuong <= 0 OR DonGia IS NULL OR DonGia <= 0)
                   OR EXISTS (SELECT SanPhamId FROM @Dong GROUP BY SanPhamId HAVING COUNT(*) > 1)
                BEGIN
                    SET @MaLoi = 4; SET @ThongBao = N'Số lượng, đơn giá phải lớn hơn 0 và mỗi sản phẩm chỉ xuất hiện một dòng.';
                    RETURN;
                END

                DECLARE @Gio TABLE
                (
                    SanPhamId INT, TenSP NVARCHAR(200), SoLuong INT, Ton INT, DonGia DECIMAL(18,0), NgungBan BIT
                );
                DECLARE @TienHang DECIMAL(18,0), @Tong DECIMAL(18,0), @Stt INT,
                        @TrangThaiBG NVARCHAR(20), @Han DATE, @GhiChuDon NVARCHAR(500);

                BEGIN TRY
                    BEGIN TRAN;

                    -- 1) Báo giá (nếu có): khóa dòng và kiểm tra còn được phép chuyển thành đơn
                    IF @BaoGiaId IS NOT NULL
                    BEGIN
                        SELECT @TrangThaiBG = TrangThai, @Han = HanHieuLuc
                        FROM dbo.BaoGia WITH (UPDLOCK, ROWLOCK)
                        WHERE Id = @BaoGiaId;

                        IF @TrangThaiBG IS NULL OR @TrangThaiBG NOT IN (N'DaGui', N'DaChapNhan')
                        BEGIN
                            ROLLBACK;
                            SET @MaLoi = 3; SET @ThongBao = N'Báo giá không còn ở trạng thái có thể chuyển thành đơn (đã chuyển, bị từ chối hoặc chưa gửi).';
                            RETURN;
                        END
                        IF @Han < CAST(GETDATE() AS DATE)
                        BEGIN
                            ROLLBACK;
                            SET @MaLoi = 3; SET @ThongBao = N'Báo giá đã hết hạn hiệu lực. Hãy gia hạn rồi chuyển lại.';
                            RETURN;
                        END
                    END

                    -- 2) Khóa các dòng sản phẩm (UPDLOCK) để người khác không mua trùng lúc đang kiểm tra
                    INSERT INTO @Gio (SanPhamId, TenSP, SoLuong, Ton, DonGia, NgungBan)
                    SELECT s.Id, s.TenSP, d.SoLuong, s.SoLuongTon, d.DonGia, s.NgungBan
                    FROM @Dong AS d
                    JOIN dbo.SanPham AS s WITH (UPDLOCK, ROWLOCK) ON s.Id = d.SanPhamId;

                    IF (SELECT COUNT(*) FROM @Gio) <> (SELECT COUNT(*) FROM @Dong)
                    BEGIN
                        ROLLBACK;
                        SET @MaLoi = 4; SET @ThongBao = N'Có sản phẩm không còn tồn tại trong hệ thống.';
                        RETURN;
                    END

                    IF EXISTS (SELECT 1 FROM @Gio WHERE NgungBan = 1 OR Ton < SoLuong)
                    BEGIN
                        SELECT SanPhamId, TenSP, SoLuong AS SoLuongYeuCau, Ton AS SoLuongCon, NgungBan
                        FROM @Gio WHERE NgungBan = 1 OR Ton < SoLuong;
                        ROLLBACK;
                        SET @MaLoi = 2; SET @ThongBao = N'Một số sản phẩm không đủ hàng hoặc đã ngừng bán.';
                        RETURN;
                    END

                    SELECT @TienHang = SUM(SoLuong * DonGia) FROM @Gio;
                    IF @TienGiam > @TienHang
                    BEGIN
                        ROLLBACK;
                        SET @MaLoi = 4; SET @ThongBao = N'Số tiền giảm không được lớn hơn tiền hàng.';
                        RETURN;
                    END
                    SET @Tong = @TienHang - @TienGiam + @PhiVanChuyen;

                    -- 3) Mã đơn: DH + yyyyMMdd + số thứ tự trong ngày (cùng quy tắc và cùng cách khóa dải với sp_DatHang)
                    SELECT @Stt = COUNT(*) + 1
                    FROM dbo.DonHang WITH (UPDLOCK, HOLDLOCK)
                    WHERE NgayDat >= CAST(CAST(GETDATE() AS DATE) AS DATETIME2)
                      AND NgayDat <  DATEADD(DAY, 1, CAST(CAST(GETDATE() AS DATE) AS DATETIME2));

                    SET @MaDon = N'DH' + CONVERT(NVARCHAR(8), GETDATE(), 112)
                               + CASE WHEN @Stt < 1000 THEN RIGHT(N'000' + CAST(@Stt AS NVARCHAR(10)), 3)
                                      ELSE CAST(@Stt AS NVARCHAR(10)) END;

                    SET @GhiChuDon = LEFT(
                        CASE WHEN @BaoGiaId IS NULL THEN N'[Nhân viên lập đơn thay khách]' ELSE N'[Từ báo giá]' END
                        + CASE WHEN @GhiChu IS NULL OR LTRIM(RTRIM(@GhiChu)) = N'' THEN N'' ELSE N' ' + LTRIM(RTRIM(@GhiChu)) END, 500);

                    -- Đơn do nhân viên tạo coi như nhân viên đã xác nhận với khách: DaXacNhan, NhanVienId = người tạo
                    INSERT INTO dbo.DonHang
                        (MaDon, NguoiDungId, NgayDat, TrangThai, PhuongThucThanhToan, TrangThaiThanhToan,
                         TenNguoiNhan, DienThoai, DiaChiGiao, PhiVanChuyen, MaGiamGiaId, TienGiam, TongTien, GhiChu, NhanVienId, NgayXacNhan)
                    VALUES
                        (@MaDon, @KhachId, GETDATE(), N'DaXacNhan', @PhuongThucThanhToan, N'ChuaThanhToan',
                         @TenNguoiNhan, @DienThoai, @DiaChiGiao, @PhiVanChuyen, NULL, @TienGiam, @Tong, @GhiChuDon, @NhanVienId, GETDATE());

                    SET @DonHangId = SCOPE_IDENTITY();

                    -- Chốt đơn giá theo báo giá / theo giá nhân viên nhập
                    INSERT INTO dbo.ChiTietDonHang (DonHangId, SanPhamId, SoLuong, DonGia)
                    SELECT @DonHangId, SanPhamId, SoLuong, DonGia FROM @Gio;

                    -- Trừ tồn kho
                    UPDATE s SET s.SoLuongTon = s.SoLuongTon - g.SoLuong
                    FROM dbo.SanPham AS s
                    JOIN @Gio AS g ON g.SanPhamId = s.Id;

                    -- Đánh dấu báo giá đã chuyển (cùng transaction nên không thể chuyển hai lần)
                    IF @BaoGiaId IS NOT NULL
                        UPDATE dbo.BaoGia
                        SET TrangThai = N'DaChuyenDon', DonHangId = @DonHangId, KhachId = @KhachId, NgayCapNhat = GETDATE()
                        WHERE Id = @BaoGiaId;

                    COMMIT;
                END TRY
                BEGIN CATCH
                    IF @@TRANCOUNT > 0 ROLLBACK;
                    SET @DonHangId = NULL;
                    SET @MaDon     = NULL;
                    SET @MaLoi     = 5;
                    SET @ThongBao  = LEFT(ERROR_MESSAGE(), 300);
                END CATCH
            END
            """;

        private const string Sql5 = """
            /* sp_LuuBaoGia: lập mới (@Id = 0) hoặc sửa báo giá đang ở trạng thái Nháp, kèm toàn bộ dòng sản phẩm, trong MỘT transaction.
               Tiền hàng và tổng tiền do thủ tục tính lại (không tin số tiền từ trình duyệt). Sửa báo giá: khóa dòng BaoGia, xóa dòng cũ rồi ghi dòng mới.
               MaLoi: 0 thành công | 3 không tìm thấy hoặc không còn ở trạng thái Nháp | 4 dữ liệu không hợp lệ | 5 lỗi khác */
            CREATE OR ALTER PROCEDURE dbo.sp_LuuBaoGia
                @Id            INT,
                @NhanVienId    NVARCHAR(450),
                @TenKhach      NVARCHAR(100),
                @DienThoai     NVARCHAR(20),
                @Email         NVARCHAR(150) = NULL,
                @DiaChi        NVARCHAR(300) = NULL,
                @HanHieuLuc    DATE,
                @GiamGia       DECIMAL(18,0) = 0,
                @PhiVanChuyen  DECIMAL(18,0) = 0,
                @GhiChu        NVARCHAR(500) = NULL,
                @DongJson      NVARCHAR(MAX),
                @BaoGiaId      INT           OUTPUT,
                @MaBaoGia      NVARCHAR(20)  OUTPUT,
                @MaLoi         INT           OUTPUT,
                @ThongBao      NVARCHAR(300) OUTPUT
            AS
            BEGIN
                SET NOCOUNT ON;
                SET XACT_ABORT ON;

                SET @BaoGiaId = NULL;
                SET @MaBaoGia = NULL;
                SET @MaLoi    = 0;
                SET @ThongBao = N'';

                IF ISNULL(ISJSON(@DongJson), 0) <> 1 OR ISNULL(@GiamGia, 0) < 0 OR ISNULL(@PhiVanChuyen, 0) < 0
                   OR @HanHieuLuc < CAST(GETDATE() AS DATE)
                BEGIN
                    SET @MaLoi = 4; SET @ThongBao = N'Dữ liệu báo giá không hợp lệ (kiểm tra hạn hiệu lực, giảm giá, phí vận chuyển).';
                    RETURN;
                END

                DECLARE @Dong TABLE (SanPhamId INT, SoLuong INT, DonGia DECIMAL(18,0));
                INSERT INTO @Dong (SanPhamId, SoLuong, DonGia)
                SELECT j.SanPhamId, j.SoLuong, j.DonGia
                FROM OPENJSON(@DongJson)
                     WITH (SanPhamId INT '$.sanPhamId', SoLuong INT '$.soLuong', DonGia DECIMAL(18,0) '$.donGia') AS j;

                IF NOT EXISTS (SELECT 1 FROM @Dong)
                BEGIN
                    SET @MaLoi = 4; SET @ThongBao = N'Báo giá chưa có sản phẩm nào.';
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM @Dong WHERE SanPhamId IS NULL OR SoLuong IS NULL OR SoLuong <= 0 OR DonGia IS NULL OR DonGia <= 0)
                   OR EXISTS (SELECT SanPhamId FROM @Dong GROUP BY SanPhamId HAVING COUNT(*) > 1)
                BEGIN
                    SET @MaLoi = 4; SET @ThongBao = N'Số lượng, đơn giá phải lớn hơn 0 và mỗi sản phẩm chỉ xuất hiện một dòng.';
                    RETURN;
                END

                IF (SELECT COUNT(*) FROM @Dong AS d JOIN dbo.SanPham AS s ON s.Id = d.SanPhamId WHERE s.NgungBan = 0) <> (SELECT COUNT(*) FROM @Dong)
                BEGIN
                    SET @MaLoi = 4; SET @ThongBao = N'Có sản phẩm không tồn tại hoặc đã ngừng bán.';
                    RETURN;
                END

                DECLARE @TienHang DECIMAL(18,0), @Tong DECIMAL(18,0), @Stt INT, @TT NVARCHAR(20);
                SELECT @TienHang = SUM(SoLuong * DonGia) FROM @Dong;

                IF @GiamGia > @TienHang
                BEGIN
                    SET @MaLoi = 4; SET @ThongBao = N'Số tiền giảm không được lớn hơn tiền hàng.';
                    RETURN;
                END
                SET @Tong = @TienHang - @GiamGia + @PhiVanChuyen;

                BEGIN TRY
                    BEGIN TRAN;

                    IF @Id = 0
                    BEGIN
                        -- Mã báo giá: BG + yyyyMMdd + số thứ tự trong ngày = số lớn nhất đã có + 1 (không dùng COUNT vì báo giá Nháp có thể bị xóa).
                        -- HOLDLOCK khóa dải mã của hôm nay nên hai người lập cùng lúc không trùng mã.
                        SELECT @Stt = ISNULL(MAX(TRY_CAST(SUBSTRING(MaBaoGia, 11, 10) AS INT)), 0) + 1
                        FROM dbo.BaoGia WITH (UPDLOCK, HOLDLOCK)
                        WHERE MaBaoGia LIKE N'BG' + CONVERT(NVARCHAR(8), GETDATE(), 112) + N'%';

                        SET @MaBaoGia = N'BG' + CONVERT(NVARCHAR(8), GETDATE(), 112)
                                      + CASE WHEN @Stt < 1000 THEN RIGHT(N'000' + CAST(@Stt AS NVARCHAR(10)), 3)
                                             ELSE CAST(@Stt AS NVARCHAR(10)) END;

                        INSERT INTO dbo.BaoGia
                            (MaBaoGia, NhanVienId, TenKhach, DienThoai, Email, DiaChi, HanHieuLuc, TrangThai, TienHang, GiamGia, PhiVanChuyen, TongTien, GhiChu)
                        VALUES
                            (@MaBaoGia, @NhanVienId, @TenKhach, @DienThoai, @Email, @DiaChi, @HanHieuLuc, N'Nhap', @TienHang, @GiamGia, @PhiVanChuyen, @Tong, @GhiChu);

                        SET @BaoGiaId = SCOPE_IDENTITY();
                    END
                    ELSE
                    BEGIN
                        SELECT @TT = TrangThai, @MaBaoGia = MaBaoGia
                        FROM dbo.BaoGia WITH (UPDLOCK, ROWLOCK)
                        WHERE Id = @Id;

                        IF @TT IS NULL
                        BEGIN
                            ROLLBACK; SET @MaBaoGia = NULL;
                            SET @MaLoi = 3; SET @ThongBao = N'Không tìm thấy báo giá.';
                            RETURN;
                        END
                        IF @TT <> N'Nhap'
                        BEGIN
                            ROLLBACK; SET @MaBaoGia = NULL;
                            SET @MaLoi = 3; SET @ThongBao = N'Chỉ sửa được báo giá đang ở trạng thái Nháp.';
                            RETURN;
                        END

                        UPDATE dbo.BaoGia
                        SET TenKhach = @TenKhach, DienThoai = @DienThoai, Email = @Email, DiaChi = @DiaChi, KhachId = NULL,
                            HanHieuLuc = @HanHieuLuc, TienHang = @TienHang, GiamGia = @GiamGia, PhiVanChuyen = @PhiVanChuyen,
                            TongTien = @Tong, GhiChu = @GhiChu, NgayCapNhat = GETDATE()
                        WHERE Id = @Id;

                        DELETE FROM dbo.ChiTietBaoGia WHERE BaoGiaId = @Id;
                        SET @BaoGiaId = @Id;
                    END

                    INSERT INTO dbo.ChiTietBaoGia (BaoGiaId, SanPhamId, SoLuong, DonGia)
                    SELECT @BaoGiaId, SanPhamId, SoLuong, DonGia FROM @Dong;

                    COMMIT;
                END TRY
                BEGIN CATCH
                    IF @@TRANCOUNT > 0 ROLLBACK;
                    SET @BaoGiaId = NULL;
                    SET @MaBaoGia = NULL;
                    SET @MaLoi    = 5;
                    SET @ThongBao = LEFT(ERROR_MESSAGE(), 300);
                END CATCH
            END
            """;
    }
}
