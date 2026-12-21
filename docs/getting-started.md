# Bắt đầu

## Yêu cầu

- .NET 8 SDK (dự án nhắm `net8.0`; SDK mới hơn vẫn build được nếu có runtime 8).
- MySQL 8. Core.Platform dùng chung database `timesheet` với auth service.
- Auth service (Identity.Auth, Java) đang chạy. Business API không khởi động được nếu không có nó: token được kiểm tra bằng khóa công khai của auth service, và quyền được hỏi từ auth service cho mọi request.
- Công cụ EF (khi làm việc với migration): `dotnet tool install --global dotnet-ef`.

## Cấu hình

Cấu hình đọc từ `Core.Platform/appsettings*.json`, user-secrets và biến môi trường, theo đúng thứ tự ưu tiên của ASP.NET Core.

| Khóa | Ý nghĩa |
|---|---|
| `ConnectionStrings:CorePlatformConnectionString` | Chuỗi kết nối MySQL |
| `JwtSettings:Authority`, `ValidIssuer`, `Audience` | Auth service phát token, issuer, audience (`core-platform-api`) |
| `Cors:AllowedOrigins` | Origin của frontend được phép gọi |
| `Authorization:ClientId` / `Authorization:ClientSecret` | Service client để hỏi quyền từ auth service. **Secret chỉ đặt trong user-secrets hoặc biến môi trường** |
| `Security:InterimAllowedTenantIds` | Các tenant được dùng API nghiệp vụ (tenant đang sở hữu dữ liệu), cho tới khi Phase 4 tách dữ liệu theo tenant. **Bắt buộc ở mọi môi trường, kể cả Development**: danh sách trống thì API không khởi động. Tenant khác nhận 403 |
| `Authorization:VersionCheckSeconds` … | Xem [reference/authorization-operations.md](reference/authorization-operations.md) |
| `Email:*` | Gửi email (tắt được bằng `Email:Enabled`) |

**Không bao giờ commit mật khẩu, secret hay chuỗi kết nối thật.** Ở máy dev, dùng user-secrets:

```bash
cd Core.Platform
dotnet user-secrets set "Authorization:ClientSecret" "<secret>"
dotnet user-secrets set "ConnectionStrings:CorePlatformConnectionString" "<chuỗi kết nối>"
dotnet user-secrets set "Security:InterimAllowedTenantIds:0" "<mã tenant sở hữu dữ liệu>"
```

Ở các môi trường khác, dùng biến môi trường (vd. `Authorization__ClientSecret`) hoặc kho secret.

### Đăng ký service client (một lần cho mỗi môi trường)

Business API phải được đăng ký là service client của auth service:
- **Local:** chạy [`database/setup/local-service-client.sql`](../database/setup/local-service-client.sql) một lần trên DB auth local. File chỉ chứa hash BCrypt của secret, secret thật nằm trong user-secrets. Sau đó khởi động lại cả hai service.
- **Môi trường khác:** làm theo [reference/authorization-operations.md](reference/authorization-operations.md), mục 1.

## Chạy

```bash
dotnet build Core.Platform.sln
dotnet run --project Core.Platform --launch-profile Core.Platform.Dev     # http://localhost:5006
```

Ở môi trường Development, Swagger UI có ở `/swagger`. `Core.Platform/Core.Platform.http` có sẵn request mẫu.

Database phải ở đúng phiên bản migration mới nhất, xem [database.md](database.md).

## Test

```bash
dotnet test Tests/TimeSheetManagement.Tests
```

- Test về kiến trúc (`Architecture/`) kiểm tra ranh giới module, cấu trúc thư mục và catalog quyền.
- Test schema (`Schema/`) dựng một DB từ migration rồi so với `live-schema.reference.txt`. Test này cần MySQL: đặt `TEST_MYSQL_CONNECTION`, hoặc có Docker; nếu thiếu cả hai, test được bỏ qua.
- Thêm hoặc đổi quyền thì chạy `UPDATE_AUTHZ_CATALOG=1 dotnet test --filter CatalogExportTests` để cập nhật `docs/authorization/catalog/core-platform-catalog.json` và bản sao bên auth service.

## Quy tắc khi làm việc với DB local

Khi tìm hiểu hay gỡ lỗi, chỉ xem **cấu trúc** DB (bảng, cột, index). Không xuất hay chia sẻ dữ liệu thật (người dùng, học sinh, lương); cần thì viết câu truy vấn và để người có quyền tự chạy.
