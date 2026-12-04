using LinhKien.Data;
using LinhKien.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
// Gán mã người dùng vào SESSION_CONTEXT để trigger nhật ký biết ai đổi giá/tồn kho
builder.Services.AddSingleton<LinhKien.Data.NguoiDungSessionInterceptor>();
builder.Services.AddDbContext<AppDbContext>((sp, o) =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default"))
     .AddInterceptors(sp.GetRequiredService<LinhKien.Data.NguoiDungSessionInterceptor>()));
	builder.Services.AddScoped<LinhKien.Services.IImageService, LinhKien.Services.ImageService>();
	builder.Services.AddScoped<LinhKien.Services.IGioHangService, LinhKien.Services.GioHangService>();
	builder.Services.Configure<LinhKien.Services.CuaHangOptions>(builder.Configuration.GetSection("CuaHang"));
	builder.Services.AddScoped<LinhKien.Services.IDonHangService, LinhKien.Services.DonHangService>();
	builder.Services.AddScoped<LinhKien.Services.INhatKyService, LinhKien.Services.NhatKyService>();
	builder.Services.AddScoped<LinhKien.Services.IBaoCaoService, LinhKien.Services.BaoCaoService>();
	builder.Services.AddScoped<LinhKien.Services.IDanhGiaService, LinhKien.Services.DanhGiaService>();
	builder.Services.AddScoped<LinhKien.Services.IHoaDonService, LinhKien.Services.HoaDonService>();
	builder.Services.AddScoped<LinhKien.Services.IKpiService, LinhKien.Services.KpiService>();
	builder.Services.AddScoped<LinhKien.Services.ITonKhoService, LinhKien.Services.TonKhoService>();
	builder.Services.AddScoped<LinhKien.Services.IKhachHangService, LinhKien.Services.KhachHangService>();
	builder.Services.AddScoped<LinhKien.Services.IDonNhanVienService, LinhKien.Services.DonNhanVienService>();
	builder.Services.AddScoped<LinhKien.Services.IBaoGiaService, LinhKien.Services.BaoGiaService>();
	builder.Services.AddDefaultIdentity<ApplicationUser>(o =>
{
    o.Password.RequiredLength = 6;
    o.Password.RequireNonAlphanumeric = false;
    o.SignIn.RequireConfirmedAccount = false;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<AppDbContext>();

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas", pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

using (var scope = app.Services.CreateScope())
    await SeedData.InitAsync(scope.ServiceProvider);
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await LinhKien.Data.CatalogSeeder.SeedAsync(db);
}
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await LinhKien.Data.OrderSeeder.SeedAsync(db);
}
app.Run();