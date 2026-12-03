# Hệ thống Quản lý Công trình (`QuanLyCongTrinh_LTCSDL`)

Đồ án môn học **Lập trình Cơ sở dữ liệu (LTCSDL)** xây dựng **Hệ thống Quản lý Công trình** theo kiến trúc 3 lớp tách biệt kết hợp RESTful API, giao diện Web App ASP.NET Core MVC và Cơ sở dữ liệu quan hệ **PostgreSQL**.

Hệ thống hỗ trợ đầy đủ vòng đời quản lý doanh nghiệp xây dựng: **Phân quyền 3 không gian làm việc (`Admin` · `Manager` · `User`)**, quản lý **Phòng ban & Hồ sơ nhân sự chi tiết**, **Khởi tạo & Điều phối dự án**, **Gửi Email tự động qua SMTP**, **Trang Poster dự án cuộn dọc 5 khối**, **Nhật ký thi công (Trigger tự động hoàn thành 100%)**, **Phiếu yêu cầu & phê duyệt vật tư**, cùng **Nhật ký truy vết hệ thống (Audit Log)**.

---

## 1. Tài khoản mẫu để đăng nhập & kiểm thử theo từng Role

Sau khi chạy script `QLCongTrinh.sql` trên PostgreSQL, bạn có thể đăng nhập ngay trên giao diện Web (`http://localhost:5104/Account/Login`) hoặc kiểm thử trên Swagger UI (`http://localhost:5000/swagger`) với bộ tài khoản tương ứng cho đủ **5 vai trò**:

| Vai trò (Role) | Tên đăng nhập | Mật khẩu | Màn hình sau đăng nhập | Phạm vi quyền & Chức năng dùng để test |
| :--- | :--- | :--- | :--- | :--- |
| **Admin** (`MaVaiTro = 1`) | `admin` | `123456` | `/Admin` | Quản trị toàn hệ thống: tạo/cấp/thu hồi quyền `Manager`, khóa/mở tài khoản, xem **Nhật ký hệ thống (Audit Log)** và **Lịch sử gửi Email SMTP**. Không thể tự khóa tài khoản gốc. |
| **Manager** (`MaVaiTro = 4`) | `manager_hr` | `Manager@123` | `/NhanSu` | Trưởng phòng Nhân sự / Điều hành: quản lý **Phòng ban**, tạo/sửa **Hồ sơ nhân sự & cấp tài khoản** (băm PBKDF2 + gửi Email Mẫu 1), thu hồi/kích hoạt lại tài khoản, **Khởi tạo dự án**, **Phân công hàng loạt** (gửi Email Mẫu 2 độc lập) & **Thu hồi quyền dự án tức thời**. |
| **PhongThiCong** (`MaVaiTro = 2`) | `chihuy01` | `123456` | `/DuAnCuaToi` | Chỉ huy trưởng / Kỹ sư thi công: xem Poster dự án `CT01` đang tham gia, quản lý hồ sơ công trình, ghi/sửa **Nhật ký thi công** (nhập `100%` kích hoạt Trigger tự chuyển `Hoàn thành`), lập & xóa **Phiếu yêu cầu vật tư** chờ duyệt. |
| **PhongThiCong** (`MaVaiTro = 2`) | `kysu01` | `123456` | `/DuAnCuaToi` | Kỹ sư hiện trường đang tham gia `CT01` & `CT02` (có thể khóa/thu hồi thử bằng `Admin`/`Manager` để test chặn đăng nhập `HTTP 401` và chặn phân công `HTTP 400`). |
| **PhongVatTu** (`MaVaiTro = 3`) | `vattu01` | `123456` | `/DuAnCuaToi` | Chuyên viên Phòng Vật tư: vào `/VatTu` xem danh sách & chi tiết phiếu vật tư, thực hiện **Duyệt phiếu** hoặc **Từ chối phiếu** (`Chờ duyệt` → `Đã duyệt` / `Từ chối`). Không được tự lập/xóa phiếu hay ghi Nhật ký thi công. |
| **User** (`MaVaiTro = 5`) | `ks_minh` | `User@123` | `/DuAnCuaToi` | Nhân viên / Kỹ sư mới (mật khẩu mã hóa `PBKDF2-SHA256`): mặc định chưa có dự án (hiển thị **Empty State**). Dùng `manager_hr` phân công `ks_minh` vào một dự án để test **Poster 5 khối**, ghi Nhật ký/Vật tư, chặn truy cập dự án không được gán và test **Thu hồi quyền tức thời**. |

> **Lưu ý bảo mật mật khẩu:** Các tài khoản tạo mới qua hệ thống (`manager_hr`, `ks_minh`, và mọi tài khoản tạo từ Web/API) đều được băm bằng **`PBKDF2-SHA256` (100.000 vòng lặp, salt 16 byte ngẫu nhiên)**. Hệ thống đồng thời giữ tương thích ngược với mật khẩu mẫu `'123456'` của 4 tài khoản nền ban đầu.

---

## 2. Kiến trúc hệ thống & Luồng dữ liệu (Dataflow)

Solution `ASP.NET/QuanLyCongTrinh/QuanLyCongTrinh.sln` được tổ chức thành **5 project** tách biệt rõ trách nhiệm:

```text
[Trình duyệt]
   │  HTML Form / Cookie Session
   ▼
QLCT.Web   (ASP.NET Core 8 MVC — Giao diện 3 không gian Admin / Manager / User Poster)
   │  HTTP JSON (ApiService)
   ▼
QLCT.API   (ASP.NET Core 8 Web API — 7 Controllers, 34 paths, 46 operations + EmailService SMTP)
   │  QLCT.DTO (Data Transfer Objects)
   ▼
QLCT.BUS   (Xử lý nghiệp vụ, validate, phân quyền dữ liệu, ghi Audit Log)
   │
   ▼
QLCT.DAO   (EF Core 8 Database-First, Npgsql 8, Transaction đa bảng, PasswordSecurity PBKDF2)
   │
   ▼
PostgreSQL (11 bảng, 4 Index, CHECK/UNIQUE/FK, Trigger trg_nhat_ky_hoan_thanh, Function fn_thong_ke_cong_trinh)
```

### Cấu trúc thư mục chính
```text
.
├── ASP.NET/QuanLyCongTrinh/
│   ├── QuanLyCongTrinh.sln
│   ├── QLCT.DTO/              # Các lớp DTO trao đổi dữ liệu giữa Web - API - BUS - DAO
│   ├── QLCT.DAO/              # EF Core Entities, 8 lớp DAO & PasswordSecurity (PBKDF2-SHA256)
│   ├── QLCT.BUS/              # 8 lớp BUS xử lý nghiệp vụ & phân quyền dữ liệu
│   ├── QLCT.API/              # 7 REST Controllers, Swagger OpenAPI & EmailService (SMTP HTML)
│   └── QLCT.Web/              # Web App MVC, Design System & Poster dự án 5 khối
├── QLCongTrinh.sql            # Script khởi tạo đầy đủ 11 bảng, 4 Index, Trigger, Function & dữ liệu mẫu
└── README.md                  # Tài liệu giới thiệu, danh sách tài khoản test & hướng dẫn chạy
```

---

## 3. Tính năng nổi bật

- **Cơ sở dữ liệu PostgreSQL (11 bảng & 4 Index):**
  - Đầy đủ ràng buộc `CHECK`, `UNIQUE`, khóa ngoại `ON DELETE CASCADE`, quan hệ 1–1 `nguoi_dung ↔ ho_so_nhan_su`.
  - **Trigger `trg_nhat_ky_hoan_thanh`:** Tự động chuyển `cong_trinh.trang_thai = 'Hoàn thành'` khi nhật ký thi công đạt `100%`.
  - **Stored Function `fn_thong_ke_cong_trinh(p_ma_ct)`:** Tổng hợp thời gian thực số nhật ký, tiến độ tối đa và tỷ lệ phiếu vật tư đã duyệt.
  - **Transaction nguyên tử:** Đảm bảo tính nhất quán khi tạo đồng thời `nguoi_dung + ho_so_nhan_su` và `phieu_yeu_cau_vat_tu + chi_tiet_yeu_cau_vat_tu`.
- **Bảo mật & Tự động hóa Email SMTP:**
  - Băm mật khẩu `PBKDF2-SHA256` + chống timing attack (`FixedTimeEquals`).
  - Mã hóa HTML chống XSS (`WebUtility.HtmlEncode`) trong cả 2 mẫu Email HTML tiếng Việt (`CAP_TAI_KHOAN` và `PHAN_CONG_DU_AN`).
  - Cơ chế chịu lỗi (**Fault Tolerance**): khi chưa cấu hình SMTP thật, API không crash mà ghi rõ log vào bảng `lich_su_email`.
- **Phân quyền dữ liệu chặt chẽ:**
  - `User` chỉ nhìn thấy và thao tác trên đúng các dự án đang ở trạng thái `'Đang tham gia'` (trên cả `/DuAnCuaToi`, `/CongTrinh`, `/NhatKy`, `/VatTu` và bị chặn ở tầng BUS khi gọi `POST /api/NhatKy` hoặc `POST /api/VatTu` sau khi thu hồi quyền).

---

## 4. Hướng dẫn cài đặt & chạy nhanh trên máy cục bộ

### Yêu cầu môi trường
- **.NET 8.0 SDK** (hoặc Visual Studio 2022 bản 17.8+)
- **PostgreSQL 14+** (kèm pgAdmin 4)

### Bước 1: Khởi tạo Cơ sở dữ liệu PostgreSQL
1. Mở **pgAdmin 4**, tạo database mới tên **`Project_QLCongTrinh_LTCSDL`**.
2. Mở **Query Tool** trên database vừa tạo, dán và chạy toàn bộ nội dung file **`QLCongTrinh.sql`**.

### Bước 2: Cấu hình chuỗi kết nối & SMTP (tùy chọn)
Tạo (hoặc chỉnh sửa) file `ASP.NET/QuanLyCongTrinh/QLCT.API/appsettings.Development.json` *(file này đã được khai báo trong `.gitignore` để không bao giờ lộ mật khẩu lên GitHub)*:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=Project_QLCongTrinh_LTCSDL;Username=postgres;Password=MAT_KHAU_POSTGRES_CUA_BAN"
  },
  "EmailSettings": {
    "SmtpHost": "smtp.gmail.com",
    "SmtpPort": 587,
    "EnableSsl": true,
    "SenderName": "Hệ thống Quản lý Công trình",
    "SenderEmail": "your-email@gmail.com",
    "SenderPassword": "YOUR_APP_PASSWORD_16_CHARS",
    "WebAppUrl": "http://localhost:5104"
  }
}
```
> *Mẹo:* Nếu chỉ chạy test bình thường chưa cần gửi mail thật, bạn có thể bỏ qua mục `EmailSettings` (hệ thống vẫn tạo nhân sự/phân công thành công và ghi log vào `/Admin/LichSuEmail`). Để gửi vào Gmail thật, hãy tạo **Gmail App Password (16 ký tự)** và điền vào `SenderEmail` / `SenderPassword`.

### Bước 3: Khởi chạy ứng dụng
- **Cách 1 — Visual Studio 2022:** Mở `ASP.NET/QuanLyCongTrinh/QuanLyCongTrinh.sln` → Chuột phải Solution chọn **Configure Startup Projects...** → chọn **Multiple startup projects** đặt **Start** cho cả `QLCT.API` và `QLCT.Web` → nhấn **F5**.
- **Cách 2 — Dòng lệnh (.NET CLI):** Mở 2 cửa sổ terminal:
  ```bash
  # Terminal 1: Chạy REST API (http://localhost:5000/swagger)
  dotnet run --project ASP.NET/QuanLyCongTrinh/QLCT.API/QLCT.API.csproj

  # Terminal 2: Chạy Web App (http://localhost:5104)
  dotnet run --project ASP.NET/QuanLyCongTrinh/QLCT.Web/QLCT.Web.csproj
  ```

---

## 5. Tài khoản & Địa chỉ truy cập sau khi chạy

- **Web App:** `http://localhost:5104`
- **RESTful API Swagger UI:** `http://localhost:5000/swagger`
- **Cơ sở dữ liệu mặc định:** PostgreSQL `localhost:5432` — Database `Project_QLCongTrinh_LTCSDL`
- **Lưu ý triển khai Host:** Cấu hình biến môi trường `ConnectionStrings__DefaultConnection` (cho `QLCT.API`) và `ApiSettings__BaseUrl` (cho `QLCT.Web`), không cần sửa mã nguồn.
