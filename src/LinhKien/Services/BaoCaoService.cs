using ClosedXML.Excel;
using LinhKien.Data;
using LinhKien.Models;
using LinhKien.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LinhKien.Services;

public interface IBaoCaoService
{
    /// <summary>nhanVienId = null: số liệu toàn cửa hàng; có giá trị: số liệu của riêng nhân viên đó.</summary>
    Task<DashboardVM> DashboardAsync(string? nhanVienId);
    Task<DoanhThuReportVM> DoanhThuAsync(DateTime tuNgay, DateTime denNgay, string theo, string? nhanVienId);
    Task<DoanhThuNhanVienVM> DoanhThuNhanVienAsync(int nam, int thang);
    Task<List<BanChayDto>> BanChayAsync(int top);
    Task<List<TonThapDto>> TonThapAsync();
    byte[] XuatDoanhThu(DoanhThuReportVM r);
    byte[] XuatDoanhThuNhanVien(DoanhThuNhanVienVM r);
    byte[] XuatBanChay(List<BanChayDto> ds);
    byte[] XuatTonThap(List<TonThapDto> ds);
}

/// <summary>Đọc các view báo cáo, tính KPI và xuất Excel bằng ClosedXML.</summary>
public class BaoCaoService : IBaoCaoService
{
    private const int MaxNgay = 366;

    private readonly AppDbContext _db;
    private readonly IKpiService _kpi;

    public BaoCaoService(AppDbContext db, IKpiService kpi)
    {
        _db = db;
        _kpi = kpi;
    }

    // ORDER BY làm bằng LINQ phía ngoài (EF bọc câu SQL thô thành truy vấn con).
    private IQueryable<DoanhThuNgayDto> ViewDoanhThu() =>
        _db.Database.SqlQuery<DoanhThuNgayDto>($"SELECT Ngay, SoDon, DoanhThu FROM dbo.vw_DoanhThuTheoNgay");

    private IQueryable<DoanhThuNhanVienNgayDto> ViewDoanhThuNhanVien() =>
        _db.Database.SqlQuery<DoanhThuNhanVienNgayDto>($"SELECT Ngay, NhanVienId, SoDon, DoanhThu FROM dbo.vw_DoanhThuNhanVienTheoNgay");

    private IQueryable<BanChayDto> ViewBanChay() =>
        _db.Database.SqlQuery<BanChayDto>($"SELECT SanPhamId, MaSP, TenSP, SoLuongBan, DoanhSo, XepHang FROM dbo.vw_SanPhamBanChay");

    private IQueryable<TonThapDto> ViewTonThap() =>
        _db.Database.SqlQuery<TonThapDto>($"SELECT SanPhamId, MaSP, TenSP, TenDanhMuc, SoLuongTon, MucTonToiThieu, NgungBan FROM dbo.vw_SanPhamTonThap");

    /// <summary>Doanh thu theo ngày của toàn cửa hàng hoặc của một nhân viên.</summary>
    private async Task<List<DoanhThuNgayDto>> DoanhThuNgayAsync(DateTime tu, DateTime den, string? nhanVienId)
    {
        if (nhanVienId == null)
            return await ViewDoanhThu().Where(x => x.Ngay >= tu && x.Ngay <= den).ToListAsync();

        return await ViewDoanhThuNhanVien()
            .Where(x => x.NhanVienId == nhanVienId && x.Ngay >= tu && x.Ngay <= den)
            .Select(x => new DoanhThuNgayDto { Ngay = x.Ngay, SoDon = x.SoDon, DoanhThu = x.DoanhThu })
            .ToListAsync();
    }

    private async Task<string> TenNhanVienAsync(string id) =>
        await _db.Users.AsNoTracking().Where(u => u.Id == id).Select(u => u.HoTen ?? u.Email).FirstOrDefaultAsync() ?? "(tài khoản đã xóa)";

    // ================= DASHBOARD =================
    public async Task<DashboardVM> DashboardAsync(string? nhanVienId)
    {
        var homNay = DateTime.Today;
        var ngayMai = homNay.AddDays(1);
        var dauThang = new DateTime(homNay.Year, homNay.Month, 1);
        var tu30 = homNay.AddDays(-29);
        var tu = tu30 < dauThang ? tu30 : dauThang;

        var ngay = await DoanhThuNgayAsync(tu, homNay, nhanVienId);

        var vm = new DashboardVM
        {
            TieuDePhamVi = nhanVienId == null ? "Toàn cửa hàng" : "Của bạn",
            DoanhThuHomNay = ngay.Where(x => x.Ngay == homNay).Sum(x => x.DoanhThu),
            DoanhThuThang = ngay.Where(x => x.Ngay >= dauThang).Sum(x => x.DoanhThu),
            KpiThang = await _kpi.MucTieuAsync(homNay.Year, homNay.Month, nhanVienId),
            DoanhThu30Ngay = DienKhoangTrong(ngay, tu30, homNay, "ngay", null)
        };

        vm.DonHomNay = await _db.DonHangs.CountAsync(d => d.NgayDat >= homNay && d.NgayDat < ngayMai && d.TrangThai != TrangThaiDon.DaHuy);
        vm.DonChoXacNhan = await _db.DonHangs.CountAsync(d => d.TrangThai == TrangThaiDon.ChoXacNhan);
        vm.SoTonThap = await ViewTonThap().CountAsync(x => !x.NgungBan);
        vm.HoaDonChoXuat = await _db.Database
            .SqlQuery<HoaDonRow>($"SELECT Id, DonHangId, TenDonVi, MaSoThue, DiaChiDonVi, EmailNhan, NgayYeuCau, SoHoaDon, NgayXuat, NguoiXuatId FROM dbo.HoaDon")
            .CountAsync(h => h.SoHoaDon == null);

        vm.BanChay = await BanChayAsync(5);
        vm.TonThap = (await TonThapAsync()).Where(x => !x.NgungBan).Take(5).ToList();

        vm.DonMoi = await _db.DonHangs.AsNoTracking().OrderByDescending(d => d.NgayDat).ThenByDescending(d => d.Id).Take(5)
            .Select(d => new DonHangRowVM
            {
                Id = d.Id, MaDon = d.MaDon, NgayDat = d.NgayDat, TrangThai = d.TrangThai,
                PhuongThucThanhToan = d.PhuongThucThanhToan, TrangThaiThanhToan = d.TrangThaiThanhToan,
                TenNguoiNhan = d.TenNguoiNhan, DienThoai = d.DienThoai, TongTien = d.TongTien,
                SoMon = d.ChiTiets.Sum(c => c.SoLuong)
            }).ToListAsync();

        return vm;
    }

    // ================= DOANH THU THEO KỲ (có KPI) =================
    public async Task<DoanhThuReportVM> DoanhThuAsync(DateTime tuNgay, DateTime denNgay, string theo, string? nhanVienId)
    {
        theo = theo == "thang" ? "thang" : "ngay";
        tuNgay = tuNgay.Date;
        denNgay = denNgay.Date;

        var r = new DoanhThuReportVM
        {
            TuNgay = tuNgay, DenNgay = denNgay, Theo = theo, NhanVienId = nhanVienId,
            TenPhamVi = nhanVienId == null ? "Toàn cửa hàng" : await TenNhanVienAsync(nhanVienId)
        };
        if (denNgay < tuNgay) { r.Loi = "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu."; return r; }
        if ((denNgay - tuNgay).TotalDays > MaxNgay) { r.Loi = $"Khoảng thời gian tối đa {MaxNgay} ngày."; return r; }

        var ngay = await DoanhThuNgayAsync(tuNgay, denNgay, nhanVienId);
        var kpi = await _kpi.LayChoKhoangAsync(tuNgay, denNgay, nhanVienId);
        r.Rows = DienKhoangTrong(ngay, tuNgay, denNgay, theo, kpi);
        return r;
    }

    /// <summary>
    /// Gom theo ngày hoặc tháng, điền 0 cho kỳ không có đơn và gắn KPI.
    /// Theo ngày: KPI ngày = KPI tháng chia đều cho số ngày của tháng đó. Theo tháng: KPI cả tháng.
    /// </summary>
    private static List<DoanhThuKyRow> DienKhoangTrong(List<DoanhThuNgayDto> ngay, DateTime tu, DateTime den, string theo,
                                                       Dictionary<(int Nam, int Thang), decimal>? kpi)
    {
        var kq = new List<DoanhThuKyRow>();
        if (theo == "thang")
        {
            var theoThang = ngay.GroupBy(x => new DateTime(x.Ngay.Year, x.Ngay.Month, 1))
                .ToDictionary(g => g.Key, g => (Don: g.Sum(x => x.SoDon), Tien: g.Sum(x => x.DoanhThu)));
            for (var t = new DateTime(tu.Year, tu.Month, 1); t <= den; t = t.AddMonths(1))
            {
                var (don, tien) = theoThang.GetValueOrDefault(t);
                decimal? muc = kpi != null && kpi.TryGetValue((t.Year, t.Month), out var m) ? m : null;
                kq.Add(new DoanhThuKyRow { Ky = t.ToString("MM/yyyy"), SoDon = don, DoanhThu = tien, Kpi = muc });
            }
        }
        else
        {
            var theoNgay = ngay.ToDictionary(x => x.Ngay.Date);
            for (var t = tu; t <= den; t = t.AddDays(1))
            {
                theoNgay.TryGetValue(t, out var d);
                decimal? kpiNgay = kpi != null && kpi.TryGetValue((t.Year, t.Month), out var m)
                    ? m / DateTime.DaysInMonth(t.Year, t.Month)
                    : null;
                kq.Add(new DoanhThuKyRow { Ky = t.ToString("dd/MM/yyyy"), SoDon = d?.SoDon ?? 0, DoanhThu = d?.DoanhThu ?? 0, Kpi = kpiNgay });
            }
        }
        return kq;
    }

    // ================= DOANH THU THEO NHÂN VIÊN =================
    public async Task<DoanhThuNhanVienVM> DoanhThuNhanVienAsync(int nam, int thang)
    {
        var tu = new DateTime(nam, thang, 1);
        var den = tu.AddMonths(1).AddDays(-1);

        var theoNv = await ViewDoanhThuNhanVien().Where(x => x.Ngay >= tu && x.Ngay <= den)
            .GroupBy(x => x.NhanVienId)
            .Select(g => new { NhanVienId = g.Key, SoDon = g.Sum(x => x.SoDon), DoanhThu = g.Sum(x => x.DoanhThu) })
            .ToListAsync();

        var cuaHangNgay = await ViewDoanhThu().Where(x => x.Ngay >= tu && x.Ngay <= den).ToListAsync();
        var kpi = await _kpi.LayThangAsync(nam, thang);

        // Gồm cả nhân viên có KPI nhưng chưa có doanh thu
        var ids = theoNv.Select(x => x.NhanVienId).Union(kpi.Keys.Where(k => k != "")).Distinct().ToList();
        var ten = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, Ten = u.HoTen ?? u.Email }).ToDictionaryAsync(u => u.Id, u => u.Ten ?? u.Id);

        var vm = new DoanhThuNhanVienVM
        {
            Nam = nam, Thang = thang,
            CuaHang = new DoanhThuNhanVienRow
            {
                Ten = "Toàn cửa hàng",
                SoDon = cuaHangNgay.Sum(x => x.SoDon),
                DoanhThu = cuaHangNgay.Sum(x => x.DoanhThu),
                Kpi = kpi.TryGetValue("", out var kc) ? kc : null
            }
        };

        vm.Rows = ids.Select(id =>
        {
            var d = theoNv.FirstOrDefault(x => x.NhanVienId == id);
            return new DoanhThuNhanVienRow
            {
                NhanVienId = id, Ten = ten.GetValueOrDefault(id, "(tài khoản đã xóa)"),
                SoDon = d?.SoDon ?? 0, DoanhThu = d?.DoanhThu ?? 0,
                Kpi = kpi.TryGetValue(id, out var k) ? k : null
            };
        }).OrderByDescending(x => x.DoanhThu).ThenBy(x => x.Ten).ToList();

        // Đơn hoàn thành nhưng chưa gán nhân viên (đơn cũ hoặc xác nhận không qua nhân viên): để tổng khớp với cả cửa hàng
        var chuaGan = vm.CuaHang.DoanhThu - vm.Rows.Sum(x => x.DoanhThu);
        var donChuaGan = vm.CuaHang.SoDon - vm.Rows.Sum(x => x.SoDon);
        if (chuaGan > 0 || donChuaGan > 0)
            vm.Rows.Add(new DoanhThuNhanVienRow { Ten = "Chưa gán nhân viên", SoDon = donChuaGan, DoanhThu = chuaGan });

        return vm;
    }

    public async Task<List<BanChayDto>> BanChayAsync(int top) =>
        await ViewBanChay().OrderBy(x => x.XepHang).ThenBy(x => x.MaSP).Take(top).ToListAsync();

    public async Task<List<TonThapDto>> TonThapAsync() =>
        await ViewTonThap().OrderBy(x => x.SoLuongTon).ThenBy(x => x.MaSP).ToListAsync();

    // ================= XUẤT EXCEL =================
    public byte[] XuatDoanhThu(DoanhThuReportVM r)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Doanh thu");
        ws.Cell(1, 1).Value = $"Báo cáo doanh thu – {r.TenPhamVi} – từ {r.TuNgay:dd/MM/yyyy} đến {r.DenNgay:dd/MM/yyyy} (đơn hoàn thành, theo {(r.Theo == "thang" ? "tháng" : "ngày")})";
        ws.Range(1, 1, 1, 6).Merge().Style.Font.Bold = true;
        ws.Cell(2, 1).Value = r.Theo == "ngay" ? "KPI ngày = KPI tháng chia đều cho số ngày trong tháng." : "KPI tháng = mục tiêu doanh thu cả tháng.";
        ws.Range(2, 1, 2, 6).Merge().Style.Font.Italic = true;

        Dau(ws, 4, "Kỳ", "Số đơn", "Doanh thu (₫)", "KPI (₫)", "% đạt KPI", "Kết quả");
        var dong = 5;
        foreach (var k in r.Rows)
        {
            ViDong(ws, dong, k.Ky, k.SoDon, k.DoanhThu, k.Kpi, k.PhanTramDat, k.KetQua);
            dong++;
        }
        ViDong(ws, dong, "Tổng", r.TongDon, r.TongDoanhThu, r.TongKpi, r.PhanTramChung, r.KetQuaChung);
        ws.Range(dong, 1, dong, 6).Style.Font.Bold = true;

        ws.Columns().AdjustToContents();
        return Luu(wb);
    }

    public byte[] XuatDoanhThuNhanVien(DoanhThuNhanVienVM r)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Theo nhân viên");
        ws.Cell(1, 1).Value = $"Doanh thu theo nhân viên – tháng {r.Thang:00}/{r.Nam} (đơn hoàn thành)";
        ws.Range(1, 1, 1, 6).Merge().Style.Font.Bold = true;

        Dau(ws, 3, "Nhân viên", "Số đơn", "Doanh thu (₫)", "KPI tháng (₫)", "% đạt KPI", "Kết quả");
        var dong = 4;
        foreach (var n in r.Rows)
        {
            ViDong(ws, dong, n.Ten, n.SoDon, n.DoanhThu, n.Kpi, n.PhanTramDat, n.KetQua);
            dong++;
        }
        ViDong(ws, dong, r.CuaHang.Ten, r.CuaHang.SoDon, r.CuaHang.DoanhThu, r.CuaHang.Kpi, r.CuaHang.PhanTramDat, r.CuaHang.KetQua);
        ws.Range(dong, 1, dong, 6).Style.Font.Bold = true;

        ws.Columns().AdjustToContents();
        return Luu(wb);
    }

    public byte[] XuatBanChay(List<BanChayDto> ds)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Bán chạy");
        Dau(ws, 1, "Hạng", "Mã SP", "Tên sản phẩm", "Số lượng bán", "Doanh số (₫)");
        var dong = 2;
        foreach (var s in ds)
        {
            ws.Cell(dong, 1).Value = s.XepHang;
            ws.Cell(dong, 2).Value = s.MaSP;
            ws.Cell(dong, 3).Value = s.TenSP;
            ws.Cell(dong, 4).Value = s.SoLuongBan;
            ws.Cell(dong, 5).Value = s.DoanhSo;
            ws.Cell(dong, 5).Style.NumberFormat.Format = "#,##0";
            dong++;
        }
        ws.Columns().AdjustToContents();
        return Luu(wb);
    }

    public byte[] XuatTonThap(List<TonThapDto> ds)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Tồn thấp");
        Dau(ws, 1, "Mã SP", "Tên sản phẩm", "Danh mục", "Tồn hiện tại", "Mức tối thiểu", "Trạng thái");
        var dong = 2;
        foreach (var s in ds)
        {
            ws.Cell(dong, 1).Value = s.MaSP;
            ws.Cell(dong, 2).Value = s.TenSP;
            ws.Cell(dong, 3).Value = s.TenDanhMuc;
            ws.Cell(dong, 4).Value = s.SoLuongTon;
            ws.Cell(dong, 5).Value = s.MucTonToiThieu;
            ws.Cell(dong, 6).Value = s.NgungBan ? "Đang ẩn" : "Đang bán";
            dong++;
        }
        ws.Columns().AdjustToContents();
        return Luu(wb);
    }

    /// <summary>Một dòng có cột KPI, % đạt và Kết quả (tô xanh khi Đạt, đỏ khi Không đạt).</summary>
    private static void ViDong(IXLWorksheet ws, int dong, string ten, int soDon, decimal doanhThu, decimal? kpi, decimal? phanTram, string ketQua)
    {
        ws.Cell(dong, 1).Value = ten;
        ws.Cell(dong, 2).Value = soDon;
        ws.Cell(dong, 3).Value = doanhThu;
        ws.Cell(dong, 3).Style.NumberFormat.Format = "#,##0";
        if (kpi.HasValue)
        {
            ws.Cell(dong, 4).Value = kpi.Value;
            ws.Cell(dong, 4).Style.NumberFormat.Format = "#,##0";
        }
        if (phanTram.HasValue)
        {
            ws.Cell(dong, 5).Value = phanTram.Value / 100m;
            ws.Cell(dong, 5).Style.NumberFormat.Format = "0.0%";
        }
        ws.Cell(dong, 6).Value = ketQua;
        ws.Cell(dong, 6).Style.Font.FontColor = ketQua switch
        {
            "Đạt" => XLColor.FromHtml("#0A6B50"),
            "Không đạt" => XLColor.FromHtml("#C0392B"),
            _ => XLColor.Gray
        };
    }

    private static void Dau(IXLWorksheet ws, int dong, params string[] tieuDe)
    {
        for (var i = 0; i < tieuDe.Length; i++) ws.Cell(dong, i + 1).Value = tieuDe[i];
        var hang = ws.Range(dong, 1, dong, tieuDe.Length);
        hang.Style.Font.Bold = true;
        hang.Style.Fill.BackgroundColor = XLColor.FromHtml("#E4F0EA");
    }

    private static byte[] Luu(XLWorkbook wb)
    {
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
