using System.Text.Json;
using Microsoft.Data.SqlClient;
using System.Data;
using LinhKien.ViewModels;

namespace LinhKien.Helpers;

/// <summary>Hàm dùng chung cho báo giá và lên đơn thay khách: đọc danh sách dòng hàng từ trình duyệt, chuẩn hóa số điện thoại, tạo tham số SQL.</summary>
public static class BanHangHelper
{
    private const int ToiDaDong = 100;
    private static readonly JsonSerializerOptions DocOpt = new() { PropertyNameCaseInsensitive = true };

    /// <summary>
    /// Đọc JSON dòng hàng do trình duyệt gửi lên. Trình duyệt không được tin: chỉ lấy mã sản phẩm, số lượng, đơn giá và kiểm tra lại;
    /// tên, tồn kho và tiền hàng luôn do máy chủ và thủ tục SQL tính lại.
    /// </summary>
    public static List<DongBaoGiaVM>? DocDong(string? json, out string? loi)
    {
        loi = null;
        List<DongBaoGiaVM>? ds;
        try
        {
            ds = string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<List<DongBaoGiaVM>>(json, DocOpt);
        }
        catch (JsonException)
        {
            loi = "Danh sách sản phẩm không đọc được. Hãy tải lại trang và nhập lại.";
            return null;
        }

        if (ds == null || ds.Count == 0) { loi = "Chưa có sản phẩm nào. Hãy tìm và thêm ít nhất một sản phẩm."; return null; }
        if (ds.Count > ToiDaDong) { loi = $"Tối đa {ToiDaDong} dòng sản phẩm."; return null; }
        if (ds.Any(d => d.SanPhamId <= 0 || d.SoLuong <= 0 || d.SoLuong > 100000 || d.DonGia <= 0 || d.DonGia > 1_000_000_000m))
        { loi = "Số lượng và đơn giá của mỗi dòng phải lớn hơn 0 (số lượng tối đa 100.000, đơn giá tối đa 1 tỷ)."; return null; }
        if (ds.GroupBy(d => d.SanPhamId).Any(g => g.Count() > 1))
        { loi = "Mỗi sản phẩm chỉ được xuất hiện một dòng. Hãy gộp số lượng lại."; return null; }

        foreach (var d in ds) d.DonGia = Math.Round(d.DonGia, 0, MidpointRounding.AwayFromZero);
        return ds;
    }

    /// <summary>JSON gửi vào thủ tục SQL: chỉ ba trường cần thiết, tên khớp OPENJSON trong sp_LuuBaoGia và sp_TaoDonNhanVien.</summary>
    public static string ToSpJson(IEnumerable<DongBaoGiaVM> dong) =>
        JsonSerializer.Serialize(dong.Select(d => new { sanPhamId = d.SanPhamId, soLuong = d.SoLuong, donGia = d.DonGia }));

    /// <summary>Giữ lại chữ số; đổi đầu +84 / 84 thành 0 (0912 345 678, +84 912 345 678 đều thành 0912345678).</summary>
    public static string ChuanHoaDienThoai(string? s)
    {
        var so = new string((s ?? "").Where(char.IsDigit).ToArray());
        if (so.StartsWith("84") && so.Length == 11) so = "0" + so[2..];
        return so;
    }

    public static SqlParameter Nvarchar(string ten, string? giaTri, int size) =>
        new(ten, SqlDbType.NVarChar, size) { Value = (object?)giaTri ?? DBNull.Value };

    public static SqlParameter Tien(string ten, decimal giaTri) =>
        new(ten, SqlDbType.Decimal) { Precision = 18, Scale = 0, Value = giaTri };

    public static string? Cat(string? s, int max)
    {
        s = s?.Trim();
        if (string.IsNullOrEmpty(s)) return null;
        return s.Length <= max ? s : s[..max];
    }
}
