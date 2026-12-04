using System.Security.Claims;
using LinhKien.Models;
using LinhKien.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LinhKien.Controllers;

[Authorize(Roles = "Admin,NhanVienKinhDoanh")]
[Route("quan-tri/bao-cao")]
public class BaoCaoController : Controller
{
    private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IBaoCaoService _bc;
    private readonly UserManager<ApplicationUser> _users;

    public BaoCaoController(IBaoCaoService bc, UserManager<ApplicationUser> users)
    {
        _bc = bc;
        _users = users;
    }

    private string MyId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool LaAdmin => User.IsInRole(VaiTro.Admin);

    /// <summary>Admin chọn được toàn cửa hàng hoặc từng nhân viên; nhân viên kinh doanh chỉ xem số liệu của chính mình.</summary>
    private string? PhamVi(string? nv) => LaAdmin ? (string.IsNullOrEmpty(nv) ? null : nv) : MyId;

    [HttpGet("")]
    public IActionResult Index() => RedirectToAction(nameof(DoanhThu));

    // ---------- Doanh thu (có KPI) ----------
    [HttpGet("doanh-thu")]
    public async Task<IActionResult> DoanhThu(DateTime? tuNgay, DateTime? denNgay, string theo = "ngay", string? nv = null)
    {
        var den = denNgay ?? DateTime.Today;
        var tu = tuNgay ?? new DateTime(den.Year, den.Month, 1);          // mặc định: từ đầu tháng đến nay
        var r = await _bc.DoanhThuAsync(tu, den, theo, PhamVi(nv));
        r.LaAdmin = LaAdmin;
        if (LaAdmin) r.NhanVienChon = await DanhSachNhanVienAsync();
        return View(r);
    }

    [HttpGet("doanh-thu/xuat")]
    public async Task<IActionResult> XuatDoanhThu(DateTime? tuNgay, DateTime? denNgay, string theo = "ngay", string? nv = null)
    {
        var den = denNgay ?? DateTime.Today;
        var tu = tuNgay ?? new DateTime(den.Year, den.Month, 1);
        var r = await _bc.DoanhThuAsync(tu, den, theo, PhamVi(nv));
        if (r.Loi != null)
        {
            TempData["Loi"] = r.Loi;
            return RedirectToAction(nameof(DoanhThu), new { tuNgay = tu, denNgay = den, theo, nv });
        }
        return File(_bc.XuatDoanhThu(r), Xlsx, $"DoanhThu_{r.TuNgay:yyyyMMdd}_{r.DenNgay:yyyyMMdd}.xlsx");
    }

    // ---------- Doanh thu theo nhân viên (Admin) ----------
    [Authorize(Roles = VaiTro.Admin)]
    [HttpGet("nhan-vien")]
    public async Task<IActionResult> DoanhThuNhanVien(int? nam, int? thang)
    {
        var (n, t) = ChuanHoaThang(nam, thang);
        return View(await _bc.DoanhThuNhanVienAsync(n, t));
    }

    [Authorize(Roles = VaiTro.Admin)]
    [HttpGet("nhan-vien/xuat")]
    public async Task<IActionResult> XuatDoanhThuNhanVien(int? nam, int? thang)
    {
        var (n, t) = ChuanHoaThang(nam, thang);
        return File(_bc.XuatDoanhThuNhanVien(await _bc.DoanhThuNhanVienAsync(n, t)), Xlsx, $"DoanhThuNhanVien_{n}{t:00}.xlsx");
    }

    // ---------- Bán chạy ----------
    [HttpGet("ban-chay")]
    public async Task<IActionResult> BanChay(int top = 20) => View(await _bc.BanChayAsync(Math.Clamp(top, 1, 100)));

    [HttpGet("ban-chay/xuat")]
    public async Task<IActionResult> XuatBanChay(int top = 20) =>
        File(_bc.XuatBanChay(await _bc.BanChayAsync(Math.Clamp(top, 1, 100))), Xlsx, $"SanPhamBanChay_{DateTime.Now:yyyyMMdd}.xlsx");

    // ---------- hỗ trợ ----------
    private static (int Nam, int Thang) ChuanHoaThang(int? nam, int? thang)
    {
        var homNay = DateTime.Today;
        var n = nam is >= 2000 and <= 2100 ? nam.Value : homNay.Year;
        var t = thang is >= 1 and <= 12 ? thang.Value : homNay.Month;
        return (n, t);
    }

    private async Task<List<(string Id, string Ten)>> DanhSachNhanVienAsync()
    {
        var admin = await _users.GetUsersInRoleAsync(VaiTro.Admin);
        var kinhDoanh = await _users.GetUsersInRoleAsync(VaiTro.NhanVienKinhDoanh);
        return admin.Concat(kinhDoanh).DistinctBy(u => u.Id)
            .Select(u => (Id: u.Id, Ten: u.HoTen ?? u.Email ?? u.Id))
            .OrderBy(x => x.Ten).ToList();
    }
}
