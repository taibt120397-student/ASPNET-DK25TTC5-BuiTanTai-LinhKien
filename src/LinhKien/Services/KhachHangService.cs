using LinhKien.Data;
using LinhKien.Helpers;
using LinhKien.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LinhKien.Services;

public record KhachTimThay(string Id, string Email, bool MoiTao);

public interface IKhachHangService
{
    /// <summary>Tìm tài khoản khách theo email, rồi theo số điện thoại; chưa có thì tạo tài khoản mới (mật khẩu ngẫu nhiên).</summary>
    Task<(KhachTimThay? Khach, string? Loi)> TimHoacTaoAsync(string hoTen, string dienThoai, string? email, string nguoiThucHienId);
}

/// <summary>
/// Đơn hàng bắt buộc thuộc về một tài khoản (DonHang.NguoiDungId). Khi nhân viên lên đơn thay khách mà khách chưa có tài khoản,
/// hệ thống tự tạo tài khoản vai trò Khách hàng. Khách muốn đăng nhập thì Admin đặt lại mật khẩu (Quản lý người dùng).
/// </summary>
public class KhachHangService : IKhachHangService
{
    private const string TenMienNoiBo = "khach.linhkien.local";

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly INhatKyService _nhatKy;

    public KhachHangService(AppDbContext db, UserManager<ApplicationUser> users, INhatKyService nhatKy)
    {
        _db = db;
        _users = users;
        _nhatKy = nhatKy;
    }

    public async Task<(KhachTimThay? Khach, string? Loi)> TimHoacTaoAsync(string hoTen, string dienThoai, string? email, string nguoiThucHienId)
    {
        var dt = BanHangHelper.ChuanHoaDienThoai(dienThoai);
        if (dt.Length < 10) return (null, "Số điện thoại khách không hợp lệ.");
        email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();

        // 1) Theo email khách cung cấp
        if (email != null)
        {
            var theoEmail = await _users.FindByEmailAsync(email);
            if (theoEmail != null) return await KiemTraKhachAsync(theoEmail);
        }

        // 2) Tài khoản khách đã có cùng số điện thoại (kể cả tài khoản tự tạo trước đó: dạng 09xxxxxxxx@khach.linhkien.local)
        var emailNoiBo = $"{dt}@{TenMienNoiBo}";
        var theoEmailNoiBo = await _users.FindByEmailAsync(emailNoiBo);
        if (theoEmailNoiBo != null) return await KiemTraKhachAsync(theoEmailNoiBo);

        var idKhach = from ur in _db.UserRoles join r in _db.Roles on ur.RoleId equals r.Id
                      where r.Name == VaiTro.KhachHang select ur.UserId;
        var theoSdt = await _users.Users.Where(u => u.PhoneNumber == dt && idKhach.Contains(u.Id))
            .OrderBy(u => u.Email).FirstOrDefaultAsync();
        if (theoSdt != null) return await KiemTraKhachAsync(theoSdt);

        // 3) Tạo mới
        var emailMoi = email ?? emailNoiBo;
        var u = new ApplicationUser
        {
            UserName = emailMoi, Email = emailMoi, EmailConfirmed = true,
            HoTen = BanHangHelper.Cat(hoTen, 100), PhoneNumber = dt
        };
        var matKhau = "Kh" + Guid.NewGuid().ToString("N")[..12] + "a1";     // đủ chữ hoa, thường, số; không ai biết cho đến khi Admin đặt lại
        var kq = await _users.CreateAsync(u, matKhau);
        if (!kq.Succeeded)
            return (null, "Không tạo được tài khoản cho khách: " + string.Join(" ", kq.Errors.Select(e => e.Description)));

        await _users.AddToRoleAsync(u, VaiTro.KhachHang);
        await _nhatKy.GhiAsync(nguoiThucHienId, "TaoTaiKhoanKhach", "AspNetUsers", emailMoi, null, VaiTro.KhachHang);
        return (new KhachTimThay(u.Id, emailMoi, true), null);
    }

    /// <summary>Không gắn đơn của khách vào tài khoản nội bộ hoặc tài khoản đang bị khóa.</summary>
    private async Task<(KhachTimThay? Khach, string? Loi)> KiemTraKhachAsync(ApplicationUser u)
    {
        var vaiTro = await _users.GetRolesAsync(u);
        if (vaiTro.Any(v => v != VaiTro.KhachHang))
            return (null, $"Email/số điện thoại này thuộc tài khoản nội bộ ({u.Email}), không dùng làm khách hàng được.");
        if (await _users.IsLockedOutAsync(u))
            return (null, $"Tài khoản của khách ({u.Email}) đang bị khóa. Nhờ Admin mở khóa rồi thử lại.");
        return (new KhachTimThay(u.Id, u.Email ?? "", false), null);
    }
}
