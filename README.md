# Core.Platform

Business API cho nền tảng quản lý giáo dục: lớp học, học sinh, chấm công, lịch dạy, chốt công, lương, KPI, thuế, doanh thu và thông báo.
Modular monolith trên .NET 8, ASP.NET Core, MediatR, EF Core + MySQL. Người dùng, vai trò và quyền do auth service (Identity.Auth) quản lý.

```bash
dotnet build Core.Platform.sln
dotnet run --project Core.Platform --launch-profile Core.Platform.Dev   # http://localhost:5006 (cần MySQL và auth service)
dotnet test Tests/TimeSheetManagement.Tests
```

Tài liệu đầy đủ ở [docs/](docs/README.md):

- [Bắt đầu](docs/getting-started.md): cài đặt, cấu hình, chạy, test
- [Kiến trúc](docs/architecture.md): module, ranh giới giữa các module, phân quyền, Unit of Work
- [Phát triển một tính năng](docs/feature-development.md)
- [Quy ước viết code](docs/coding-conventions.md)
- [Database](docs/database.md): migration, triển khai, các script trong `database/`

Hướng dẫn cho AI (tiếng Anh): [docs/ai/development-guide.md](docs/ai/development-guide.md), được nạp qua `CLAUDE.md` và `AGENTS.md`.
