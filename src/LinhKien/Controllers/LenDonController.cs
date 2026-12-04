using System.Security.Claims;
using LinhKien.Helpers;
using LinhKien.Models;
using LinhKien.Services;
using LinhKien.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LinhKien.Controllers;

/// <summary>Nhân viên kinh doanh (và Admin) lên đơn trực tiếp thay khách: khách gọi điện hoặc đến cửa hàng.</summary>
[Authorize(Roles = VaiTro.BanHang)]
[Route("quan-tri/len-don")]
public class LenDonController : Controller
{
    private readonly IDonNhanVienService _don;
    private readonly IKhachHangService _khach;
    private readonly CuaHangOptions _shop;

    public LenDonController(IDonNhanVienService don, IKhachHangService khach, IOptions<CuaHangOptions> shop)
    {
        _don = don;
        _khach = khach;
        _shop = shop.Value;
    }

    private string MyId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private LenDonVM MoiForm() => new() { PhiCoDinh = _shop.PhiVanChuyen, NguongMienPhi = _shop.NguongMienPhi };

    private void GanCauHinh(LenDonVM vm)
    {
        vm.PhiCoDinh = _shop.PhiVanChuyen;
        vm.NguongMienPhi = _shop.NguongMienPhi;
    }

    [HttpGet("")]
    public IActionResult Index() => View(MoiForm());

    [HttpPost(""), ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(LenDonVM vm)
    {
        GanCauHinh(vm);

        if (vm.PhuongThucThanhToan is not (PhuongThucThanhToan.COD or PhuongThucThanhToan.ChuyenKhoan))
            ModelState.AddModelError(nameof(vm.PhuongThucThanhToan), "Hình thức thanh toán không hợp lệ.");
        if (string.IsNullOrWhiteSpace(vm.DiaChi) || vm.DiaChi.Trim().Length < 10)
            ModelState.AddModelError(nameof(vm.DiaChi), "Nhập địa chỉ giao hàng đầy đủ (số nhà, đường, phường/xã, quận/huyện, tỉnh/thành).");

        var dong = BanHangHelper.DocDong(vm.DongJson, out var loiDong);
        if (dong == null) ModelState.AddModelError("", loiDong!);
        if (!ModelState.IsValid) return View(vm);

        var tienHang = dong!.Sum(d => d.SoLuong * d.DonGia);
        if (vm.GiamGia > tienHang)
        {
            ModelState.AddModelError(nameof(vm.GiamGia), "Số tiền giảm không được lớn hơn tiền hàng.");
            return View(vm);
        }

        var (khach, loiKhach) = await _khach.TimHoacTaoAsync(vm.TenKhach, vm.DienThoai, vm.Email, MyId);
        if (khach == null)
        {
            ModelState.AddModelError("", loiKhach ?? "Không xác định được tài khoản khách hàng.");
            return View(vm);
        }

        var kq = await _don.TaoDonAsync(new YeuCauTaoDon
        {
            NhanVienId = MyId, KhachId = khach.Id,
            TenNguoiNhan = BanHangHelper.Cat(vm.TenKhach, 100)!,
            DienThoai = BanHangHelper.ChuanHoaDienThoai(vm.DienThoai),
            DiaChiGiao = BanHangHelper.Cat(vm.DiaChi, 300)!,
            PhuongThuc = vm.PhuongThucThanhToan,
            Dong = dong!, TienGiam = vm.GiamGia, PhiVanChuyen = vm.PhiVanChuyen, GhiChu = vm.GhiChu
        });

        if (kq.Ok)
        {
            TempData["ThongBao"] = $"Đã tạo đơn {kq.MaDon} cho khách {vm.TenKhach.Trim()}"
                + (khach.MoiTao ? $" (đã tạo tài khoản khách mới: {khach.Email})." : ".");
            return RedirectToAction("ChiTiet", "QuanLyDonHang", new { id = kq.DonHangId });
        }

        ModelState.AddModelError("", kq.ThongBao);
        ViewBag.Thieu = kq.Thieu;
        return View(vm);
    }

    /// <summary>Tìm sản phẩm theo mã hoặc tên (dùng chung cho lên đơn và lập báo giá).</summary>
    [HttpGet("tim-san-pham")]
    public async Task<IActionResult> TimSanPham(string? tuKhoa) => Json(await _don.TimSanPhamAsync(tuKhoa));
}
