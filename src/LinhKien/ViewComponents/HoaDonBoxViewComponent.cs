using LinhKien.Services;
using LinhKien.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LinhKien.ViewComponents;

/// <summary>Khối "Hóa đơn" trong trang chi tiết đơn hàng: dùng cho khách (xem đơn của mình) và cho nhân viên.</summary>
public class HoaDonBoxViewComponent : ViewComponent
{
    private readonly IHoaDonService _hd;

    public HoaDonBoxViewComponent(IHoaDonService hd) => _hd = hd;

    public async Task<IViewComponentResult> InvokeAsync(int donHangId, string trangThaiDon, bool laNhanVien)
    {
        var hd = await _hd.LayAsync(donHangId);
        var vm = new HoaDonBoxVM { DonHangId = donHangId, TrangThaiDon = trangThaiDon, LaNhanVien = laNhanVien, HoaDon = hd };
        if (hd != null)
            vm.Form = new HoaDonFormVM { TenDonVi = hd.TenDonVi, MaSoThue = hd.MaSoThue, DiaChiDonVi = hd.DiaChiDonVi, EmailNhan = hd.EmailNhan };
        return View(vm);
    }
}
