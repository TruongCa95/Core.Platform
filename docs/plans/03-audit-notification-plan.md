# Phase 3A — Kế hoạch: Module nhật ký thay đổi (Audit) và thông báo có đích đến

Trạng thái: **Gate P đã được duyệt; Gate I đã làm xong phần code và test, chờ nghiệm thu** (theo đề xuất; Q4 = đã chạy `AddWorkSchedule`; Q6 = gom về một chỗ; Q7 = đặt dưới "Quản trị hệ thống"). **Đang làm Gate I.** Yêu cầu kèm theo: (1) bỏ các phần nhật ký riêng của từng module, (2) bổ sung hướng dẫn sử dụng cho các module mới (đã làm xong, xem mục 8).

Quy tắc dự án vẫn áp dụng: không hard-code dữ liệu nghiệp vụ, chữ hiển thị đặt trong class hằng, mọi endpoint có `[HasPermission]`, ranh giới module do `ModuleBoundaryTests` kiểm tra, mỗi handler chỉ gọi `CompleteAsync()` một lần.

---

## 1. Mục tiêu

1. **Một nơi duy nhất** ghi và xem nhật ký thay đổi của mọi module (module `Audit`).
2. **Bỏ nhật ký riêng** của từng module: bảng, màn hình và API của chúng.
3. Mỗi thay đổi **liên quan đến một nhân viên có tài khoản** thì nhân viên đó nhận thông báo; bấm vào thông báo mở đúng trang liên quan.
4. Có hướng dẫn sử dụng cho trang của module mới.

Ngoài phạm vi: sửa hay xóa dòng nhật ký; xuất báo cáo nhật ký; nhật ký đọc dữ liệu (chỉ ghi thay đổi).

## 2. Hiện trạng (đã kiểm tra trong code)

| Nơi | Hiện trạng | Việc cần làm |
|---|---|---|
| `WorkScheduleChangeLog` (bảng, `IWorkScheduleLog`, `GetWorkChangeLog`, `WorkChangeLogController`, tab "Nhật ký") | Nhật ký riêng duy nhất trong hệ thống | Gỡ hoàn toàn, thay bằng gọi `IAuditTrail` |
| Auth service: "Lịch sử thay đổi" của ma trận phân quyền | Dữ liệu nằm ở auth service (repo khác) | **Gom về màn Nhật ký thay đổi (Q6)**: dữ liệu vẫn ở auth service, màn `/audit` có thêm nguồn "Phân quyền và thành viên" đọc từ API lịch sử có sẵn của nó; nút "Lịch sử thay đổi" ở màn quản trị chuyển sang đây |
| Payroll, Timesheet, Organization, Classroom | Lý do và trạng thái nằm trên từng bản ghi nghiệp vụ, chưa có nhật ký thay đổi | Nối dần sau khi khung đã chạy (mục 9) |
| `AppNotification` và `NotificationMessage` | Có `Type, Title, Message, Year, Month, TeacherId`; không có đích đến | Thêm đích đến (mục 5) |

## 3. Mô hình dữ liệu (bảng mới, thêm vào bằng migration)

`AuditEntry` (kế thừa `BaseEntity`, nên có `TenantId`; chỉ thêm, không sửa, không xóa):

| Cột | Ghi chú |
|---|---|
| `OccurredAtUtc` | Giờ UTC |
| `ActorUserId`, `ActorName` | Người làm. Lưu tên tại thời điểm làm để đọc lại được khi tài khoản bị xóa |
| `Module` | Mã module, ví dụ `WORK_SCHEDULE` |
| `EntityType`, `EntityId` | Loại và id đối tượng, ví dụ `WorkScheduleRule` |
| `Action` | Mã hành động dạng chuỗi (`Created`, `Updated`, `Cancelled`...). Mã do module phát sinh định nghĩa; Audit không biết nghĩa nghiệp vụ |
| `Summary` | Câu mô tả tiếng Việt, do module phát sinh (lấy từ class Messages của module đó) |
| `BeforeJson`, `AfterJson` | Giá trị trước và sau, JSON ngắn (giới hạn 4 KB, cắt nếu dài) |
| `Reason` | Lý do (nếu có) |
| `OrgUnitId` | Đơn vị bị tác động, dùng cho phạm vi quyền xem |
| `SubjectEmployeeId` | Nhân viên bị tác động (nếu có) |

Chỉ mục: `(TenantId, OccurredAtUtc)`, `(TenantId, Module, OccurredAtUtc)`, `(TenantId, EntityType, EntityId)`, `(TenantId, SubjectEmployeeId)`.

Cột thông báo (bảng `Notifications` đã có): thêm `TargetRoute` (varchar 100, null) và `TargetQuery` (varchar 300, null).

## 4. Cổng ghi nhật ký

- `IAuditTrail` đặt ở BuildingBlocks: `Task RecordAsync(AuditRecord record, CancellationToken ct)`. Chỉ **stage** dòng vào unit of work của request; handler vẫn gọi `CompleteAsync()` một lần, nên nhật ký và thay đổi nghiệp vụ nằm cùng một giao dịch (cùng thành công hoặc cùng thất bại).
- Module Audit implement cổng; các module khác chỉ biết cổng, không đọc bảng `AuditEntry`.
- `AuditRecord` mang thêm `Notify` (có thông báo cho nhân viên không) và đích đến (mục 5). Cổng sau khi ghi sẽ gọi thông báo.

## 5. Thông báo có đích đến

- `NotificationMessage` thêm hai trường tùy chọn `TargetRoute`, `TargetQuery`. Handler Payroll và Timesheet hiện có không phải đổi vì trường mới có giá trị mặc định null.
- Quy tắc gửi khi `AuditRecord.Notify` bật và có `SubjectEmployeeId`:
  - Tìm `UserId` của nhân viên (qua `IEmployeeAssignmentSource`). Không có tài khoản: chỉ ghi nhật ký, không thông báo.
  - Bỏ qua khi người làm chính là nhân viên đó.
  - Chỉ gửi trong ứng dụng (chuông), **không gửi email** (đề xuất 2). Email dành cho việc quan trọng (lương, khóa công) và vẫn do các handler đó tự quyết.
  - Gộp: nhiều thay đổi cùng một request cho cùng một người chỉ tạo **một** thông báo ("Lịch làm của bạn có N thay đổi").
- Frontend: chuông bấm vào thì đánh dấu đã đọc rồi đi tới `TargetRoute`. Frontend chỉ chấp nhận đường dẫn nằm trong danh sách cho phép (các tab của `NAV_ITEMS`), đường dẫn lạ thì bỏ qua và chỉ đánh dấu đã đọc. Trang đích đọc `TargetQuery` (ví dụ tuần cần xem).
- Thông báo cho nhân viên nhận **chỉ chứa tóm tắt**, không kèm giá trị trước và sau.

Sự kiện đề xuất có thông báo (câu hỏi Q3, sẽ chốt khi duyệt):

| Module | Sự kiện | Đích đến |
|---|---|---|
| WorkSchedule | Tạo, sửa, kết thúc quy tắc; thêm ca một lần; hủy, đổi giờ, đổi người | `/work-schedule?tab=mine&week=...` |
| Organization | Phân công mới, đổi hoặc kết thúc phân công | `/employees` (tab phân công) |
| Payroll | Lương được duyệt, được trả (đã có thông báo, chỉ thêm đích đến) | `/salary` hoặc trang lương liên quan |
| Timesheet | Công được mở lại, được khóa (đã có thông báo, chỉ thêm đích đến) | `/timesheets?month=...` |

## 6. Phân quyền và API (module `Audit`)

Mã module `AUDIT`, thêm vào catalog (đồng bộ bản sao catalog ở auth service theo quy trình hiện có):

| Quyền | Ý nghĩa | Theo đơn vị |
|---|---|---|
| `AUDIT.ACCESS` | Mở module | Không |
| `AUDIT.VIEW` | Xem nhật ký | Có (theo `OrgUnitId` của dòng) |

API:
- `GET api/Audit/Entries?from&to&module&entityType&entityId&actorUserId&employeeId&orgUnitId&page&pageSize` — phân trang (tối đa 100 dòng mỗi trang), `[HasPermission(AUDIT.VIEW)]`. Dòng không có `OrgUnitId` chỉ hiện với người có phạm vi "tất cả".
- `GET api/Audit/Modules` — danh sách module có nhật ký (để lọc), lấy từ dữ liệu đã ghi, không hard-code.

Không có API sửa hay xóa. Nhân viên không có quyền xem nhật ký của người khác (đề xuất 5).

## 7. Gỡ nhật ký riêng của WorkSchedule

Thứ tự (mỗi bước build và test được):
1. Thay các lời gọi `IWorkScheduleLog.AddAsync` bằng `IAuditTrail.RecordAsync`; giữ phần `Describe(...)` (tạo câu mô tả) trong WorkSchedule vì đó là chữ của module.
2. Gỡ `GetWorkChangeLog` (query, handler, result), `WorkChangeLogController`, entity `WorkScheduleChangeLog`, `IUnitOfWork.WorkScheduleChangeLogs`, DbSet, và các test double.
3. `AddWorkSchedule` **đã được chạy** (Q4), nên không sửa migration đó. Migration mới `AddAudit` vừa tạo `AuditEntries`, thêm hai cột vào `Notifications`, vừa xóa bảng `WorkScheduleChangeLogs`. Dòng nhật ký cũ trong bảng đó (nếu có) **không chuyển sang bảng mới**; script deploy có câu SELECT đếm trước khi xóa để bạn xem còn dòng nào cần giữ không.
4. Frontend: gỡ tab "Nhật ký" (`ChangeLogTab`, `changeLogApi`, kiểu dữ liệu, chữ trong messages) và quyền hiển thị tab đó.
5. Cập nhật `live-schema.reference.txt`, script deploy và rollback tương ứng.
6. Cập nhật `docs/architecture.md`, `module-boundaries.md`, `development-guide.md` (ba bản, và bản tiếng Việt).

## 8. Giao diện và hướng dẫn sử dụng

- Trang mới `/audit`, mục menu "Nhật ký thay đổi" (cần `AUDIT.ACCESS` và `AUDIT.VIEW`) nằm ngay dưới "Quản trị hệ thống". Hai nguồn trong một trang: "Nghiệp vụ" (bảng `AuditEntry`) và "Phân quyền và thành viên" (đọc từ auth service, chỉ hiện cho người đã có quyền xem lịch sử đó ở auth service). Bảng có lọc ngày, module, đối tượng, người làm, nhân viên, đơn vị; mở dòng để xem trước và sau.
- Danh mục chữ tiếng Việt cho quyền `AUDIT.*` ở `permissionCatalogVi.ts`.
- **Hướng dẫn sử dụng:** thêm mục `audit` vào `src/shared/guides/pageGuides.ts` khi làm trang. Hai module đang thiếu hướng dẫn đã được bổ sung xong: `employees` (Quản lý nhân sự) và `work-schedule` (Lịch làm nhân viên), gắn vào `PageHero` bằng `guide=`. Mỗi trang mới về sau phải có mục hướng dẫn mới coi là xong; sẽ ghi vào `docs/feature-development.md` như một tiêu chí hoàn thành.

## 9. Kế hoạch test

- Audit: dòng chỉ thêm được; ghi trong cùng giao dịch (lỗi thì cả hai cùng rollback); lọc theo phạm vi đơn vị; dòng không có đơn vị chỉ hiện với phạm vi tất cả; tenant khác không thấy; cắt JSON dài.
- Thông báo: nhân viên có tài khoản nhận một thông báo gộp; không có tài khoản thì không; người tự làm không tự nhận; đích đến lưu đúng; handler cũ không đổi hành vi.
- WorkSchedule: các test hiện có vẫn đạt sau khi đổi sang `IAuditTrail`; mọi hành động vẫn tạo đúng dòng nhật ký.
- `ModuleBoundaryTests` và `CatalogArchitectureTests` cập nhật cho module Audit.
- Frontend: kiểm tra danh sách đường dẫn cho phép; model lọc; `tsc`, lint, vitest.

**Tiến độ nối module (sau Gate I):** Organization đã nối xong (vị trí, nhân viên, phân công, nhập giáo viên; đổi phân công thông báo cho nhân viên, đích `/employees`; test trong `SaveAssignmentTests`). Timesheet (chốt công: gửi, chốt, mở lại, ngày chốt) và Payroll (duyệt, thanh toán, hủy duyệt, hủy thanh toán, đổi KPI) đã nối xong, không thêm thông báo vì các handler này đã tự thông báo. Còn lại: buổi dạy và lịch dạy, mức lương, tiêu chí và thang KPI, thuế, doanh thu.

## 10. Migration, triển khai và rollback

- Migration `AddAudit`: tạo `AuditEntries` và thêm hai cột vào `Notifications`. Chỉ thêm, không đụng dữ liệu hiện có.
- Script deploy idempotent trong `database/deploy/`, script rollback trong `docs/plans/03-audit-notification-rollback.sql` (xóa bảng, bỏ hai cột, xóa dòng lịch sử migration).
- Tôi không chạy migration trên database thật; bạn chạy trên bản sao trước.

## 11. Thứ tự thực hiện sau khi duyệt (Gate I)

1. Module Audit: entity, bảng, cổng, API, catalog, test.
2. Thông báo có đích đến (backend và chuông ở frontend).
3. Chuyển WorkSchedule sang `IAuditTrail`, gỡ nhật ký riêng (backend, frontend, DB, tài liệu).
4. Thông báo cho nhân viên với WorkSchedule.
5. Trang `/audit`, hướng dẫn sử dụng, tài liệu.
6. Báo cáo Gate I, dừng chờ nghiệm thu. Nối Organization, Payroll, Timesheet là các lượt riêng sau đó.

## 12. Câu hỏi cần bạn chốt

| # | Câu hỏi | Đề xuất |
|---|---|---|
| Q1 | Phạm vi lần này | Chỉ mục 11 bước 1–6 (Audit + thông báo + WorkSchedule) |
| Q2 | Thông báo email | Chỉ chuông, không email, cho thay đổi lịch |
| Q3 | Danh sách sự kiện có thông báo | Như bảng ở mục 5 |
| Q4 | Nhật ký WorkSchedule cũ | **Đã chọn:** đã chạy `AddWorkSchedule`, dùng migration mới `AddAudit` |
| Q5 | Ai xem nhật ký | `AUDIT.VIEW` theo đơn vị; nhân viên không xem nhật ký người khác |
| Q6 | "Lịch sử thay đổi" của phân quyền ở auth service | **Đã chọn:** gom về một chỗ (màn `/audit`) |
| Q7 | Vị trí menu | **Đã chọn:** ngay dưới "Quản trị hệ thống" |

## 13. Tiêu chí hoàn thành

- `dotnet build` và `dotnet test` sạch; `tsc`, lint, vitest sạch; auth service test sạch sau khi đồng bộ catalog.
- Không còn nhật ký riêng của module nào trong code, DB và giao diện.
- Một thay đổi lịch làm của nhân viên có tài khoản tạo đúng một dòng nhật ký và một thông báo; bấm thông báo mở đúng trang.
- Trang `/audit` và hai trang đã bổ sung đều có hướng dẫn sử dụng.
- Tài liệu cập nhật, script deploy và rollback có sẵn, chưa chạy trên DB thật.
