using System.ComponentModel.DataAnnotations;
using System.Globalization;
using LinhKien.Services;

namespace LinhKien.ViewModels;

// ======================= BÁO CÁO / DASHBOARD =======================
// Các lớp *Dto khớp tên cột của view SQL để đọc bằng Database.SqlQuery<T>.

public class DoanhThuNgayDto
{
    public DateTime Ngay { get; set; }
    public int SoDon { get; set; }
    public decimal DoanhThu { get; set; }
}

public class BanChayDto
{
    public int SanPhamId { get; set; }
    public string MaSP { get; set; } = "";
    public string TenSP { get; set; } = "";
    public int SoLuongBan { get; set; }
    public decimal DoanhSo { get; set; }
    public long XepHang { get; set; }
}

public class TonThapDto
{
    public int SanPhamId { get; set; }
    public string MaSP { get; set; } = "";
    public string TenSP { get; set; } = "";
    public string TenDanhMuc { get; set; } = "";
    public int SoLuongTon { get; set; }
    public int MucTonToiThieu { get; set; }
    public bool NgungBan { get; set; }
}

public class DoanhThuKyRow
{
    public string Ky { get; set; } = "";
    public int SoDon { get; set; }
    public decimal DoanhThu { get; set; }

    /// <summary>KPI của kỳ: theo ngày thì lấy KPI tháng chia đều cho số ngày trong tháng; theo tháng thì lấy KPI cả tháng.</summary>
    public decimal? Kpi { get; set; }

    public decimal? PhanTramDat => Kpi is > 0 ? Math.Round(DoanhThu / Kpi.Value * 100, 1) : null;
    public string KetQua => Kpi is not > 0 ? "Chưa đặt KPI" : DoanhThu >= Kpi.Value ? "Đạt" : "Không đạt";
}

public class DoanhThuReportVM
{
    public DateTime TuNgay { get; set; }
    public DateTime DenNgay { get; set; }
    public string Theo { get; set; } = "ngay";      // ngay | thang
    public string? NhanVienId { get; set; }          // null = toàn cửa hàng
    public string TenPhamVi { get; set; } = "Toàn cửa hàng";
    public bool LaAdmin { get; set; }
    public List<(string Id, string Ten)> NhanVienChon { get; set; } = new();
    public List<DoanhThuKyRow> Rows { get; set; } = new();
    public string? Loi { get; set; }

    public decimal TongDoanhThu => Rows.Sum(r => r.DoanhThu);
    public int TongDon => Rows.Sum(r => r.SoDon);
    public decimal? TongKpi => Rows.Any(r => r.Kpi.HasValue) ? Rows.Sum(r => r.Kpi ?? 0) : null;
    public decimal? PhanTramChung => TongKpi is > 0 ? Math.Round(TongDoanhThu / TongKpi.Value * 100, 1) : null;
    public string KetQuaChung => TongKpi is not > 0 ? "Chưa đặt KPI" : TongDoanhThu >= TongKpi.Value ? "Đạt" : "Không đạt";
}

public class DoanhThuNhanVienNgayDto
{
    public DateTime Ngay { get; set; }
    public string NhanVienId { get; set; } = "";
    public int SoDon { get; set; }
    public decimal DoanhThu { get; set; }
}

public class DoanhThuNhanVienRow
{
    public string? NhanVienId { get; set; }          // null = đơn chưa gán nhân viên
    public string Ten { get; set; } = "";
    public int SoDon { get; set; }
    public decimal DoanhThu { get; set; }
    public decimal? Kpi { get; set; }

    public decimal? PhanTramDat => Kpi is > 0 ? Math.Round(DoanhThu / Kpi.Value * 100, 1) : null;
    public string KetQua => Kpi is not > 0 ? "Chưa đặt KPI" : DoanhThu >= Kpi.Value ? "Đạt" : "Không đạt";
}

public class DoanhThuNhanVienVM
{
    public int Nam { get; set; }
    public int Thang { get; set; }
    public DoanhThuNhanVienRow CuaHang { get; set; } = new() { Ten = "Toàn cửa hàng" };
    public List<DoanhThuNhanVienRow> Rows { get; set; } = new();
}

// ----- KPI (Admin) -----
public class KpiRow
{
    public int Id { get; set; }
    public int Nam { get; set; }
    public int Thang { get; set; }
    public string? NhanVienId { get; set; }
    public decimal MucTieuDoanhThu { get; set; }
}

public class KpiDongVM
{
    public string Khoa { get; set; } = "";           // "_all" = toàn cửa hàng, còn lại là mã nhân viên
    public string Ten { get; set; } = "";
    public string? VaiTro { get; set; }
    public decimal? MucTieu { get; set; }
    public decimal DoanhThuDaDat { get; set; }
    public decimal? PhanTram => MucTieu is > 0 ? Math.Round(DoanhThuDaDat / MucTieu.Value * 100, 1) : null;
}

public class KpiTrangVM
{
    public int Nam { get; set; }
    public int Thang { get; set; }
    public List<KpiDongVM> Dong { get; set; } = new();
}

public class DashboardVM
{
    public decimal DoanhThuHomNay { get; set; }
    public decimal DoanhThuThang { get; set; }
    public string TieuDePhamVi { get; set; } = "Toàn cửa hàng";
    public decimal? KpiThang { get; set; }
    public decimal? TyLeKpi => KpiThang is > 0 ? Math.Round(DoanhThuThang / KpiThang.Value * 100, 1) : null;
    public int DonHomNay { get; set; }
    public int DonChoXacNhan { get; set; }
    public int SoTonThap { get; set; }
    public int HoaDonChoXuat { get; set; }
    public List<DoanhThuKyRow> DoanhThu30Ngay { get; set; } = new();
    public List<BanChayDto> BanChay { get; set; } = new();
    public List<TonThapDto> TonThap { get; set; } = new();
    public List<DonHangRowVM> DonMoi { get; set; } = new();
}

// ======================= NGƯỜI DÙNG (ADMIN) =======================
public class NguoiDungRowVM
{
    public string Id { get; set; } = "";
    public string Email { get; set; } = "";
    public string? HoTen { get; set; }
    public List<string> VaiTro { get; set; } = new();
    public bool BiKhoa { get; set; }
    public bool LaToi { get; set; }
}

public class NguoiDungListVM
{
    public List<NguoiDungRowVM> Rows { get; set; } = new();
    public string? TuKhoa { get; set; }
    public string? VaiTro { get; set; }
    public int Trang { get; set; } = 1;
    public int TongTrang { get; set; } = 1;
    public int TongSo { get; set; }

    public string Link(int? trang = null)
    {
        var pairs = new List<(string, string?)> { ("tuKhoa", TuKhoa), ("vaiTro", VaiTro), ("trang", trang is > 1 ? trang.ToString() : null) };
        var qs = string.Join("&", pairs.Where(p => !string.IsNullOrEmpty(p.Item2)).Select(p => $"{p.Item1}={Uri.EscapeDataString(p.Item2!)}"));
        return qs == "" ? "?" : "?" + qs;
    }
}

public class NguoiDungTaoVM
{
    [Display(Name = "Email đăng nhập")]
    [Required(ErrorMessage = "Nhập email"), EmailAddress(ErrorMessage = "Email không hợp lệ"), StringLength(256)]
    public string Email { get; set; } = "";

    [Display(Name = "Họ tên")]
    [StringLength(100)]
    public string? HoTen { get; set; }

    [Display(Name = "Mật khẩu")]
    [Required(ErrorMessage = "Nhập mật khẩu"), StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
    [DataType(DataType.Password)]
    public string MatKhau { get; set; } = "";

    [Display(Name = "Vai trò")]
    [Required(ErrorMessage = "Chọn vai trò")]
    public string VaiTro { get; set; } = "NhanVienKinhDoanh";
}

public class DatLaiMatKhauVM
{
    public string Id { get; set; } = "";
    public string? Email { get; set; }

    [Display(Name = "Mật khẩu mới")]
    [Required(ErrorMessage = "Nhập mật khẩu mới"), StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
    [DataType(DataType.Password)]
    public string MatKhauMoi { get; set; } = "";
}

// ======================= NHẬT KÝ =======================
public class NhatKyRowVM
{
    public int Id { get; set; }
    public DateTime ThoiGian { get; set; }
    public string NguoiThucHien { get; set; } = "";
    public string HanhDong { get; set; } = "";
    public string BangTacDong { get; set; } = "";
    public string? KhoaBanGhi { get; set; }
    public string? GiaTriCu { get; set; }
    public string? GiaTriMoi { get; set; }
}

public class NhatKyListVM
{
    public List<NhatKyRowVM> Rows { get; set; } = new();
    public string? TuKhoa { get; set; }
    public string? HanhDong { get; set; }
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
    public List<string> DanhSachHanhDong { get; set; } = new();
    public int Trang { get; set; } = 1;
    public int TongTrang { get; set; } = 1;
    public int TongSo { get; set; }

    public string Link(int? trang = null)
    {
        var pairs = new List<(string, string?)>
        {
            ("tuKhoa", TuKhoa), ("hanhDong", HanhDong),
            ("tuNgay", TuNgay?.ToString("yyyy-MM-dd")), ("denNgay", DenNgay?.ToString("yyyy-MM-dd")),
            ("trang", trang is > 1 ? trang.ToString() : null)
        };
        var qs = string.Join("&", pairs.Where(p => !string.IsNullOrEmpty(p.Item2)).Select(p => $"{p.Item1}={Uri.EscapeDataString(p.Item2!)}"));
        return qs == "" ? "?" : "?" + qs;
    }
}

// ======================= ĐÁNH GIÁ =======================
public class DanhGiaItemVM
{
    public int Id { get; set; }
    public string TenHienThi { get; set; } = "";
    public int SoSao { get; set; }
    public string? NoiDung { get; set; }
    public DateTime NgayTao { get; set; }
    public bool LaCuaToi { get; set; }
}

public class DanhGiaTomTatVM
{
    public int SanPhamId { get; set; }
    public int Tong { get; set; }
    public double TrungBinh { get; set; }
    public int[] PhanBo { get; set; } = new int[6];     // chỉ số 1..5 = số lượt của từng mức sao

    public int PhanTramSao => (int)Math.Round(TrungBinh / 5.0 * 100);
    public string TrungBinhText => TrungBinh.ToString("0.0", CultureInfo.GetCultureInfo("vi-VN"));
}

public class DanhGiaListVM
{
    public int SanPhamId { get; set; }
    public string? Slug { get; set; }
    public DanhGiaTomTatVM TomTat { get; set; } = new();
    public List<DanhGiaItemVM> Items { get; set; } = new();
    public int Trang { get; set; } = 1;
    public int TongTrang { get; set; } = 1;

    public bool DaDangNhap { get; set; }
    public bool LaNhanVien { get; set; }
    public bool DaMua { get; set; }                     // đã mua trong đơn Hoàn thành
    public DanhGiaItemVM? CuaToi { get; set; }
}

// ======================= HÓA ĐƠN =======================
/// <summary>Một dòng của bảng dbo.HoaDon (đọc bằng SqlQuery).</summary>
public class HoaDonRow
{
    public int Id { get; set; }
    public int DonHangId { get; set; }
    public string TenDonVi { get; set; } = "";
    public string MaSoThue { get; set; } = "";
    public string DiaChiDonVi { get; set; } = "";
    public string EmailNhan { get; set; } = "";
    public DateTime NgayYeuCau { get; set; }
    public string? SoHoaDon { get; set; }
    public DateTime? NgayXuat { get; set; }
    public string? NguoiXuatId { get; set; }

    public bool DaXuat => SoHoaDon != null;
}

public class HoaDonListRow
{
    public int Id { get; set; }
    public int DonHangId { get; set; }
    public string MaDon { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public decimal TongTien { get; set; }
    public string TenDonVi { get; set; } = "";
    public string MaSoThue { get; set; } = "";
    public string EmailNhan { get; set; } = "";
    public DateTime NgayYeuCau { get; set; }
    public string? SoHoaDon { get; set; }
    public DateTime? NgayXuat { get; set; }
}

public class HoaDonFormVM
{
    [Display(Name = "Tên đơn vị / công ty")]
    [Required(ErrorMessage = "Nhập tên đơn vị"), StringLength(200)]
    public string? TenDonVi { get; set; }

    [Display(Name = "Mã số thuế")]
    [Required(ErrorMessage = "Nhập mã số thuế")]
    [RegularExpression(@"^\d{10}(-\d{3})?$", ErrorMessage = "Mã số thuế gồm 10 chữ số (hoặc 13 số dạng 0123456789-001)")]
    public string? MaSoThue { get; set; }

    [Display(Name = "Địa chỉ đơn vị")]
    [Required(ErrorMessage = "Nhập địa chỉ đơn vị"), StringLength(300)]
    public string? DiaChiDonVi { get; set; }

    [Display(Name = "Email nhận hóa đơn")]
    [Required(ErrorMessage = "Nhập email nhận hóa đơn"), EmailAddress(ErrorMessage = "Email không hợp lệ"), StringLength(150)]
    public string? EmailNhan { get; set; }
}

public class HoaDonListVM
{
    public List<HoaDonListRow> Rows { get; set; } = new();
    public string? TuKhoa { get; set; }
    public string? TrangThai { get; set; }         // cho | daxuat
    public int Trang { get; set; } = 1;
    public int TongTrang { get; set; } = 1;
    public int TongSo { get; set; }
    public int DemCho { get; set; }
    public int DemDaXuat { get; set; }

    public string Link(int? trang = null, string? trangThai = "__giu")
    {
        var tt = trangThai == "__giu" ? TrangThai : trangThai;
        var pairs = new List<(string, string?)> { ("tuKhoa", TuKhoa), ("trangThai", tt), ("trang", trang is > 1 ? trang.ToString() : null) };
        var qs = string.Join("&", pairs.Where(p => !string.IsNullOrEmpty(p.Item2)).Select(p => $"{p.Item1}={Uri.EscapeDataString(p.Item2!)}"));
        return qs == "" ? "?" : "?" + qs;
    }
}

public class HoaDonBoxVM
{
    public int DonHangId { get; set; }
    public string TrangThaiDon { get; set; } = "";
    public bool LaNhanVien { get; set; }
    public HoaDonRow? HoaDon { get; set; }
    public HoaDonFormVM Form { get; set; } = new();

    public bool DonDaHuy => TrangThaiDon == Models.TrangThaiDon.DaHuy;
    public bool DonHoanThanh => TrangThaiDon == Models.TrangThaiDon.HoanThanh;
}

public class HoaDonInVM
{
    public HoaDonRow HoaDon { get; set; } = new();
    public DonHangChiTietVM Don { get; set; } = new();
    public CuaHangOptions Shop { get; set; } = new();

    /// <summary>Giá bán đã gồm thuế GTGT: tách ngược ra giá trị chưa thuế.</summary>
    public decimal TienChuaThue => Math.Round(Don.TongTien / (1 + Shop.ThueGTGT / 100m), 0, MidpointRounding.AwayFromZero);
    public decimal TienThue => Don.TongTien - TienChuaThue;
}
