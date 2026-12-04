# Báo cáo tiến độ – Tuần 5

| Thông tin | Nội dung |
| :---- | :---- |
| Đề tài | Xây dựng website bán linh kiện điện tử trên nền tảng ASP.NET Core (LinhKien) |
| Sinh viên | Bùi Tấn Tài |
| MSSV | 170125376 |
| Lớp | DK25TTC5 |
| Giảng viên hướng dẫn | TS. Nguyễn Nhứt Lam |
| Thời gian báo cáo | Tuần 5 (30/11/2026 – 06/12/2026) |
| Repository | <https://github.com/taibt120397-student/ASPNET-DK25TTC5-BuiTanTai-LinhKien> |

## 1. Mục tiêu của tuần

Hoàn thiện khu quản trị và các nghiệp vụ vận hành của cửa hàng, cụ thể:

- Đánh giá sản phẩm (chỉ khách đã mua mới được đánh giá).
- Dashboard và báo cáo doanh thu, sản phẩm bán chạy (có xuất Excel); KPI doanh thu theo tháng; doanh số theo từng nhân viên.
- Nhật ký thao tác bằng trigger và màn hình xem nhật ký.
- Quản lý người dùng cho Admin; phân quyền năm vai trò (Admin, Nhân viên kinh doanh, Kiểm kho, Thu mua, Khách hàng).
- Xuất hóa đơn có số liên tục theo từng năm.
- Tồn kho và kế hoạch nhập hàng theo quy trình ba bên (Kiểm kho, Thu mua, Kiểm kho nhận).
- Bổ sung: nhân viên kinh doanh lập báo giá và lên đơn thay khách (03/12 – 06/12).
- Kiểm thử, sửa lỗi; viết Chương 3 (phần cài đặt), Chương 4 và Chương 5.

## 2. Công việc đã thực hiện

| STT | Công việc | Kết quả | Trạng thái |
| :---- | :---- | :---- | :---- |
| 1 | Đánh giá sản phẩm (`DanhGiaService`) | Khách chỉ đánh giá được sản phẩm đã mua trong đơn Hoàn thành, mỗi người một đánh giá cho mỗi sản phẩm (ràng buộc `UNIQUE`); sửa, xóa đánh giá của mình; hiển thị điểm trung bình và danh sách trên trang chi tiết bằng View Component; nhân viên gỡ được đánh giá không phù hợp | Hoàn thành |
| 2 | Dashboard và báo cáo (`QuanTriController`, `BaoCaoController`) | Trang tổng quan có các ô số liệu, biểu đồ doanh thu 30 ngày và sản phẩm bán chạy (Chart.js); báo cáo doanh thu theo ngày hoặc tháng, báo cáo sản phẩm bán chạy; xuất Excel bằng ClosedXML; dựa trên các view `vw_DoanhThuTheoNgay`, `vw_DoanhThuNhanVienTheoNgay`, `vw_SanPhamBanChay`, `vw_SanPhamTonThap` | Hoàn thành |
| 3 | KPI doanh thu (`QuanLyKpiController`) | Bảng `KpiThang`; Admin đặt KPI theo tháng cho toàn cửa hàng và từng nhân viên; báo cáo có cột KPI, phần trăm đạt, kết quả Đạt hoặc Không đạt (xem theo ngày thì KPI tháng chia đều cho số ngày); Excel xuất đủ cột và tô màu | Hoàn thành |
| 4 | Doanh số theo nhân viên | Đơn lưu `NhanVienId` và `NgayXacNhan` của người bấm "Xác nhận đơn"; báo cáo "Theo nhân viên" cho Admin; nhân viên kinh doanh chỉ thấy số liệu của chính mình | Hoàn thành |
| 5 | Nhật ký thao tác (`QuanLyNhatKyController`) | Trigger `trg_NhatKy_SanPham` ghi lại mọi lần đổi giá hoặc tồn kho (giá trị cũ, giá trị mới, người thực hiện) kể cả khi sửa trực tiếp bằng SQL; ứng dụng ghi thêm đổi trạng thái đơn, hóa đơn, tạo hoặc khóa tài khoản, đổi vai trò; màn hình xem có lọc theo hành động, email, ngày | Hoàn thành |
| 6 | Quản lý người dùng và 5 vai trò (`QuanLyNguoiDungController`) | Admin tạo tài khoản, đổi vai trò, khóa hoặc mở khóa, đặt lại mật khẩu; thêm ba vai trò `NhanVienKinhDoanh`, `KiemKho`, `ThuMua` (đổi tên vai trò `NhanVien` cũ, giữ nguyên tài khoản); có ba lớp bảo vệ: không tự đổi vai trò hoặc khóa chính mình, không bỏ được Admin cuối cùng, đổi vai trò thì phiên cũ phải đăng nhập lại | Hoàn thành |
| 7 | Xuất hóa đơn (`HoaDonService`, `QuanLyHoaDonController`) | Khách chọn xuất hóa đơn công ty khi đặt hàng hoặc bổ sung ở trang chi tiết đơn (kiểm tra mã số thuế); nhân viên xuất hóa đơn cho đơn Hoàn thành bằng thủ tục `sp_XuatHoaDon`, số dạng `HD2026000001` liên tục theo từng năm; mẫu hóa đơn để xem và in, danh sách hóa đơn có xuất Excel | Hoàn thành |
| 8 | Tồn kho và kế hoạch nhập hàng (`TonKhoController`, `TonKhoService`) | Trang Tồn kho (tìm, lọc, chỉ tồn thấp, xuất Excel); kế hoạch nhập hàng dạng lịch tháng; quy trình ba bên: Kiểm kho tạo yêu cầu (có gợi ý số lượng) → Thu mua xác nhận, mua, cập nhật số hóa đơn, nhà cung cấp, số lượng → Kiểm kho nhận hàng; thông báo bằng nốt đỏ và popup; các thủ tục `sp_TaoYeuCauNhapHang`, `sp_XacNhanNhapKho` | Hoàn thành |
| 9 | Báo giá và lên đơn thay khách (bổ sung 03/12 – 06/12) | Bảng `BaoGia`, `ChiTietBaoGia`, view `vw_BaoGia`, thủ tục `sp_LuuBaoGia`, `sp_TaoDonNhanVien`; nhân viên lập báo giá có hạn hiệu lực, gửi khách, ghi nhận khách chấp nhận hoặc từ chối, chuyển báo giá thành đơn, in báo giá; lên đơn trực tiếp thay khách (khách chưa có tài khoản thì hệ thống tự tạo); `QuanLyBaoGiaController`, `LenDonController`, script `setup/08_bao_gia_len_don.sql` | Đã cài đặt, đang kiểm thử |
| 10 | Kiểm thử | Kiểm thử thủ công theo 29 kịch bản (bình thường, lỗi, phân quyền, đồng thời), trong đó kịch bản 26 đến 29 thuộc báo giá và lên đơn | *(điền: Hoàn thành / Đang kiểm thử)* |
| 11 | Viết báo cáo | Chương 3 (phần cài đặt), Chương 4, Chương 5; cập nhật theo phần báo giá và lên đơn | *(điền: Hoàn thành / Đang viết)* |

Mã nguồn đã được đẩy lên GitHub với hai commit: "Them danh gia, bao cao, KPI, nhat ky, hoa don, ton kho va ke hoach nhap hang" và "Them bao gia va len don thay khach".

## 3. Các quyết định kỹ thuật chính

| Nội dung | Cách thực hiện | Lý do |
| :---- | :---- | :---- |
| Doanh thu | Chỉ tính đơn Hoàn thành, theo ngày đặt | Bảng `DonHang` chưa có cột ngày hoàn thành; đơn đã hoàn thành không sửa nên con số không đổi về sau |
| Báo cáo bằng view | Doanh thu, bán chạy, tồn thấp, nhập hàng, tồn kho đều đọc từ view | Truy vấn tổng hợp nằm ở cơ sở dữ liệu, ứng dụng chỉ lọc và hiển thị |
| Nhật ký bằng trigger | `trg_NhatKy_SanPham` ghi khi `Gia` hoặc `SoLuongTon` đổi; người thực hiện lấy từ `SESSION_CONTEXT` do `NguoiDungSessionInterceptor` đặt cho mỗi kết nối | Dù sửa bằng ứng dụng hay trực tiếp trong SSMS đều được ghi lại, không thể bỏ sót |
| Khai báo trigger cho EF Core | `ToTable("SanPham", t => t.HasTrigger("trg_NhatKy_SanPham"))` trong `AppDbContext` và snapshot | `SanPham` có cột `RowVersion` nên EF dùng `OUTPUT`; SQL Server cấm `OUTPUT` trên bảng có trigger nếu EF không được báo trước |
| Số hóa đơn liên tục | Bộ đếm `SoHoaDonCounter` theo năm, `sp_XuatHoaDon` khóa bộ đếm, tăng số và ghi hóa đơn trong một transaction; không dùng `SEQUENCE` | `SEQUENCE` bị mất số khi rollback; bộ đếm trong transaction thì lỗi sẽ không mất số, nhiều người bấm cùng lúc không trùng |
| Điều kiện xuất hóa đơn | Chỉ xuất cho đơn Hoàn thành; hóa đơn đã xuất không sửa; giá bán đã gồm thuế GTGT 10%, hóa đơn tách ngược | Đơn hoàn thành không sửa hay hủy nên hóa đơn không bao giờ lệch với đơn; mẫu in ghi rõ là mẫu minh họa, chưa phải hóa đơn điện tử |
| Phân quyền năm vai trò | Trang bán hàng cho Admin và Nhân viên kinh doanh; KPI, mã giảm giá, người dùng, nhật ký chỉ Admin; tồn kho cho Kiểm kho, Thu mua (nhân viên kinh doanh chỉ xem) | Mỗi vai trò chỉ có quyền cần cho việc của mình, tránh một người làm được mọi việc |
| Nhân viên chỉ thấy dữ liệu của mình | Báo cáo, dashboard và báo giá lọc theo mã người dùng đăng nhập; mở báo giá của người khác bằng đường dẫn trực tiếp nhận về "không tìm thấy" | Không lộ doanh số và báo giá của người khác |
| Nhập hàng ba bên | Tồn kho chỉ tăng ở bước Kiểm kho nhận, trong thủ tục `sp_XacNhanNhapKho`; các bước đổi trạng thái đều cập nhật có điều kiện trạng thái cũ | Hai người bấm cùng lúc thì chỉ một lần có hiệu lực, tồn không bị cộng đôi |
| Thông báo bằng hỏi định kỳ | Trình duyệt hỏi máy chủ mỗi 20 giây, popup nhớ bằng `localStorage` theo tài khoản; không dùng SignalR | Đơn giản, đủ dùng cho cửa hàng nhỏ; đổi lại thông báo có thể chậm tối đa 20 giây |
| Báo giá không giữ hàng | Tồn kho chỉ bị trừ khi báo giá được chuyển thành đơn; việc chuyển nằm trong `sp_TaoDonNhanVien`, khóa theo thứ tự cố định báo giá, sản phẩm, dải mã đơn | Báo giá có thể bị từ chối hoặc hết hạn nên không nên giữ hàng; thứ tự khóa cố định để tránh hai giao dịch chờ nhau (deadlock) |
| Số tiền do máy chủ tính | Đơn giá, tiền hàng, tổng tiền được thủ tục tính lại, không tin số từ trình duyệt | Chống sửa giá từ phía người dùng |
| Chart.js đóng gói sẵn | Đặt file trong `wwwroot/lib/chartjs` | Biểu đồ vẫn chạy khi không có Internet, thuận tiện lúc demo |

## 4. Kết quả đạt được và tự kiểm tra

**Đánh giá, báo cáo, nhật ký, người dùng**

- [ ] Khách chưa mua sản phẩm thì không đánh giá được; đơn Hoàn thành rồi thì đánh giá được, gửi lần hai là cập nhật
- [ ] Trang tổng quan hiển thị đúng số liệu và biểu đồ; báo cáo doanh thu đổi được khoảng ngày, theo ngày hoặc tháng
- [ ] Xuất Excel báo cáo mở được; có cột KPI, phần trăm đạt, kết quả
- [ ] Sửa giá hoặc đặt hàng làm đổi tồn thì nhật ký có dòng kèm người thực hiện; sửa trực tiếp trong SSMS thì người thực hiện là "Không xác định"
- [ ] Sau khi tạo trigger, sửa sản phẩm và đặt hàng vẫn chạy bình thường
- [ ] Nhân viên kinh doanh không vào được trang người dùng và KPI; Admin không khóa được chính mình hay Admin cuối cùng

**Hóa đơn**

- [ ] Nhập sai mã số thuế thì báo lỗi và không tạo đơn
- [ ] Đơn chưa hoàn thành thì không xuất được hóa đơn
- [ ] Xuất hai hóa đơn liên tiếp được số `HD2026000001`, `HD2026000002`; xuất lỗi một đơn rồi xuất đơn khác, số vẫn liền nhau
- [ ] Khách xem và in được hóa đơn của mình, đổi đường dẫn sang đơn người khác nhận 404

**Tồn kho và nhập hàng**

- [ ] Kiểm kho tạo yêu cầu thì Thu mua thấy nốt đỏ và popup trong tối đa 20 giây
- [ ] Thu mua xác nhận, từ chối (bắt buộc ghi lý do), cập nhật thông tin mua
- [ ] Kiểm kho nhận hàng thì tồn tăng đúng số thực nhận; nhận thiếu phải có ghi chú; bấm nhận hai lần thì tồn không cộng đôi
- [ ] Lịch kế hoạch nhập hàng hiển thị yêu cầu đúng ngày

**Báo giá và lên đơn thay khách**

- [ ] Nhân viên lập, sửa, gửi báo giá; ghi nhận khách chấp nhận hoặc từ chối
- [ ] Chuyển báo giá thành đơn: tồn bị trừ, báo giá sang "Đã chuyển thành đơn"; báo giá hết hạn hoặc đã chuyển thì không chuyển được
- [ ] Lên đơn trực tiếp: đơn ở trạng thái Đã xác nhận, doanh thu tính cho nhân viên tạo; thiếu tồn thì báo danh sách sản phẩm không đủ hàng
- [ ] Nhân viên chỉ thấy báo giá của chính mình; Admin thấy tất cả

**Hình ảnh minh chứng** (thêm ảnh vào thư mục `docs/` rồi chỉnh tên file cho khớp; dòng nào chưa có ảnh thì xóa dòng đó):

Trang tổng quan quản trị:

<p align="center">
  <img src="../docs/tuan05-tong-quan.png" alt="Trang tong quan quan tri" width="720">
  <br>
  <em>Hình 1. Trang tổng quan quản trị</em>
</p>

Báo cáo doanh thu có KPI:

<p align="center">
  <img src="../docs/tuan05-bao-cao-doanh-thu.png" alt="Bao cao doanh thu va KPI" width="720">
  <br>
  <em>Hình 2. Báo cáo doanh thu theo ngày kèm KPI</em>
</p>

Nhật ký thao tác (do trigger ghi):

<p align="center">
  <img src="../docs/tuan05-nhat-ky.png" alt="Nhat ky thao tac" width="720">
  <br>
  <em>Hình 3. Nhật ký thao tác</em>
</p>

Quản lý người dùng và vai trò:

<p align="center">
  <img src="../docs/tuan05-nguoi-dung.png" alt="Quan ly nguoi dung" width="720">
  <br>
  <em>Hình 4. Quản lý người dùng và vai trò</em>
</p>

Hóa đơn đã xuất:

<p align="center">
  <img src="../docs/tuan05-hoa-don.png" alt="Hoa don" width="720">
  <br>
  <em>Hình 5. Hóa đơn đã xuất</em>
</p>

Tồn kho và lịch kế hoạch nhập hàng:

<p align="center">
  <img src="../docs/tuan05-ton-kho.png" alt="Ton kho" width="720">
  <br>
  <em>Hình 6. Trang Tồn kho</em>
</p>

<p align="center">
  <img src="../docs/tuan05-lich-nhap-hang.png" alt="Lich ke hoach nhap hang" width="720">
  <br>
  <em>Hình 7. Lịch kế hoạch nhập hàng</em>
</p>

Chi tiết yêu cầu nhập hàng (ba bên):

<p align="center">
  <img src="../docs/tuan05-yeu-cau-nhap-hang.png" alt="Chi tiet yeu cau nhap hang" width="720">
  <br>
  <em>Hình 8. Chi tiết yêu cầu nhập hàng</em>
</p>

Danh sách và chi tiết báo giá:

<p align="center">
  <img src="../docs/tuan05-bao-gia.png" alt="Bao gia" width="720">
  <br>
  <em>Hình 9. Báo giá</em>
</p>

Lên đơn thay khách:

<p align="center">
  <img src="../docs/tuan05-len-don.png" alt="Len don thay khach" width="720">
  <br>
  <em>Hình 10. Lên đơn thay khách</em>
</p>

## 5. Khó khăn và cách giải quyết

- **Chạy script SQL nhầm database:** chạy `setup/08_bao_gia_len_don.sql` trong SSMS khi ô chọn database đang là `master` nên báo lỗi `Foreign key ... references invalid table 'dbo.AspNetUsers'`. Script không có lệnh `USE` nên chạy vào database đang chọn. Giải quyết bằng cách thêm bước kiểm tra đầu file (thiếu bảng của dự án thì tự dừng kèm hướng dẫn) và ghi chú trong hướng dẫn cài đặt.
- **Thủ tục `sp_` bị sót trong `master`:** lần chạy nhầm đã tạo `sp_LuuBaoGia` và `sp_TaoDonNhanVien` trong `master`; tên bắt đầu bằng `sp_` nên SQL Server tìm vào `master`, làm lệnh `CREATE OR ALTER` trong database `LinhKien` báo `Invalid object name`. Giải quyết bằng cách xóa hai thủ tục khỏi `master` rồi chạy lại script; script mới tự phát hiện trường hợp này và chỉ báo thành công khi đủ 2 bảng, 1 view, 2 thủ tục.
- **Dung lượng thư mục dự án quá lớn:** thư mục debug (`bin`, `obj`, `.vs`) làm dự án nặng hơn 150 MB trong khi quy định nộp tối đa 50 MB. Các thư mục này sinh ra lại khi build nên xóa trước khi nén, và kiểm tra `.gitignore` đã loại chúng để không đưa lên GitHub.
- *(điền thêm nếu tuần này còn lỗi khác khi build hoặc chạy, ví dụ lỗi biên dịch, lỗi migration)*

## 6. Kế hoạch tuần 6 (07/12 – 13/12)

- Hoàn tất kiểm thử 29 kịch bản (nhất là kịch bản 26 đến 29 của báo giá, lên đơn) và điền kết quả thực tế; sửa lỗi nếu có.
- Chụp bổ sung ảnh màn hình tuần 5 và Đợt 3, chụp lại ảnh SSMS cho khớp 18 bảng, 7 view, 7 thủ tục.
- Cập nhật báo cáo theo phần báo giá và lên đơn, rút gọn, soát mục lục, danh mục hình và bảng; xuất PDF.
- Làm slide và quay video demo.
- Dọn dự án (xóa `bin`, `obj`, `.vs`), nén dưới 50 MB và nộp ngày 13/12/2026.

## 7. Nhận xét của giảng viên
