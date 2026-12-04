using System.Security.Claims;
using LinhKien.Services;
using LinhKien.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LinhKien.Controllers;

/// <summary>Khách hàng: yêu cầu xuất hóa đơn cho đơn của mình và xem/in hóa đơn đã xuất.</summary>
[Authorize]
[Route("hoa-don")]
public class HoaDonController : Controller
{
    private readonly IHoaDonService _hd;

    public HoaDonController(IHoaDonService hd) => _hd = hd;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost("don-hang/{donHangId:int}/yeu-cau"), ValidateAntiForgeryToken]
    public async Task<IActionResult> YeuCau(int donHangId, HoaDonFormVM form)
    {
        if (!ModelState.IsValid)
        {
            TempData["Loi"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
        }
        else
        {
            var kq = await _hd.LuuYeuCauAsync(donHangId, UserId, laNhanVien: false, form);
            TempData[kq.Ok ? "ThongBao" : "Loi"] = kq.ThongBao;
        }
        return RedirectToAction("ChiTietDon", "TaiKhoan", new { id = donHangId });
    }

    [HttpGet("don-hang/{donHangId:int}")]
    public async Task<IActionResult> Xem(int donHangId)
    {
        var vm = await _hd.LayDeInAsync(donHangId, UserId);
        return vm == null ? NotFound() : View("~/Views/Shared/HoaDonIn.cshtml", vm);
    }
}
