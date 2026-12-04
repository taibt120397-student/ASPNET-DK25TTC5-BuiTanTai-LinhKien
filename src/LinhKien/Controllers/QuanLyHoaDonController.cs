using System.Security.Claims;
using LinhKien.Services;
using LinhKien.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LinhKien.Controllers;

/// <summary>Nhân viên và Admin: xem yêu cầu xuất hóa đơn, ghi nhận thông tin, xuất hóa đơn, in, xuất Excel.</summary>
[Authorize(Roles = "Admin,NhanVienKinhDoanh")]
[Route("quan-tri/hoa-don")]
public class QuanLyHoaDonController : Controller
{
    private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IHoaDonService _hd;

    public QuanLyHoaDonController(IHoaDonService hd) => _hd = hd;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("")]
    public async Task<IActionResult> Index(string? tuKhoa, string? trangThai, int trang = 1) =>
        View(await _hd.DanhSachAsync(tuKhoa, trangThai, trang));

    [HttpGet("xuat-excel")]
    public async Task<IActionResult> XuatExcel(string? tuKhoa, string? trangThai) =>
        File(_hd.XuatExcel(await _hd.TatCaDeXuatExcelAsync(tuKhoa, trangThai)), Xlsx, $"HoaDon_{DateTime.Now:yyyyMMdd}.xlsx");

    /// <summary>Nhân viên ghi nhận hoặc sửa thông tin xuất hóa đơn thay cho khách.</summary>
    [HttpPost("don-hang/{donHangId:int}/luu"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(int donHangId, HoaDonFormVM form)
    {
        if (!ModelState.IsValid)
            TempData["Loi"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
        else
        {
            var kq = await _hd.LuuYeuCauAsync(donHangId, UserId, laNhanVien: true, form);
            TempData[kq.Ok ? "ThongBao" : "Loi"] = kq.ThongBao;
        }
        return RedirectToAction("ChiTiet", "QuanLyDonHang", new { id = donHangId });
    }

    [HttpPost("don-hang/{donHangId:int}/xuat"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Xuat(int donHangId, string? returnUrl)
    {
        var kq = await _hd.XuatAsync(donHangId, UserId);
        TempData[kq.Ok ? "ThongBao" : "Loi"] = kq.ThongBao;
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("ChiTiet", "QuanLyDonHang", new { id = donHangId });
    }

    [HttpGet("don-hang/{donHangId:int}/in")]
    public async Task<IActionResult> In(int donHangId)
    {
        var vm = await _hd.LayDeInAsync(donHangId, chiChoNguoiDungId: null);
        return vm == null ? NotFound() : View("~/Views/Shared/HoaDonIn.cshtml", vm);
    }
}
