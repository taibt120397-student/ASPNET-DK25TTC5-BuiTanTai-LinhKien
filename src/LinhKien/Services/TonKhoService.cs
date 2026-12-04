using System.Data;
using ClosedXML.Excel;
using LinhKien.Data;
using LinhKien.Helpers;
using LinhKien.Models;
using LinhKien.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LinhKien.Services;

public interface ITonKhoService
{
    Task<TonKhoListVM> TonKhoAsync(string? tuKhoa, int? danhMucId, bool chiTonThap, int trang);
    Task<List<TonKhoRow>> TatCaDeXuatAsync(string? tuKhoa, int? danhMucId, bool chiTonThap);
    byte[] XuatExcel(List<TonKhoRow> ds);

    Task<LichThangVM> LichAsync(int nam, int thang, string xem);
    Task<YeuCauListVM> DanhSachAsync(string? trangThai, string? tuKhoa, int trang, VaiTroXuLy vaiTro);
    Task<YeuCauNhapHangRow?> LayAsync(int id);
    Task<List<SelectListItem>> SanPhamChonAsync();
    Task<(int GoiY, TonKhoRow? Info)> GoiYSoLuongAsync(int sanPhamId);

    Task<(KetQuaThaoTac Kq, int? Id)> TaoAsync(int sanPhamId, int soLuong, DateTime ngayCan, string? ghiChu, string nguoiId);
    Task<KetQuaThaoTac> HuyAsync(int id, string nguoiId, bool laAdmin);
    Task<KetQuaThaoTac> XacNhanAsync(int id, string nguoiId);
    Task<KetQuaThaoTac> TuChoiAsync(int id, string nguoiId, string lyDo);
    Task<KetQuaThaoTac> CapNhatMuaAsync(int id, string nguoiId, CapNhatMuaVM vm);
    Task<KetQuaThaoTac> NhanHangAsync(int id, string nguoiId, int soLuongNhan, string? ghiChu);
    Task<KetQuaThaoTac> TraLaiAsync(int id, string nguoiId, string lyDo);

    Task<int> DemCanXuLyAsync(VaiTroXuLy vaiTro);
    Task<ThongBaoVM> ThongBaoAsync(VaiTroXuLy vaiTro);
}

/// <summary>Vai trò của người đang xem, quyết định việc "cần xử lý" của họ.</summary>
public record VaiTroXuLy(bool ThuMua, bool KiemKho)
{
    public bool CoViec => ThuMua || KiemKho;
}

/// <summary>Tồn kho và kế hoạch nhập hàng. Bảng YeuCauNhapHang được tạo bằng script SQL nên đọc và ghi bằng SQL tham số hóa.</summary>
public class TonKhoService : ITonKhoService
{
    private const int MoiTrang = 20;
    private const int MoiTrangYeuCau = 15;

    private readonly AppDbContext _db;
    private readonly INhatKyService _nhatKy;

    public TonKhoService(AppDbContext db, INhatKyService nhatKy)
    {
        _db = db;
        _nhatKy = nhatKy;
    }

    private IQueryable<TonKhoRow> BangTonKho() =>
        _db.Database.SqlQuery<TonKhoRow>(
            $"SELECT SanPhamId, MaSP, TenSP, DanhMucId, TenDanhMuc, SoLuongTon, MucTonToiThieu, NgungBan, SoYeuCauDangXuLy, SoLuongDangDat FROM dbo.vw_TonKho");

    private IQueryable<YeuCauNhapHangRow> BangYeuCau() =>
        _db.Database.SqlQuery<YeuCauNhapHangRow>(
            $@"SELECT Id, MaYeuCau, SanPhamId, SoLuongMuon, ThoiGianDat, NgayCanCoHang, NguoiDatId, GhiChu, TrangThai,
                      ThuMuaId, NgayThuMuaXacNhan, LyDoTuChoi, SoHoaDonMua, NgayMua, NhaCungCap, SoLuongDaMua, NgayCapNhatMua,
                      SoLuongNhan, NguoiNhanId, NgayNhan, GhiChuNhan, NgayCapNhat,
                      MaSP, TenSP, SoLuongTon, MucTonToiThieu, NguoiDat, ThuMua, NguoiNhan
               FROM dbo.vw_YeuCauNhapHang");

    // ================= TỒN KHO =================
    private IQueryable<TonKhoRow> Loc(IQueryable<TonKhoRow> q, string? tuKhoa, int? danhMucId, bool chiTonThap, List<int>? dsDanhMuc)
    {
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var k = tuKhoa.Trim();
            q = q.Where(x => x.MaSP.Contains(k) || x.TenSP.Contains(k));
        }
        if (dsDanhMuc != null) q = q.Where(x => dsDanhMuc.Contains(x.DanhMucId));
        if (chiTonThap) q = q.Where(x => x.SoLuongTon <= x.MucTonToiThieu);
        return q;
    }

    private async Task<List<int>?> CayDanhMucAsync(int? danhMucId)
    {
        if (!danhMucId.HasValue) return null;
        var all = await _db.DanhMucs.AsNoTracking().ToListAsync();
        return DanhMucTree.SubtreeIds(all, danhMucId.Value);
    }

    public async Task<TonKhoListVM> TonKhoAsync(string? tuKhoa, int? danhMucId, bool chiTonThap, int trang)
    {
        var ds = await CayDanhMucAsync(danhMucId);
        var q = Loc(BangTonKho(), tuKhoa, danhMucId, chiTonThap, ds);

        var tong = await q.CountAsync();
        var tongTrang = Math.Max(1, (int)Math.Ceiling(tong / (double)MoiTrang));
        trang = Math.Clamp(trang, 1, tongTrang);

        // Tồn thấp lên đầu, trong nhóm đó ít hàng nhất lên trước
        var rows = await q.OrderBy(x => x.SoLuongTon <= x.MucTonToiThieu ? 0 : 1).ThenBy(x => x.SoLuongTon).ThenBy(x => x.MaSP)
            .Skip((trang - 1) * MoiTrang).Take(MoiTrang).ToListAsync();

        var all = await _db.DanhMucs.AsNoTracking().ToListAsync();
        return new TonKhoListVM
        {
            Rows = rows, TuKhoa = tuKhoa, DanhMucId = danhMucId, ChiTonThap = chiTonThap,
            DanhMucList = DanhMucTree.Options(all),
            Trang = trang, TongTrang = tongTrang, TongSo = tong,
            SoTonThap = await BangTonKho().CountAsync(x => x.SoLuongTon <= x.MucTonToiThieu && !x.NgungBan)
        };
    }

    public async Task<List<TonKhoRow>> TatCaDeXuatAsync(string? tuKhoa, int? danhMucId, bool chiTonThap)
    {
        var ds = await CayDanhMucAsync(danhMucId);
        return await Loc(BangTonKho(), tuKhoa, danhMucId, chiTonThap, ds)
            .OrderBy(x => x.SoLuongTon <= x.MucTonToiThieu ? 0 : 1).ThenBy(x => x.SoLuongTon).ThenBy(x => x.MaSP).ToListAsync();
    }

    public byte[] XuatExcel(List<TonKhoRow> ds)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Tồn kho");
        var tieuDe = new[] { "Mã SP", "Tên sản phẩm", "Danh mục", "Tồn hiện tại", "Mức tối thiểu", "Đang đặt thêm", "Số yêu cầu đang xử lý", "Tình trạng" };
        for (var i = 0; i < tieuDe.Length; i++) ws.Cell(1, i + 1).Value = tieuDe[i];
        ws.Range(1, 1, 1, tieuDe.Length).Style.Font.Bold = true;
        ws.Range(1, 1, 1, tieuDe.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#E4F0EA");

        var dong = 2;
        foreach (var x in ds)
        {
            ws.Cell(dong, 1).Value = x.MaSP;
            ws.Cell(dong, 2).Value = x.TenSP;
            ws.Cell(dong, 3).Value = x.TenDanhMuc;
            ws.Cell(dong, 4).Value = x.SoLuongTon;
            ws.Cell(dong, 5).Value = x.MucTonToiThieu;
            ws.Cell(dong, 6).Value = x.SoLuongDangDat;
            ws.Cell(dong, 7).Value = x.SoYeuCauDangXuLy;
            ws.Cell(dong, 8).Value = x.SoLuongTon == 0 ? "Hết hàng" : x.TonThap ? "Tồn thấp" : "Đủ hàng";
            if (x.TonThap) ws.Range(dong, 1, dong, 8).Style.Fill.BackgroundColor = XLColor.FromHtml("#FDECEA");
            dong++;
        }
        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    // ================= LỊCH THEO THÁNG =================
    public async Task<LichThangVM> LichAsync(int nam, int thang, string xem)
    {
        xem = xem == "dat" ? "dat" : "can";
        var dauThang = new DateTime(nam, thang, 1);
        var cuoiThang = dauThang.AddMonths(1).AddDays(-1);

        // Lưới bắt đầu từ thứ hai của tuần chứa ngày 1, kết thúc ở chủ nhật của tuần chứa ngày cuối tháng
        var batDau = dauThang.AddDays(-(((int)dauThang.DayOfWeek + 6) % 7));
        var ketThuc = cuoiThang.AddDays(6 - (((int)cuoiThang.DayOfWeek + 6) % 7));

        var q = BangYeuCau().Where(x => x.TrangThai != TrangThaiNhapHang.DaHuy);
        var rows = xem == "dat"
            ? await q.Where(x => x.ThoiGianDat >= batDau && x.ThoiGianDat < ketThuc.AddDays(1)).ToListAsync()
            : await q.Where(x => x.NgayCanCoHang >= batDau && x.NgayCanCoHang <= ketThuc).ToListAsync();

        DateTime Ngay(YeuCauNhapHangRow r) => xem == "dat" ? r.ThoiGianDat.Date : r.NgayCanCoHang.Date;

        var vm = new LichThangVM { Nam = nam, Thang = thang, Xem = xem };
        var homNay = DateTime.Today;
        var tuan = new List<LichNgayVM>();
        for (var d = batDau; d <= ketThuc; d = d.AddDays(1))
        {
            tuan.Add(new LichNgayVM
            {
                Ngay = d, TrongThang = d.Month == thang, LaHomNay = d == homNay,
                Items = rows.Where(r => Ngay(r) == d).OrderBy(r => r.ThoiGianDat).ToList()
            });
            if (tuan.Count == 7) { vm.Tuan.Add(tuan); tuan = new List<LichNgayVM>(); }
        }
        vm.TrongThangRows = rows.Where(r => Ngay(r) >= dauThang && Ngay(r) <= cuoiThang).OrderBy(Ngay).ThenBy(r => r.Id).ToList();
        return vm;
    }

    // ================= DANH SÁCH YÊU CẦU =================
    private static IQueryable<YeuCauNhapHangRow> LocCanXuLy(IQueryable<YeuCauNhapHangRow> q, VaiTroXuLy v)
    {
        var thuMua = TrangThaiNhapHang.ChoThuMuaXuLy;
        if (v.ThuMua && v.KiemKho) return q.Where(x => thuMua.Contains(x.TrangThai) || x.TrangThai == TrangThaiNhapHang.DaMua);
        if (v.ThuMua) return q.Where(x => thuMua.Contains(x.TrangThai));
        if (v.KiemKho) return q.Where(x => x.TrangThai == TrangThaiNhapHang.DaMua);
        return q.Where(x => false);
    }

    public async Task<YeuCauListVM> DanhSachAsync(string? trangThai, string? tuKhoa, int trang, VaiTroXuLy vaiTro)
    {
        var q = BangYeuCau();
        if (trangThai == "canxuly") q = LocCanXuLy(q, vaiTro);
        else if (trangThai == "dangxuly") q = q.Where(x => TrangThaiNhapHang.DangXuLy.Contains(x.TrangThai));
        else if (!string.IsNullOrEmpty(trangThai)) q = q.Where(x => x.TrangThai == trangThai);

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var k = tuKhoa.Trim();
            q = q.Where(x => x.MaYeuCau.Contains(k) || x.MaSP.Contains(k) || x.TenSP.Contains(k));
        }

        var tong = await q.CountAsync();
        var tongTrang = Math.Max(1, (int)Math.Ceiling(tong / (double)MoiTrangYeuCau));
        trang = Math.Clamp(trang, 1, tongTrang);

        var rows = await q.OrderByDescending(x => x.NgayCapNhat).ThenByDescending(x => x.Id)
            .Skip((trang - 1) * MoiTrangYeuCau).Take(MoiTrangYeuCau).ToListAsync();

        return new YeuCauListVM
        {
            Rows = rows, TrangThai = trangThai, TuKhoa = tuKhoa, Trang = trang, TongTrang = tongTrang, TongSo = tong,
            SoCanXuLy = await DemCanXuLyAsync(vaiTro)
        };
    }

    public Task<YeuCauNhapHangRow?> LayAsync(int id) => BangYeuCau().Where(x => x.Id == id).FirstOrDefaultAsync();

    public async Task<List<SelectListItem>> SanPhamChonAsync()
    {
        var ds = await BangTonKho().Where(x => !x.NgungBan)
            .OrderBy(x => x.SoLuongTon <= x.MucTonToiThieu ? 0 : 1).ThenBy(x => x.SoLuongTon).ThenBy(x => x.MaSP).ToListAsync();
        return ds.Select(x => new SelectListItem(
            $"{x.MaSP} – {x.TenSP} (tồn {x.SoLuongTon}, tối thiểu {x.MucTonToiThieu}{(x.SoYeuCauDangXuLy > 0 ? $", đang đặt {x.SoLuongDangDat}" : "")})",
            x.SanPhamId.ToString())).ToList();
    }

    /// <summary>Gợi ý số lượng nhập = đủ để tồn lên gấp đôi mức tối thiểu, trừ số đã đặt chưa về.</summary>
    public async Task<(int GoiY, TonKhoRow? Info)> GoiYSoLuongAsync(int sanPhamId)
    {
        var info = await BangTonKho().Where(x => x.SanPhamId == sanPhamId).FirstOrDefaultAsync();
        if (info == null) return (10, null);
        var can = info.MucTonToiThieu * 2 - info.SoLuongTon - info.SoLuongDangDat;
        return (Math.Max(can, 1), info);
    }

    // ================= TẠO YÊU CẦU: sp_TaoYeuCauNhapHang =================
    public async Task<(KetQuaThaoTac Kq, int? Id)> TaoAsync(int sanPhamId, int soLuong, DateTime ngayCan, string? ghiChu, string nguoiId)
    {
        var pId = new SqlParameter("@Id", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var pMa = new SqlParameter("@MaYeuCau", SqlDbType.NVarChar, 20) { Direction = ParameterDirection.Output };
        var pLoi = new SqlParameter("@MaLoi", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var pTb = new SqlParameter("@ThongBao", SqlDbType.NVarChar, 300) { Direction = ParameterDirection.Output };

        await _db.Database.OpenConnectionAsync();
        try
        {
            await using var cmd = _db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "dbo.sp_TaoYeuCauNhapHang";
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add(new SqlParameter("@SanPhamId", SqlDbType.Int) { Value = sanPhamId });
            cmd.Parameters.Add(new SqlParameter("@SoLuongMuon", SqlDbType.Int) { Value = soLuong });
            cmd.Parameters.Add(new SqlParameter("@NgayCanCoHang", SqlDbType.Date) { Value = ngayCan.Date });
            cmd.Parameters.Add(new SqlParameter("@GhiChu", SqlDbType.NVarChar, 500) { Value = string.IsNullOrWhiteSpace(ghiChu) ? DBNull.Value : ghiChu.Trim() });
            cmd.Parameters.Add(new SqlParameter("@NguoiDatId", SqlDbType.NVarChar, 450) { Value = nguoiId });
            cmd.Parameters.Add(pId);
            cmd.Parameters.Add(pMa);
            cmd.Parameters.Add(pLoi);
            cmd.Parameters.Add(pTb);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }

        if (pLoi.Value is not int loi || loi != 0)
            return (new KetQuaThaoTac(false, pTb.Value as string ?? "Không tạo được yêu cầu."), null);

        var ma = pMa.Value as string;
        var id = pId.Value as int?;
        await _nhatKy.GhiAsync(nguoiId, "TaoYeuCauNhap", "YeuCauNhapHang", ma, null, $"SP {sanPhamId} x {soLuong}");
        return (new KetQuaThaoTac(true, $"Đã gửi yêu cầu nhập hàng {ma} tới bộ phận thu mua."), id);
    }

    // ================= CÁC BƯỚC CHUYỂN TRẠNG THÁI =================
    // Mỗi bước là một câu UPDATE có điều kiện trạng thái cũ: hai người bấm cùng lúc thì chỉ một người thành công.

    public async Task<KetQuaThaoTac> HuyAsync(int id, string nguoiId, bool laAdmin)
    {
        var yc = await LayAsync(id);
        if (yc == null) return Khong("Không tìm thấy yêu cầu.");
        if (!laAdmin && yc.NguoiDatId != nguoiId) return Khong("Chỉ người tạo yêu cầu mới được hủy.");

        var n = await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE dbo.YeuCauNhapHang SET TrangThai = {TrangThaiNhapHang.DaHuy}, NgayCapNhat = GETDATE()
               WHERE Id = {id} AND TrangThai = {TrangThaiNhapHang.ChoThuMua}");
        if (n == 0) return Khong("Thu mua đã xử lý yêu cầu này nên không hủy được nữa.");

        await _nhatKy.GhiAsync(nguoiId, "HuyYeuCauNhap", "YeuCauNhapHang", yc.MaYeuCau);
        return Duoc($"Đã hủy yêu cầu {yc.MaYeuCau}.");
    }

    public async Task<KetQuaThaoTac> XacNhanAsync(int id, string nguoiId)
    {
        var yc = await LayAsync(id);
        if (yc == null) return Khong("Không tìm thấy yêu cầu.");

        var n = await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE dbo.YeuCauNhapHang
               SET TrangThai = {TrangThaiNhapHang.ThuMuaXacNhan}, ThuMuaId = {nguoiId}, NgayThuMuaXacNhan = GETDATE(), NgayCapNhat = GETDATE()
               WHERE Id = {id} AND TrangThai = {TrangThaiNhapHang.ChoThuMua}");
        if (n == 0) return Khong("Yêu cầu đã được xử lý hoặc bị hủy. Vui lòng tải lại trang.");

        await _nhatKy.GhiAsync(nguoiId, "XacNhanYeuCauNhap", "YeuCauNhapHang", yc.MaYeuCau);
        return Duoc($"Đã xác nhận yêu cầu {yc.MaYeuCau}. Sau khi mua xong hãy cập nhật thông tin mua hàng.");
    }

    public async Task<KetQuaThaoTac> TuChoiAsync(int id, string nguoiId, string lyDo)
    {
        lyDo = (lyDo ?? "").Trim();
        if (lyDo.Length < 5) return Khong("Vui lòng ghi rõ lý do từ chối (ít nhất 5 ký tự).");
        if (lyDo.Length > 500) lyDo = lyDo[..500];

        var yc = await LayAsync(id);
        if (yc == null) return Khong("Không tìm thấy yêu cầu.");

        var n = await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE dbo.YeuCauNhapHang
               SET TrangThai = {TrangThaiNhapHang.TuChoi}, ThuMuaId = {nguoiId}, LyDoTuChoi = {lyDo}, NgayCapNhat = GETDATE()
               WHERE Id = {id} AND TrangThai IN ({TrangThaiNhapHang.ChoThuMua}, {TrangThaiNhapHang.ThuMuaXacNhan})");
        if (n == 0) return Khong("Yêu cầu không còn ở bước có thể từ chối.");

        await _nhatKy.GhiAsync(nguoiId, "TuChoiYeuCauNhap", "YeuCauNhapHang", yc.MaYeuCau, null, lyDo);
        return Duoc($"Đã từ chối yêu cầu {yc.MaYeuCau}.");
    }

    public async Task<KetQuaThaoTac> CapNhatMuaAsync(int id, string nguoiId, CapNhatMuaVM vm)
    {
        var yc = await LayAsync(id);
        if (yc == null) return Khong("Không tìm thấy yêu cầu.");

        var ngayMua = vm.NgayMua!.Value.Date;
        if (ngayMua > DateTime.Today) return Khong("Ngày mua không được ở tương lai.");

        var soHd = vm.SoHoaDonMua!.Trim();
        var ncc = vm.NhaCungCap!.Trim();
        var n = await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE dbo.YeuCauNhapHang
               SET TrangThai = {TrangThaiNhapHang.DaMua}, ThuMuaId = {nguoiId}, SoHoaDonMua = {soHd}, NgayMua = {ngayMua},
                   NhaCungCap = {ncc}, SoLuongDaMua = {vm.SoLuongDaMua}, NgayCapNhatMua = GETDATE(), NgayCapNhat = GETDATE()
               WHERE Id = {id} AND TrangThai IN ({TrangThaiNhapHang.ThuMuaXacNhan}, {TrangThaiNhapHang.CanDieuChinh})");
        if (n == 0) return Khong("Yêu cầu chưa được xác nhận hoặc đã chuyển sang bước khác. Vui lòng tải lại trang.");

        await _nhatKy.GhiAsync(nguoiId, "CapNhatMuaHang", "YeuCauNhapHang", yc.MaYeuCau, null, $"{ncc} / HĐ {soHd} / SL {vm.SoLuongDaMua}");
        return Duoc($"Đã cập nhật thông tin mua hàng. Yêu cầu {yc.MaYeuCau} đã chuyển cho kiểm kho xác nhận nhận hàng.");
    }

    public async Task<KetQuaThaoTac> TraLaiAsync(int id, string nguoiId, string lyDo)
    {
        lyDo = (lyDo ?? "").Trim();
        if (lyDo.Length < 5) return Khong("Vui lòng ghi rõ lý do trả lại (ít nhất 5 ký tự).");
        if (lyDo.Length > 500) lyDo = lyDo[..500];

        var yc = await LayAsync(id);
        if (yc == null) return Khong("Không tìm thấy yêu cầu.");

        var n = await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE dbo.YeuCauNhapHang
               SET TrangThai = {TrangThaiNhapHang.CanDieuChinh}, NguoiNhanId = {nguoiId}, GhiChuNhan = {lyDo}, NgayCapNhat = GETDATE()
               WHERE Id = {id} AND TrangThai = {TrangThaiNhapHang.DaMua}");
        if (n == 0) return Khong("Yêu cầu không còn ở bước chờ nhận hàng.");

        await _nhatKy.GhiAsync(nguoiId, "TraLaiHangNhap", "YeuCauNhapHang", yc.MaYeuCau, null, lyDo);
        return Duoc($"Đã trả lại yêu cầu {yc.MaYeuCau} cho thu mua điều chỉnh.");
    }

    // ================= XÁC NHẬN NHẬN HÀNG: sp_XacNhanNhapKho =================
    public async Task<KetQuaThaoTac> NhanHangAsync(int id, string nguoiId, int soLuongNhan, string? ghiChu)
    {
        var pLoi = new SqlParameter("@MaLoi", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var pTb = new SqlParameter("@ThongBao", SqlDbType.NVarChar, 300) { Direction = ParameterDirection.Output };

        await _db.Database.OpenConnectionAsync();
        try
        {
            await using var cmd = _db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "dbo.sp_XacNhanNhapKho";
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add(new SqlParameter("@YeuCauId", SqlDbType.Int) { Value = id });
            cmd.Parameters.Add(new SqlParameter("@NguoiId", SqlDbType.NVarChar, 450) { Value = nguoiId });
            cmd.Parameters.Add(new SqlParameter("@SoLuongNhan", SqlDbType.Int) { Value = soLuongNhan });
            cmd.Parameters.Add(new SqlParameter("@GhiChu", SqlDbType.NVarChar, 500) { Value = string.IsNullOrWhiteSpace(ghiChu) ? DBNull.Value : ghiChu.Trim() });
            cmd.Parameters.Add(pLoi);
            cmd.Parameters.Add(pTb);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }

        if (pLoi.Value is not int loi || loi != 0)
            return Khong(pTb.Value as string ?? "Không xác nhận được nhận hàng.");

        var yc = await LayAsync(id);
        await _nhatKy.GhiAsync(nguoiId, "NhapKho", "YeuCauNhapHang", yc?.MaYeuCau, null, $"+{soLuongNhan} {yc?.MaSP}");
        return Duoc($"Đã nhập kho {soLuongNhan} sản phẩm {yc?.MaSP}. Tồn kho đã được cập nhật.");
    }

    // ================= THÔNG BÁO CHO THU MUA / KIỂM KHO =================
    public async Task<int> DemCanXuLyAsync(VaiTroXuLy vaiTro) =>
        vaiTro.CoViec ? await LocCanXuLy(BangYeuCau(), vaiTro).CountAsync() : 0;

    /// <summary>Số việc cần xử lý và sự kiện mới nhất để hiện popup. Trình duyệt hỏi lại mỗi vài chục giây.</summary>
    public async Task<ThongBaoVM> ThongBaoAsync(VaiTroXuLy vaiTro)
    {
        var vm = new ThongBaoVM { SoCanXuLy = await DemCanXuLyAsync(vaiTro) };
        if (!vaiTro.CoViec) return vm;
        if (vaiTro.ThuMua == vaiTro.KiemKho) return vm;   // Admin (có cả hai bên) chỉ thấy số lượng, không hiện popup

        // Thu mua nhận thông báo yêu cầu mới và yêu cầu bị trả lại; Kiểm kho nhận thông báo hàng đã mua và yêu cầu bị từ chối
        var gioiHan = DateTime.Now.AddDays(-7);
        YeuCauNhapHangRow? moi = null;
        string tieuDe = "", noiDung = "";

        if (vaiTro.ThuMua)
        {
            var khoa = new[] { TrangThaiNhapHang.ChoThuMua, TrangThaiNhapHang.CanDieuChinh };
            moi = await BangYeuCau().Where(x => khoa.Contains(x.TrangThai) && x.NgayCapNhat >= gioiHan)
                .OrderByDescending(x => x.NgayCapNhat).FirstOrDefaultAsync();
            if (moi != null)
            {
                tieuDe = moi.TrangThai == TrangThaiNhapHang.ChoThuMua ? "Có yêu cầu nhập hàng mới" : "Kiểm kho trả lại một yêu cầu";
                noiDung = moi.TrangThai == TrangThaiNhapHang.ChoThuMua
                    ? $"{moi.MaYeuCau}: {moi.MaSP} – {moi.TenSP}, số lượng {moi.SoLuongMuon}, cần có hàng ngày {moi.NgayCanCoHang:dd/MM/yyyy}. Người đặt: {moi.NguoiDat}."
                    : $"{moi.MaYeuCau}: {moi.TenSP}. Lý do: {moi.GhiChuNhan}";
            }
        }
        else if (vaiTro.KiemKho)
        {
            var khoa = new[] { TrangThaiNhapHang.DaMua, TrangThaiNhapHang.TuChoi };
            moi = await BangYeuCau().Where(x => khoa.Contains(x.TrangThai) && x.NgayCapNhat >= gioiHan)
                .OrderByDescending(x => x.NgayCapNhat).FirstOrDefaultAsync();
            if (moi != null)
            {
                tieuDe = moi.TrangThai == TrangThaiNhapHang.DaMua ? "Thu mua đã mua hàng, chờ bạn xác nhận nhận hàng" : "Thu mua từ chối một yêu cầu";
                noiDung = moi.TrangThai == TrangThaiNhapHang.DaMua
                    ? $"{moi.MaYeuCau}: {moi.MaSP} – {moi.TenSP}, đã mua {moi.SoLuongDaMua} từ {moi.NhaCungCap} (HĐ {moi.SoHoaDonMua})."
                    : $"{moi.MaYeuCau}: {moi.TenSP}. Lý do: {moi.LyDoTuChoi}";
            }
        }

        if (moi != null)
            vm.ThongBao = new ThongBaoItemVM
            {
                Khoa = $"{moi.Id}|{moi.NgayCapNhat.Ticks}",
                TieuDe = tieuDe, NoiDung = noiDung,
                Url = $"/ton-kho/yeu-cau/{moi.Id}"
            };
        return vm;
    }

    private static KetQuaThaoTac Khong(string tb) => new(false, tb);
    private static KetQuaThaoTac Duoc(string tb) => new(true, tb);
}
