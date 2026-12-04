using System.ComponentModel.DataAnnotations;
using LinhKien.Models;

namespace LinhKien.ViewModels;

// ----- Dòng đọc từ view SQL vw_BaoGia (tên thuộc tính khớp tên cột) -----
public class BaoGiaRow
{
    public int Id { get; set; }
    public string MaBaoGia { get; set; } = "";
    public string NhanVienId { get; set; } = "";
    public string? KhachId { get; set; }
    public string TenKhach { get; set; } = "";
    public string DienThoai { get; set; } = "";
    public string? Email { get; set; }
    public string? DiaChi { get; set; }
    public DateTime NgayLap { get; set; }
    public DateTime HanHieuLuc { get; set; }
    public string TrangThai { get; set; } = "";
    public decimal TienHang { get; set; }
    public decimal GiamGia { get; set; }
    public decimal PhiVanChuyen { get; set; }
    public decimal TongTien { get; set; }
    public string? GhiChu { get; set; }
    public DateTime? NgayGui { get; set; }
    public DateTime? NgayPhanHoi { get; set; }
    public string? LyDoTuChoi { get; set; }
    public int? DonHangId { get; set; }
    public DateTime NgayCapNhat { get; set; }
    public string? NhanVien { get; set; }
    public string? MaDon { get; set; }
    public int SoDong { get; set; }
    public bool HetHan { get; set; }

    public bool SuaDuoc => TrangThai == TrangThaiBaoGia.Nhap;
    public bool ChuyenDonDuoc => TrangThaiBaoGia.ChuyenDuoc.Contains(TrangThai) && !HetHan;
}

/// <summary>Dòng sản phẩm của báo giá, kèm giá hiện tại và tồn kho để nhân viên so sánh.</summary>
public class BaoGiaDongRow
{
    public int Id { get; set; }
    public int BaoGiaId { get; set; }
    public int SanPhamId { get; set; }
    public string MaSP { get; set; } = "";
    public string TenSP { get; set; } = "";
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal GiaHienTai { get; set; }
    public int SoLuongTon { get; set; }
    public bool NgungBan { get; set; }
    public decimal ThanhTien => SoLuong * DonGia;
}

/// <summary>Dòng sản phẩm trên biểu mẫu (trình duyệt gửi lên dạng JSON trong trường DongJson).</summary>
public class DongBaoGiaVM
{
    public int SanPhamId { get; set; }
    public string? MaSP { get; set; }
    public string? TenSP { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal GiaNiemYet { get; set; }
    public int Ton { get; set; }
}

/// <summary>Phần dùng chung của biểu mẫu báo giá và biểu mẫu lên đơn thay khách.</summary>
public class DonThayKhachVM
{
    [Display(Name = "Họ tên khách")]
    [Required(ErrorMessage = "Nhập họ tên khách"), StringLength(100)]
    public string TenKhach { get; set; } = "";

    [Display(Name = "Số điện thoại")]
    [Required(ErrorMessage = "Nhập số điện thoại")]
    [RegularExpression(@"^(0|\+84)\d{9}$", ErrorMessage = "Số điện thoại không hợp lệ (ví dụ 0912345678)")]
    public string DienThoai { get; set; } = "";

    [Display(Name = "Email (nếu có)")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ"), StringLength(150)]
    public string? Email { get; set; }

    [Display(Name = "Địa chỉ")]
    [StringLength(300)]
    public string? DiaChi { get; set; }

    [Display(Name = "Giảm giá thêm (₫)")]
    [Range(0, 1000000000, ErrorMessage = "Số tiền giảm không hợp lệ")]
    public decimal GiamGia { get; set; }

    [Display(Name = "Phí vận chuyển (₫)")]
    [Range(0, 1000000000, ErrorMessage = "Phí vận chuyển không hợp lệ")]
    public decimal PhiVanChuyen { get; set; }

    [Display(Name = "Ghi chú")]
    [StringLength(500)]
    public string? GhiChu { get; set; }

    /// <summary>Danh sách dòng sản phẩm dạng JSON: [{"sanPhamId":1,"soLuong":2,"donGia":12000,...}].</summary>
    public string DongJson { get; set; } = "[]";

    // Cấu hình phí vận chuyển gợi ý (không do người dùng nhập; controller gán lại mỗi lần hiển thị)
    public decimal PhiCoDinh { get; set; }
    public decimal NguongMienPhi { get; set; }
}

public class BaoGiaFormVM : DonThayKhachVM
{
    public int Id { get; set; }

    [Display(Name = "Hạn hiệu lực")]
    [Required(ErrorMessage = "Chọn hạn hiệu lực của báo giá")]
    public DateTime? HanHieuLuc { get; set; }
}

public class LenDonVM : DonThayKhachVM
{
    [Display(Name = "Hình thức thanh toán")]
    public string PhuongThucThanhToan { get; set; } = "COD";
}

/// <summary>Biểu mẫu "Chuyển báo giá thành đơn hàng".</summary>
public class ChuyenDonVM
{
    public int Id { get; set; }

    [Display(Name = "Tên người nhận hàng")]
    [Required(ErrorMessage = "Nhập tên người nhận"), StringLength(100)]
    public string TenNguoiNhan { get; set; } = "";

    [Display(Name = "Số điện thoại")]
    [Required(ErrorMessage = "Nhập số điện thoại")]
    [RegularExpression(@"^(0|\+84)\d{9}$", ErrorMessage = "Số điện thoại không hợp lệ (ví dụ 0912345678)")]
    public string DienThoai { get; set; } = "";

    [Display(Name = "Địa chỉ giao hàng")]
    [Required(ErrorMessage = "Nhập địa chỉ giao hàng")]
    [StringLength(300, MinimumLength = 10, ErrorMessage = "Địa chỉ cần ghi rõ số nhà, đường, phường/xã, quận/huyện, tỉnh/thành")]
    public string DiaChiGiao { get; set; } = "";

    [Display(Name = "Hình thức thanh toán")]
    public string PhuongThucThanhToan { get; set; } = "COD";

    [Display(Name = "Ghi chú thêm")]
    [StringLength(400)]
    public string? GhiChu { get; set; }
}

public class BaoGiaListVM
{
    public List<BaoGiaRow> Rows { get; set; } = new();
    public string? TrangThai { get; set; }
    public string? TuKhoa { get; set; }
    public int Trang { get; set; } = 1;
    public int TongTrang { get; set; } = 1;
    public int TongSo { get; set; }
    public bool LaAdmin { get; set; }
    public Dictionary<string, int> DemTheoTrangThai { get; set; } = new();
    public int SoHetHan { get; set; }

    public string Link(int? trang = null, string? trangThai = "__giu")
    {
        var tt = trangThai == "__giu" ? TrangThai : trangThai;
        var pairs = new List<(string, string?)>
        {
            ("trangThai", tt), ("tuKhoa", TuKhoa), ("trang", trang is > 1 ? trang.ToString() : null)
        };
        var qs = string.Join("&", pairs.Where(p => !string.IsNullOrEmpty(p.Item2))
            .Select(p => $"{p.Item1}={Uri.EscapeDataString(p.Item2!)}"));
        return qs == "" ? "?" : "?" + qs;
    }
}

public class BaoGiaChiTietVM
{
    public BaoGiaRow Bg { get; set; } = new();
    public List<BaoGiaDongRow> Dong { get; set; } = new();
}

public class BaoGiaInVM
{
    public BaoGiaRow Bg { get; set; } = new();
    public List<BaoGiaDongRow> Dong { get; set; } = new();
    public LinhKien.Services.CuaHangOptions Shop { get; set; } = new();
}

/// <summary>Kết quả tìm sản phẩm (AJAX) khi lập báo giá hoặc lên đơn.</summary>
public class SanPhamTimVM
{
    public int Id { get; set; }
    public string MaSP { get; set; } = "";
    public string TenSP { get; set; } = "";
    public decimal Gia { get; set; }
    public int Ton { get; set; }
    public bool NgungBan { get; set; }
}
