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
GO
