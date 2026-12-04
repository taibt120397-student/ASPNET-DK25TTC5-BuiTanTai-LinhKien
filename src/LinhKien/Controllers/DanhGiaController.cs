using System.Security.Claims;
using LinhKien.Data;
using LinhKien.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LinhKien.Controllers;

[Authorize]
[Route("danh-gia")]
public class DanhGiaController : Controller
{
    private readonly AppDbContext _db;
    private readonly IDanhGiaService _dg;

    public DanhGiaController(AppDbContext db, IDanhGiaService dg)
    {
        _db = db;
        _dg = dg;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost("{sanPhamId:int}/gui"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Gui(int sanPhamId, int soSao, string? noiDung)
    {
        var kq = await _dg.GuiAsync(sanPhamId, UserId, soSao, noiDung);
        TempData[kq.Ok ? "ThongBao" : "Loi"] = kq.ThongBao;
        return await VeSanPhamAsync(sanPhamId);
    }

    [HttpPost("{sanPhamId:int}/xoa"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int sanPhamId)
    {
        var kq = await _dg.XoaCuaToiAsync(sanPhamId, UserId);
        TempData[kq.Ok ? "ThongBao" : "Loi"] = kq.ThongBao;
        return await VeSanPhamAsync(sanPhamId);
    }

    /// <summary>Nhân viên hoặc Admin gỡ đánh giá không phù hợp.</summary>
    [Authorize(Roles = "Admin,NhanVienKinhDoanh")]
    [HttpPost("{id:int}/go"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Go(int id)
    {
        var sanPhamId = await _db.DanhGias.Where(x => x.Id == id).Select(x => x.SanPhamId).FirstOrDefaultAsync();
        var kq = await _dg.GoAsync(id, UserId);
        TempData[kq.Ok ? "ThongBao" : "Loi"] = kq.ThongBao;
        return sanPhamId == 0 ? RedirectToAction("Index", "Home") : await VeSanPhamAsync(sanPhamId);
    }

    private async Task<IActionResult> VeSanPhamAsync(int sanPhamId)
    {
        var slug = await _db.SanPhams.AsNoTracking().Where(s => s.Id == sanPhamId).Select(s => s.Slug).FirstOrDefaultAsync();
        if (string.IsNullOrEmpty(slug)) return RedirectToAction("Index", "Home");
        return Redirect(Url.Action("ChiTiet", "SanPham", new { slug })! + "#danh-gia");
    }
}
