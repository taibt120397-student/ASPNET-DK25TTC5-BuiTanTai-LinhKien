using System.Security.Claims;
using LinhKien.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinhKien.ViewComponents;

/// <summary>Khối đánh giá ở trang chi tiết sản phẩm: tóm tắt sao, danh sách, form gửi đánh giá.</summary>
public class DanhGiaViewComponent : ViewComponent
{
    private readonly IDanhGiaService _dg;

    public DanhGiaViewComponent(IDanhGiaService dg) => _dg = dg;

    public async Task<IViewComponentResult> InvokeAsync(int sanPhamId)
    {
        var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        var laNhanVien = UserClaimsPrincipal.IsInRole("Admin") || UserClaimsPrincipal.IsInRole("NhanVienKinhDoanh");
        _ = int.TryParse(HttpContext.Request.Query["dg"], out var trang);

        var vm = await _dg.LayAsync(sanPhamId, userId, laNhanVien, trang <= 0 ? 1 : trang);
        return View(vm);
    }
}

/// <summary>Dòng "★ 4,5 (12 đánh giá)" ngay dưới tên sản phẩm.</summary>
public class DanhGiaTomTatViewComponent : ViewComponent
{
    private readonly IDanhGiaService _dg;

    public DanhGiaTomTatViewComponent(IDanhGiaService dg) => _dg = dg;

    public async Task<IViewComponentResult> InvokeAsync(int sanPhamId) => View(await _dg.TomTatAsync(sanPhamId));
}
