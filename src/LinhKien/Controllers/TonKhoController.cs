using System.Security.Claims;
using LinhKien.Models;
using LinhKien.Services;
using LinhKien.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LinhKien.Controllers;

/// <summary>
/// Tồn kho và kế hoạch nhập hàng.
/// Kiểm kho: tạo yêu cầu, xác nhận nhận hàng. Thu mua: xác nhận, mua và cập nhật. Admin làm được cả hai bên.
/// Nhân viên kinh doanh chỉ xem tồn kho và kế hoạch.
/// </summary>
[Authorize(Roles = "Admin,NhanVienKinhDoanh,KiemKho,ThuMua")]
[Route("ton-kho")]
public class TonKhoController : Controller
{
    private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string BenKiemKho = "Admin,KiemKho";
    private const string BenThuMua = "Admin,ThuMua";

    private readonly ITonKhoService _tk;

    public TonKhoController(ITonKhoService tk) => _tk = tk;

    private string MyId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool LaAdmin => User.IsInRole(VaiTro.Admin);
    private bool LaKiemKho => LaAdmin || User.IsInRole(VaiTro.KiemKho);
    private VaiTroXuLy Vai => new(LaAdmin || User.IsInRole(VaiTro.ThuMua), LaKiemKho);

    // ================= TỒN KHO =================
    [HttpGet("")]
    public async Task<IActionResult> Index(string? tuKhoa, int? danhMucId, bool chiTonThap = false, int trang = 1)
    {
        var vm = await _tk.TonKhoAsync(tuKhoa, danhMucId, chiTonThap, trang);
        vm.CoTheTaoYeuCau = LaKiemKho;
        return View(vm);
    }

    [HttpGet("xuat-excel")]
    public async Task<IActionResult> XuatExcel(string? tuKhoa, int? danhMucId, bool chiTonThap = false) =>
        File(_tk.XuatExcel(await _tk.TatCaDeXuatAsync(tuKhoa, danhMucId, chiTonThap)), Xlsx, $"TonKho_{DateTime.Now:yyyyMMdd}.xlsx");

    // ================= LỊCH KẾ HOẠCH NHẬP HÀNG =================
    [HttpGet("ke-hoach")]
    public async Task<IActionResult> KeHoach(int? nam, int? thang, string xem = "can")
    {
        var homNay = DateTime.Today;
        var n = nam is >= 2000 and <= 2100 ? nam.Value : homNay.Year;
        var t = thang is >= 1 and <= 12 ? thang.Value : homNay.Month;
        var vm = await _tk.LichAsync(n, t, xem);
        vm.CoTheTaoYeuCau = LaKiemKho;
        return View(vm);
    }

    // ================= DANH SÁCH YÊU CẦU =================
    [HttpGet("yeu-cau")]
    public async Task<IActionResult> DanhSach(string? trangThai, string? tuKhoa, int trang = 1)
    {
        var vm = await _tk.DanhSachAsync(trangThai, tuKhoa, trang, Vai);
        vm.CoTheTaoYeuCau = LaKiemKho;
        return View(vm);
    }

    // ================= TẠO YÊU CẦU (Kiểm kho) =================
    [Authorize(Roles = BenKiemKho)]
    [HttpGet("yeu-cau/tao")]
    public async Task<IActionResult> Tao(int? sanPhamId)
    {
        var vm = new TaoYeuCauVM { SanPhamId = sanPhamId, NgayCanCoHang = DateTime.Today.AddDays(7) };
        if (sanPhamId.HasValue)
        {
            var (goiY, info) = await _tk.GoiYSoLuongAsync(sanPhamId.Value);
            vm.SoLuongMuon = goiY;
            ViewBag.Info = info;
        }
        ViewBag.SanPham = await _tk.SanPhamChonAsync();
        return View(vm);
    }

    [Authorize(Roles = BenKiemKho)]
    [HttpPost("yeu-cau/tao"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Tao(TaoYeuCauVM vm)
    {
        if (vm.NgayCanCoHang.HasValue && vm.NgayCanCoHang.Value.Date < DateTime.Today)
            ModelState.AddModelError(nameof(vm.NgayCanCoHang), "Ngày cần có hàng không được ở quá khứ.");

        if (ModelState.IsValid)
        {
            var (kq, id) = await _tk.TaoAsync(vm.SanPhamId!.Value, vm.SoLuongMuon, vm.NgayCanCoHang!.Value, vm.GhiChu, MyId);
            if (kq.Ok)
            {
                TempData["ThongBao"] = kq.ThongBao;
                return RedirectToAction(nameof(ChiTiet), new { id });
            }
            ModelState.AddModelError("", kq.ThongBao);
        }

        if (vm.SanPhamId.HasValue) ViewBag.Info = (await _tk.GoiYSoLuongAsync(vm.SanPhamId.Value)).Info;
        ViewBag.SanPham = await _tk.SanPhamChonAsync();
        return View(vm);
    }

    // ================= CHI TIẾT =================
    [HttpGet("yeu-cau/{id:int}")]
    public async Task<IActionResult> ChiTiet(int id)
    {
        var yc = await _tk.LayAsync(id);
        return yc == null ? NotFound() : View(yc);
    }

    // ================= THAO TÁC: Kiểm kho =================
    [Authorize(Roles = BenKiemKho)]
    [HttpPost("yeu-cau/{id:int}/huy"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Huy(int id) => Ket(await _tk.HuyAsync(id, MyId, LaAdmin), id);

    [Authorize(Roles = BenKiemKho)]
    [HttpPost("yeu-cau/{id:int}/nhan-hang"), ValidateAntiForgeryToken]
    public async Task<IActionResult> NhanHang(int id, int soLuongNhan, string? ghiChu) =>
        Ket(await _tk.NhanHangAsync(id, MyId, soLuongNhan, ghiChu), id);

    [Authorize(Roles = BenKiemKho)]
    [HttpPost("yeu-cau/{id:int}/tra-lai"), ValidateAntiForgeryToken]
    public async Task<IActionResult> TraLai(int id, string? lyDo) => Ket(await _tk.TraLaiAsync(id, MyId, lyDo ?? ""), id);

    // ================= THAO TÁC: Thu mua =================
    [Authorize(Roles = BenThuMua)]
    [HttpPost("yeu-cau/{id:int}/xac-nhan"), ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhan(int id) => Ket(await _tk.XacNhanAsync(id, MyId), id);

    [Authorize(Roles = BenThuMua)]
    [HttpPost("yeu-cau/{id:int}/tu-choi"), ValidateAntiForgeryToken]
    public async Task<IActionResult> TuChoi(int id, string? lyDo) => Ket(await _tk.TuChoiAsync(id, MyId, lyDo ?? ""), id);

    [Authorize(Roles = BenThuMua)]
    [HttpPost("yeu-cau/{id:int}/cap-nhat-mua"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatMua(int id, CapNhatMuaVM vm)
    {
        if (!ModelState.IsValid)
        {
            TempData["Loi"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(ChiTiet), new { id });
        }
        return Ket(await _tk.CapNhatMuaAsync(id, MyId, vm), id);
    }

    // ================= THÔNG BÁO (JavaScript hỏi định kỳ) =================
    [HttpGet("thong-bao")]
    public async Task<IActionResult> ThongBao() => Json(await _tk.ThongBaoAsync(Vai));

    private IActionResult Ket(KetQuaThaoTac kq, int id)
    {
        TempData[kq.Ok ? "ThongBao" : "Loi"] = kq.ThongBao;
        return RedirectToAction(nameof(ChiTiet), new { id });
    }
}
