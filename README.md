# LinhKien – Website bán linh kiện điện tử
 
> Đồ án tốt nghiệp: **Xây dựng website bán linh kiện điện tử trên nền tảng ASP.NET Core**
 
| Sinh viên | Bùi Tấn Tài |
| :---- | :---- |
| MSSV | 170125376 |
| Lớp | DK25TTC5 |
| Giảng viên hướng dẫn | TS. Nguyễn Nhứt Lam |
| Hạn hoàn thành | 13/12/2026 |
| Email liên hệ | [taibt120397@tvu-onschool.edu.vn](mailto:taibt120397@tvu-onschool.edu.vn) |
| Điện thoại | 0395917248 |
| Link demo (nếu có) | \[https\://...\] |
 
## 1. Giới thiệu
 
Website giúp khách hàng tìm kiếm, lọc và đặt mua linh kiện điện tử (vi điều khiển, cảm biến, module, IC...) kèm thông số kỹ thuật và datasheet.
 
Phía cửa hàng, hệ thống hỗ trợ quản lý sản phẩm, đơn hàng, hóa đơn, tồn kho và kế hoạch nhập hàng; nhân viên kinh doanh lập báo giá và lên đơn thay khách; có báo cáo doanh thu kèm KPI, phân quyền theo 5 vai trò và nhật ký thao tác.
 
## 2. Chức năng
 
Hệ thống có 5 vai trò:
 
| Vai trò | Quyền chính |
| :---- | :---- |
| Quản trị viên (`Admin`) | Toàn bộ chức năng; riêng Admin có KPI, mã giảm giá, người dùng và phân quyền, nhật ký, báo cáo theo nhân viên |
| Nhân viên kinh doanh (`NhanVienKinhDoanh`) | Sản phẩm, danh mục, thương hiệu, đơn hàng, hóa đơn, báo cáo (số liệu của chính mình), báo giá và lên đơn thay khách, xem tồn kho |
| Kiểm kho (`KiemKho`) | Xem tồn kho, tạo yêu cầu nhập hàng, xác nhận nhập kho |
| Thu mua (`ThuMua`) | Xử lý yêu cầu nhập hàng (xác nhận, từ chối, cập nhật thông tin mua) |
| Khách hàng (`KhachHang`) | Mua hàng và quản lý tài khoản cá nhân |
 
**Khách hàng**
 
- [x] Đăng ký, đăng nhập, quản lý hồ sơ và sổ địa chỉ
- [x] Xem, tìm kiếm (có gợi ý khi gõ), lọc, sắp xếp sản phẩm
- [x] Xem chi tiết sản phẩm (thông số, datasheet, đánh giá)
- [x] Giỏ hàng, đặt hàng (COD hoặc chuyển khoản), áp mã giảm giá, yêu cầu xuất hóa đơn công ty
- [x] Theo dõi và hủy đơn hàng, đánh giá sản phẩm đã mua
 
**Quản trị (Admin, Nhân viên kinh doanh)**
 
- [x] Quản lý danh mục (nhiều cấp), thương hiệu, sản phẩm (thông số kỹ thuật, upload ảnh)
- [x] Xử lý đơn hàng theo trạng thái, ghi nhận nhân viên xác nhận từng đơn
- [x] Xuất hóa đơn có số liên tục, không mất số
- [x] Tổng quan, báo cáo doanh thu, sản phẩm bán chạy, xuất Excel
- [ ] Báo giá và lên đơn thay khách (đã viết xong, đang kiểm thử)
 
**Chỉ Admin**
 
- [x] Quản lý mã giảm giá, tài khoản và phân quyền
- [x] KPI doanh thu theo tháng (toàn cửa hàng và từng nhân viên), báo cáo theo nhân viên
- [x] Nhật ký thao tác (kể cả đổi giá và tồn kho, do trigger ghi)
 
**Kho và thu mua (Kiểm kho, Thu mua, Admin)**
 
- [x] Tồn kho (tìm, lọc, xuất Excel), kế hoạch nhập hàng dạng lịch tháng
- [x] Yêu cầu nhập hàng: Kiểm kho tạo → Thu mua xác nhận và cập nhật thông tin mua → Kiểm kho xác nhận nhận hàng (tồn kho tăng)
- [x] Thông báo bằng nốt đỏ và popup cho bên cần xử lý
 
> Đánh dấu `[x]` khi hoàn thành từng chức năng.
 
**Các trang chính**
 
| Đường dẫn | Nội dung | Ai dùng |
| :---- | :---- | :---- |
| `/`, `/san-pham`, `/gio-hang`, `/dat-hang`, `/tai-khoan` | Trang chủ, danh sách và chi tiết sản phẩm, giỏ hàng, đặt hàng, tài khoản | Khách hàng |
| `/quan-tri` | Tổng quan | Admin, Nhân viên kinh doanh |
| `/quan-tri/san-pham`, `/quan-tri/danh-muc`, `/quan-tri/thuong-hieu` | Quản lý sản phẩm, danh mục, thương hiệu | Admin, Nhân viên kinh doanh |
| `/quan-tri/don-hang`, `/quan-tri/hoa-don`, `/quan-tri/bao-cao` | Đơn hàng, hóa đơn, báo cáo | Admin, Nhân viên kinh doanh |
| `/quan-tri/bao-gia`, `/quan-tri/len-don` | Báo giá, lên đơn thay khách | Admin, Nhân viên kinh doanh |
| `/ton-kho` | Tồn kho, kế hoạch nhập hàng, yêu cầu nhập hàng | Admin, Nhân viên kinh doanh (chỉ xem), Kiểm kho, Thu mua |
| `/quan-tri/ma-giam-gia`, `/quan-tri/kpi`, `/quan-tri/nguoi-dung`, `/quan-tri/nhat-ky` | Mã giảm giá, KPI, người dùng, nhật ký | Admin |
 
## 3. Công nghệ sử dụng
 
- ASP.NET Core MVC (.NET 10), Entity Framework Core 10 (Code First)
- SQL Server (stored procedure, view, trigger, transaction; khóa `UPDLOCK` để không bán quá tồn)
- ASP.NET Core Identity (phân quyền theo vai trò)
- Razor View, Bootstrap, jQuery, Chart.js (đã đóng gói sẵn trong `wwwroot/lib`, chạy được khi không có Internet)
- ClosedXML (xuất Excel), X.PagedList (phân trang)
 
## 4. Hướng dẫn cài đặt và chạy dự án
 
Phần này hướng dẫn từng bước để chạy được dự án trên một máy Windows chưa cài gì. Làm lần lượt từ 4.1 đến 4.6; nếu gặp lỗi, xem mục 4.7.
 
### 4.1. Yêu cầu môi trường
 
| Phần mềm | Phiên bản | Ghi chú |
| :---- | :---- | :---- |
| .NET SDK | 10.x | Tải tại <https://dotnet.microsoft.com/download>. Chọn **SDK** (không phải Runtime). |
| SQL Server | Express, Developer hoặc **LocalDB** | LocalDB có sẵn khi cài Visual Studio kèm workload ASP.NET. Hoặc cài SQL Server Express. |
| Công cụ EF Core (`dotnet-ef`) | Bản mới nhất | Cài ở bước 4.4. |
| Git | Bất kỳ | Chỉ cần nếu lấy mã nguồn bằng `git clone`. |
| SQL Server Management Studio (SSMS) | Bất kỳ | Tùy chọn, dùng để xem CSDL hoặc chạy file `.sql`. |
| Visual Studio | Bản hỗ trợ .NET 10 | Tùy chọn. Có thể chỉ dùng dòng lệnh. |
 
Kiểm tra đã cài đúng bằng cách mở **PowerShell** hoặc **Command Prompt** và gõ:
 
```sh
dotnet --version        # phải bắt đầu bằng 10.
sqllocaldb info         # nếu dùng LocalDB, phải thấy MSSQLLocalDB trong danh sách
```
 
Máy cần có kết nối Internet ở lần chạy đầu tiên để tải các gói NuGet (ClosedXML, X.PagedList...).
 
### 4.2. Lấy mã nguồn
 
**Cách A. Từ file nén (.zip) đã nộp**
 
1. Giải nén file `.zip` vào một thư mục, ví dụ `D:\LinhKien`. Tránh đường dẫn có dấu tiếng Việt hoặc quá dài.
2. Thư mục dự án nằm ở `src\LinhKien` (chứa file `LinhKien.csproj`). Thư mục `bin`, `obj` và `.vs` đã được xóa, sẽ tự được tạo lại khi chạy.
 
**Cách B. Từ GitHub**
 
```sh
git clone https://github.com/taibt120397-student/ASPNET-DK25TTC5-BuiTanTai-LinhKien.git
cd ASPNET-DK25TTC5-BuiTanTai-LinhKien/src/LinhKien
```
 
Từ các bước sau, mọi lệnh `dotnet` đều chạy **trong thư mục `src/LinhKien`** (thư mục có file `LinhKien.csproj`).
 
### 4.3. Cấu hình chuỗi kết nối
 
Mở file `src/LinhKien/appsettings.json`, sửa mục `ConnectionStrings:Default` cho khớp với SQL Server trên máy. Tên CSDL (`LinhKien` trong ví dụ) có thể đặt tùy ý, sẽ được tạo tự động ở bước 4.4. **Hãy nhớ tên này**: nếu chạy file `.sql` bằng SSMS thì phải chọn đúng CSDL này.
 
**LocalDB** (đi kèm Visual Studio, là giá trị mặc định trong repository):
 
```json
"ConnectionStrings": {
  "Default": "Server=(localdb)\\MSSQLLocalDB;Database=LinhKien;Trusted_Connection=True;TrustServerCertificate=True"
}
```
 
**SQL Server Express** (đăng nhập bằng tài khoản Windows):
 
```json
"ConnectionStrings": {
  "Default": "Server=.\\SQLEXPRESS;Database=LinhKien;Trusted_Connection=True;TrustServerCertificate=True"
}
```
 
**SQL Server đăng nhập bằng tài khoản SQL** (ví dụ `sa`):
 
```json
"ConnectionStrings": {
  "Default": "Server=localhost;Database=LinhKien;User Id=sa;Password=<mật_khẩu_của_bạn>;TrustServerCertificate=True"
}
```
 
> Trong JSON, dấu `\` phải viết hai lần (`\\`). Không đưa mật khẩu thật lên GitHub.
 
Mục `CuaHang` trong cùng file là cấu hình của cửa hàng: phí vận chuyển (30.000 đ), ngưỡng miễn phí vận chuyển (đơn từ 500.000 đ), thông tin tài khoản ngân hàng hiện ra khi khách chọn chuyển khoản. Sửa cho đúng thông tin thật nếu cần.
 
### 4.4. Tạo cơ sở dữ liệu
 
**Cách chính: dùng EF Core Migration.** Đây là cách duy nhất tạo ra CSDL, các bảng nền và dữ liệu cấu trúc; ứng dụng **không tự chạy migration** khi khởi động nên bước này phải làm trước khi chạy website.
 
```sh
# Chỉ cần cài một lần trên máy
dotnet tool install --global dotnet-ef
 
# Tạo CSDL, các bảng, view, stored procedure, trigger
dotnet ef database update
```
 
Kết thúc thành công sẽ có dòng `Done.` Lệnh này áp dụng lần lượt 4 migration:
 
| Migration | Nội dung |
| :---- | :---- |
| `20261104120110_Init` | CSDL, các bảng nghiệp vụ và các bảng Identity |
| `20261123100000_ThemStoredProcedureDonHang` | `sp_DatHang`, `sp_HuyDonHang` |
| `20261130100000_ThemBaoCaoNhatKyHoaDon` | View báo cáo, trigger nhật ký sản phẩm, hóa đơn, KPI, yêu cầu nhập hàng, cột `NhanVienId` và `NgayXacNhan` của đơn hàng |
| `20261205100000_ThemBaoGiaLenDon` | Bảng báo giá, `sp_LuuBaoGia`, `sp_TaoDonNhanVien` |
 
**Script SQL trong thư mục `setup/` (tùy chọn)**
 
Các file `setup/*.sql` (`sp_DatHang`, `sp_HuyDonHang`, `03` đến `08`) chứa cùng nội dung với các migration ở trên, dùng để cài lại hoặc cập nhật từng đối tượng (view, thủ tục, trigger) khi bạn muốn xem hay sửa bằng SSMS. Chúng **không tạo CSDL và không tạo các bảng nền** (`SanPham`, `DonHang`, `AspNetUsers`...), nên chỉ chạy được sau khi đã làm xong lệnh `dotnet ef database update`. Mỗi file chạy lại nhiều lần được và nên chạy theo thứ tự số.
 
1. Mở SSMS, kết nối tới SQL Server (ví dụ `(localdb)\MSSQLLocalDB` hoặc `.\SQLEXPRESS`).
2. Chọn **File → Open → File...**, mở file `.sql` cần chạy.
3. **Chọn đúng CSDL của dự án ở ô dropdown phía trên cửa sổ query** (ví dụ `LinhKien`, đúng tên ở `Database=` trong chuỗi kết nối). Script không có lệnh `USE`, nên nếu để mặc định là `master` thì nó chạy nhầm chỗ.
4. Nhấn **Execute** (phím `F5`). Script `08_bao_gia_len_don.sql` có bước kiểm tra: nếu chọn nhầm CSDL, nó dừng và in dòng `DỪNG: database đang chọn (...) chưa có đủ bảng của dự án`.
 
Kiểm tra nhanh đã chọn đúng CSDL: `SELECT DB_NAME(), OBJECT_ID(N'dbo.AspNetUsers');` phải ra tên CSDL của dự án và một con số khác `NULL`.
 
**Dữ liệu mẫu** được nạp tự động khi website chạy lần đầu (`SeedData`, `CatalogSeeder`, `OrderSeeder` trong `Program.cs`, chỉ nạp khi bảng còn trống): 5 vai trò, tài khoản Admin, 21 danh mục (6 cấp cha, 15 cấp con), 14 thương hiệu, 47 sản phẩm kèm thông số kỹ thuật, 4 mã giảm giá để thử. Ảnh sản phẩm để trống, upload qua trang quản trị.
 
### 4.5. Chạy ứng dụng
 
**Dùng dòng lệnh**
 
```sh
dotnet restore    # tải các gói NuGet (lần đầu)
dotnet run
```
 
Khi chạy thành công, terminal in ra các dòng dạng `Now listening on: https://localhost:xxxx`. Mở địa chỉ đó trong trình duyệt. Số cổng (port) cụ thể nằm trong `Properties/launchSettings.json`.
 
Nếu trình duyệt cảnh báo chứng chỉ HTTPS, chạy một lần lệnh sau rồi mở lại trình duyệt:
 
```sh
dotnet dev-certs https --trust
```
 
Muốn tự động nạp lại khi sửa code, dùng `dotnet watch run`. Nhấn `Ctrl + C` trong terminal để dừng ứng dụng.
 
**Dùng Visual Studio**
 
1. Mở file `src/LinhKien/LinhKien.csproj` (hoặc file `.sln` nếu có).
2. Mở **Tools → NuGet Package Manager → Package Manager Console**, gõ `Update-Database` (tương đương `dotnet ef database update`).
3. Nhấn `F5` (chạy có debug) hoặc `Ctrl + F5` (chạy không debug).
 
### 4.6. Đăng nhập thử và kiểm tra nhanh
 
**Tài khoản demo** (chỉ dùng để thử nghiệm, đổi mật khẩu nếu đưa lên môi trường thật)
 
| Vai trò | Email | Mật khẩu |
| :---- | :---- | :---- |
| Admin | admin@shop.local | `Admin@123` |
 
Hệ thống chỉ tạo sẵn tài khoản Admin. Muốn thử các vai trò khác: đăng ký tài khoản mới ở trang **Đăng ký**, đăng nhập bằng Admin, vào **Quản trị → Người dùng** để gán vai trò (Nhân viên kinh doanh, Kiểm kho, Thu mua), rồi đăng xuất và đăng nhập lại bằng tài khoản đó để menu mới hiện ra.
 
**Mã giảm giá mẫu:** `GIAM10` (giảm 10%, đơn từ 200.000 đ), `GIAM50K` (giảm 50.000 đ, đơn từ 300.000 đ), `HETHAN` (mã đã hết hạn) và `DAKHOA` (mã bị khóa); hai mã cuối dùng để thử thông báo lỗi.
 
Sau khi chạy, kiểm tra nhanh:
 
1. Trang chủ hiển thị được danh sách sản phẩm.
2. Đăng nhập bằng tài khoản Admin, vào được khu vực quản trị (tổng quan, sản phẩm, đơn hàng, báo cáo).
3. Đăng ký một tài khoản khách hàng mới, thêm sản phẩm vào giỏ và đặt thử một đơn hàng.
4. Trong Quản trị, xác nhận đơn vừa đặt, rồi xem đơn đó ở **Báo cáo**.
5. Vào **Quản trị → Báo giá**, lập thử một báo giá và chuyển thành đơn.
 
### 4.7. Các lỗi thường gặp
 
| Lỗi | Nguyên nhân và cách xử lý |
| :---- | :---- |
| `dotnet` không được nhận diện hoặc sai phiên bản | Chưa cài .NET 10 SDK. Cài xong, đóng và mở lại terminal, kiểm tra bằng `dotnet --list-sdks`. |
| `Could not execute because the specified command or file was not found` khi gõ `dotnet ef` | Chưa cài công cụ EF. Chạy `dotnet tool install --global dotnet-ef`, rồi mở lại terminal. |
| `A network-related or instance-specific error` hoặc `Cannot open database` | SQL Server chưa chạy hoặc sai `Server=` trong chuỗi kết nối. Mở `services.msc`, bật dịch vụ **SQL Server (SQLEXPRESS)**; với LocalDB chạy `sqllocaldb start MSSQLLocalDB`. |
| `The certificate chain was issued by an authority that is not trusted` | Thêm `TrustServerCertificate=True` vào chuỗi kết nối. |
| `Login failed for user` | Sai tên đăng nhập hoặc mật khẩu SQL, hoặc SQL Server chưa bật chế độ SQL authentication. Thử dùng Windows Authentication (`Trusted_Connection=True`). |
| Cổng đã được sử dụng (address already in use) | Đổi cổng bằng `dotnet run --urls "https://localhost:5002"` hoặc sửa trong `Properties/launchSettings.json`. |
| Lỗi migration (bảng đã tồn tại, CSDL lệch phiên bản) | Xóa CSDL rồi tạo lại: `dotnet ef database drop --force` sau đó `dotnet ef database update`. |
| `Invalid object name 'dbo.SanPham'` (hoặc tên bảng khác) khi chạy website | Chưa tạo bảng. Chạy `dotnet ef database update` rồi chạy lại website. |
| `Foreign key ... references invalid table 'dbo.AspNetUsers'` hoặc `Invalid object name` khi chạy file `.sql` trong SSMS | Đang chọn nhầm CSDL (thường là `master`) hoặc chưa chạy migration. Chọn đúng CSDL ở ô dropdown, hoặc chạy `dotnet ef database update` trước (xem 4.4). Nếu script đã chạy nhầm vào `master`, xóa hai thủ tục tạo nhầm: `DROP PROCEDURE IF EXISTS dbo.sp_TaoDonNhanVien; DROP PROCEDURE IF EXISTS dbo.sp_LuuBaoGia;` trong CSDL đó. |
| Không thấy menu Tồn kho, Báo giá hoặc các nút xử lý | Tài khoản chưa có vai trò phù hợp, hoặc vừa đổi vai trò mà chưa đăng xuất. Gán vai trò ở Quản trị → Người dùng, rồi đăng xuất và đăng nhập lại. |
| Lỗi khôi phục gói NuGet khi build | Kiểm tra kết nối Internet, chạy lại `dotnet restore`. |
 
## 5. Cấu trúc thư mục của repository
 
```
.
├── README.md             # tập tin này
├── src/                  # mã nguồn
│   └── LinhKien/         # project ASP.NET Core MVC
│       ├── Controllers/  # điều khiển (khách hàng và quản trị)
│       ├── Services/     # xử lý nghiệp vụ (đặt hàng, báo cáo, hóa đơn, tồn kho, báo giá...)
│       ├── Models/       # thực thể và hằng số (vai trò, trạng thái)
│       ├── Data/         # DbContext, dữ liệu mẫu (seeder)
│       ├── Migrations/   # migration EF Core, gồm cả SQL của thủ tục, view, trigger
│       ├── Views/        # giao diện Razor
│       └── wwwroot/      # CSS, JavaScript, ảnh upload
├── setup/                # script SQL (sp_DatHang, sp_HuyDonHang, 03 đến 08), dữ liệu mẫu, hướng dẫn cài đặt
├── progress-report/      # báo cáo tiến độ hàng tuần (tuan-01.md, tuan-02.md, ...)
├── docs/                 # hình ảnh dùng trong README (ERD, ảnh chụp màn hình)
├── thesis/               # tài liệu văn bản của đồ án
│   ├── doc/              # báo cáo dạng .docx
│   ├── pdf/              # báo cáo dạng .pdf
│   ├── abs/              # slide báo cáo, video demo
│   └── refs/             # tài liệu tham khảo
├── docker/               # (nếu có) Dockerfile, docker-compose
└── soft/                 # (nếu có) phần mềm liên quan
```
 
## 6. Cơ sở dữ liệu
 
| Loại | Đối tượng |
| :---- | :---- |
| Bảng nghiệp vụ (tạo bởi EF Core) | `DanhMuc`, `ThuongHieu`, `SanPham`, `ThongSoKyThuat`, `GioHang`, `ChiTietGioHang`, `DiaChiGiaoHang`, `MaGiamGia`, `DonHang`, `ChiTietDonHang`, `DanhGia`, `NhatKyThaoTac` |
| Bảng Identity | `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens` |
| Bảng tạo bằng SQL (migration) | `HoaDon`, `SoHoaDonCounter` (bộ đếm số hóa đơn theo năm), `KpiThang`, `YeuCauNhapHang`, `BaoGia`, `ChiTietBaoGia` |
| View | `vw_DoanhThuTheoNgay`, `vw_DoanhThuNhanVienTheoNgay`, `vw_SanPhamBanChay`, `vw_SanPhamTonThap`, `vw_TonKho`, `vw_YeuCauNhapHang`, `vw_BaoGia` |
| Stored procedure | `sp_DatHang`, `sp_HuyDonHang`, `sp_XuatHoaDon`, `sp_TaoYeuCauNhapHang`, `sp_XacNhanNhapKho`, `sp_LuuBaoGia`, `sp_TaoDonNhanVien` |
| Trigger | `trg_NhatKy_SanPham` (ghi nhật ký khi đổi giá hoặc tồn kho của sản phẩm) |
 
Các thao tác nhiều bước (đặt hàng, hủy đơn, xuất hóa đơn, nhập kho, lập báo giá, lên đơn) đều chạy trong **một transaction**; những chỗ tranh chấp (tồn kho, mã đơn, số hóa đơn) được khóa bằng `UPDLOCK` nên hai người thao tác cùng lúc không làm sai số liệu. Sơ đồ ERD đầy đủ nằm trong báo cáo đồ án.
 
<p align="center">
  <img src="docs/erd.png" alt="Sơ đồ ERD các bảng chính của hệ thống LinhKien" width="720">
  <br>
  <em>Hình 1. Sơ đồ ERD rút gọn (các bảng chính quanh SanPham)</em>
</p>
 
## 7. Ảnh chụp màn hình
 
**Tuần 1 – Khởi tạo project**
 
| | |
| :---: | :---: |
| <img src="docs/tuan01-login-admin.png" width="420"><br><em>Đăng nhập bằng tài khoản Admin</em> | <img src="docs/tuan01-ssms-tables.png" width="420"><br><em>Các bảng trong SQL Server (SSMS)</em> |
 
**Tuần 2 – Quản lý danh mục, sản phẩm, phân quyền**
 
| | |
| :---: | :---: |
| <img src="docs/tuan02-danh-muc.png" width="420"><br><em>Quản lý danh mục nhiều cấp</em> | <img src="docs/tuan02-san-pham.png" width="420"><br><em>Danh sách sản phẩm (trang quản trị)</em> |
| <img src="docs/tuan02-form-san-pham.png" width="420"><br><em>Form thêm, sửa sản phẩm và thông số kỹ thuật</em> | <img src="docs/tuan02-vai-tro.png" width="420"><br><em>Tài khoản và vai trò trong CSDL</em> |
 
**Tuần 3 – Tìm kiếm, lọc, chi tiết sản phẩm, giỏ hàng**
 
| | |
| :---: | :---: |
| <img src="docs/tuan03-trang-chu.png" width="420"><br><em>Trang chủ</em> | <img src="docs/tuan03-goi-y.png" width="420"><br><em>Gợi ý tìm kiếm khi gõ</em> |
| <img src="docs/tuan03-danh-sach-loc.png" width="420"><br><em>Danh sách sản phẩm và bộ lọc</em> | <img src="docs/tuan03-the-san-pham-led.png" width="420"><br><em>Thẻ sản phẩm có đèn LED báo tồn kho</em> |
| <img src="docs/tuan03-chi-tiet.png" width="420"><br><em>Chi tiết sản phẩm</em> | <img src="docs/tuan03-gio-hang.png" width="420"><br><em>Giỏ hàng</em> |
 
**Tuần 4 – Đặt hàng, mã giảm giá, quản lý đơn**
 
| | |
| :---: | :---: |
| <img src="docs/tuan04-dat-hang.png" width="420"><br><em>Trang đặt hàng</em> | <img src="docs/tuan04-ma-giam-gia.png" width="420"><br><em>Quản lý mã giảm giá</em> |
| <img src="docs/tuan04-quan-ly-don.png" width="420"><br><em>Quản lý đơn hàng</em> | <img src="docs/tuan04-chi-tiet-don.png" width="420"><br><em>Chi tiết đơn hàng</em> |
| <img src="docs/tuan04-phieu-giao-hang.png" width="420"><br><em>Phiếu giao hàng</em> | <img src="docs/tuan04-stored-procedure.png" width="420"><br><em>Stored procedure trong SSMS</em> |
 
<!-- Bổ sung sau: ảnh tuần 5 (tổng quan, báo cáo, nhật ký, hóa đơn, tồn kho và lịch nhập hàng) và ảnh báo giá, lên đơn. Lưu vào docs/ rồi thêm vào mục này. -->
 
## 8. Tiến độ thực hiện
 
| Tuần | Thời gian | Nội dung | Trạng thái |
| :---- | :---- | :---- | :---- |
| 1 | 02/11 – 08/11 | Đề cương, use case, ERD, khởi tạo project, Identity, migration | Đã hoàn thành |
| 2 | 09/11 – 15/11 | Danh mục, sản phẩm, upload ảnh, phân quyền | Đã hoàn thành |
| 3 | 16/11 – 22/11 | Tìm kiếm, lọc, chi tiết sản phẩm, giỏ hàng | Đã hoàn thành |
| 4 | 23/11 – 29/11 | Đặt hàng, thanh toán, mã giảm giá, quản lý đơn | Đã hoàn thành |
| 5 | 30/11 – 06/12 | Đánh giá, báo cáo và KPI, nhật ký, hóa đơn, phân quyền 5 vai trò, tồn kho và kế hoạch nhập hàng, kiểm thử | Đã hoàn thành |
| 5 (bổ sung) | 03/12 – 06/12 | Nhân viên kinh doanh lập báo giá và lên đơn thay khách | Đang kiểm thử |
| 6 | 07/12 – 13/12 | Hoàn thiện báo cáo, slide, demo | ☐ |
 
Báo cáo từng tuần xem trong thư mục [`progress-report`](./progress-report).
 
## 9. Tài liệu tham khảo
 
- Tài liệu ASP.NET Core và Entity Framework Core của Microsoft
- Tài liệu SQL Server của Microsoft
 
