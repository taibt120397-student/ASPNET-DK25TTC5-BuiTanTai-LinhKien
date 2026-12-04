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
GO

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
GO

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
GO
