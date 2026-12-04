using System.Data;
using System.Text.Json;
using LinhKien.Data;
using LinhKien.Helpers;
using LinhKien.Models;
using LinhKien.ViewModels;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LinhKien.Services;

public interface IBaoGiaService
{
    Task<BaoGiaListVM> DanhSachAsync(string? trangThai, string? tuKhoa, int trang, string nguoiId, bool laAdmin);
    Task<BaoGiaChiTietVM?> LayAsync(int id, string nguoiId, bool laAdmin);
    Task<BaoGiaFormVM?> LayDeSuaAsync(int id, string nguoiId, bool laAdmin);

    Task<(KetQuaThaoTac Kq, int? Id)> LuuAsync(BaoGiaFormVM vm, string nguoiId, bool laAdmin);
    Task<KetQuaThaoTac> GuiAsync(int id, string nguoiId, bool laAdmin);
    Task<KetQuaThaoTac> ChapNhanAsync(int id, string nguoiId, bool laAdmin);
    Task<KetQuaThaoTac> TuChoiAsync(int id, string lyDo, string nguoiId, bool laAdmin);
    Task<KetQuaThaoTac> MoLaiAsync(int id, string nguoiId, bool laAdmin);
    Task<KetQuaThaoTac> GiaHanAsync(int id, DateTime hanMoi, string nguoiId, bool laAdmin);
    Task<KetQuaThaoTac> XoaAsync(int id, string nguoiId, bool laAdmin);
    Task<KetQuaDatHang> ChuyenDonAsync(int id, ChuyenDonVM vm, string nguoiId, bool laAdmin);
}

/// <summary>
/// Báo giá của nhân viên kinh doanh. Bảng BaoGia / ChiTietBaoGia tạo bằng script SQL nên đọc bằng SqlQuery, ghi bằng SQL tham số hóa
/// hoặc thủ tục (sp_LuuBaoGia, sp_TaoDonNhanVien). Mọi chuyển trạng thái đều là UPDATE có điều kiện trên trạng thái cũ.
/// Nhân viên chỉ thấy và thao tác báo giá do chính mình lập; Admin thấy tất cả.
/// </summary>
public class BaoGiaService : IBaoGiaService
{
    private const int MoiTrang = 15;
    private const string KhongThay = "Không tìm thấy báo giá.";
    private const string DaDoi = "Báo giá vừa được thay đổi ở nơi khác. Vui lòng tải lại trang.";

    private readonly AppDbContext _db;
    private readonly INhatKyService _nhatKy;
    private readonly IKhachHangService _khach;
    private readonly IDonNhanVienService _don;

    public BaoGiaService(AppDbContext db, INhatKyService nhatKy, IKhachHangService khach, IDonNhanVienService don)
    {
        _db = db;
        _nhatKy = nhatKy;
        _khach = khach;
        _don = don;
    }

    // ---------- Truy vấn nền (không có ORDER BY để EF ghép thêm Where/OrderBy/Skip) ----------
    private IQueryable<BaoGiaRow> Bang() =>
        _db.Database.SqlQuery<BaoGiaRow>(
            $@"SELECT Id, MaBaoGia, NhanVienId, KhachId, TenKhach, DienThoai, Email, DiaChi, NgayLap, HanHieuLuc, TrangThai,
                      TienHang, GiamGia, PhiVanChuyen, TongTien, GhiChu, NgayGui, NgayPhanHoi, LyDoTuChoi, DonHangId, NgayCapNhat,
                      NhanVien, MaDon, SoDong, HetHan
               FROM dbo.vw_BaoGia");

    private IQueryable<BaoGiaDongRow> BangDong() =>
        _db.Database.SqlQuery<BaoGiaDongRow>(
            $@"SELECT c.Id, c.BaoGiaId, c.SanPhamId, s.MaSP, s.TenSP, c.SoLuong, c.DonGia,
                      COALESCE(s.GiaKhuyenMai, s.Gia) AS GiaHienTai, s.SoLuongTon, s.NgungBan
               FROM dbo.ChiTietBaoGia AS c
               JOIN dbo.SanPham AS s ON s.Id = c.SanPhamId");

    /// <summary>Lấy báo giá nếu tồn tại và người xem được phép (chủ báo giá hoặc Admin); ngược lại trả null.</summary>
    private async Task<BaoGiaRow?> LayHangAsync(int id, string nguoiId, bool laAdmin)
    {
        var r = await Bang().Where(x => x.Id == id).FirstOrDefaultAsync();
        if (r == null) return null;
        return laAdmin || r.NhanVienId == nguoiId ? r : null;
    }

    private Task<List<BaoGiaDongRow>> LayDongAsync(int id) =>
        BangDong().Where(x => x.BaoGiaId == id).OrderBy(x => x.Id).ToListAsync();

    // ================= DANH SÁCH =================
    public async Task<BaoGiaListVM> DanhSachAsync(string? trangThai, string? tuKhoa, int trang, string nguoiId, bool laAdmin)
    {
        var goc = Bang();
        if (!laAdmin) goc = goc.Where(x => x.NhanVienId == nguoiId);

        var q = goc;
        if (trangThai == TrangThaiBaoGia.LocHetHan) q = q.Where(x => x.HetHan);
        else if (!string.IsNullOrEmpty(trangThai)) q = q.Where(x => x.TrangThai == trangThai);
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var k = tuKhoa.Trim();
            q = q.Where(x => x.MaBaoGia.Contains(k) || x.TenKhach.Contains(k) || x.DienThoai.Contains(k));
        }

        var tong = await q.CountAsync();
        var tongTrang = Math.Max(1, (int)Math.Ceiling(tong / (double)MoiTrang));
        trang = Math.Clamp(trang, 1, tongTrang);

        var rows = await q.OrderByDescending(x => x.NgayLap).ThenByDescending(x => x.Id)
            .Skip((trang - 1) * MoiTrang).Take(MoiTrang).ToListAsync();

        var dem = await goc.GroupBy(x => x.TrangThai).Select(g => new { g.Key, Dem = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Dem);

        return new BaoGiaListVM
        {
            Rows = rows, TrangThai = trangThai, TuKhoa = tuKhoa, Trang = trang, TongTrang = tongTrang, TongSo = tong,
            LaAdmin = laAdmin, DemTheoTrangThai = dem, SoHetHan = await goc.CountAsync(x => x.HetHan)
        };
    }

    // ================= CHI TIẾT / SỬA =================
    public async Task<BaoGiaChiTietVM?> LayAsync(int id, string nguoiId, bool laAdmin)
    {
        var bg = await LayHangAsync(id, nguoiId, laAdmin);
        return bg == null ? null : new BaoGiaChiTietVM { Bg = bg, Dong = await LayDongAsync(id) };
    }

    public async Task<BaoGiaFormVM?> LayDeSuaAsync(int id, string nguoiId, bool laAdmin)
    {
        var bg = await LayHangAsync(id, nguoiId, laAdmin);
        if (bg == null || bg.TrangThai != TrangThaiBaoGia.Nhap) return null;
        var dong = await LayDongAsync(id);

        return new BaoGiaFormVM
        {
            Id = bg.Id, TenKhach = bg.TenKhach, DienThoai = bg.DienThoai, Email = bg.Email, DiaChi = bg.DiaChi,
            HanHieuLuc = bg.HanHieuLuc, GiamGia = bg.GiamGia, PhiVanChuyen = bg.PhiVanChuyen, GhiChu = bg.GhiChu,
            DongJson = JsonSerializer.Serialize(dong.Select(d => new
            {
                sanPhamId = d.SanPhamId, maSP = d.MaSP, tenSP = d.TenSP, soLuong = d.SoLuong, donGia = d.DonGia,
                giaNiemYet = d.GiaHienTai, ton = d.SoLuongTon
            }))
        };
    }

    // ================= LẬP / SỬA (sp_LuuBaoGia) =================
    public async Task<(KetQuaThaoTac Kq, int? Id)> LuuAsync(BaoGiaFormVM vm, string nguoiId, bool laAdmin)
    {
        var dong = BanHangHelper.DocDong(vm.DongJson, out var loiDong);
        if (dong == null) return (new KetQuaThaoTac(false, loiDong!), null);

        string? maCu = null;
        if (vm.Id != 0)
        {
            var cu = await LayHangAsync(vm.Id, nguoiId, laAdmin);
            if (cu == null) return (new KetQuaThaoTac(false, KhongThay), null);
            maCu = cu.MaBaoGia;
        }

        var pId = new SqlParameter("@BaoGiaId", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var pMa = new SqlParameter("@MaBaoGia", SqlDbType.NVarChar, 20) { Direction = ParameterDirection.Output };
        var pMaLoi = new SqlParameter("@MaLoi", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var pTb = new SqlParameter("@ThongBao", SqlDbType.NVarChar, 300) { Direction = ParameterDirection.Output };

        await _db.Database.OpenConnectionAsync();
        try
        {
            await using var cmd = _db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "dbo.sp_LuuBaoGia";
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = vm.Id });
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@NhanVienId", nguoiId, 450));
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@TenKhach", BanHangHelper.Cat(vm.TenKhach, 100), 100));
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@DienThoai", BanHangHelper.ChuanHoaDienThoai(vm.DienThoai), 20));
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@Email", BanHangHelper.Cat(vm.Email, 150), 150));
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@DiaChi", BanHangHelper.Cat(vm.DiaChi, 300), 300));
            cmd.Parameters.Add(new SqlParameter("@HanHieuLuc", SqlDbType.Date) { Value = vm.HanHieuLuc!.Value.Date });
            cmd.Parameters.Add(BanHangHelper.Tien("@GiamGia", vm.GiamGia));
            cmd.Parameters.Add(BanHangHelper.Tien("@PhiVanChuyen", vm.PhiVanChuyen));
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@GhiChu", BanHangHelper.Cat(vm.GhiChu, 500), 500));
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@DongJson", BanHangHelper.ToSpJson(dong), -1));
            cmd.Parameters.Add(pId);
            cmd.Parameters.Add(pMa);
            cmd.Parameters.Add(pMaLoi);
            cmd.Parameters.Add(pTb);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }

        var ok = pMaLoi.Value is int m && m == 0;
        if (!ok) return (new KetQuaThaoTac(false, pTb.Value as string ?? "Không lưu được báo giá."), null);

        var id = pId.Value is int i ? i : 0;
        var ma = pMa.Value as string ?? maCu ?? "";
        await _nhatKy.GhiAsync(nguoiId, vm.Id == 0 ? "LapBaoGia" : "SuaBaoGia", "BaoGia", ma, null, $"{dong.Count} dòng");
        return (new KetQuaThaoTac(true, vm.Id == 0 ? $"Đã lập báo giá {ma} (trạng thái Nháp)." : $"Đã lưu báo giá {ma}."), id);
    }

    // ================= CHUYỂN TRẠNG THÁI =================
    public async Task<KetQuaThaoTac> GuiAsync(int id, string nguoiId, bool laAdmin)
    {
        var bg = await LayHangAsync(id, nguoiId, laAdmin);
        if (bg == null) return new KetQuaThaoTac(false, KhongThay);
        if (bg.TrangThai != TrangThaiBaoGia.Nhap) return new KetQuaThaoTac(false, "Chỉ gửi được báo giá đang ở trạng thái Nháp.");
        if (bg.HanHieuLuc.Date < DateTime.Today) return new KetQuaThaoTac(false, "Hạn hiệu lực đã qua. Hãy sửa lại hạn trước khi gửi khách.");

        var n = await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE dbo.BaoGia SET TrangThai = N'DaGui', NgayGui = GETDATE(), NgayCapNhat = GETDATE()
               WHERE Id = {id} AND TrangThai = N'Nhap' AND HanHieuLuc >= CAST(GETDATE() AS DATE)
                 AND EXISTS (SELECT 1 FROM dbo.ChiTietBaoGia WHERE BaoGiaId = {id})");
        if (n == 0) return new KetQuaThaoTac(false, DaDoi);

        await _nhatKy.GhiAsync(nguoiId, "GuiBaoGia", "BaoGia", bg.MaBaoGia, TrangThaiBaoGia.Nhap, TrangThaiBaoGia.DaGui);
        return new KetQuaThaoTac(true, $"Đã đánh dấu báo giá {bg.MaBaoGia} là đã gửi khách (bạn có thể in và gửi cho khách).");
    }

    public async Task<KetQuaThaoTac> ChapNhanAsync(int id, string nguoiId, bool laAdmin)
    {
        var bg = await LayHangAsync(id, nguoiId, laAdmin);
        if (bg == null) return new KetQuaThaoTac(false, KhongThay);
        if (bg.TrangThai != TrangThaiBaoGia.DaGui) return new KetQuaThaoTac(false, "Chỉ ghi nhận được phản hồi cho báo giá đang ở trạng thái Đã gửi khách.");
        if (bg.HetHan) return new KetQuaThaoTac(false, "Báo giá đã hết hạn. Hãy gia hạn rồi mới ghi nhận khách chấp nhận.");

        var n = await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE dbo.BaoGia SET TrangThai = N'DaChapNhan', NgayPhanHoi = GETDATE(), NgayCapNhat = GETDATE()
               WHERE Id = {id} AND TrangThai = N'DaGui' AND HanHieuLuc >= CAST(GETDATE() AS DATE)");
        if (n == 0) return new KetQuaThaoTac(false, DaDoi);

        await _nhatKy.GhiAsync(nguoiId, "KhachChapNhanBaoGia", "BaoGia", bg.MaBaoGia, TrangThaiBaoGia.DaGui, TrangThaiBaoGia.DaChapNhan);
        return new KetQuaThaoTac(true, $"Đã ghi nhận khách chấp nhận báo giá {bg.MaBaoGia}. Có thể chuyển thành đơn hàng.");
    }

    public async Task<KetQuaThaoTac> TuChoiAsync(int id, string lyDo, string nguoiId, bool laAdmin)
    {
        var bg = await LayHangAsync(id, nguoiId, laAdmin);
        if (bg == null) return new KetQuaThaoTac(false, KhongThay);
        if (bg.TrangThai is not (TrangThaiBaoGia.DaGui or TrangThaiBaoGia.DaChapNhan))
            return new KetQuaThaoTac(false, "Chỉ ghi nhận khách từ chối với báo giá đã gửi hoặc đã được chấp nhận (chưa chuyển đơn).");

        var ly = BanHangHelper.Cat(lyDo, 500);
        var cu = bg.TrangThai;
        var n = await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE dbo.BaoGia SET TrangThai = N'TuChoi', LyDoTuChoi = {ly}, NgayPhanHoi = GETDATE(), NgayCapNhat = GETDATE()
               WHERE Id = {id} AND TrangThai = {cu}");
        if (n == 0) return new KetQuaThaoTac(false, DaDoi);

        await _nhatKy.GhiAsync(nguoiId, "KhachTuChoiBaoGia", "BaoGia", bg.MaBaoGia, cu, ly);
        return new KetQuaThaoTac(true, $"Đã ghi nhận khách từ chối báo giá {bg.MaBaoGia}.");
    }

    public async Task<KetQuaThaoTac> MoLaiAsync(int id, string nguoiId, bool laAdmin)
    {
        var bg = await LayHangAsync(id, nguoiId, laAdmin);
        if (bg == null) return new KetQuaThaoTac(false, KhongThay);
        if (bg.TrangThai is not (TrangThaiBaoGia.DaGui or TrangThaiBaoGia.DaChapNhan or TrangThaiBaoGia.TuChoi))
            return new KetQuaThaoTac(false, "Báo giá ở trạng thái này không mở lại để sửa được.");

        var cu = bg.TrangThai;
        var n = await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE dbo.BaoGia SET TrangThai = N'Nhap', NgayGui = NULL, NgayPhanHoi = NULL, LyDoTuChoi = NULL, NgayCapNhat = GETDATE()
               WHERE Id = {id} AND TrangThai = {cu}");
        if (n == 0) return new KetQuaThaoTac(false, DaDoi);

        await _nhatKy.GhiAsync(nguoiId, "MoLaiBaoGia", "BaoGia", bg.MaBaoGia, cu, TrangThaiBaoGia.Nhap);
        return new KetQuaThaoTac(true, $"Đã mở lại báo giá {bg.MaBaoGia} về Nháp để chỉnh sửa. Nhớ gửi lại cho khách.");
    }

    public async Task<KetQuaThaoTac> GiaHanAsync(int id, DateTime hanMoi, string nguoiId, bool laAdmin)
    {
        var bg = await LayHangAsync(id, nguoiId, laAdmin);
        if (bg == null) return new KetQuaThaoTac(false, KhongThay);
        if (bg.TrangThai is not (TrangThaiBaoGia.DaGui or TrangThaiBaoGia.DaChapNhan))
            return new KetQuaThaoTac(false, "Chỉ gia hạn được báo giá đã gửi hoặc đã được chấp nhận (chưa chuyển đơn).");
        var han = hanMoi.Date;
        if (han < DateTime.Today) return new KetQuaThaoTac(false, "Hạn mới không được ở quá khứ.");
        if (han > DateTime.Today.AddDays(365)) return new KetQuaThaoTac(false, "Hạn mới không được quá 365 ngày kể từ hôm nay.");

        var cu = bg.TrangThai;
        var n = await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE dbo.BaoGia SET HanHieuLuc = {han}, NgayCapNhat = GETDATE()
               WHERE Id = {id} AND TrangThai = {cu}");
        if (n == 0) return new KetQuaThaoTac(false, DaDoi);

        await _nhatKy.GhiAsync(nguoiId, "GiaHanBaoGia", "BaoGia", bg.MaBaoGia, bg.HanHieuLuc.ToString("dd/MM/yyyy"), han.ToString("dd/MM/yyyy"));
        return new KetQuaThaoTac(true, $"Đã gia hạn báo giá {bg.MaBaoGia} đến {han:dd/MM/yyyy}.");
    }

    public async Task<KetQuaThaoTac> XoaAsync(int id, string nguoiId, bool laAdmin)
    {
        var bg = await LayHangAsync(id, nguoiId, laAdmin);
        if (bg == null) return new KetQuaThaoTac(false, KhongThay);
        if (bg.TrangThai is not (TrangThaiBaoGia.Nhap or TrangThaiBaoGia.TuChoi))
            return new KetQuaThaoTac(false, "Chỉ xóa được báo giá Nháp hoặc báo giá khách đã từ chối.");

        var cu = bg.TrangThai;
        var n = await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"DELETE FROM dbo.BaoGia WHERE Id = {id} AND TrangThai = {cu}");     // dòng chi tiết xóa theo (ON DELETE CASCADE)
        if (n == 0) return new KetQuaThaoTac(false, DaDoi);

        await _nhatKy.GhiAsync(nguoiId, "XoaBaoGia", "BaoGia", bg.MaBaoGia, cu, null);
        return new KetQuaThaoTac(true, $"Đã xóa báo giá {bg.MaBaoGia}.");
    }

    // ================= CHUYỂN THÀNH ĐƠN =================
    public async Task<KetQuaDatHang> ChuyenDonAsync(int id, ChuyenDonVM vm, string nguoiId, bool laAdmin)
    {
        static KetQuaDatHang Loi(int ma, string tb) => new() { MaLoi = ma, ThongBao = tb };

        var bg = await LayHangAsync(id, nguoiId, laAdmin);
        if (bg == null) return Loi(3, KhongThay);
        if (!TrangThaiBaoGia.ChuyenDuoc.Contains(bg.TrangThai))
            return Loi(3, "Báo giá chưa gửi khách, đã bị từ chối hoặc đã chuyển thành đơn nên không chuyển được.");
        if (bg.HetHan) return Loi(3, "Báo giá đã hết hạn hiệu lực. Hãy gia hạn rồi chuyển lại.");
        if (vm.PhuongThucThanhToan is not (PhuongThucThanhToan.COD or PhuongThucThanhToan.ChuyenKhoan))
            return Loi(4, "Hình thức thanh toán không hợp lệ.");

        var dong = (await LayDongAsync(id)).Select(d => new DongBaoGiaVM
        {
            SanPhamId = d.SanPhamId, SoLuong = d.SoLuong, DonGia = d.DonGia      // giữ đúng đơn giá đã báo cho khách
        }).ToList();
        if (dong.Count == 0) return Loi(1, "Báo giá không có dòng sản phẩm nào.");

        var (khach, loiKhach) = await _khach.TimHoacTaoAsync(bg.TenKhach, bg.DienThoai, bg.Email, nguoiId);
        if (khach == null) return Loi(4, loiKhach ?? "Không xác định được tài khoản khách hàng.");

        return await _don.TaoDonAsync(new YeuCauTaoDon
        {
            NhanVienId = nguoiId, KhachId = khach.Id,
            TenNguoiNhan = BanHangHelper.Cat(vm.TenNguoiNhan, 100) ?? bg.TenKhach,
            DienThoai = BanHangHelper.ChuanHoaDienThoai(vm.DienThoai),
            DiaChiGiao = BanHangHelper.Cat(vm.DiaChiGiao, 300) ?? "",
            PhuongThuc = vm.PhuongThucThanhToan,
            Dong = dong, TienGiam = bg.GiamGia, PhiVanChuyen = bg.PhiVanChuyen,
            GhiChu = vm.GhiChu, BaoGiaId = id, MaBaoGia = bg.MaBaoGia
        });
    }
}
