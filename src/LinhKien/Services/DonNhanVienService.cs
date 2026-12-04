using System.Data;
using LinhKien.Data;
using LinhKien.Helpers;
using LinhKien.Models;
using LinhKien.ViewModels;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LinhKien.Services;

/// <summary>Dữ liệu để tạo đơn thay khách (trực tiếp hoặc từ báo giá).</summary>
public class YeuCauTaoDon
{
    public string NhanVienId { get; set; } = "";
    public string KhachId { get; set; } = "";
    public string TenNguoiNhan { get; set; } = "";
    public string DienThoai { get; set; } = "";
    public string DiaChiGiao { get; set; } = "";
    public string PhuongThuc { get; set; } = PhuongThucThanhToan.COD;
    public List<DongBaoGiaVM> Dong { get; set; } = new();
    public decimal TienGiam { get; set; }
    public decimal PhiVanChuyen { get; set; }
    public string? GhiChu { get; set; }
    public int? BaoGiaId { get; set; }
    public string? MaBaoGia { get; set; }
}

public interface IDonNhanVienService
{
    Task<KetQuaDatHang> TaoDonAsync(YeuCauTaoDon yc);
    Task<List<SanPhamTimVM>> TimSanPhamAsync(string? tuKhoa);
}

/// <summary>Nhân viên kinh doanh lên đơn thay khách: gọi sp_TaoDonNhanVien (một transaction, khóa và trừ tồn như sp_DatHang).</summary>
public class DonNhanVienService : IDonNhanVienService
{
    private readonly AppDbContext _db;
    private readonly INhatKyService _nhatKy;

    public DonNhanVienService(AppDbContext db, INhatKyService nhatKy)
    {
        _db = db;
        _nhatKy = nhatKy;
    }

    public async Task<KetQuaDatHang> TaoDonAsync(YeuCauTaoDon yc)
    {
        var pId = new SqlParameter("@DonHangId", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var pMaDon = new SqlParameter("@MaDon", SqlDbType.NVarChar, 30) { Direction = ParameterDirection.Output };
        var pMaLoi = new SqlParameter("@MaLoi", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var pThongBao = new SqlParameter("@ThongBao", SqlDbType.NVarChar, 300) { Direction = ParameterDirection.Output };

        var kq = new KetQuaDatHang();

        await _db.Database.OpenConnectionAsync();
        try
        {
            await using var cmd = _db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "dbo.sp_TaoDonNhanVien";
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@NhanVienId", yc.NhanVienId, 450));
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@KhachId", yc.KhachId, 450));
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@TenNguoiNhan", yc.TenNguoiNhan, 100));
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@DienThoai", yc.DienThoai, 20));
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@DiaChiGiao", yc.DiaChiGiao, 300));
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@PhuongThucThanhToan", yc.PhuongThuc, 20));
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@DongJson", BanHangHelper.ToSpJson(yc.Dong), -1));
            cmd.Parameters.Add(BanHangHelper.Tien("@TienGiam", yc.TienGiam));
            cmd.Parameters.Add(BanHangHelper.Tien("@PhiVanChuyen", yc.PhiVanChuyen));
            cmd.Parameters.Add(BanHangHelper.Nvarchar("@GhiChu", BanHangHelper.Cat(yc.GhiChu, 450), 500));
            cmd.Parameters.Add(new SqlParameter("@BaoGiaId", SqlDbType.Int) { Value = (object?)yc.BaoGiaId ?? DBNull.Value });
            cmd.Parameters.Add(pId);
            cmd.Parameters.Add(pMaDon);
            cmd.Parameters.Add(pMaLoi);
            cmd.Parameters.Add(pThongBao);

            // Result set đầu tiên (nếu có) là danh sách sản phẩm thiếu hàng, cùng cột với sp_DatHang
            await using (var rd = await cmd.ExecuteReaderAsync())
            {
                while (await rd.ReadAsync())
                {
                    kq.Thieu.Add(new SanPhamThieu
                    {
                        SanPhamId = rd.GetInt32(0),
                        TenSP = rd.GetString(1),
                        SoLuongYeuCau = rd.GetInt32(2),
                        SoLuongCon = rd.GetInt32(3),
                        NgungBan = rd.GetBoolean(4)
                    });
                }
            }   // đóng reader rồi mới đọc được tham số OUTPUT

            kq.MaLoi = pMaLoi.Value is int loi ? loi : 5;
            kq.ThongBao = pThongBao.Value as string ?? "";
            kq.DonHangId = pId.Value is int id ? id : null;
            kq.MaDon = pMaDon.Value as string;
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }

        if (kq.Ok)
        {
            if (yc.BaoGiaId.HasValue)
                await _nhatKy.GhiAsync(yc.NhanVienId, "ChuyenBaoGiaThanhDon", "BaoGia", yc.MaBaoGia, null, kq.MaDon);
            else
                await _nhatKy.GhiAsync(yc.NhanVienId, "LenDonThayKhach", "DonHang", kq.MaDon, null,
                    $"{yc.TenNguoiNhan} / {yc.Dong.Count} dòng");
        }
        return kq;
    }

    /// <summary>Tìm sản phẩm đang bán theo mã hoặc tên để thêm vào báo giá hoặc đơn hàng (tối đa 12 kết quả).</summary>
    public async Task<List<SanPhamTimVM>> TimSanPhamAsync(string? tuKhoa)
    {
        var k = tuKhoa?.Trim();
        if (string.IsNullOrEmpty(k) || k.Length < 2) return new List<SanPhamTimVM>();

        return await _db.SanPhams.AsNoTracking()
            .Where(s => !s.NgungBan && (s.MaSP.Contains(k) || s.TenSP.Contains(k)))
            .OrderBy(s => s.MaSP)
            .Take(12)
            .Select(s => new SanPhamTimVM
            {
                Id = s.Id, MaSP = s.MaSP, TenSP = s.TenSP,
                Gia = s.GiaKhuyenMai ?? s.Gia, Ton = s.SoLuongTon, NgungBan = s.NgungBan
            }).ToListAsync();
    }
}
