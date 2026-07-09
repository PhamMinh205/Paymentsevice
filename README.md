# PaymentService

PaymentService là ứng dụng quản lý tài chính cá nhân được xây dựng bằng ASP.NET Core. Project cung cấp cả giao diện Razor Pages và REST API để quản lý ví tiền, danh mục, giao dịch, ngân sách, giao dịch định kỳ, báo cáo và chia sẻ chi tiêu theo phòng.

## Tính năng chính

- Đăng ký, đăng nhập và xác thực bằng ASP.NET Core Identity + JWT.
- Quản lý ví tiền, số dư ban đầu, lưu trữ và khôi phục ví.
- Quản lý danh mục thu/chi mặc định và danh mục riêng của người dùng.
- Quản lý giao dịch thu/chi, lọc theo ngày, ví, danh mục và loại giao dịch.
- Quản lý ngân sách theo danh mục, tháng và năm.
- Tự động sinh giao dịch định kỳ bằng background hosted service.
- Báo cáo tổng quan, thống kê theo danh mục, thống kê theo ngày, top chi tiêu và xuất CSV.
- Razor Pages cho dashboard, ví, giao dịch, ngân sách, báo cáo, phòng chi tiêu, công nợ, thông báo và chat.
- SignalR hub tại `/hubs/rooms` cho các sự kiện phòng chi tiêu theo thời gian thực.
- Tích hợp Gemini AI thông qua `Gemini:ApiKey` để hỗ trợ các tính năng AI trong ứng dụng.

## Công nghệ sử dụng

- ASP.NET Core Web App / Web API
- Razor Pages
- Entity Framework Core
- SQL Server / LocalDB
- ASP.NET Core Identity
- JWT Bearer Authentication
- SignalR
- Swagger / OpenAPI
- CsvHelper

## Yêu cầu môi trường

- .NET SDK 10.0 hoặc phiên bản phù hợp với `TargetFramework` trong `PaymentService/PaymentService.csproj`.
- SQL Server LocalDB hoặc SQL Server instance khác.
- Visual Studio, Rider hoặc VS Code.

## Cài đặt và chạy project

Clone repository:

```bash
git clone <repository-url>
cd PaymentService
```

Restore package:

```bash
dotnet restore PaymentService/PaymentService.csproj
```

Cập nhật cấu hình trong `PaymentService/appsettings.json` hoặc dùng User Secrets:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=ExpenseTrackerDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  },
  "Gemini": {
    "ApiKey": "<your-gemini-api-key>",
    "Model": "gemini-3.5-flash"
  },
  "Jwt": {
    "Key": "<your-long-jwt-secret-key>",
    "Issuer": "ExpenseTracker",
    "Audience": "ExpenseTrackerUsers",
    "ExpiryMinutes": 1440
  }
}
```

Chạy ứng dụng:

```bash
dotnet run --project PaymentService/PaymentService.csproj
```

Mặc định profile development chạy tại:

- `http://localhost:5265`
- `https://localhost:7074`

Khi ứng dụng khởi động, EF Core sẽ tự động gọi `Database.Migrate()` để tạo hoặc cập nhật database theo migrations hiện có.

## Swagger

Swagger chỉ được bật trong môi trường Development:

```text
http://localhost:5265/swagger
```

Với các API cần xác thực, đăng nhập hoặc đăng ký trước để lấy JWT, sau đó gắn header:

```text
Authorization: Bearer <token>
```

## API chính

| Nhóm | Endpoint | Mô tả |
| --- | --- | --- |
| Auth | `POST /api/Auth/register` | Đăng ký tài khoản |
| Auth | `POST /api/Auth/login` | Đăng nhập và nhận JWT |
| Wallets | `GET /api/Wallets` | Danh sách ví của người dùng |
| Wallets | `POST /api/Wallets` | Tạo ví mới |
| Wallets | `PUT /api/Wallets/{id}` | Cập nhật ví |
| Wallets | `DELETE /api/Wallets/{id}` | Xóa ví |
| Wallets | `POST /api/Wallets/{id}/archive` | Lưu trữ ví |
| Wallets | `POST /api/Wallets/{id}/unarchive` | Khôi phục ví |
| Wallets | `GET /api/Wallets/{id}/balance` | Lấy số dư ví |
| Categories | `GET /api/Categories` | Danh sách danh mục |
| Transactions | `GET /api/Transactions` | Danh sách giao dịch có lọc |
| Transactions | `POST /api/Transactions` | Tạo giao dịch |
| Transactions | `PUT /api/Transactions/{id}` | Cập nhật giao dịch |
| Transactions | `DELETE /api/Transactions/{id}` | Xóa giao dịch |
| Budgets | `GET /api/Budgets` | Danh sách ngân sách |
| Budgets | `GET /api/Budgets/status` | Trạng thái ngân sách theo tháng |
| Recurring | `GET /api/RecurringTransactions` | Danh sách giao dịch định kỳ |
| Recurring | `POST /api/RecurringTransactions/run` | Chạy sinh giao dịch định kỳ đến hạn |
| Reports | `GET /api/Reports/summary` | Báo cáo tổng quan |
| Reports | `GET /api/Reports/category-breakdown` | Thống kê theo danh mục |
| Reports | `GET /api/Reports/daily` | Thống kê theo ngày |
| Reports | `GET /api/Reports/top-expenses` | Top khoản chi |
| Reports | `GET /api/Reports/export.csv` | Xuất giao dịch ra CSV |

## Cấu trúc thư mục

```text
PaymentService/
  Common/          Kết quả service và response dùng chung
  Controllers/     REST API controllers
  Data/            DbContext và cấu hình Entity Framework
  DTOs/            Request/response models
  Filters/         Filter hỗ trợ request pipeline
  Hubs/            SignalR hubs
  Middleware/      Xử lý lỗi tập trung
  Migrations/      EF Core migrations
  Models/          Entity/domain models
  Pages/           Razor Pages UI
  Repositories/    Data access layer
  Services/        Business logic layer
  wwwroot/         Static files
```

## Cấu hình bảo mật

Không nên commit secret production lên GitHub. Với môi trường thật, hãy dùng User Secrets, biến môi trường hoặc secret manager:

```bash
dotnet user-secrets init --project PaymentService/PaymentService.csproj
dotnet user-secrets set "Jwt:Key" "<your-long-secret-key>" --project PaymentService/PaymentService.csproj
dotnet user-secrets set "Gemini:ApiKey" "<your-gemini-api-key>" --project PaymentService/PaymentService.csproj
```

## Lệnh hữu ích

Nếu chưa có `dotnet-ef`, cài bằng lệnh:

```bash
dotnet tool install --global dotnet-ef
```

Thêm migration mới:

```bash
dotnet ef migrations add <MigrationName> --project PaymentService/PaymentService.csproj
```

Cập nhật database thủ công:

```bash
dotnet ef database update --project PaymentService/PaymentService.csproj
```

Build project:

```bash
dotnet build PaymentService/PaymentService.csproj
```

## Ghi chú

- API ngoài `Auth` yêu cầu người dùng đã xác thực.
- Database mặc định là `ExpenseTrackerDb` trên LocalDB.
- Danh mục mặc định được seed trong `PaymentDbContext`.
- Background service kiểm tra giao dịch định kỳ mỗi 1 giờ.
