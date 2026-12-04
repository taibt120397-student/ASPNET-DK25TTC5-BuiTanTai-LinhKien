using System.Security.Claims;
using LinhKien.Data;
using LinhKien.Models;
using LinhKien.Services;
using LinhKien.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LinhKien.Controllers;

/// <summary>Quản lý tài khoản và phân quyền: chỉ Admin (UC13).</summary>
[Authorize(Roles = "Admin")]
[Route("quan-tri/nguoi-dung")]
public class QuanLyNguoiDungController : Controller
{
    private const int MoiTrang = 15;
    private static readonly string[] VaiTros = VaiTro.TatCa;

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly INhatKyService _nhatKy;

    public QuanLyNguoiDungController(AppDbContext db, UserManager<ApplicationUser> users, INhatKyService nhatKy)
    {
        _db = db;
        _users = users;
        _nhatKy = nhatKy;
    }

    private string MyId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // ================= DANH SÁCH =================
    [HttpGet("")]
    public async Task<IActionResult> Index(string? tuKhoa, string? vaiTro, int trang = 1)
    {
        var q = _users.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var k = tuKhoa.Trim();
            q = q.Where(u => (u.Email != null && u.Email.Contains(k)) || (u.HoTen != null && u.HoTen.Contains(k))
                             || (u.PhoneNumber != null && u.PhoneNumber.Contains(k)));
        }
        if (vaiTro != null && VaiTros.Contains(vaiTro))
        {
            var idTrongVaiTro = from ur in _db.UserRoles join r in _db.Roles on ur.RoleId equals r.Id where r.Name == vaiTro select ur.UserId;
            q = q.Where(u => idTrongVaiTro.Contains(u.Id));
        }

        var tong = await q.CountAsync();
        var tongTrang = Math.Max(1, (int)Math.Ceiling(tong / (double)MoiTrang));
        trang = Math.Clamp(trang, 1, tongTrang);

        var users = await q.OrderBy(u => u.Email).Skip((trang - 1) * MoiTrang).Take(MoiTrang)
            .Select(u => new { u.Id, u.Email, u.HoTen, u.LockoutEnd }).ToListAsync();

        var ids = users.Select(u => u.Id).ToList();
        var vaiTroCua = (await (from ur in _db.UserRoles join r in _db.Roles on ur.RoleId equals r.Id
                                where ids.Contains(ur.UserId) select new { ur.UserId, r.Name }).ToListAsync())
            .GroupBy(x => x.UserId).ToDictionary(g => g.Key, g => g.Select(x => x.Name!).ToList());

        var now = DateTimeOffset.Now;
        return View(new NguoiDungListVM
        {
            Rows = users.Select(u => new NguoiDungRowVM
            {
                Id = u.Id, Email = u.Email ?? "", HoTen = u.HoTen,
                VaiTro = vaiTroCua.GetValueOrDefault(u.Id) ?? new List<string>(),
                BiKhoa = u.LockoutEnd.HasValue && u.LockoutEnd > now,
                LaToi = u.Id == MyId
            }).ToList(),
            TuKhoa = tuKhoa, VaiTro = vaiTro, Trang = trang, TongTrang = tongTrang, TongSo = tong
        });
    }

    // ================= TẠO TÀI KHOẢN =================
    [HttpGet("tao")]
    public IActionResult Create() => View(new NguoiDungTaoVM());

    [HttpPost("tao"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(NguoiDungTaoVM vm)
    {
        if (!VaiTros.Contains(vm.VaiTro)) ModelState.AddModelError(nameof(vm.VaiTro), "Vai trò không hợp lệ.");
        var email = vm.Email?.Trim() ?? "";
        if (email != "" && await _users.FindByEmailAsync(email) != null)
            ModelState.AddModelError(nameof(vm.Email), "Email này đã có tài khoản.");
        if (!ModelState.IsValid) return View(vm);

        var u = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, HoTen = vm.HoTen?.Trim() };
        var kq = await _users.CreateAsync(u, vm.MatKhau);
        if (!kq.Succeeded)
        {
            foreach (var e in kq.Errors) ModelState.AddModelError("", e.Description);
            return View(vm);
        }
        await _users.AddToRoleAsync(u, vm.VaiTro);
        await _nhatKy.GhiAsync(MyId, "TaoTaiKhoan", "AspNetUsers", email, null, vm.VaiTro);

        TempData["ThongBao"] = $"Đã tạo tài khoản {email} với vai trò {vm.VaiTro}.";
        return RedirectToAction(nameof(Index));
    }

    // ================= ĐỔI VAI TRÒ =================
    [HttpPost("{id}/vai-tro"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiVaiTro(string id, string vaiTro)
    {
        var u = await _users.FindByIdAsync(id);
        if (u == null) return NotFound();
        if (!VaiTros.Contains(vaiTro)) return Loi("Vai trò không hợp lệ.");
        if (id == MyId) return Loi("Bạn không thể đổi vai trò của chính mình.");

        var cu = await _users.GetRolesAsync(u);
        if (cu.Contains("Admin") && vaiTro != "Admin" && await SoAdminKhacConHoatDongAsync(id) == 0)
            return Loi("Không thể bỏ quyền của Admin cuối cùng.");

        if (cu.Count > 0) await _users.RemoveFromRolesAsync(u, cu);
        await _users.AddToRoleAsync(u, vaiTro);
        await _users.UpdateSecurityStampAsync(u);          // buộc đăng nhập lại để quyền mới có hiệu lực
        await _nhatKy.GhiAsync(MyId, "DoiVaiTro", "AspNetUsers", u.Email, string.Join(",", cu), vaiTro);

        TempData["ThongBao"] = $"Đã đổi vai trò của {u.Email} thành {vaiTro}.";
        return RedirectToAction(nameof(Index));
    }

    // ================= KHÓA / MỞ KHÓA =================
    [HttpPost("{id}/khoa"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Khoa(string id)
    {
        var u = await _users.FindByIdAsync(id);
        if (u == null) return NotFound();
        if (id == MyId) return Loi("Bạn không thể khóa chính tài khoản của mình.");

        var dangKhoa = u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.Now;
        if (!dangKhoa)
        {
            if (await _users.IsInRoleAsync(u, "Admin") && await SoAdminKhacConHoatDongAsync(id) == 0)
                return Loi("Không thể khóa Admin cuối cùng.");
            await _users.SetLockoutEnabledAsync(u, true);
            await _users.SetLockoutEndDateAsync(u, DateTimeOffset.MaxValue);
        }
        else
        {
            await _users.SetLockoutEndDateAsync(u, null);
            await _users.ResetAccessFailedCountAsync(u);
        }
        await _users.UpdateSecurityStampAsync(u);
        await _nhatKy.GhiAsync(MyId, dangKhoa ? "MoKhoaTaiKhoan" : "KhoaTaiKhoan", "AspNetUsers", u.Email);

        TempData["ThongBao"] = dangKhoa ? $"Đã mở khóa tài khoản {u.Email}." : $"Đã khóa tài khoản {u.Email}.";
        return RedirectToAction(nameof(Index));
    }

    // ================= ĐẶT LẠI MẬT KHẨU =================
    [HttpGet("{id}/mat-khau")]
    public async Task<IActionResult> DatLaiMatKhau(string id)
    {
        var u = await _users.FindByIdAsync(id);
        return u == null ? NotFound() : View(new DatLaiMatKhauVM { Id = u.Id, Email = u.Email });
    }

    [HttpPost("{id}/mat-khau"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DatLaiMatKhau(string id, DatLaiMatKhauVM vm)
    {
        var u = await _users.FindByIdAsync(id);
        if (u == null) return NotFound();
        vm.Id = id;
        vm.Email = u.Email;
        if (!ModelState.IsValid) return View(vm);

        var token = await _users.GeneratePasswordResetTokenAsync(u);
        var kq = await _users.ResetPasswordAsync(u, token, vm.MatKhauMoi);
        if (!kq.Succeeded)
        {
            foreach (var e in kq.Errors) ModelState.AddModelError("", e.Description);
            return View(vm);
        }
        await _nhatKy.GhiAsync(MyId, "DatLaiMatKhau", "AspNetUsers", u.Email);   // không ghi mật khẩu vào nhật ký

        TempData["ThongBao"] = $"Đã đặt lại mật khẩu cho {u.Email}.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- hỗ trợ ----------
    private IActionResult Loi(string thongBao)
    {
        TempData["Loi"] = thongBao;
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Số Admin khác (không bị khóa) còn lại, để luôn còn ít nhất một Admin.</summary>
    private async Task<int> SoAdminKhacConHoatDongAsync(string loaiTruId)
    {
        var adminRoleId = await _db.Roles.Where(r => r.Name == "Admin").Select(r => r.Id).FirstOrDefaultAsync();
        if (adminRoleId == null) return 0;
        var now = DateTimeOffset.Now;
        return await (from ur in _db.UserRoles
                      join u in _db.Users on ur.UserId equals u.Id
                      where ur.RoleId == adminRoleId && u.Id != loaiTruId && (u.LockoutEnd == null || u.LockoutEnd <= now)
                      select u.Id).CountAsync();
    }
}
