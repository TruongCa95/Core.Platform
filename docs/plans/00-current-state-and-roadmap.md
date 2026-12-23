# Gate 0 — Hiện trạng và lộ trình mở rộng HR cho trung tâm giáo dục

Trạng thái: **Gate 0 đã được duyệt** (2026-12-22). Đã cập nhật theo câu trả lời Q1–Q6 (2026-12-21) và Q1b, Q2b, Q5b (2026-12-22), xem mục 8. Đây là kết quả khảo sát chỉ đọc, không sửa code, schema hay cấu hình. Không đọc dữ liệu dòng của database nào.

Yêu cầu gốc: [docs/task/README.md](../task/README.md) và sáu file `01`–`06` cùng thư mục. README ghi đường dẫn `docs/tasks/`, còn thư mục thật là `docs/task/`, và thư mục này chưa được commit (git: untracked).

Phạm vi khảo sát:

| Repo | Đường dẫn |
|---|---|
| Core.Platform (.NET 8, EF Core + MySQL) | `d:\Work\SourceCode\Core Platform\Core.Platform` |
| Auth service (Java/Spring, Flyway) | `d:\Work\SourceCode\Identity.Auth\auth-service` |
| Frontend (Next.js 15, React 19, Ant Design 5) | `d:\Work\SourceCode\timesheet-management` |

Mọi đường dẫn bên dưới tính từ thư mục gốc Core.Platform, trừ khi có ghi chú khác.

---

## 1. Tóm tắt

1. **Chưa có khái niệm "trung tâm"** ở cả ba repo. Dấu vết duy nhất:
   - `ClassRoom.Location`: chuỗi tự do, tối đa 100 ký tự.
   - `LocationEnums { None, VLB, TC }`: có vẻ là hai cơ sở được hard-code, chỉ xuất hiện trong một DTO không dùng tới.
2. **Chưa có hồ sơ nhân viên, vị trí công việc hay hợp đồng.**
   - "Giáo viên" chỉ là một user id của auth service.
   - Hiện có ba cách khác nhau để xác định ai là giáo viên:
     - theo mã role ở frontend;
     - theo người giữ quyền `TIMESHEET.SUBMIT`;
     - theo người có buổi dạy trong tháng.
3. **Phân quyền chỉ có một chiều là tenant.**
   - Auth service (`UserRoles`, `Permissions.Scope = TENANT|PLATFORM`) không có cột trung tâm hay phạm vi nào.
   - Snapshot quyền mà Core nhận được chỉ là tập mã quyền.
   - Phạm vi dữ liệu hiện chỉ có hai mức: của mình, hoặc tất cả (`TIMESHEET.VIEW_ALL`).
   - Lịch dạy, học sinh và lớp chưa giới hạn phạm vi trong tenant.
4. **Tách dữ liệu theo tenant đã xong ở mức code nhưng chưa áp dụng lên database thật.**
   - Migration `AddTenantIsolation` và script gán dữ liệu cũ đã có.
   - Các gate trong [ownership-register.md](../authorization/ownership-register.md) chưa được ký.
   - Collation lệch đang chặn foreign key tổng hợp `(TenantId, Id)`.
   - Đây là điều kiện tiên quyết cho Phase 1.
5. **Lịch dạy và buổi dạy không có khóa liên kết.**
   - Buổi dạy (`TimeSheets`) được tạo đồng bộ ngay trong request tạo hoặc sao chép lịch, bằng cách chép buổi gần nhất của lớp. Không có khóa nguồn, không có unique key; sửa và xóa lịch đoán buổi dạy theo "cùng lớp và cùng ngày".
   - Điều này trái với bất biến 5 ("idempotent, theo dõi nguồn") và phải xử lý trước Phase 3.
6. **Bảng đơn giá chưa có phiên bản theo ngày hiệu lực.**
   - Đơn giá buổi dạy (`Salaries`: Level × số học sinh) không có phiên bản.
   - Lương được tính lại mỗi lần xem cho tới khi duyệt, nên đổi đơn giá sẽ làm thay đổi các tháng chưa duyệt.
   - Hệ số KPI bị hard-code trong code; `KPIScale.Factor` không được dùng.
   - Cả hai điểm này trái với bất biến 7 và cần quyết định trước Phase 4.
7. **Không có background job hay chức năng export** nào trong toàn bộ solution. Mọi xử lý đều chạy trong request.

---

## 2. Hiện trạng chi tiết

### 2.1 Kiến trúc và quyền sở hữu bảng

- Modular monolith gồm các module Classroom, Student, Timesheet, Payroll, Notification. Ranh giới module được kiểm tra bởi `Tests/TimeSheetManagement.Tests/Architecture/ModuleBoundaryTests.cs`; bảng sở hữu xem tại [module-boundaries.md](../reference/module-boundaries.md).
- Hướng tham chiếu giữa các module:
  - Timesheet → Classroom, Payroll, Student
  - Payroll → Classroom
  - Classroom và Notification không tham chiếu module nào.
- Mọi entity kế thừa `SharedKernel/Domain/BaseEntity.cs` gồm: Id (Guid), TenantId, IsActive, trường audit.
- Một handler gọi đúng một lần `IUnitOfWork.CompleteAsync`. Dữ liệu chạy ngược hướng tham chiếu đi qua port trong `Contracts`. Thay đổi lan sang module khác đi qua event MediatR.
- Thư mục `Modules/Auth`, `Modules/Course`, `Modules/Teacher` chỉ còn `bin/obj`, không có source.

### 2.2 Danh tính người dùng

- `BuildingBlocks/Identity/IUserDirectory.cs`:
  - `DirectoryUser(Id, Username, Email, DisplayName)`, `DirectoryRole(Code, Name)`.
  - Các truy vấn: theo id, theo quyền (`GetByPermissionAsync`), theo role.
- Implementation là `Infrastructure/Identity/AuthServiceUserDirectory.cs`. Nó gọi `/internal/directory/tenants/{tenantId}/...` của auth service.
- Auth service, các bảng chính:
  - `Users`: TenantId, Username, Email (unique theo tenant), FirstName, LastName, PhoneNumber, TimeZone, cờ trạng thái.
  - `roles`: Code, unique theo tenant.
  - `UserRoles`: khóa (UserId, RoleId).
  - `RolePermissions`.
  - Định nghĩa: `auth-service/src/main/resources/db/migration/V1..V7`.
- Không có bảng hay cột nào về vị trí công việc, phòng ban hay trung tâm.
- Teacher id được lưu ở `ClassRoom.TeacherId`, `TimeSheetSchedule.TeacherId`, `ClassRoomTimeSheet.TeacherId` (giáo viên dạy thay), `TimesheetSubmission.TeacherId`, `PayrollPayment.TeacherId` và `TeacherTaxProfile.TeacherId`.
  - Các cột này không có foreign key. Id được kiểm tra qua `UserReferenceBehavior` + `IReferencesUsers` (`BuildingBlocks/Behaviors/UserReferenceBehavior.cs`).

### 2.3 Phân quyền

- Mỗi endpoint đi qua `[HasPermission(code)]`. `PermissionPolicyProvider` ghép các yêu cầu: Bearer, `TenantAccessRequirement` (danh sách tenant tạm được phép), rồi `ModuleAccess` hoặc `Permission`.
- Snapshot quyền lấy từ `POST internal/authz/context` (`AuthorizationContext`: TenantId, UserId, Version, Permissions, Roles) và có kiểm tra version.
  - Phía auth service: `AuthorizationContextService.contextFor` / `holdersOf`.
  - Role ADMIN hệ thống nhận mọi quyền phạm vi TENANT.
- Mã quyền hiện có:
  - CLASSROOM, STUDENT: ACCESS, VIEW, CREATE, UPDATE, DELETE
  - TIMESHEET: ACCESS, VIEW, VIEW_ALL, CREATE, UPDATE, DELETE, SCHEDULE_VIEW, SCHEDULE_MANAGE, CLOSING_VIEW, SUBMISSION_VIEW, PERIOD_LOCK\*, SUBMIT, FINALIZE\*, REOPEN\*, LOCKED_EDIT
  - PAYROLL: ACCESS, KPI_VIEW, KPI_MANAGE\*, KPI_APPROVE\*, KPI_CONFIG_VIEW, KPI_CONFIG_MANAGE\*, SALARY_RATE_VIEW, SALARY_RATE_MANAGE\*, TAX_VIEW, TAX_MANAGE\*, TAX_PROFILE_MANAGE\*, PAYMENT_VIEW, PAYMENT_APPROVE\*, PAYMENT_MARK_PAID\*, REVENUE_VIEW, REVENUE_MANAGE\*
  - NOTIFICATION: ACCESS, ANNOUNCEMENT_VIEW, ANNOUNCEMENT_SEND, ANNOUNCEMENT_RECALL
  - \* = high-risk, được kiểm tra lại trước khi lưu (`HighRiskCommitCheck`).
- Phạm vi dữ liệu:
  - `UserContextQuery.IsFullAccess` mặc định là `true`, kèm ghi chú "until data scopes (Phase 5)".
  - Chỉ danh sách chấm công dùng `VIEW_ALL`.
  - Ghi chấm công kiểm tra quyền sở hữu tại `Modules/Timesheet/Application/Services/TimesheetLockGuard.cs`.
  - Lịch dạy để mở, có TODO tại `GetListTimeSheetScheduleQueryHandler.cs`.
- Các quyết định phân quyền đang chờ:
  - Mức role, quyền GRANT/DENY riêng cho từng user, `TIMESHEET.TEACH` (đề xuất C3).
  - Phạm vi ALL/OWN/ASSIGNED/LOCATION được để dành cho một "Phase 5" của lộ trình phân quyền trước đó.
  - Nguồn: [analysis-role-hierarchy-and-user-permissions.md](../authorization/analysis-role-hierarchy-and-user-permissions.md), [role-mapping-template.md](../authorization/role-mapping-template.md).

### 2.4 Tách dữ liệu theo tenant (giữ nguyên, không thiết kế lại)

- Cài đặt tại `Infrastructure/Database/TenantIsolation.cs`:
  - query filter theo tenant;
  - tự gán tenant cho dòng mới;
  - chặn dòng khác tenant và foreign key một cột trỏ sang tenant khác.
- `TenantMiddleware` lấy tenant từ claim `tenant_id`.
- `TenantInitializer` + `Seeds/TenantDefaults.cs` tạo danh mục mặc định cho tenant mới.
- Bảo vệ tạm thời: `Security:InterimAllowedTenantIds`, cấu hình bắt buộc (`Core.Platform/Program.cs`).
- Migration `20261217081404_AddTenantIsolation` và `database/maintenance/assign_existing_data_to_tenant.sql` **chưa chạy trên database thật**; các gate 1–5 của ownership register chưa ký. Chưa kiểm chứng được qua database, vì không có quyền đọc.
- Theo [schema-reconciliation.md](../reference/schema-reconciliation.md) (Finding 3), một số cột `char(36)` dùng `utf8mb4_0900_ai_ci` trong khi khóa chính dùng `ascii_general_ci`. Vì vậy chưa tạo được foreign key tổng hợp theo tenant.

### 2.5 Lịch dạy (Teaching Schedule)

- `TimeSheetSchedule` (bảng `timesheetschedules`) gồm: ClassroomId, TeacherId, ScheduledDate, StartTime, EndTime, RoomName?, Note?, Status (int, không có enum, chỉ để hiển thị).
- Mỗi dòng là một buổi đã có ngày cụ thể. Không có mẫu lặp hằng tuần; "hằng tuần" chỉ là lệnh sao chép tuần (`CloneWeekTimeSheetScheduleCommand`).
- **Tự tạo buổi chấm công:**
  - `Modules/Timesheet/Application/Helpers/TimeSheetScheduleHelper.cs` (`CreateAutoTimeSheetAsync`) được gọi khi tạo, sao chép và sửa lịch.
  - Nó chép buổi `ClassRoomTimeSheet` mới nhất của lớp: số học sinh, mô tả, danh sách học sinh dưới dạng review trống.
  - Lớp chưa có buổi nào trước đó thì không tạo buổi chấm công.
- **Không có khóa nguồn hay unique key.**
  - Sửa và xóa lịch tìm buổi dạy theo cùng lớp và cùng ngày.
  - Tạo lịch không kiểm tra trùng; sao chép chỉ bỏ qua bản trùng khi bật `SkipDuplicates`.
- **Xóa lịch:**
  - Lịch bị xóa mềm.
  - Buổi chấm công, các liên kết và review bị **xóa cứng**.
  - Không kiểm tra ngày quá khứ, không đi qua `TimesheetLockGuard`.
  - Đây là rủi ro sẵn có: có thể xóa buổi của tháng đã chốt.
- **Dạy thay:** `ClassRoomTimeSheet.TeacherId` chỉ được ghi khi khác giáo viên của lớp.

### 2.6 Chấm công giáo viên và chốt tháng

- Xác nhận "đã dạy xong":
  - Ghi `TimeSheet.CompletedAt/CompletedBy` (`Modules/Timesheet/Application/Services/SessionCompletion.cs`).
  - Chỉ xác nhận được từ ngày dạy (theo giờ Việt Nam) cho tới khi tháng của người sở hữu buổi bị đóng.
- Khóa tháng: `TimesheetPeriod.LockAt` theo tenant và tháng, quyền `TIMESHEET.PERIOD_LOCK`.
- `TimesheetSubmissionStatus { Submitted=1, Finalized=2, Reopened=3 }`, theo giáo viên và tháng. Không có dòng nghĩa là đang mở.
- Luồng trạng thái hiện tại:

```text
(mở) ──teacher Submit (cần LockAt đã đặt)──> Submitted
bất kỳ ──admin Finalize (TIMESHEET.FINALIZE)──> Finalized      (không kiểm tra trạng thái trước)
bất kỳ ──admin Reopen (TIMESHEET.REOPEN)──> Reopened            (bị chặn nếu đã có PayrollPayment)
```

- Không có bước "quản lý duyệt từng buổi". Việc duyệt diễn ra ở mức tháng (Finalize), còn bằng chứng từng buổi là `CompletedAt` do giáo viên tự xác nhận. Phase 3 phải ánh xạ đúng mô hình này, không giả định là đã có duyệt từng buổi.

### 2.7 Đơn giá buổi dạy (bất biến 8)

- "Loại lớp" trong yêu cầu, trong code là `ClassRoom.Level` (`LevelEnums`: PrimarySchool, SecondarySchool, HighSchool, Other).
  - Level được đóng băng lên buổi đã dạy khi lớp đổi level (`ClassRoomTimeSheet.Level`, event `ClassroomLevelChanged` → `FreezeLevelOfTaughtSessions`).
  - Không có trường "class type" riêng.
- Bảng đơn giá `Salaries(Level, NumberOfStudent, Money decimal(18,4))`, **không có ngày hiệu lực**.
  - Tra cứu tại `Modules/Payroll/Contracts/SessionRates.cs` (`For`): khớp đúng số học sinh, chặn trên ở số lớn nhất của level đó, trả 0 nếu không có đơn giá.
- **Số học sinh dùng để tính là `ClassRoomTimeSheet.NumberOfStudent` của từng buổi**, tức số học sinh ghi nhận tại buổi đó.
  - Validator (`TimesheetStudentCountRules`) bắt buộc: ≥ 1, bằng số review, ≤ sĩ số lớp, mọi học sinh đang ghi danh.
  - Đây không phải sĩ số ghi danh. Phải giữ nguyên ngữ nghĩa này.
- Hệ số KPI theo lớp và tháng:
  - Lấy từ `TeacherClassMonthlyKPIs` đã duyệt.
  - Hệ số hard-code trong `CalculationSalaryService.CalculateKi`: A+ 1.4, A 1.25, B+ 1.1, C 0.8, D 0.65, mặc định 1.0.
- Công thức (`Modules/Payroll/Application/Services/MonthlyPayrollCalculator.cs`):
  - Mỗi lớp: Σ(đơn giá × hệ số KPI) + Σ phụ cấp.
  - Gross: tổng các lớp.
  - Thuế: tính trên gross của cả tháng.
  - Chỉ thuế được làm tròn (2 chữ số, AwayFromZero).
  - Trang Chấm công dùng cùng `SessionRates`; `PayrollPaymentTests.PayIsComputedLikeTheTimesheetPage` giữ cho hai nơi không lệch nhau.
- Chỉ buổi đã xác nhận (`CompletedAt != null`) mới được tính lương (`PayrollTimesheetSource`).

### 2.8 Thanh toán lương, thuế, điều chỉnh

- `PayrollPayment`, unique theo (TeacherId, Year, Month):
  - Không có dòng = chờ duyệt; `Approved=1`; `Paid=2`.
  - Lúc duyệt, đóng băng BaseGross/BaseTax, Gross/Tax/Net và `LinesJson`. Lúc đánh dấu đã trả, đóng băng PaidGross/PaidTax/PaidNet.
  - Được duyệt khi giáo viên đã Submitted hoặc Finalized. Net âm bị từ chối.
- **Rút duyệt xóa cứng payment và mọi khoản điều chỉnh.** Không còn lịch sử nào ngoài các trường audit.
  - Bất biến 6 cần dấu vết điều chỉnh có kiểm toán. Phase 5 phải xử lý điểm này.
- `PayrollAdjustment`:
  - Stage: Approval/Payment.
  - Kind: Bonus/Penalty/AddBack/Deduction.
  - Target: Gross (tính lại thuế) hoặc Net.
- Thuế:
  - `ITaxService.ResolveAsync`: profile của giáo viên theo tháng (`TeacherTaxProfile`) → loại hợp đồng thuế (`TaxContractType`) → `TaxRule` có phiên bản theo tháng (Flat/Threshold/Progressive). Không có rule thì dùng flat 2%.
  - Đổi phiên bản bị chặn nếu làm thay đổi tháng đã khóa.
- Doanh thu (`RevenueEntry`) nhập tay theo tháng, có thể gắn lớp.
- Chưa có: bảo hiểm xã hội, phúc lợi, chuyển khoản ngân hàng, làm thêm giờ theo luật.

### 2.9 Job, báo cáo, export

- Không có `IHostedService`/`BackgroundService`/Hangfire/Quartz và không có thư viện Excel/CSV. Báo cáo là các query JSON (payroll report, revenue report, teacher report).

### 2.10 Frontend

- Next 15 App Router, Ant Design 5, dayjs, axios.
- Các route: `dashboard` (lịch dạy), `timesheets`, `students`, `classrooms`, `teacher-report`, `payroll-report`, `revenue-report`, `salary`, `kpi`, `tax`, `announcements`, `admin-management`, `profile`, `platform`.
- Hiển thị menu theo quyền tại `src/layout/AppShell.tsx`. Quyền lấy từ `GET /api/authorization/me` (`src/features/auth/context/AuthContext.tsx`).
- **Không có thư viện lịch.**
  - Lịch tuần là lưới tự viết bằng antd: `src/features/schedule/components/WeekTimetable.tsx`, `ScheduleCard`, `ScheduleFormModal`, `CopyWeekModal`.
  - Phase 2 nên dùng lại các component này.
- Danh sách giáo viên lấy từ `/admin/users/directory`, lọc theo mã role `TEACHER` / `TEACHING_ASSISTANT` (`src/features/teacher/model/mappers.ts`).

### 2.11 Test hiện có (regression cần giữ)

- Timesheet: `TimesheetClosingHandlerTests`, `TimesheetLockRulesTests`, `TimesheetOwnershipTests`, `SessionCompletionTests`, `TimesheetStudentCountRulesTests`, `CloneWeekTimeSheetScheduleCommandHandlerTests`.
- Payroll: `PayrollPaymentTests` (18), `KpiChangeRequestTests` (13), `TaxTests` (20), `CalculationSalaryServiceTests`.
- Kiến trúc và bảo mật: `ModuleBoundaryTests`, `TenantIsolationTests` (12), `UserReferenceBehaviorTests`, `PhaseTwoEnforcementTests`, `PhaseSSecurityTests`, `TimesheetViewScopeTests`, `CatalogExportTests`.
- Schema: `SchemaReconciliationTests` (cần MySQL).
- **Còn thiếu**:
  - test trực tiếp cho `SessionRates.For` theo Level × số học sinh (mới chỉ được bao gián tiếp qua `PayrollPaymentTests`);
  - test cho tạo và xóa lịch (ngoài phần sao chép tuần).
  - Cả hai cần bổ sung **trước** khi sửa các khu vực này.

---

## 3. Khoảng trống theo từng phase

| Phase | Yêu cầu | Hiện trạng | Khoảng trống chính |
|---|---|---|---|
| 1. RBAC theo trung tâm | Trung tâm; nhân viên dùng chung trong tenant; phân công theo trung tâm/vị trí có hiệu lực; quyền theo trung tâm | Không có trung tâm, nhân viên, vị trí; quyền chỉ theo tenant | Entity Center, Employee, Assignment; thêm chiều trung tâm vào phân quyền, cần sửa cả auth service hoặc thêm lớp trong Core; gắn trung tâm cho Classroom và dữ liệu con; chặn IDOR |
| 2. Lịch làm việc | Ca làm, phân ca, lặp tuần, ngoại lệ, cảnh báo trùng với lịch dạy | Chỉ có lịch dạy theo lớp, không lặp | Domain mới hoàn toàn; chưa có module nghỉ phép/ngày lễ |
| 3. Chấm công hợp nhất | Nguồn (dạy, ca, cố định, thủ công), khoảng dự kiến/thực tế, máy trạng thái, idempotent | Buổi dạy không có khóa nguồn; duyệt theo tháng, không theo buổi; không có giờ thực tế | Khóa nguồn và unique key; bảng chấm công chung hoặc lớp bao quanh; ánh xạ trạng thái; audit |
| 4. Chính sách lương | PER_SESSION, FIXED_SALARY, FIXED_PLUS_EXCESS, định mức, thiếu/vượt định mức, thứ tự ưu tiên | Chỉ có theo buổi; đơn giá không có phiên bản; KPI hard-code | Thỏa thuận lương có hiệu lực; phiên bản đơn giá; snapshot; quyết định nghiệp vụ |
| 5. Bảng lương | Một bảng lương cho mỗi nhân viên mỗi kỳ ở cấp tenant, có dòng theo trung tâm/vị trí; draft → reviewed → approved → finalized; đảo bút toán | `PayrollPayment` theo giáo viên và tháng, Approved/Paid, `LinesJson` theo lớp; rút duyệt xóa cứng | Dòng lương có trung tâm/vị trí; trạng thái mới; đảo bút toán thay cho xóa; xem trước tính lại |
| 6. Hợp đồng | Hợp đồng, phụ lục, file, hết hạn | Không có (chỉ có loại hợp đồng thuế) | Toàn bộ; lưu trữ file; câu hỏi pháp lý |

---

## 4. Rủi ro

| # | Rủi ro | Mức | Giảm thiểu |
|---|---|---|---|
| R1 | Tách tenant chưa áp dụng trên database thật; thêm trung tâm trước khi xong sẽ chồng hai đợt backfill lên nhau | Cao | Đặt việc hoàn tất backfill tenant (theo ownership register) làm điều kiện vào Phase 1 |
| R2 | Collation lệch chặn foreign key tổng hợp tenant/trung tâm | Trung bình | Migration chuyển collation riêng, có kiểm tra orphan và định dạng GUID, được duyệt riêng |
| R3 | Trung tâm cần có mặt trong phân quyền ở auth service (Java); sửa hai repo, đổi API `internal/authz/context` và cách cache theo version | Cao | Chọn phương án ở Q3 trước khi lập kế hoạch Phase 1; giữ tương thích ngược (quyền phạm vi tenant vẫn chạy như cũ) |
| R4 | Gán trung tâm cho lớp cũ: `Location` là chuỗi tự do, có thể sai chính tả, rỗng hoặc mơ hồ | Trung bình | Báo cáo các giá trị khác nhau (người dùng tự chạy SQL), lập bảng ánh xạ có người ký, liệt kê dòng mơ hồ; không tự đoán |
| R5 | Đổi đơn giá hiện làm thay đổi các tháng chưa duyệt (tính khi xem) | Trung bình | Thêm phiên bản đơn giá theo ngày hiệu lực ở Phase 4, kiểm tra lại toàn bộ đơn giá |
| R6 | Xóa lịch xóa cứng buổi chấm công, kể cả tháng đã chốt | Trung bình (đã có sẵn) | Sửa trong Phase 3, hoặc sớm hơn nếu bạn muốn (Q12) |
| R7 | Ba định nghĩa "giáo viên" khác nhau; thêm "vị trí" có thể tạo định nghĩa thứ tư | Trung bình | Phase 1 chốt một nguồn duy nhất (phân công vị trí) và dần thay các chỗ khác |
| R8 | Hợp nhất chấm công có thể làm đổi ID hoặc ngữ nghĩa của `TimeSheets` mà frontend, bảng lương và KPI đang dùng | Cao | Không di chuyển `TimeSheets`: thêm lớp chấm công trỏ tới nguồn (xem 5.3) |
| R9 | Bảo hiểm, làm thêm giờ, thuế TNCN theo luật Việt Nam chưa được kiểm chứng | Cao | Không tự tính; chỉ để điểm tích hợp hoặc nhập tay cho tới khi có quy tắc đã được thẩm định |
| R10 | Hợp đồng lưu file chứa dữ liệu cá nhân nhạy cảm (quy định tổ chức về dữ liệu cá nhân) | Cao | Phase 6 quyết định lưu trữ, mã hóa, thời gian lưu và quyền tải xuống trước khi code |

---

## 5. Chiến lược dữ liệu (định hướng, chưa phải thiết kế)

### 5.1 Trung tâm và nhân viên

- Module mới (tên tạm: **Organization**) sở hữu các bảng:
  - `Centers`: theo tenant, Code unique theo tenant.
  - `Employees`: một dòng cho mỗi người trong tenant. Có `UserId` (tùy chọn hay bắt buộc: xem Q2), unique (TenantId, UserId).
  - `Positions`: danh mục vị trí theo tenant (TEACHER, RECEPTIONIST, ...).
  - `EmployeeAssignments`: EmployeeId, CenterId, PositionId, EffectiveFrom, EffectiveTo; cho phép trùng thời gian.
- Classroom và Timesheet đọc các bảng này qua `Organization.Contracts`. Hướng tham chiếu mới không tạo vòng: mọi module có thể tham chiếu Organization, còn Organization không tham chiếu ai.
- Vị trí là dữ liệu HR và **không cấp quyền gì**. Quyền vẫn nằm ở role/permission.
- Gắn trung tâm theo cây sở hữu:
  - Thêm `CenterId` vào `Classrooms`. Lịch dạy, buổi dạy và KPI lấy trung tâm theo lớp, không cần cột riêng; chỉ thêm khi cần snapshot (lớp đổi trung tâm).
  - `RevenueEntry` cần `CenterId` cho phần doanh thu "toàn trung tâm".
  - Không thêm `CenterId` vào các danh mục chung của tenant (thuế, KPI) khi chưa có quyết định ở Phase 4.
- Backfill:
  - Tạo trung tâm theo bảng ánh xạ `Location → Center` đã được ký.
  - Mỗi giáo viên đang có lớp → một Employee và các Assignment (TEACHER) ở các trung tâm của lớp mình dạy, từ ngày bắt đầu là buổi dạy đầu tiên.
  - Lớp không ánh xạ được thì đưa vào danh sách chờ xử lý, không gán mặc định.

### 5.2 Phân quyền theo trung tâm

Hai phương án, sẽ so sánh kỹ trong kế hoạch Phase 1 (Q3):

- **A. Phạm vi gán role nằm ở auth service** (đề xuất):
  - Thêm `CenterId` (null = toàn tenant) vào `UserRoles`, hoặc một bảng `UserRoleScopes`.
  - Context trả về quyền theo từng trung tâm.
  - Ma trận quyền vẫn có một nguồn duy nhất, áp dụng được cho cả `holdersOf` (ai giữ quyền ở trung tâm X).
  - Đổi lại phải sửa hai repo.
- **B. Phạm vi trung tâm nằm ở Core**:
  - Quyền vẫn theo tenant. Core có bảng `CenterAccessGrants(UserId, CenterId)` giới hạn dữ liệu được thấy.
  - Nhanh hơn, nhưng gánh nặng "quyền ở đâu" bị chia đôi, và `holdersOf` (gửi thông báo cho người duyệt) không biết tới trung tâm.

Với cả hai phương án, mọi truy vấn và lệnh có phạm vi trung tâm đều lọc phía backend. Lọc dựa trên trung tâm của bản ghi (lấy từ lớp), không dựa trên tham số từ client.

### 5.3 Chấm công hợp nhất

- Giữ nguyên `TimeSheets`/`ClassRoomTimeSheets` và ID của chúng.
- Thêm `AttendanceRecords`, khóa nguồn unique `(TenantId, SourceType, SourceId, OccurrenceDate, EmployeeId)`.
  - Buổi dạy là một nguồn (`SourceType = TeachingSession`, `SourceId = TimeSheet.Id`).
  - Ca làm là một nguồn khác.
- Trước đó phải thêm `ScheduleId` vào `TimeSheets` và backfill theo "cùng lớp và cùng ngày". Các trường hợp mơ hồ (nhiều lịch hoặc nhiều buổi cùng ngày) được liệt kê để duyệt.

### 5.4 Tiền và phiên bản

- Đơn giá, thỏa thuận lương và chính sách có `EffectiveFrom`.
- Mỗi dòng lương lưu snapshot đầu vào: đơn giá, Level, số học sinh, hệ số, chính sách và lý do.
- Mọi số tiền dùng `decimal`. Quy tắc làm tròn được chốt ở Phase 4/5.

---

## 6. Thứ tự phụ thuộc và lộ trình đề xuất

```text
P0  Điều kiện tiên quyết (không phải phase HR, nhưng chặn Phase 1)
    a. Hoàn tất ownership register, chạy AddTenantIsolation + backfill trên DB thật (theo gate 1–5)
    b. Migration chuyển collation các cột char(36) (Finding 3)
    c. Bổ sung regression test: SessionRates.For, tạo/xóa lịch
        │
P1  Trung tâm, nhân viên, vị trí, phân công; phân quyền theo trung tâm; CenterId trên Classroom
        │
P2  Ca làm và lịch làm việc ──┐
        │                     │ (P4 có thể bắt đầu phần "thỏa thuận lương + phiên bản đơn giá"
P3  Chấm công hợp nhất   ◄────┘  song song với P2/P3, sau khi duyệt)
        │
P4  Chính sách lương, định mức dạy
        │
P5  Bảng lương (mở rộng PayrollPayment hoặc thay bằng PayrollStatement)
        │
P6  Hợp đồng (mở rộng thỏa thuận lương của P4, không tạo bản trùng)
```

Ghi chú:
- P0a/P0b là thay đổi database thật và cần bạn duyệt riêng. Mình sẽ không chạy chúng trên database thật; mình chỉ chuẩn bị script và hướng dẫn.
- Mỗi phase vẫn đi qua Gate P và Gate I theo README.

---

## 7. Câu hỏi nghiệp vụ cần trả lời

**Cần trả lời trước khi lập kế hoạch Phase 1:**

1. **Q1 — Danh sách trung tâm:** Hiện có những trung tâm nào? `VLB` và `TC` trong `LocationEnums` có phải là hai cơ sở không? Giá trị `ClassRoom.Location` có tương ứng với trung tâm không? Mình có thể đưa bạn câu SQL đếm các giá trị khác nhau để bạn tự chạy.
2. **Q2 — Nhân viên có tài khoản không?** Mọi nhân viên (lễ tân, kế toán, ...) có tài khoản đăng nhập trong auth service không, hay có người chỉ có hồ sơ HR mà không đăng nhập?
3. **Q3 — Phạm vi trung tâm đặt ở đâu?** Chọn phương án A (auth service, đề xuất) hay B (Core), xem mục 5.2. Phương án A cần sửa repo `Identity.Auth`.
4. **Q4 — Quyết định phân quyền đang treo:** Quyết định `TIMESHEET.TEACH` (C3) có được thay bằng "phân công vị trí TEACHER" không, hay vẫn cần một capability riêng?
5. **Q5 — Thứ tự với tenant backfill:** P0a (chạy tách tenant trên DB thật) có được làm trước Phase 1 không, và ai là người duyệt thứ hai?
6. **Q6 — Phân quyền theo trung tâm:** Có vai trò nào cần nhìn nhiều trung tâm nhưng không phải toàn tenant (ví dụ quản lý vùng)? Quản lý trung tâm có được xem lương của giáo viên dạy ở trung tâm mình nhưng có hợp đồng chính ở trung tâm khác không?

**Cần trả lời trước Phase 2–3:**

7. **Q7 — Nghỉ phép và ngày lễ:** Hiện quản lý ở đâu (hệ thống khác, Excel)? Có cần module nghỉ phép không, hay chỉ đánh dấu ngoại lệ trên lịch?
8. **Q8 — Ai xác nhận giờ làm thực tế** của ca (nhân viên tự xác nhận giống "đã dạy xong", quản lý duyệt, hay máy chấm công)? Có thiết bị chấm công cần tích hợp không?
9. **Q9 — Duyệt từng buổi dạy:** Hiện chỉ có xác nhận của giáo viên và chốt theo tháng. Có cần thêm bước quản lý duyệt từng buổi không, hay giữ nguyên?

**Cần trả lời trước Phase 4–5** (sẽ được hỏi chi tiết ở Gate P, liệt kê trước để chuẩn bị):

10. **Q10 — Định mức dạy:** Tính theo tháng dương lịch? Đơn vị là buổi hay giờ? Nhân viên vào hoặc nghỉ giữa tháng thì xử lý thế nào? Buổi dạy thay, buổi hủy có được tính không? Buổi vượt định mức được chọn theo thứ tự thời gian?
11. **Q11 — Hệ số KPI và bảng đơn giá:** Có chuyển hệ số KPI đang hard-code sang `KPIScale.Factor` (cấu hình được theo tenant) không? Có thêm phiên bản theo ngày hiệu lực cho bảng đơn giá không (sẽ thay đổi màn "Khung lương")?
12. **Q12 — Lỗi xóa lịch:** Có sửa ngay lỗi xóa lịch xóa cứng buổi chấm công của tháng đã chốt (R6), tách khỏi lộ trình, không?
13. **Q13 — Phạm vi pháp lý:** Phạm vi là Việt Nam? Bảo hiểm xã hội và làm thêm giờ theo luật có nằm trong phạm vi không, hay chỉ ghi nhận/nhập tay?
14. **Q14 — Bảng lương nhiều vị trí:** Mỗi người có một bảng lương ở cấp tenant mỗi tháng. Thuế tính trên tổng gross của mọi vị trí và trung tâm, giống cách đang tính cho giáo viên?

**Cần trả lời trước Phase 6:**

15. **Q15 — Hợp đồng:** Có những loại hợp đồng nào (lao động, CTV, dịch vụ)? File hợp đồng lưu ở đâu (server, object storage)? Thời gian lưu giữ bao lâu, ai được tải xuống?

---

## 8. Câu trả lời đã nhận (2026-12-21) và tác động

| Câu | Trả lời | Tác động lên lộ trình |
|---|---|---|
| Q1 | Ba trung tâm: VLB (Vincom Long Biên), TC (Times City), SM (Smart City). Sau này có thể thêm trung tâm, hoặc dạy tại nhà ở các khu vực khác thay vì mở trung tâm. | `Centers` là danh mục mở, theo tenant, không hard-code (bỏ dần `LocationEnums`). Cần một loại đơn vị: **trung tâm vật lý** hay **khu vực dạy tại nhà**, xem Q1b. Backfill ánh xạ `ClassRoom.Location` → VLB/TC/SM. |
| Q2 | Không phải nhân viên nào cũng có tài khoản. Lễ tân, thư ký, ...: kế toán export bảng chấm công gửi cho người đó; nếu người đó xác nhận thì chốt công, nếu không thì … *(câu trả lời bị cắt, xem Q2b)* | `Employees.UserId` **tùy chọn**. Chấm công của người không có tài khoản do quản lý/kế toán nhập và xác nhận thay. Phase 3 cần **export bảng chấm công** (hiện chưa có export nào) và một bước "người lao động xác nhận ngoài hệ thống", được ghi lại kèm người ghi và thời điểm. |
| Q3 | Đồng ý phương án A: phạm vi trung tâm nằm ở auth service. | Phase 1 sửa cả repo `Identity.Auth`: phạm vi gán role (CenterId, null = toàn tenant), context trả quyền theo trung tâm, `holdersOf` theo trung tâm. |
| Q4 | Hiện vẫn phân quyền theo role/permission, chưa theo user; muốn biết sau này thêm theo user có được không. | Được, xem 8.1. Đề xuất: "ai là giáo viên" lấy từ **phân công vị trí TEACHER**, không tạo `TIMESHEET.TEACH`; quyền theo user (GRANT/DENY) để sau. |
| Q5 | Các bản ghi đã có TenantId. | P0a có thể đã xong ít nhất trên một database. Cần xác nhận môi trường và kiểm chứng, xem Q5b. Còn lại P0b (collation) và P0c (test). |
| Q6 | Mỗi tenant có role sysadmin riêng. | Không cần phạm vi "vùng". Hai mức: toàn tenant (sysadmin, gán role với CenterId = null) và từng trung tâm. |

### 8.1 Phân quyền theo user để sau có được không (Q4)

Được, và không phải làm lại.

- Phase 1 chỉ thêm **phạm vi vào việc gán role**: "user X giữ role R ở trung tâm C". Quyền vẫn đến từ role, giống hôm nay.
- Quyền theo user (phương án B2 trong `analysis-role-hierarchy-and-user-permissions.md`) sau này chỉ cần thêm một bảng `UserPermissionOverrides(UserId, Permission, CenterId?, GRANT|DENY)`. Bảng này được cộng hoặc trừ vào kết quả trong `contextFor`.
- Phần Core không đổi, vì Core chỉ nhận "tập quyền theo trung tâm" đã tính sẵn. Điều kiện duy nhất là Phase 1 thiết kế snapshot theo dạng `{ tenantWide: [...], byCenter: { C: [...] } }`, và mình sẽ làm như vậy.

### 8.2 Câu trả lời bổ sung (2026-12-22)

| Câu | Trả lời | Tác động |
|---|---|---|
| Q1b | Lớp dạy tại nhà vẫn do một trung tâm quản lý. Đơn giá hiện dùng chung, sau này có thể tách riêng. | Không cần đơn vị "khu vực": mọi lớp thuộc một trung tâm (`Classrooms.CenterId`). Thêm **hình thức dạy** của lớp (tại trung tâm / tại nhà) như thuộc tính của lớp. Phase 4 chừa chỗ cho đơn giá theo hình thức dạy nhưng chưa dùng; tra đơn giá giữ nguyên Level × số học sinh. |
| Q2b | Nhân viên không xác nhận bảng chấm công theo quy định thì không được thanh toán lương. Giờ làm do người có permission xếp lịch; sau này sẽ tích hợp giờ thực tế từ máy chấm công, hiện chưa có. | Giống quy tắc buổi dạy "chưa xác nhận thì không tính lương". Phase 3: giờ thực tế mặc định bằng giờ theo lịch; người có quyền ghi nhận "nhân viên đã xác nhận / không xác nhận"; chỉ bản ghi đã xác nhận mới vào lương. Nguồn "máy chấm công" là điểm tích hợp để sau, không làm bây giờ. Hạn xác nhận ("theo quy định") được hỏi ở Gate P của Phase 3. |
| Q5b | Toàn bộ dự án mới ở development, chưa lên production. | P0a coi như xong ở development. Với production, migration `AddTenantIsolation` + backfill trở thành một bước triển khai, theo gate của ownership register, khi lên production lần đầu. Backfill trung tâm của Phase 1 cũng chạy trên database development trước. |

### 8.3 Câu hỏi bổ sung (đã trả lời ở 8.2)

- **Q1b — Dạy tại nhà:** Một lớp dạy tại nhà thuộc về "khu vực" nào (ví dụ một quận), hay thuộc một trung tâm quản lý? Quản lý khu vực có phân quyền giống quản lý trung tâm không? Đơn giá có khác lớp tại trung tâm không?
- **Q2b — Khi nhân viên không xác nhận:** Câu trả lời bị cắt ở "…không thì". Khi nhân viên không xác nhận bảng chấm công thì làm gì: kế toán sửa rồi gửi lại, hay ghi nhận khiếu nại để quản lý xử lý? Kế toán là người nhập giờ làm cho các vị trí này, hay quản lý trung tâm?
- **Q5b — TenantId đã có ở database nào:** Đó là database local hay production/staging? Để chắc chắn không còn dòng nào thiếu tenant, bạn chạy bước 4 ("Verify") của `database/maintenance/assign_existing_data_to_tenant.sql`. Bước này chỉ đọc và chỉ đếm số dòng; mọi bảng phải ra 0. Sau đó mình sẽ ghi P0a là xong cho môi trường đó.

## 9. Việc chưa làm trong Gate 0

- Không sửa source, schema hay cấu hình. Chỉ tạo file này.
- Chưa xác minh database thật (đã áp dụng `AddTenantIsolation` chưa, giá trị `Location` có những gì), vì không đọc dữ liệu dòng. Các câu SQL kiểm tra sẽ được đưa cho bạn chạy khi cần.
- Chưa khảo sát `d:\Work\SourceCode\v26gfx03867-be` / `-fe`; có vẻ không liên quan, bạn xác nhận giúp.
