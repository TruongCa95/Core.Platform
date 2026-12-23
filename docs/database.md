# Database

Core.Platform dùng MySQL 8, database `timesheet`, **dùng chung với auth service**.

| Ai sở hữu | Bảng | Công cụ quản lý schema |
|---|---|---|
| Core.Platform (EF Core) | Bảng nghiệp vụ: lớp, học sinh, chấm công, lịch, lương, KPI, thuế, thông báo… | EF migration trong `Infrastructure/Migrations` |
| Auth service (Java) | `users`, `roles`, `userroles`, `permissions`, `rolepermissions`, `tenants`, `refreshtokens`, `passwordresettokens`, `ServiceClients`… | Flyway trong Identity.Auth |

**Không bao giờ** sửa bảng của auth service bằng migration của Core.Platform, và ngược lại.

## Thư mục `database/`

Mọi script SQL và công cụ liên quan đến DB nằm ở đây, chia theo mục đích:

| Thư mục | Nội dung | Khi nào dùng |
|---|---|---|
| `deploy/` | Script triển khai migration **idempotent**, tên theo id migration (`<id>_<Tên>.sql`) | Áp migration lên môi trường không chạy `dotnet ef database update` |
| `maintenance/` | Script sửa dữ liệu hoặc schema chạy tay một lần | Theo ghi chú ở đầu mỗi file. Luôn chạy thử trên bản sao trước |
| `setup/` | Thiết lập môi trường local (vd. đăng ký service client) | Khi dựng máy dev mới |
| `reports/` | Truy vấn **chỉ đọc** để lấy báo cáo | Theo quy trình liên quan (vd. sổ sở hữu tenant) |
| `authorization/` | `generate-seed.mjs`: sinh seed gán quyền từ bản mapping **đã ký** | Không bắt buộc; xem `docs/authorization/` |

Hiện có:

| File | Mục đích |
|---|---|
| `deploy/20261215030626_AddPayrollTax.sql` | Bảng thuế: loại hợp đồng, quy tắc thuế, hồ sơ thuế giáo viên |
| `deploy/20261215070938_AddPayrollPaymentsAndRevenue.sql` | Bảng duyệt/chi lương và doanh thu |
| `deploy/20261217023900_AddSessionCompletionAndKpiChangeRequests.sql` | Cột xác nhận "Đã dạy xong" của buổi dạy (các buổi đã qua ngày được đánh dấu đã dạy) và bảng yêu cầu thay đổi KPI |
| `deploy/20261217070754_AddPayrollAdjustments.sql` | Bảng khoản điều chỉnh lương (thưởng, phạt, bù trừ) và các cột số gốc / số thực chi của `PayrollPayments` |
| `deploy/20261217081404_AddTenantIsolation.sql` | Cách ly dữ liệu theo tenant: cột `TenantId` (rỗng) cho mọi bảng nghiệp vụ, mã lớp / tháng chốt công / mã loại hợp đồng thuế duy nhất theo từng tenant. **Không xóa dữ liệu.** Sau đó chạy `maintenance/assign_existing_data_to_tenant.sql` |
| `maintenance/add_query_indexes.sql` | Index cho các truy vấn nóng (khai báo `HasIndex` trong `MySqlDBContext`). Chạy tay vì lúc viết, snapshot EF còn lệch schema thật |
| `maintenance/freeze_classroom_level_for_past_sessions.sql` | Khôi phục cấp độ (giá) của các buổi đã dạy trước khi lớp đổi cấp |
| `maintenance/assign_existing_data_to_tenant.sql` | Gán toàn bộ dữ liệu hiện có cho tenant sở hữu nó (sau migration AddTenantIsolation). Chạy từng bước, có xem trước và kiểm tra trong một transaction |
| `maintenance/set_classroomtimesheets_teacher.sql` | Gán giáo viên dạy cho các buổi đã qua (`ClassRoomTimeSheets.TeacherId`) |
| `setup/local-service-client.sql` | Đăng ký Core.Platform là service client của auth service (local; chỉ chứa hash của secret) |
| `maintenance/assign_classrooms_to_org_units.sql` | Gán lớp (theo bảng ánh xạ `Location` → đơn vị do bạn điền) và học viên vào đơn vị tổ chức (sau migration AddOrganizationUnits; không đoán, liệt kê phần chưa gán). Chạy lại được |
| `setup/tenant_default_catalogs.sql` | Không bắt buộc: tạo tiêu chí và thang KPI, loại hợp đồng thuế mặc định (2%) cho một tenant. Code không tự tạo dữ liệu này nữa; không chạy thì thiết lập tay trên màn KPI và Thuế |
| `reports/tenant-ownership-report.sql` | Báo cáo chỉ đọc để xác định tenant sở hữu từng dòng dữ liệu (cổng 1 của Phase 4) |

Quy tắc cho script mới:
- Đầu file có comment nói: làm gì, vì sao, chạy ở đâu, có chạy lại được không, cách kiểm tra kết quả.
- Script sửa dữ liệu chạy trong transaction, và có câu `SELECT` để kiểm tra trước và sau.
- **Không** commit file có dữ liệu thật (dump, export). Cũng không đưa mật khẩu hay secret vào; nếu cần thì chỉ dùng hash.

## Migration

### Tạo migration

```bash
dotnet ef migrations add <TenMigration> --project Infrastructure --startup-project Core.Platform
```

1. Xem lại file migration được sinh ra: chỉ chứa đúng thay đổi mong muốn, có `Down` hợp lý (hoặc ghi rõ vì sao để trống).
2. Không đổi tên hay sửa migration đã được áp lên môi trường nào đó; muốn sửa thì tạo migration mới.
3. Sinh script triển khai idempotent và lưu vào `database/deploy/`:

   ```bash
   dotnet ef migrations script <MigrationTruoc> <TenMigration> --idempotent \
     --project Infrastructure --startup-project Core.Platform \
     -o database/deploy/<id>_<TenMigration>.sql
   ```

4. **Cập nhật `Tests/TimeSheetManagement.Tests/Schema/live-schema.reference.txt`.** File này mô tả schema thật (chỉ cấu trúc, không có dữ liệu). Test `SchemaReconciliationTests` dựng một DB từ mọi migration rồi so với nó. Chạy test có MySQL (`TEST_MYSQL_CONNECTION`): khi test thất bại, nó in ra các dòng `Missing` / `Unexpected`. Kiểm tra đó đúng là thay đổi của migration mới, rồi cập nhật file cho khớp.
5. Kiểm tra model không còn thay đổi chưa có migration:

   ```bash
   dotnet ef migrations has-pending-model-changes --project Infrastructure --startup-project Core.Platform
   ```

### Áp migration

- **Local:** `dotnet ef database update --project Infrastructure --startup-project Core.Platform`.
- **Môi trường khác:** chạy các script trong `database/deploy/` theo thứ tự id. Script idempotent, nên chạy lại không hỏng gì. Trước khi chạy: sao lưu DB, chạy thử trên bản sao.
- Trước khi triển khai `ReconcileLiveSchema` lên staging hay production, làm bước so sánh schema trong [reference/schema-reconciliation.md](reference/schema-reconciliation.md) (mục "Repeat on staging and production").

## Các vấn đề schema còn tồn tại

Chi tiết ở [reference/schema-reconciliation.md](reference/schema-reconciliation.md):
- Một số cột trong model khác DB thật (Finding 2). Mỗi mục cần quyết định riêng và migration riêng.
- **Collation lệch** giữa khóa chính (`ascii_general_ci`) và cột tham chiếu (`utf8mb4_0900_ai_ci`) (Finding 3). Phải chuyển đổi trước khi tạo khóa ngoại tenant ở Phase 4.
- Bảng backup thủ công (`classroomtimesheets_*_backup`) chờ chủ dữ liệu quyết định xóa hay lưu trữ.

## Làm việc với dữ liệu thật

- Khi tìm hiểu hay gỡ lỗi, chỉ xem **cấu trúc** (`information_schema`), không xuất dữ liệu người dùng, học sinh, lương.
- Báo cáo cần dữ liệu thì viết truy vấn chỉ đọc (như `reports/`), để người có quyền chạy trên **bản sao**.
