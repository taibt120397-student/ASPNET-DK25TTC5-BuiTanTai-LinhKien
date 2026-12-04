using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using LinhKien.Data;
using LinhKien.Models;
using LinhKien.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LinhKien.Services;

public interface IHoaDonService
{
    Task<HoaDonRow?> LayAsync(int donHangId);
    Task<KetQuaThaoTac> LuuYeuCauAsync(int donHangId, string nguoiThucHienId, bool laNhanVien, HoaDonFormVM form);
    Task<KetQuaThaoTac> XuatAsync(int donHangId, string nguoiThucHienId);
    Task<HoaDonListVM> DanhSachAsync(string? tuKhoa, string? trangThai, int trang);
    Task<List<HoaDonListRow>> TatCaDeXuatExcelAsync(string? tuKhoa, string? trangThai);
    Task<HoaDonInVM?> LayDeInAsync(int donHangId, string? chiChoNguoiDungId);
    byte[] XuatExcel(List<HoaDonListRow> ds);
}

/// <summary>
/// Ghi nhận thông tin xuất hóa đơn (bảng dbo.HoaDon) và xuất hóa đơn có số.
/// Bảng HoaDon được tạo bằng script SQL nên đọc/ghi bằng SQL tham số hóa (không qua DbSet).
/// </summary>
public class HoaDonService : IHoaDonService
{
    private const int MoiTrang = 15;

    private readonly AppDbContext _db;
    private readonly INhatKyService _nhatKy;
    private readonly CuaHangOptions _opt;

    public HoaDonService(AppDbContext db, INhatKyService nhatKy, IOptions<CuaHangOptions> opt)
    {
        _db = db;
        _nhatKy = nhatKy;
        _opt = opt.Value;
    }

    private IQueryable<HoaDonRow> BangHoaDon() =>
        _db.Database.SqlQuery<HoaDonRow>(
            $"SELECT Id, DonHangId, TenDonVi, MaSoThue, DiaChiDonVi, EmailNhan, NgayYeuCau, SoHoaDon, NgayXuat, NguoiXuatId FROM dbo.HoaDon");

    private IQueryable<HoaDonListRow> BangDanhSach() =>
        _db.Database.SqlQuery<HoaDonListRow>(
            $@"SELECT h.Id, h.DonHangId, d.MaDon, d.TrangThai, d.TongTien, h.TenDonVi, h.MaSoThue, h.EmailNhan,
                      h.NgayYeuCau, h.SoHoaDon, h.NgayXuat
               FROM dbo.HoaDon AS h JOIN dbo.DonHang AS d ON d.Id = h.DonHangId");

    public Task<HoaDonRow?> LayAsync(int donHangId) =>
        BangHoaDon().Where(h => h.DonHangId == donHangId).FirstOrDefaultAsync();

    // ================= GHI NHẬN YÊU CẦU XUẤT HÓA ĐƠN =================
    public async Task<KetQuaThaoTac> LuuYeuCauAsync(int donHangId, string nguoiThucHienId, bool laNhanVien, HoaDonFormVM form)
    {
        var don = await _db.DonHangs.AsNoTracking().Where(d => d.Id == donHangId)
            .Select(d => new { d.NguoiDungId, d.TrangThai, d.MaDon }).FirstOrDefaultAsync();

        // Khách chỉ thao tác trên đơn của mình; đơn người khác trả về cùng thông báo như đơn không tồn tại
        if (don == null || (!laNhanVien && don.NguoiDungId != nguoiThucHienId))
            return new KetQuaThaoTac(false, "Không tìm thấy đơn hàng.");
        if (don.TrangThai == TrangThaiDon.DaHuy)
            return new KetQuaThaoTac(false, "Đơn hàng đã hủy, không thể yêu cầu xuất hóa đơn.");

        var hd = await LayAsync(donHangId);
        if (hd?.DaXuat == true)
            return new KetQuaThaoTac(false, "Hóa đơn đã được xuất nên không thể sửa thông tin.");

        var ten = form.TenDonVi!.Trim();
        var mst = form.MaSoThue!.Trim();
        var diaChi = form.DiaChiDonVi!.Trim();
        var email = form.EmailNhan!.Trim();

        try
        {
            if (hd == null)
            {
                await _db.Database.ExecuteSqlInterpolatedAsync(
                    $@"INSERT INTO dbo.HoaDon (DonHangId, TenDonVi, MaSoThue, DiaChiDonVi, EmailNhan)
                       VALUES ({donHangId}, {ten}, {mst}, {diaChi}, {email})");
            }
            else
            {
                var n = await _db.Database.ExecuteSqlInterpolatedAsync(
                    $@"UPDATE dbo.HoaDon SET TenDonVi = {ten}, MaSoThue = {mst}, DiaChiDonVi = {diaChi}, EmailNhan = {email}
                       WHERE DonHangId = {donHangId} AND SoHoaDon IS NULL");
                if (n == 0) return new KetQuaThaoTac(false, "Hóa đơn vừa được xuất nên không thể sửa thông tin.");
            }
        }
        catch (DbException)
        {
            return new KetQuaThaoTac(false, "Không lưu được thông tin hóa đơn, vui lòng tải lại trang và thử lại.");
        }

        await _nhatKy.GhiAsync(nguoiThucHienId, hd == null ? "YeuCauHoaDon" : "SuaYeuCauHoaDon", "HoaDon", don.MaDon, null, $"{ten} / MST {mst}");
        return new KetQuaThaoTac(true, hd == null ? "Đã ghi nhận yêu cầu xuất hóa đơn." : "Đã cập nhật thông tin xuất hóa đơn.");
    }

    // ================= XUẤT HÓA ĐƠN (số liên tục) =================
    /// <summary>
    /// Gọi sp_XuatHoaDon: cấp số và ghi số vào hóa đơn trong MỘT transaction, khóa bộ đếm theo năm.
    /// Nếu lỗi thì cả hai cùng rollback nên không mất số (không có "lỗ hổng" trong dãy số hóa đơn).
    /// </summary>
    public async Task<KetQuaThaoTac> XuatAsync(int donHangId, string nguoiThucHienId)
    {
        var pSo = new SqlParameter("@SoHoaDon", SqlDbType.NVarChar, 20) { Direction = ParameterDirection.Output };
        var pMaLoi = new SqlParameter("@MaLoi", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var pThongBao = new SqlParameter("@ThongBao", SqlDbType.NVarChar, 300) { Direction = ParameterDirection.Output };

        await _db.Database.OpenConnectionAsync();
        try
        {
            await using var cmd = _db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "dbo.sp_XuatHoaDon";
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add(new SqlParameter("@DonHangId", SqlDbType.Int) { Value = donHangId });
            cmd.Parameters.Add(new SqlParameter("@NguoiXuatId", SqlDbType.NVarChar, 450) { Value = nguoiThucHienId });
            cmd.Parameters.Add(pSo);
            cmd.Parameters.Add(pMaLoi);
            cmd.Parameters.Add(pThongBao);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }

        var ok = pMaLoi.Value is int loi && loi == 0;
        var tb = pThongBao.Value as string ?? "Không xuất được hóa đơn.";
        if (!ok) return new KetQuaThaoTac(false, tb);

        var so = pSo.Value as string;
        var maDon = await _db.DonHangs.AsNoTracking().Where(d => d.Id == donHangId).Select(d => d.MaDon).FirstOrDefaultAsync();
        await _nhatKy.GhiAsync(nguoiThucHienId, "XuatHoaDon", "HoaDon", maDon, null, so);
        return new KetQuaThaoTac(true, $"Đã xuất hóa đơn số {so} cho đơn {maDon}.");
    }

    // ================= DANH SÁCH (nhân viên) =================
    private static IQueryable<HoaDonListRow> Loc(IQueryable<HoaDonListRow> q, string? tuKhoa, string? trangThai)
    {
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var k = tuKhoa.Trim();
            q = q.Where(x => x.TenDonVi.Contains(k) || x.MaSoThue.Contains(k) || x.MaDon.Contains(k)
                             || x.EmailNhan.Contains(k) || (x.SoHoaDon != null && x.SoHoaDon.Contains(k)));
        }
        if (trangThai == "cho") q = q.Where(x => x.SoHoaDon == null);
        else if (trangThai == "daxuat") q = q.Where(x => x.SoHoaDon != null);
        return q;
    }

    public async Task<HoaDonListVM> DanhSachAsync(string? tuKhoa, string? trangThai, int trang)
    {
        var q = Loc(BangDanhSach(), tuKhoa, trangThai);
        var tong = await q.CountAsync();
        var tongTrang = Math.Max(1, (int)Math.Ceiling(tong / (double)MoiTrang));
        trang = Math.Clamp(trang, 1, tongTrang);

        var rows = await q.OrderBy(x => x.SoHoaDon != null).ThenByDescending(x => x.NgayYeuCau)
            .Skip((trang - 1) * MoiTrang).Take(MoiTrang).ToListAsync();

        var tatCa = BangDanhSach();
        return new HoaDonListVM
        {
            Rows = rows, TuKhoa = tuKhoa, TrangThai = trangThai, Trang = trang, TongTrang = tongTrang, TongSo = tong,
            DemCho = await tatCa.CountAsync(x => x.SoHoaDon == null),
            DemDaXuat = await tatCa.CountAsync(x => x.SoHoaDon != null)
        };
    }

    public Task<List<HoaDonListRow>> TatCaDeXuatExcelAsync(string? tuKhoa, string? trangThai) =>
        Loc(BangDanhSach(), tuKhoa, trangThai).OrderByDescending(x => x.NgayYeuCau).ToListAsync();

    // ================= DỮ LIỆU ĐỂ IN HÓA ĐƠN =================
    public async Task<HoaDonInVM?> LayDeInAsync(int donHangId, string? chiChoNguoiDungId)
    {
        var hd = await LayAsync(donHangId);
        if (hd == null || !hd.DaXuat) return null;

        var q = _db.DonHangs.AsNoTracking().Where(d => d.Id == donHangId);
        if (chiChoNguoiDungId != null) q = q.Where(d => d.NguoiDungId == chiChoNguoiDungId);   // khách chỉ xem hóa đơn của mình

        var don = await q.Select(d => new DonHangChiTietVM
        {
            Id = d.Id, MaDon = d.MaDon, NgayDat = d.NgayDat, TrangThai = d.TrangThai,
            PhuongThucThanhToan = d.PhuongThucThanhToan, TrangThaiThanhToan = d.TrangThaiThanhToan,
            TenNguoiNhan = d.TenNguoiNhan, DienThoai = d.DienThoai, DiaChiGiao = d.DiaChiGiao, GhiChu = d.GhiChu,
            PhiVanChuyen = d.PhiVanChuyen, TienGiam = d.TienGiam, TongTien = d.TongTien,
            MaGiamGia = d.MaGiamGia != null ? d.MaGiamGia.Ma : null
        }).FirstOrDefaultAsync();
        if (don == null) return null;

        don.Dong = await _db.ChiTietDonHangs.AsNoTracking().Where(c => c.DonHangId == donHangId).OrderBy(c => c.Id)
            .Select(c => new DonHangDongVM
            {
                SanPhamId = c.SanPhamId, MaSP = c.SanPham!.MaSP, TenSP = c.SanPham.TenSP, Slug = c.SanPham.Slug,
                HinhAnh = c.SanPham.HinhAnh, SoLuong = c.SoLuong, DonGia = c.DonGia
            }).ToListAsync();

        return new HoaDonInVM { HoaDon = hd, Don = don, Shop = _opt };
    }

    // ================= EXCEL =================
    public byte[] XuatExcel(List<HoaDonListRow> ds)
    {
        using var wb = new ClosedXML.Excel.XLWorkbook();
        var ws = wb.AddWorksheet("Hóa đơn");
        var tieuDe = new[] { "Mã đơn", "Tên đơn vị", "Mã số thuế", "Email nhận", "Ngày yêu cầu", "Số hóa đơn", "Ngày xuất", "Giá trị đơn (₫)" };
        for (var i = 0; i < tieuDe.Length; i++) ws.Cell(1, i + 1).Value = tieuDe[i];
        ws.Range(1, 1, 1, tieuDe.Length).Style.Font.Bold = true;

        var dong = 2;
        foreach (var h in ds)
        {
            ws.Cell(dong, 1).Value = h.MaDon;
            ws.Cell(dong, 2).Value = h.TenDonVi;
            ws.Cell(dong, 3).Value = h.MaSoThue;             // gán chuỗi nên Excel giữ nguyên số 0 đầu
            ws.Cell(dong, 4).Value = h.EmailNhan;
            ws.Cell(dong, 5).Value = h.NgayYeuCau;
            ws.Cell(dong, 5).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            ws.Cell(dong, 6).Value = h.SoHoaDon ?? "Chưa xuất";
            if (h.NgayXuat.HasValue)
            {
                ws.Cell(dong, 7).Value = h.NgayXuat.Value;
                ws.Cell(dong, 7).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            }
            ws.Cell(dong, 8).Value = h.TongTien;
            ws.Cell(dong, 8).Style.NumberFormat.Format = "#,##0";
            dong++;
        }
        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
