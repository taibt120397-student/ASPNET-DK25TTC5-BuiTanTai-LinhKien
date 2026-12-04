namespace LinhKien.Models;

/// <summary>Trạng thái của báo giá (bảng BaoGia, lưu dạng chuỗi). "Hết hạn" không lưu mà tính từ HanHieuLuc.</summary>
public static class TrangThaiBaoGia
{
    public const string Nhap = "Nhap";                   // đang soạn, chưa gửi khách
    public const string DaGui = "DaGui";                 // đã gửi khách, chờ phản hồi
    public const string DaChapNhan = "DaChapNhan";       // khách đồng ý
    public const string TuChoi = "TuChoi";               // khách từ chối
    public const string DaChuyenDon = "DaChuyenDon";     // đã chuyển thành đơn hàng

    /// <summary>Giá trị lọc đặc biệt trên danh sách (không phải trạng thái lưu trong CSDL).</summary>
    public const string LocHetHan = "HetHan";

    /// <summary>Các trạng thái còn có thể chuyển thành đơn.</summary>
    public static readonly string[] ChuyenDuoc = { DaGui, DaChapNhan };

    public static string Ten(string t, bool hetHan = false) => hetHan ? "Hết hạn" : t switch
    {
        Nhap => "Nháp",
        DaGui => "Đã gửi khách",
        DaChapNhan => "Khách chấp nhận",
        TuChoi => "Khách từ chối",
        DaChuyenDon => "Đã chuyển thành đơn",
        _ => t
    };

    public static string Badge(string t, bool hetHan = false) => hetHan ? "text-bg-danger" : t switch
    {
        Nhap => "text-bg-secondary",
        DaGui => "text-bg-info",
        DaChapNhan => "text-bg-primary",
        TuChoi => "text-bg-dark",
        DaChuyenDon => "text-bg-success",
        _ => "text-bg-light"
    };
}
