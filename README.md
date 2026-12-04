# WEBSITE THƯƠNG MẠI ĐIỆN TỬ BÁN MỸ PHẨM (BEAUTY COSMETICS STORE)

> **Công nghệ cốt lõi:** ASP.NET Core MVC (.NET 10) • Entity Framework Core (Code-First) • Clean Architecture

---

## 1. TỔNG QUAN HỆ THỐNG & CÔNG NGHỆ (TECH STACK)

* **Nền tảng:** Microsoft .NET 10 / C# (ASP.NET Core MVC kết hợp Razor Views).
* **ORM & Cơ sở dữ liệu:** Entity Framework Core (Code-First Approach, tự động khởi tạo lược đồ và seed dữ liệu mẫu khi chạy).
* **Hệ quản trị CSDL:** Microsoft SQL Server LocalDB (`(localdb)\mssqllocaldb`) hoặc SQL Server Express (`CosmeticsShopDb` & `CosmeticsShopIdentityDb`).
* **Xác thực & Phân quyền:** ASP.NET Core Identity (Role-based Authorization: `Admin`, `Customer`).
* **Frontend & Giao diện:** Vanilla CSS kết hợp Bootstrap 5.3, FontAwesome 6, Google Fonts (Inter). Tông màu Rose Pastel sang trọng chuẩn ngành mỹ phẩm, Responsive đa thiết bị.
* **Kiểm thử tự động:** xUnit kết hợp Moq với bộ kiểm thử đơn vị (Unit Tests) đạt tỷ lệ vượt qua 100%.

---

## 2. KIẾN TRÚC DỰ ÁN (CLEAN ARCHITECTURE)

Giải pháp (`CosmeticsShop.slnx`) được tổ chức thành 4 project độc lập theo nguyên tắc Dependency Inversion:

```text
website-ban-my-pham/
├── Cosmetics.ApplicationCore/      # LÕI NGHIỆP VỤ (Không phụ thuộc tầng ngoài)
│   ├── Entities/                   # CatalogItem, CatalogBrand, CatalogType, Basket, BasketItem
│   │   └── OrderAggregate/         # Order, OrderItem, Address, OrderStatus, PaymentMethod
│   ├── Interfaces/                 # IRepository<T>, ISpecification<T>, IBasketService, IOrderService
│   └── Specifications/             # Bộ lọc truy vấn dữ liệu phân trang, lọc nâng cao
│
├── Cosmetics.Infrastructure/       # HẠ TẦNG DỮ LIỆU & DỊCH VỤ
│   ├── Data/                       # CatalogContext, EfRepository<T>, SpecificationEvaluator, CatalogContextSeed
│   ├── Identity/                   # AppIdentityDbContext, AppIdentityDbContextSeed
│   └── Services/                   # BasketService, OrderService
│
├── Cosmetics.Web/                  # ỨNG DỤNG WEB CHÍNH (Presentation Layer - ASP.NET Core MVC)
│   ├── Areas/Admin/                # Phân hệ Quản trị viên (Dashboard, Sản phẩm, Thương hiệu, Loại, Đơn hàng)
│   ├── Controllers/                # CatalogController, BasketController, OrderController, AccountController
│   ├── ViewModels/                 # ViewModels truyền dữ liệu cho Razor Views
│   ├── Views/                      # Giao diện cửa hàng mỹ phẩm, giỏ hàng, thanh toán, đơn hàng
│   └── wwwroot/                    # CSS, JavaScript và thư viện ảnh sản phẩm
│
├── Cosmetics.UnitTests/            # KIỂM THỬ ĐƠN VỊ (xUnit + Moq)
│   ├── ApplicationCore/            # Kiểm thử Entities, Value Objects, Specifications
│   └── Infrastructure/             # Kiểm thử Services, Mock Repositories
│
├── .vscode/                        # Cấu hình chạy & debug trực tiếp trên Visual Studio Code (F5)
├── CosmeticsShop.slnx              # File Solution .NET
└── README.md                       # Tài liệu hướng dẫn dự án
```

---

## 3. CÁC TÍNH NĂNG CHÍNH

### Phân hệ Khách hàng (Customer Storefront)
1. **Trang chủ & Danh mục sản phẩm (`/Catalog`):**
   - Banner Hero quảng bá thương hiệu mỹ phẩm chính hãng.
   - Bộ lọc đa tiêu chí: Thương hiệu (La Roche-Posay, Innisfree, CeraVe, MAC, Anessa, Klairs...), Danh mục (Kem chống nắng, Serum dưỡng da, Nước tẩy trang, Son môi, Kem dưỡng ẩm...), Loại da, Khoảng giá VNĐ.
   - Tìm kiếm từ khóa theo thời gian thực và phân trang khoa học.
   - Thẻ sản phẩm hiển thị ảnh, nhãn giảm giá (%), giá gốc/giá bán, dung tích, loại da và nút thêm nhanh vào giỏ hàng.

2. **Chi tiết sản phẩm (`/Catalog/Details/{id}`):**
   - Hiển thị đầy đủ hình ảnh, thương hiệu, xuất xứ, thành phần chính, loại da phù hợp, dung tích, hạn sử dụng và tình trạng tồn kho thực tế.

3. **Giỏ hàng thông minh (`/Basket`):**
   - Hỗ trợ giỏ hàng ẩn danh (Session/Cookie) cho khách vãng lai chưa đăng nhập.
   - Tự động đồng bộ/gộp giỏ hàng vào tài khoản khi người dùng đăng nhập hoặc đăng ký.
   - Tăng/giảm số lượng, xóa sản phẩm, cập nhật tổng tiền và số lượng trên Header qua Ajax.

4. **Thanh toán & Đặt hàng (`/Order/Checkout`):**
   - Nhập địa chỉ giao hàng chi tiết (Người nhận, SĐT, Đường, Phường/Xã, Quận/Huyện, Tỉnh/TP).
   - Hỗ trợ chọn phương thức thanh toán (`COD`, Chuyển khoản, VNPay).
   - Tự động kiểm tra và trừ số lượng tồn kho khi đặt hàng thành công.

5. **Lịch sử đơn hàng cá nhân (`/Order/MyOrders`):**
   - Theo dõi danh sách đơn đã đặt, trạng thái xử lý và chi tiết từng đơn hàng (`/Order/Details/{id}`).

6. **Tài khoản & Xác thực (`/Account`):**
   - Đăng nhập, Đăng ký, Đăng xuất bảo mật với ASP.NET Core Identity.

---

### Phân hệ Quản trị viên (Admin Area - `/Admin`)
1. **Bảng điều khiển (`/Admin/Dashboard`):**
   - Thống kê doanh thu hoàn thành, tổng số đơn hàng, đơn chờ xác nhận, tổng mặt hàng.
   - Cảnh báo sản phẩm sắp hết hàng (tồn kho thấp).
2. **Quản lý sản phẩm (`/Admin/Dashboard/Products`):**
   - Tìm kiếm, phân trang, thêm mới (hỗ trợ upload ảnh hoặc nhập URL ảnh), chỉnh sửa và xóa sản phẩm.
3. **Quản lý thương hiệu & Danh mục (`/Admin/Dashboard/Brands`, `/Admin/Dashboard/Types`):**
   - Xem danh sách và thêm mới thương hiệu, loại sản phẩm mỹ phẩm.
4. **Quản lý đơn hàng (`/Admin/Dashboard/Orders`):**
   - Lọc đơn theo trạng thái, xem chi tiết đơn hàng (`OrderDetail`) và cập nhật trạng thái đơn.

---

## 4. TÀI KHOẢN ĐĂNG NHẬP MẪU (TEST ACCOUNTS)

Ứng dụng tự động tạo CSDL và nạp sẵn các tài khoản mặc định khi khởi chạy lần đầu:

| Vai trò | Email đăng nhập | Mật khẩu | Quyền hạn |
| :--- | :--- | :--- | :--- |
| **Quản trị viên (Admin)** | `admin@beauty.com` | `P@ssword123` | Toàn quyền Dashboard & Quản trị `/Admin` |
| **Khách hàng (Customer)** | `customer@beauty.com` | `P@ssword123` | Mua sắm, Đặt hàng, Xem lịch sử đơn hàng |

---

## 5. HƯỚNG DẪN CÀI ĐẶT & CHẠY BẰNG VS CODE (VISUAL STUDIO CODE)

### Yêu cầu môi trường
* **.NET 10 SDK**
* **Visual Studio Code** (nên cài extension **C#** / **C# Dev Kit**)
* **SQL Server LocalDB** (tự động tạo CSDL `CosmeticsShopDb` và `CosmeticsShopIdentityDb` ngay lần chạy đầu tiên, không cần chạy file SQL thủ công).

### Cách 1: Chạy nhanh bằng Terminal trong VS Code
Mở thư mục `website-ban-my-pham` bằng VS Code, mở Terminal (`Ctrl + ~`) và chạy:

```bash
# 1. Chạy kiểm thử đơn vị (Unit Tests)
dotnet test

# 2. Khởi chạy Website
dotnet run --project Cosmetics.Web
```

### Cách 2: Bấm F5 trực tiếp trong VS Code
* Mở thư mục gốc `website-ban-my-pham` trong VS Code.
* Nhấn **`F5`** (chọn cấu hình `.NET Core Launch (BeautyStore Web)` đã thiết lập sẵn trong `.vscode/launch.json`), trình duyệt sẽ tự động mở trang web.

### Địa chỉ truy cập sau khi chạy
* **Trang cửa hàng:** `http://localhost:5098` (hoặc `https://localhost:7079` theo profile HTTPS)
* **Trang quản trị (Admin):** `http://localhost:5098/Admin`
