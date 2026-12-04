namespace LinhKien.Models;

/// <summary>Trạng thái của một yêu cầu nhập hàng (bảng YeuCauNhapHang, lưu dạng chuỗi).</summary>
public static class TrangThaiNhapHang
{
    public const string ChoThuMua = "ChoThuMua";             // Kiểm kho vừa gửi, chờ Thu mua xác nhận
    public const string ThuMuaXacNhan = "ThuMuaXacNhan";     // Thu mua đã nhận việc, chưa mua xong
    public const string DaMua = "DaMua";                     // Thu mua đã mua và cập nhật, chờ Kiểm kho xác nhận nhận hàng
    public const string CanDieuChinh = "CanDieuChinh";       // Kiểm kho trả lại, Thu mua cần cập nhật lại
    public const string DaNhapKho = "DaNhapKho";             // Kiểm kho đã nhận hàng, tồn kho đã tăng
    public const string TuChoi = "TuChoi";                   // Thu mua từ chối
    public const string DaHuy = "DaHuy";                     // Kiểm kho hủy khi chưa ai xử lý

    /// <summary>Các trạng thái còn đang xử lý (chưa kết thúc).</summary>
    public static readonly string[] DangXuLy = { ChoThuMua, ThuMuaXacNhan, DaMua, CanDieuChinh };

    /// <summary>Việc đang chờ Thu mua làm.</summary>
    public static readonly string[] ChoThuMuaXuLy = { ChoThuMua, ThuMuaXacNhan, CanDieuChinh };

    public static string Ten(string t) => t switch
    {
        ChoThuMua => "Chờ thu mua xác nhận",
        ThuMuaXacNhan => "Thu mua đã xác nhận",
        DaMua => "Đã mua, chờ kiểm kho nhận",
        CanDieuChinh => "Kiểm kho trả lại",
        DaNhapKho => "Đã nhập kho",
        TuChoi => "Thu mua từ chối",
        DaHuy => "Đã hủy",
        _ => t
    };

    /// <summary>Lớp màu dùng cho nhãn trạng thái và chip trên lịch.</summary>
    public static string Mau(string t) => t switch
    {
        ChoThuMua => "cho",
        ThuMuaXacNhan => "xacnhan",
        DaMua => "damua",
        CanDieuChinh => "dieuchinh",
        DaNhapKho => "nhapkho",
        _ => "tuchoi"
    };
}
