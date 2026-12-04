using LinhKien.Data;
using LinhKien.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LinhKien.Services;

public interface IKpiService
{
    /// <summary>KPI doanh thu của một tháng; nhanVienId = null là KPI toàn cửa hàng. Trả về null nếu chưa đặt.</summary>
    Task<decimal?> MucTieuAsync(int nam, int thang, string? nhanVienId);

    /// <summary>KPI các tháng nằm trong khoảng ngày [tu, den], khóa là (năm, tháng).</summary>
    Task<Dictionary<(int Nam, int Thang), decimal>> LayChoKhoangAsync(DateTime tu, DateTime den, string? nhanVienId);

    /// <summary>Toàn bộ KPI của một tháng: khóa "" là toàn cửa hàng, còn lại là mã nhân viên.</summary>
    Task<Dictionary<string, decimal>> LayThangAsync(int nam, int thang);

    /// <summary>Lưu KPI; muc rỗng hoặc bằng 0 nghĩa là xóa KPI.</summary>
    Task LuuAsync(int nam, int thang, string? nhanVienId, decimal? muc, string nguoiCapNhatId);
}

/// <summary>KPI doanh thu theo tháng, lưu ở bảng dbo.KpiThang (tạo bằng script SQL).</summary>
public class KpiService : IKpiService
{
    private readonly AppDbContext _db;
    private readonly INhatKyService _nhatKy;

    public KpiService(AppDbContext db, INhatKyService nhatKy)
    {
        _db = db;
        _nhatKy = nhatKy;
    }

    private IQueryable<KpiRow> Bang() =>
        _db.Database.SqlQuery<KpiRow>($"SELECT Id, Nam, Thang, NhanVienId, MucTieuDoanhThu FROM dbo.KpiThang");

    public async Task<decimal?> MucTieuAsync(int nam, int thang, string? nhanVienId)
    {
        var r = await Bang().Where(x => x.Nam == nam && x.Thang == thang && x.NhanVienId == nhanVienId).FirstOrDefaultAsync();
        return r?.MucTieuDoanhThu;
    }

    public async Task<Dictionary<(int Nam, int Thang), decimal>> LayChoKhoangAsync(DateTime tu, DateTime den, string? nhanVienId)
    {
        var tuKey = tu.Year * 100 + tu.Month;
        var denKey = den.Year * 100 + den.Month;
        var rows = await Bang().Where(x => x.NhanVienId == nhanVienId && x.Nam * 100 + x.Thang >= tuKey && x.Nam * 100 + x.Thang <= denKey).ToListAsync();
        return rows.ToDictionary(x => (x.Nam, x.Thang), x => x.MucTieuDoanhThu);
    }

    public async Task<Dictionary<string, decimal>> LayThangAsync(int nam, int thang)
    {
        var rows = await Bang().Where(x => x.Nam == nam && x.Thang == thang).ToListAsync();
        return rows.ToDictionary(x => x.NhanVienId ?? "", x => x.MucTieuDoanhThu);
    }

    public async Task LuuAsync(int nam, int thang, string? nhanVienId, decimal? muc, string nguoiCapNhatId)
    {
        var cu = await MucTieuAsync(nam, thang, nhanVienId);
        var khoa = $"{thang:00}/{nam} · {(nhanVienId ?? "toàn cửa hàng")}";

        if (muc is null or <= 0)
        {
            if (cu == null) return;
            if (nhanVienId == null)
                await _db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM dbo.KpiThang WHERE Nam = {nam} AND Thang = {thang} AND NhanVienId IS NULL");
            else
                await _db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM dbo.KpiThang WHERE Nam = {nam} AND Thang = {thang} AND NhanVienId = {nhanVienId}");
            await _nhatKy.GhiAsync(nguoiCapNhatId, "XoaKpi", "KpiThang", khoa, cu.Value.ToString("0"), null);
            return;
        }

        if (cu == muc) return;   // không đổi thì không ghi
        var bayGio = DateTime.Now;
        int n;
        if (nhanVienId == null)
        {
            n = await _db.Database.ExecuteSqlInterpolatedAsync(
                $@"UPDATE dbo.KpiThang SET MucTieuDoanhThu = {muc}, NguoiCapNhatId = {nguoiCapNhatId}, NgayCapNhat = {bayGio}
                   WHERE Nam = {nam} AND Thang = {thang} AND NhanVienId IS NULL");
            if (n == 0)
                await _db.Database.ExecuteSqlInterpolatedAsync(
                    $@"INSERT INTO dbo.KpiThang (Nam, Thang, NhanVienId, MucTieuDoanhThu, NguoiCapNhatId) VALUES ({nam}, {thang}, NULL, {muc}, {nguoiCapNhatId})");
        }
        else
        {
            n = await _db.Database.ExecuteSqlInterpolatedAsync(
                $@"UPDATE dbo.KpiThang SET MucTieuDoanhThu = {muc}, NguoiCapNhatId = {nguoiCapNhatId}, NgayCapNhat = {bayGio}
                   WHERE Nam = {nam} AND Thang = {thang} AND NhanVienId = {nhanVienId}");
            if (n == 0)
                await _db.Database.ExecuteSqlInterpolatedAsync(
                    $@"INSERT INTO dbo.KpiThang (Nam, Thang, NhanVienId, MucTieuDoanhThu, NguoiCapNhatId) VALUES ({nam}, {thang}, {nhanVienId}, {muc}, {nguoiCapNhatId})");
        }
        await _nhatKy.GhiAsync(nguoiCapNhatId, "DatKpi", "KpiThang", khoa, cu?.ToString("0"), muc.Value.ToString("0"));
    }
}
