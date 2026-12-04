using LinhKien.Data;
using LinhKien.Models;

namespace LinhKien.Services;

public interface INhatKyService
{
    Task GhiAsync(string? nguoiDungId, string hanhDong, string bangTacDong, string? khoaBanGhi, string? giaTriCu = null, string? giaTriMoi = null);
}

/// <summary>Ghi nhật ký thao tác quan trọng (ai làm gì, lúc nào). Thay đổi giá và tồn kho do trigger ghi.</summary>
public class NhatKyService : INhatKyService
{
    private readonly AppDbContext _db;

    public NhatKyService(AppDbContext db) => _db = db;

    public async Task GhiAsync(string? nguoiDungId, string hanhDong, string bangTacDong, string? khoaBanGhi,
                               string? giaTriCu = null, string? giaTriMoi = null)
    {
        _db.NhatKys.Add(new NhatKyThaoTac
        {
            ThoiGian = DateTime.Now,
            NguoiDungId = nguoiDungId,
            HanhDong = hanhDong,
            BangTacDong = bangTacDong,
            KhoaBanGhi = khoaBanGhi,
            GiaTriCu = giaTriCu,
            GiaTriMoi = giaTriMoi
        });
        await _db.SaveChangesAsync();
    }
}
