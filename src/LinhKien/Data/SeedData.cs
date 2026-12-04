using LinhKien.Models;
using Microsoft.AspNetCore.Identity;

namespace LinhKien.Data;

public static class SeedData
{
    public static async Task InitAsync(IServiceProvider sp)
    {
        var roleMgr = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userMgr = sp.GetRequiredService<UserManager<ApplicationUser>>();

        await DoiTenVaiTroCuAsync(roleMgr, userMgr);

        foreach (var r in VaiTro.TatCa)
            if (!await roleMgr.RoleExistsAsync(r))
                await roleMgr.CreateAsync(new IdentityRole(r));

        const string email = "admin@shop.local";
        if (await userMgr.FindByEmailAsync(email) == null)
        {
            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                HoTen = "Quản trị viên",
                EmailConfirmed = true
            };
            await userMgr.CreateAsync(admin, "Admin@123");
            await userMgr.AddToRoleAsync(admin, VaiTro.Admin);
        }
    }

    /// <summary>
    /// Vai trò "NhanVien" được đổi thành "NhanVienKinhDoanh". Giữ nguyên các tài khoản đã gán vai trò cũ.
    /// Chạy lại nhiều lần vẫn an toàn.
    /// </summary>
    private static async Task DoiTenVaiTroCuAsync(RoleManager<IdentityRole> roleMgr, UserManager<ApplicationUser> userMgr)
    {
        var cu = await roleMgr.FindByNameAsync(VaiTro.NhanVienCu);
        if (cu == null) return;

        var moi = await roleMgr.FindByNameAsync(VaiTro.NhanVienKinhDoanh);
        if (moi == null)
        {
            // Chưa có vai trò mới: đổi tên trực tiếp (Identity tự cập nhật NormalizedName)
            await roleMgr.SetRoleNameAsync(cu, VaiTro.NhanVienKinhDoanh);
            await roleMgr.UpdateAsync(cu);
            return;
        }

        // Đã có cả hai (ví dụ ứng dụng chạy trước khi đổi tên): chuyển người dùng sang vai trò mới rồi xóa vai trò cũ
        foreach (var u in await userMgr.GetUsersInRoleAsync(VaiTro.NhanVienCu))
        {
            if (!await userMgr.IsInRoleAsync(u, VaiTro.NhanVienKinhDoanh))
                await userMgr.AddToRoleAsync(u, VaiTro.NhanVienKinhDoanh);
            await userMgr.RemoveFromRoleAsync(u, VaiTro.NhanVienCu);
        }
        await roleMgr.DeleteAsync(cu);
    }
}
