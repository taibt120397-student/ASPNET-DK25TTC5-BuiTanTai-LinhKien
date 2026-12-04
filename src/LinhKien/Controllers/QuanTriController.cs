using System.Security.Claims;
using LinhKien.Models;
using LinhKien.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LinhKien.Controllers;

/// <summary>Trang tổng quan: Admin xem toàn cửa hàng, nhân viên kinh doanh xem doanh thu và KPI của chính mình.</summary>
[Authorize(Roles = "Admin,NhanVienKinhDoanh")]
[Route("quan-tri")]
public class QuanTriController : Controller
{
    private readonly IBaoCaoService _bc;

    public QuanTriController(IBaoCaoService bc) => _bc = bc;

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var nhanVienId = User.IsInRole(VaiTro.Admin) ? null : User.FindFirstValue(ClaimTypes.NameIdentifier);
        return View(await _bc.DashboardAsync(nhanVienId));
    }
}
