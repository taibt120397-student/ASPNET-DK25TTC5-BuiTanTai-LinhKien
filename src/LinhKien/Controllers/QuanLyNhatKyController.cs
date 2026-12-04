using LinhKien.Data;
using LinhKien.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LinhKien.Controllers;

/// <summary>Tra cứu nhật ký thao tác theo người dùng, hành động, thời gian: chỉ Admin (UC15).</summary>
[Authorize(Roles = "Admin")]
[Route("quan-tri/nhat-ky")]
public class QuanLyNhatKyController : Controller
{
    private const int MoiTrang = 20;

    private readonly AppDbContext _db;

    public QuanLyNhatKyController(AppDbContext db) => _db = db;

    [HttpGet("")]
    public async Task<IActionResult> Index(string? tuKhoa, string? hanhDong, DateTime? tuNgay, DateTime? denNgay, int trang = 1)
    {
        var q = _db.NhatKys.AsNoTracking().AsQueryable();

        if (!string.IsNullOrEmpty(hanhDong)) q = q.Where(x => x.HanhDong == hanhDong);
        if (tuNgay.HasValue) q = q.Where(x => x.ThoiGian >= tuNgay.Value.Date);
        if (denNgay.HasValue)
        {
            var den = denNgay.Value.Date.AddDays(1);
            q = q.Where(x => x.ThoiGian < den);
        }
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var k = tuKhoa.Trim();
            var idKhop = _db.Users.Where(u => (u.Email != null && u.Email.Contains(k)) || (u.HoTen != null && u.HoTen.Contains(k))).Select(u => u.Id);
            q = q.Where(x => (x.NguoiDungId != null && idKhop.Contains(x.NguoiDungId))
                             || (x.KhoaBanGhi != null && x.KhoaBanGhi.Contains(k)) || x.BangTacDong.Contains(k));
        }

        var tong = await q.CountAsync();
        var tongTrang = Math.Max(1, (int)Math.Ceiling(tong / (double)MoiTrang));
        trang = Math.Clamp(trang, 1, tongTrang);

        var items = await q.OrderByDescending(x => x.ThoiGian).ThenByDescending(x => x.Id)
            .Skip((trang - 1) * MoiTrang).Take(MoiTrang).ToListAsync();

        var ids = items.Where(x => x.NguoiDungId != null).Select(x => x.NguoiDungId!).Distinct().ToList();
        var email = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Email ?? u.Id);

        return View(new NhatKyListVM
        {
            Rows = items.Select(x => new NhatKyRowVM
            {
                Id = x.Id, ThoiGian = x.ThoiGian, HanhDong = x.HanhDong, BangTacDong = x.BangTacDong,
                KhoaBanGhi = x.KhoaBanGhi, GiaTriCu = x.GiaTriCu, GiaTriMoi = x.GiaTriMoi,
                NguoiThucHien = x.NguoiDungId == null ? "Không xác định (SSMS hoặc hệ thống)" : email.GetValueOrDefault(x.NguoiDungId, "(tài khoản đã xóa)")
            }).ToList(),
            TuKhoa = tuKhoa, HanhDong = hanhDong, TuNgay = tuNgay, DenNgay = denNgay,
            DanhSachHanhDong = await _db.NhatKys.AsNoTracking().Select(x => x.HanhDong).Distinct().OrderBy(x => x).ToListAsync(),
            Trang = trang, TongTrang = tongTrang, TongSo = tong
        });
    }
}
