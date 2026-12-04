using System.ComponentModel.DataAnnotations;
using LinhKien.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LinhKien.ViewModels;

// ----- Dòng đọc từ view SQL (tên thuộc tính khớp tên cột) -----
public class TonKhoRow
{
    public int SanPhamId { get; set; }
    public string MaSP { get; set; } = "";
    public string TenSP { get; set; } = "";
    public int DanhMucId { get; set; }
    public string TenDanhMuc { get; set; } = "";
    public int SoLuongTon { get; set; }
    public int MucTonToiThieu { get; set; }
    public bool NgungBan { get; set; }
    public int SoYeuCauDangXuLy { get; set; }
    public int SoLuongDangDat { get; set; }

    public bool TonThap => SoLuongTon <= MucTonToiThieu;
}

public class YeuCauNhapHangRow
{
    public int Id { get; set; }
    public string MaYeuCau { get; set; } = "";
    public int SanPhamId { get; set; }
    public int SoLuongMuon { get; set; }
    public DateTime ThoiGianDat { get; set; }
    public DateTime NgayCanCoHang { get; set; }
    public string NguoiDatId { get; set; } = "";
    public string? GhiChu { get; set; }
    public string TrangThai { get; set; } = "";
    public string? ThuMuaId { get; set; }
    public DateTime? NgayThuMuaXacNhan { get; set; }
    public string? LyDoTuChoi { get; set; }
    public string? SoHoaDonMua { get; set; }
    public DateTime? NgayMua { get; set; }
    public string? NhaCungCap { get; set; }
    public int? SoLuongDaMua { get; set; }
    public DateTime? NgayCapNhatMua { get; set; }
    public int? SoLuongNhan { get; set; }
    public string? NguoiNhanId { get; set; }
    public DateTime? NgayNhan { get; set; }
    public string? GhiChuNhan { get; set; }
    public DateTime NgayCapNhat { get; set; }
    public string MaSP { get; set; } = "";
    public string TenSP { get; set; } = "";
    public int SoLuongTon { get; set; }
    public int MucTonToiThieu { get; set; }
    public string? NguoiDat { get; set; }
    public string? ThuMua { get; set; }
    public string? NguoiNhan { get; set; }

    public bool CoTheHuy => TrangThai == TrangThaiNhapHang.ChoThuMua;
    public bool TreHan => TrangThaiNhapHang.DangXuLy.Contains(TrangThai) && NgayCanCoHang.Date < DateTime.Today;
}

// ----- Trang Tồn kho -----
public class TonKhoListVM
{
    public List<TonKhoRow> Rows { get; set; } = new();
    public string? TuKhoa { get; set; }
    public int? DanhMucId { get; set; }
    public bool ChiTonThap { get; set; }
    public List<SelectListItem> DanhMucList { get; set; } = new();
    public int Trang { get; set; } = 1;
    public int TongTrang { get; set; } = 1;
    public int TongSo { get; set; }
    public int SoTonThap { get; set; }
    public bool CoTheTaoYeuCau { get; set; }

    public string Link(int? trang = null)
    {
        var pairs = new List<(string, string?)>
        {
            ("tuKhoa", TuKhoa), ("danhMucId", DanhMucId?.ToString()), ("chiTonThap", ChiTonThap ? "true" : null),
            ("trang", trang is > 1 ? trang.ToString() : null)
        };
        var qs = string.Join("&", pairs.Where(p => !string.IsNullOrEmpty(p.Item2)).Select(p => $"{p.Item1}={Uri.EscapeDataString(p.Item2!)}"));
        return qs == "" ? "?" : "?" + qs;
    }
}

// ----- Lịch kế hoạch -----
public class LichNgayVM
{
    public DateTime Ngay { get; set; }
    public bool TrongThang { get; set; }
    public bool LaHomNay { get; set; }
    public List<YeuCauNhapHangRow> Items { get; set; } = new();
}

public class LichThangVM
{
    public int Nam { get; set; }
    public int Thang { get; set; }
    public string Xem { get; set; } = "can";                 // can = theo ngày cần có hàng | dat = theo ngày đặt
    public List<List<LichNgayVM>> Tuan { get; set; } = new();
    public List<YeuCauNhapHangRow> TrongThangRows { get; set; } = new();
    public bool CoTheTaoYeuCau { get; set; }
    public DateTime ThangTruoc => new DateTime(Nam, Thang, 1).AddMonths(-1);
    public DateTime ThangSau => new DateTime(Nam, Thang, 1).AddMonths(1);
}

// ----- Danh sách yêu cầu -----
public class YeuCauListVM
{
    public List<YeuCauNhapHangRow> Rows { get; set; } = new();
    public string? TrangThai { get; set; }                   // null = tất cả; "canxuly" = việc đang chờ vai trò hiện tại
    public string? TuKhoa { get; set; }
    public int Trang { get; set; } = 1;
    public int TongTrang { get; set; } = 1;
    public int TongSo { get; set; }
    public int SoCanXuLy { get; set; }
    public bool CoTheTaoYeuCau { get; set; }

    public string Link(int? trang = null, string? trangThai = "__giu")
    {
        var tt = trangThai == "__giu" ? TrangThai : trangThai;
        var pairs = new List<(string, string?)> { ("trangThai", tt), ("tuKhoa", TuKhoa), ("trang", trang is > 1 ? trang.ToString() : null) };
        var qs = string.Join("&", pairs.Where(p => !string.IsNullOrEmpty(p.Item2)).Select(p => $"{p.Item1}={Uri.EscapeDataString(p.Item2!)}"));
        return qs == "" ? "?" : "?" + qs;
    }
}

// ----- Biểu mẫu -----
public class TaoYeuCauVM
{
    [Display(Name = "Sản phẩm")]
    [Required(ErrorMessage = "Chọn sản phẩm cần nhập")]
    public int? SanPhamId { get; set; }

    [Display(Name = "Số lượng mong muốn")]
    [Range(1, 1_000_000, ErrorMessage = "Số lượng từ 1 đến 1.000.000")]
    public int SoLuongMuon { get; set; } = 10;

    [Display(Name = "Thời gian yêu cầu có hàng")]
    [Required(ErrorMessage = "Chọn ngày cần có hàng")]
    public DateTime? NgayCanCoHang { get; set; }

    [Display(Name = "Ghi chú")]
    [StringLength(500)]
    public string? GhiChu { get; set; }
}

public class CapNhatMuaVM
{
    [Display(Name = "Số hóa đơn mua hàng")]
    [Required(ErrorMessage = "Nhập số hóa đơn mua"), StringLength(50)]
    public string? SoHoaDonMua { get; set; }

    [Display(Name = "Ngày mua")]
    [Required(ErrorMessage = "Chọn ngày mua")]
    public DateTime? NgayMua { get; set; }

    [Display(Name = "Nhà cung cấp")]
    [Required(ErrorMessage = "Nhập nhà cung cấp"), StringLength(200)]
    public string? NhaCungCap { get; set; }

    [Display(Name = "Số lượng đã mua")]
    [Range(1, 1_000_000, ErrorMessage = "Số lượng từ 1 đến 1.000.000")]
    public int SoLuongDaMua { get; set; }
}

// ----- Thông báo (poll bằng JavaScript) -----
public class ThongBaoItemVM
{
    public string Khoa { get; set; } = "";       // đổi khi có sự kiện mới, trình duyệt dùng để biết đã hiện popup chưa
    public string TieuDe { get; set; } = "";
    public string NoiDung { get; set; } = "";
    public string Url { get; set; } = "";
}

public class ThongBaoVM
{
    public int SoCanXuLy { get; set; }
    public ThongBaoItemVM? ThongBao { get; set; }
}
