using LinhKien.Data;
using LinhKien.Models;
using LinhKien.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LinhKien.Services;

public interface IDanhGiaService
{
    Task<DanhGiaTomTatVM> TomTatAsync(int sanPhamId);
    Task<DanhGiaListVM> LayAsync(int sanPhamId, string? userId, bool laNhanVien, int trang);
    Task<KetQuaThaoTac> GuiAsync(int sanPhamId, string userId, int soSao, string? noiDung);
    Task<KetQuaThaoTac> XoaCuaToiAsync(int sanPhamId, string userId);
    Task<KetQuaThaoTac> GoAsync(int danhGiaId, string nguoiThucHienId);
}

/// <summary>Quy tắc: chỉ khách đã mua sản phẩm trong đơn Hoàn thành mới được đánh giá; mỗi người một đánh giá cho mỗi sản phẩm.</summary>
public class DanhGiaService : IDanhGiaService
{
    public const int MoiTrang = 5;

    private readonly AppDbContext _db;
    private readonly INhatKyService _nhatKy;

    public DanhGiaService(AppDbContext db, INhatKyService nhatKy)
    {
        _db = db;
        _nhatKy = nhatKy;
    }

    public async Task<DanhGiaTomTatVM> TomTatAsync(int sanPhamId)
    {
        var phanBo = await _db.DanhGias.AsNoTracking().Where(x => x.SanPhamId == sanPhamId)
            .GroupBy(x => x.SoSao).Select(g => new { Sao = g.Key, Dem = g.Count() }).ToListAsync();

        var vm = new DanhGiaTomTatVM { SanPhamId = sanPhamId };
        foreach (var p in phanBo.Where(p => p.Sao is >= 1 and <= 5)) vm.PhanBo[p.Sao] = p.Dem;
        vm.Tong = vm.PhanBo.Sum();
        vm.TrungBinh = vm.Tong == 0 ? 0 : Enumerable.Range(1, 5).Sum(s => s * vm.PhanBo[s]) / (double)vm.Tong;
        return vm;
    }

    public async Task<DanhGiaListVM> LayAsync(int sanPhamId, string? userId, bool laNhanVien, int trang)
    {
        var vm = new DanhGiaListVM
        {
            SanPhamId = sanPhamId,
            DaDangNhap = userId != null,
            LaNhanVien = laNhanVien,
            TomTat = await TomTatAsync(sanPhamId)
        };

        vm.Slug = await _db.SanPhams.AsNoTracking().Where(s => s.Id == sanPhamId).Select(s => s.Slug).FirstOrDefaultAsync();
        vm.TongTrang = Math.Max(1, (int)Math.Ceiling(vm.TomTat.Tong / (double)MoiTrang));
        vm.Trang = Math.Clamp(trang, 1, vm.TongTrang);

        var rows = await _db.DanhGias.AsNoTracking().Where(x => x.SanPhamId == sanPhamId)
            .OrderByDescending(x => x.NgayTao).ThenByDescending(x => x.Id)
            .Skip((vm.Trang - 1) * MoiTrang).Take(MoiTrang)
            .Select(x => new { x.Id, x.SoSao, x.NoiDung, x.NgayTao, x.NguoiDungId, HoTen = x.NguoiDung!.HoTen, Email = x.NguoiDung.Email })
            .ToListAsync();

        vm.Items = rows.Select(x => new DanhGiaItemVM
        {
            Id = x.Id, SoSao = x.SoSao, NoiDung = x.NoiDung, NgayTao = x.NgayTao,
            TenHienThi = !string.IsNullOrWhiteSpace(x.HoTen) ? x.HoTen! : CheEmail(x.Email),
            LaCuaToi = userId != null && x.NguoiDungId == userId
        }).ToList();

        if (userId != null)
        {
            vm.DaMua = await DaMuaHoanThanhAsync(sanPhamId, userId);
            var cua = await _db.DanhGias.AsNoTracking().FirstOrDefaultAsync(x => x.SanPhamId == sanPhamId && x.NguoiDungId == userId);
            if (cua != null)
                vm.CuaToi = new DanhGiaItemVM { Id = cua.Id, SoSao = cua.SoSao, NoiDung = cua.NoiDung, NgayTao = cua.NgayTao, LaCuaToi = true };
        }
        return vm;
    }

    public async Task<KetQuaThaoTac> GuiAsync(int sanPhamId, string userId, int soSao, string? noiDung)
    {
        if (soSao is < 1 or > 5) return new KetQuaThaoTac(false, "Vui lòng chọn số sao từ 1 đến 5.");
        noiDung = string.IsNullOrWhiteSpace(noiDung) ? null : noiDung.Trim();
        if (noiDung != null && noiDung.Length > 1000) return new KetQuaThaoTac(false, "Nhận xét tối đa 1000 ký tự.");

        if (!await DaMuaHoanThanhAsync(sanPhamId, userId))
            return new KetQuaThaoTac(false, "Bạn chỉ có thể đánh giá sản phẩm đã mua trong đơn hàng hoàn thành.");

        var dg = await _db.DanhGias.FirstOrDefaultAsync(x => x.SanPhamId == sanPhamId && x.NguoiDungId == userId);
        var moi = dg == null;
        if (moi)
            _db.DanhGias.Add(new DanhGia { SanPhamId = sanPhamId, NguoiDungId = userId, SoSao = soSao, NoiDung = noiDung, NgayTao = DateTime.Now });
        else
        {
            dg!.SoSao = soSao;
            dg.NoiDung = noiDung;
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)   // chỉ mục duy nhất (SanPhamId, NguoiDungId): hai lần gửi cùng lúc
        {
            return new KetQuaThaoTac(false, "Không lưu được đánh giá, vui lòng thử lại.");
        }
        return new KetQuaThaoTac(true, moi ? "Cảm ơn bạn đã đánh giá sản phẩm." : "Đã cập nhật đánh giá của bạn.");
    }

    public async Task<KetQuaThaoTac> XoaCuaToiAsync(int sanPhamId, string userId)
    {
        var dg = await _db.DanhGias.FirstOrDefaultAsync(x => x.SanPhamId == sanPhamId && x.NguoiDungId == userId);
        if (dg == null) return new KetQuaThaoTac(false, "Không tìm thấy đánh giá của bạn.");
        _db.DanhGias.Remove(dg);
        await _db.SaveChangesAsync();
        return new KetQuaThaoTac(true, "Đã xóa đánh giá của bạn.");
    }

    /// <summary>Nhân viên hoặc Admin gỡ đánh giá không phù hợp; có ghi nhật ký.</summary>
    public async Task<KetQuaThaoTac> GoAsync(int danhGiaId, string nguoiThucHienId)
    {
        var dg = await _db.DanhGias.FirstOrDefaultAsync(x => x.Id == danhGiaId);
        if (dg == null) return new KetQuaThaoTac(false, "Không tìm thấy đánh giá.");

        var ma = await _db.SanPhams.Where(s => s.Id == dg.SanPhamId).Select(s => s.MaSP).FirstOrDefaultAsync();
        var noiDung = $"{dg.SoSao} sao: {(dg.NoiDung ?? "(không nhận xét)")}";
        _db.DanhGias.Remove(dg);
        await _db.SaveChangesAsync();
        await _nhatKy.GhiAsync(nguoiThucHienId, "GoDanhGia", "DanhGia", ma, noiDung.Length > 200 ? noiDung[..200] : noiDung, null);
        return new KetQuaThaoTac(true, "Đã gỡ đánh giá.");
    }

    private Task<bool> DaMuaHoanThanhAsync(int sanPhamId, string userId) =>
        (from c in _db.ChiTietDonHangs
         join d in _db.DonHangs on c.DonHangId equals d.Id
         where d.NguoiDungId == userId && d.TrangThai == TrangThaiDon.HoanThanh && c.SanPhamId == sanPhamId
         select c.Id).AnyAsync();

    /// <summary>nguyenvana@gmail.com thành ng***@gmail.com để không lộ email đầy đủ.</summary>
    private static string CheEmail(string? email)
    {
        if (string.IsNullOrEmpty(email) || !email.Contains('@')) return "Khách hàng";
        var i = email.IndexOf('@');
        var dau = email[..Math.Min(2, i)];
        return dau + "***" + email[i..];
    }
}
