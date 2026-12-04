using System.Security.Claims;
using LinhKien.Models;
using LinhKien.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinhKien.ViewComponents;

public class TonKhoBadgeVM
{
    public int Dem { get; set; }
    public string UserId { get; set; } = "";
}

/// <summary>Nốt đỏ ghi số yêu cầu nhập hàng đang chờ người dùng xử lý, đặt cạnh chữ "Tồn kho" trên menu.</summary>
public class TonKhoBadgeViewComponent : ViewComponent
{
    private readonly ITonKhoService _tk;

    public TonKhoBadgeViewComponent(ITonKhoService tk) => _tk = tk;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var laAdmin = UserClaimsPrincipal.IsInRole(VaiTro.Admin);
        var vai = new VaiTroXuLy(laAdmin || UserClaimsPrincipal.IsInRole(VaiTro.ThuMua), laAdmin || UserClaimsPrincipal.IsInRole(VaiTro.KiemKho));
        return View(new TonKhoBadgeVM
        {
            Dem = await _tk.DemCanXuLyAsync(vai),
            UserId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier) ?? ""
        });
    }
}
