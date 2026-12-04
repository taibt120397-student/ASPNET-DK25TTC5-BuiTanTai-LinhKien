using System.Security.Claims;
using LinhKien.Helpers;
using LinhKien.Models;
using LinhKien.Services;
using LinhKien.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LinhKien.Controllers;

/// <summary>
/// Báo giá của nhân viên kinh doanh: lập (Nháp) → gửi khách → khách chấp nhận / từ chối → chuyển thành đơn hàng.
/// Nhân viên chỉ thao tác báo giá của mình; Admin thao tác được tất cả.
/// </summary>
[Authorize(Roles = VaiTro.BanHang)]
[Route("quan-tri/bao-gia")]
public class QuanLyBaoGiaController : Controller
{
    private readonly IBaoGiaService _bg;
    private readonly CuaHangOptions _shop;

    public QuanLyBaoGiaController(IBaoGiaService bg, IOptions<CuaHangOptions> shop)
    {
        _bg = bg;
        _shop = shop.Value;
    }

    private string MyId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool LaAdmin => User.IsInRole(VaiTro.Admin);

    private void GanCauHinh(BaoGiaFormVM vm)
    {
        vm.PhiCoDinh = _shop.PhiVanChuyen;
        vm.NguongMienPhi = _shop.NguongMienPhi;
    }

    // ================= DANH SÁCH =================
    [HttpGet("")]
    public async Task<IActionResult> Index(string? trangThai, string? tuKhoa, int trang = 1) =>
        View(await _bg.DanhSachAsync(trangThai, tuKhoa, trang, MyId, LaAdmin));

    // ================= LẬP MỚI =================
    [HttpGet("tao")]
    public IActionResult Tao()
    {
        var vm = new BaoGiaFormVM { HanHieuLuc = DateTime.Today.AddDays(7) };
        GanCauHinh(vm);
        return View("Form", vm);
    }

    [HttpPost("tao"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Tao(BaoGiaFormVM vm)
    {
        vm.Id = 0;      // không tin giá trị Id từ trình duyệt khi lập mới
        return await LuuAsync(vm);
    }

    // ================= SỬA (chỉ khi Nháp) =================
    [HttpGet("{id:int}/sua")]
    public async Task<IActionResult> Sua(int id)
    {
        var vm = await _bg.LayDeSuaAsync(id, MyId, LaAdmin);
        if (vm == null)
        {
            TempData["Loi"] = "Không tìm thấy báo giá, hoặc báo giá không còn ở trạng thái Nháp. Hãy bấm \"Mở lại để sửa\" trước.";
            return RedirectToAction(nameof(Index));
        }
        GanCauHinh(vm);
        return View("Form", vm);
    }

    [HttpPost("{id:int}/sua"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Sua(int id, BaoGiaFormVM vm)
    {
        vm.Id = id;
        return await LuuAsync(vm);
    }

    private async Task<IActionResult> LuuAsync(BaoGiaFormVM vm)
    {
        GanCauHinh(vm);
        if (vm.HanHieuLuc.HasValue && vm.HanHieuLuc.Value.Date < DateTime.Today)
            ModelState.AddModelError(nameof(vm.HanHieuLuc), "Hạn hiệu lực không được ở quá khứ.");

        if (ModelState.IsValid)
        {
            var (kq, id) = await _bg.LuuAsync(vm, MyId, LaAdmin);
            if (kq.Ok)
            {
                TempData["ThongBao"] = kq.ThongBao;
                return RedirectToAction(nameof(ChiTiet), new { id });
            }
            ModelState.AddModelError("", kq.ThongBao);
        }
        return View("Form", vm);
    }

    // ================= CHI TIẾT / IN =================
    [HttpGet("{id:int}")]
    public async Task<IActionResult> ChiTiet(int id)
    {
        var vm = await _bg.LayAsync(id, MyId, LaAdmin);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpGet("{id:int}/in")]
    public async Task<IActionResult> In(int id)
    {
        var vm = await _bg.LayAsync(id, MyId, LaAdmin);
        if (vm == null) return NotFound();
        return View(new BaoGiaInVM { Bg = vm.Bg, Dong = vm.Dong, Shop = _shop });
    }

    // ================= CHUYỂN TRẠNG THÁI =================
    [HttpPost("{id:int}/gui"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Gui(int id) => Ket(await _bg.GuiAsync(id, MyId, LaAdmin), id);

    [HttpPost("{id:int}/chap-nhan"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ChapNhan(int id) => Ket(await _bg.ChapNhanAsync(id, MyId, LaAdmin), id);

    [HttpPost("{id:int}/tu-choi"), ValidateAntiForgeryToken]
    public async Task<IActionResult> TuChoi(int id, string? lyDo) => Ket(await _bg.TuChoiAsync(id, lyDo ?? "", MyId, LaAdmin), id);

    [HttpPost("{id:int}/mo-lai"), ValidateAntiForgeryToken]
    public async Task<IActionResult> MoLai(int id) => Ket(await _bg.MoLaiAsync(id, MyId, LaAdmin), id);

    [HttpPost("{id:int}/gia-han"), ValidateAntiForgeryToken]
    public async Task<IActionResult> GiaHan(int id, DateTime? hanMoi)
    {
        if (!hanMoi.HasValue)
        {
            TempData["Loi"] = "Chọn hạn hiệu lực mới.";
            return RedirectToAction(nameof(ChiTiet), new { id });
        }
        return Ket(await _bg.GiaHanAsync(id, hanMoi.Value, MyId, LaAdmin), id);
    }

    [HttpPost("{id:int}/xoa"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var kq = await _bg.XoaAsync(id, MyId, LaAdmin);
        if (kq.Ok)
        {
            TempData["ThongBao"] = kq.ThongBao;
            return RedirectToAction(nameof(Index));
        }
        return Ket(kq, id);
    }

    // ================= CHUYỂN THÀNH ĐƠN =================
    [HttpGet("{id:int}/chuyen-don")]
    public async Task<IActionResult> ChuyenDon(int id)
    {
        var ct = await _bg.LayAsync(id, MyId, LaAdmin);
        if (ct == null) return NotFound();
        if (!ct.Bg.ChuyenDonDuoc)
        {
            TempData["Loi"] = "Báo giá này chưa thể chuyển thành đơn (chưa gửi khách, bị từ chối, đã hết hạn hoặc đã chuyển).";
            return RedirectToAction(nameof(ChiTiet), new { id });
        }
        ViewBag.ChiTiet = ct;
        return View(new ChuyenDonVM
        {
            Id = id, TenNguoiNhan = ct.Bg.TenKhach, DienThoai = ct.Bg.DienThoai, DiaChiGiao = ct.Bg.DiaChi ?? ""
        });
    }

    [HttpPost("{id:int}/chuyen-don"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ChuyenDon(int id, ChuyenDonVM vm)
    {
        vm.Id = id;
        if (ModelState.IsValid)
        {
            var kq = await _bg.ChuyenDonAsync(id, vm, MyId, LaAdmin);
            if (kq.Ok)
            {
                TempData["ThongBao"] = $"Đã chuyển báo giá thành đơn {kq.MaDon}. Tồn kho đã được trừ.";
                return RedirectToAction("ChiTiet", "QuanLyDonHang", new { id = kq.DonHangId });
            }
            ModelState.AddModelError("", kq.ThongBao);
            ViewBag.Thieu = kq.Thieu;
        }

        var ct = await _bg.LayAsync(id, MyId, LaAdmin);
        if (ct == null) return NotFound();
        ViewBag.ChiTiet = ct;
        return View(vm);
    }

    private IActionResult Ket(KetQuaThaoTac kq, int id)
    {
        TempData[kq.Ok ? "ThongBao" : "Loi"] = kq.ThongBao;
        return RedirectToAction(nameof(ChiTiet), new { id });
    }
}
