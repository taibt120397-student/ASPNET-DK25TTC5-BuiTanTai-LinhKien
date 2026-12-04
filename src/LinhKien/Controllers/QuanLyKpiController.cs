using System.Globalization;
using System.Security.Claims;
using LinhKien.Models;
using LinhKien.Services;
using LinhKien.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LinhKien.Controllers;

/// <summary>Admin đặt KPI doanh thu theo tháng: toàn cửa hàng và từng nhân viên kinh doanh.</summary>
[Authorize(Roles = VaiTro.Admin)]
[Route("quan-tri/kpi")]
public class QuanLyKpiController : Controller
{
    private const string KhoaCuaHang = "_all";

    private readonly IKpiService _kpi;
    private readonly IBaoCaoService _bc;
    private readonly UserManager<ApplicationUser> _users;

    public QuanLyKpiController(IKpiService kpi, IBaoCaoService bc, UserManager<ApplicationUser> users)
    {
        _kpi = kpi;
        _bc = bc;
        _users = users;
    }

    private string MyId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("")]
    public async Task<IActionResult> Index(int? nam, int? thang)
    {
        var homNay = DateTime.Today;
        var n = nam is >= 2000 and <= 2100 ? nam.Value : homNay.Year;
        var t = thang is >= 1 and <= 12 ? thang.Value : homNay.Month;

        var muc = await _kpi.LayThangAsync(n, t);
        var doanhThu = await _bc.DoanhThuNhanVienAsync(n, t);

        var vm = new KpiTrangVM { Nam = n, Thang = t };
        vm.Dong.Add(new KpiDongVM
        {
            Khoa = KhoaCuaHang, Ten = "Toàn cửa hàng",
            MucTieu = muc.TryGetValue("", out var kc) ? kc : null,
            DoanhThuDaDat = doanhThu.CuaHang.DoanhThu
        });

        var admin = await _users.GetUsersInRoleAsync(VaiTro.Admin);
        var kinhDoanh = await _users.GetUsersInRoleAsync(VaiTro.NhanVienKinhDoanh);
        foreach (var u in kinhDoanh.Concat(admin).DistinctBy(x => x.Id).OrderBy(x => x.HoTen ?? x.Email))
        {
            vm.Dong.Add(new KpiDongVM
            {
                Khoa = u.Id, Ten = u.HoTen ?? u.Email ?? u.Id,
                VaiTro = kinhDoanh.Any(x => x.Id == u.Id) ? VaiTro.Ten(VaiTro.NhanVienKinhDoanh) : VaiTro.Ten(VaiTro.Admin),
                MucTieu = muc.TryGetValue(u.Id, out var k) ? k : null,
                DoanhThuDaDat = doanhThu.Rows.FirstOrDefault(r => r.NhanVienId == u.Id)?.DoanhThu ?? 0
            });
        }
        return View(vm);
    }

    [HttpPost("luu"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(int nam, int thang, Dictionary<string, string?> muc)
    {
        if (nam is < 2000 or > 2100 || thang is < 1 or > 12)
        {
            TempData["Loi"] = "Tháng hoặc năm không hợp lệ.";
            return RedirectToAction(nameof(Index));
        }

        var soLuu = 0;
        foreach (var (khoa, giaTri) in muc)
        {
            decimal? v = null;
            if (!string.IsNullOrWhiteSpace(giaTri))
            {
                if (!decimal.TryParse(giaTri.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) || d < 0 || d > 1_000_000_000_000m)
                {
                    TempData["Loi"] = $"Giá trị KPI \"{giaTri}\" không hợp lệ.";
                    return RedirectToAction(nameof(Index), new { nam, thang });
                }
                v = d;
            }
            await _kpi.LuuAsync(nam, thang, khoa == KhoaCuaHang ? null : khoa, v, MyId);
            soLuu++;
        }

        TempData["ThongBao"] = $"Đã lưu KPI tháng {thang:00}/{nam}.";
        return RedirectToAction(nameof(Index), new { nam, thang });
    }
}
