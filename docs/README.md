# Tài liệu Core.Platform (business API)

Có hai bản tài liệu nói cùng một nội dung:

- **Cho người đọc (tiếng Việt):** các file trong thư mục này, giải thích kỹ và có ví dụ.
- **Cho AI (tiếng Anh):** [ai/development-guide.md](ai/development-guide.md), một file ngắn gồm các quy tắc. `CLAUDE.md` và `AGENTS.md` ở thư mục gốc trỏ tới file này.

**Sửa quy ước hay cấu trúc thì sửa cả hai bản trong cùng một thay đổi.**

## Đọc theo thứ tự

| Tài liệu | Dùng khi |
|---|---|
| [getting-started.md](getting-started.md) | Cài đặt, cấu hình, chạy API, chạy test |
| [architecture.md](architecture.md) | Cấu trúc solution, module, ranh giới giữa các module, phân quyền, Unit of Work |
| [feature-development.md](feature-development.md) | Thêm use case, endpoint, quyền hoặc bảng mới, từng bước, kèm checklist |
| [coding-conventions.md](coding-conventions.md) | Quy ước viết C#: đặt tên, lỗi, ngày giờ, tiền, validation, test |
| [database.md](database.md) | Migration, triển khai lên môi trường, các script SQL và khi nào dùng |

## Tài liệu tham khảo chi tiết (tiếng Anh, giữ nguyên bản gốc)

| Tài liệu | Nội dung |
|---|---|
| [reference/module-boundaries.md](reference/module-boundaries.md) | Bảng nào thuộc module nào, các port giữa module, lịch sử gỡ vi phạm. Được `ModuleBoundaryTests` kiểm tra |
| [reference/authorization-operations.md](reference/authorization-operations.md) | Vận hành phân quyền: đăng ký service client, cấp quyền cho vai trò, cấu hình `Authorization` |
| [reference/schema-reconciliation.md](reference/schema-reconciliation.md) | Đối chiếu schema EF với DB thật (F1): các khác biệt còn tồn tại và việc cần làm trước Phase 4 |

## Hồ sơ triển khai phân quyền (`authorization/`)

| File | Trạng thái |
|---|---|
| [authorization/catalog/core-platform-catalog.json](authorization/catalog/core-platform-catalog.json) | **Sinh tự động** bởi test `CatalogExportTests`. Không sửa tay |
| [authorization/role-mapping-draft.md](authorization/role-mapping-draft.md) | Bản nháp gán quyền cho vai trò, **chưa ký**. Không bắt buộc: quyền giờ được cấp trên màn "Ma trận phân quyền" |
| [authorization/role-mapping-template.md](authorization/role-mapping-template.md) | Mẫu trống của bản gán quyền |
| [authorization/analysis-role-hierarchy-and-user-permissions.md](authorization/analysis-role-hierarchy-and-user-permissions.md) | **Bản phân tích chờ quyết định:** phân cấp role, quyền riêng theo user, xác định giáo viên theo quyền |
| [authorization/ownership-register.md](authorization/ownership-register.md) | Sổ đăng ký quyền sở hữu dữ liệu theo tenant: các cổng phải qua trước khi backfill `TenantId` (Phase 4) |

Script SQL và công cụ không còn nằm trong `docs/`: tất cả ở [`../database/`](../database/), xem [database.md](database.md).
