namespace LinhKien.Models;

/// <summary>Các vai trò trong hệ thống. Dùng hằng số này thay vì gõ chuỗi để tránh sai chính tả.</summary>
public static class VaiTro
{
    public const string Admin = "Admin";
    public const string NhanVienKinhDoanh = "NhanVienKinhDoanh";
    public const string KiemKho = "KiemKho";
    public const string ThuMua = "ThuMua";
    public const string KhachHang = "KhachHang";

    /// <summary>Vai trò cũ, đã đổi tên thành NhanVienKinhDoanh.</summary>
    public const string NhanVienCu = "NhanVien";

    /// <summary>Dùng cho [Authorize(Roles = ...)]: các trang bán hàng (sản phẩm, đơn hàng, hóa đơn, báo cáo).</summary>
    public const string BanHang = Admin + "," + NhanVienKinhDoanh;

    public static readonly string[] TatCa = { Admin, NhanVienKinhDoanh, KiemKho, ThuMua, KhachHang };

    public static string Ten(string v) => v switch
    {
        Admin => "Quản trị viên",
        NhanVienKinhDoanh => "Nhân viên kinh doanh",
        KiemKho => "Kiểm kho",
        ThuMua => "Thu mua",
        KhachHang => "Khách hàng",
        _ => v
    };
}
