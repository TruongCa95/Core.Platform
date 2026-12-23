# Phase 1 — Kế hoạch: Trung tâm, nhân viên dùng chung và phân quyền theo trung tâm

Trạng thái: **kế hoạch đã duyệt** (2026-12-22). Mọi quyết định D1-1 đến D1-13 theo phương án đề xuất. Đang thực hiện (Gate I).

> **Điều chỉnh D1-14 (2026-12-22, bạn đồng ý "ok thế thì triển khai"): "trung tâm" trở thành cây đơn vị tổ chức.** Phần còn lại của tài liệu viết theo "trung tâm"; khi đọc, hiểu theo bảng sau.
>
> | Trong tài liệu | Trong code / DB |
> |---|---|
> | Center / Centers | `OrgUnit` / `OrgUnits` (cây, có `ParentId`) |
> | loại đơn vị (Trung tâm, Phòng ban...) | `OrgUnitTypes`, tenant tự khai báo, không seed |
> | UserCenterRoles | `UserUnitRoles` |
> | IsCenterScopable / CenterScope | `IsUnitScopable` / `UnitScope` |
> | CenterId | `OrgUnitId` (lớp, học viên, phân công) |
> | Flyway V8 auth | `V8__org_units_and_scoped_roles.sql` (rollback: `01-center-rbac-rollback-auth.sql`) |
>
> Quy tắc: vai trò gán tại một đơn vị có hiệu lực ở đơn vị đó và mọi đơn vị con đang hoạt động; quyền tính riêng theo từng (mã, đơn vị), không trộn giữa các đơn vị (người ở phòng Giáo viên và phòng Truyền thông không thấy dữ liệu của nhau). Dữ liệu (lớp, học viên, phân công) chỉ gắn được vào đơn vị có **loại cho phép gắn dữ liệu** (`OrgUnitTypes.CanOwnData`, tenant tự tick trên màn hình loại đơn vị; Flyway V9). Bạn chọn phương án B ngày 2026-12-22. Core từ chối đơn vị không hoạt động, thuộc tenant khác, không có loại, hoặc loại không được gắn dữ liệu. Dữ liệu đã gắn trước khi tắt cờ vẫn giữ nguyên; chỉ việc gắn mới bị kiểm tra.

Đầu vào:
- [docs/task/01-center-rbac.md](../task/01-center-rbac.md)
- [00-current-state-and-roadmap.md](00-current-state-and-roadmap.md) (Gate 0, đã duyệt)
- Câu trả lời Q1–Q6, Q1b, Q2b, Q5b

Các quyết định cần bạn chọn được đánh số **D1-x** ở mục 10. Mỗi quyết định có phương án đề xuất.

---

## 1. Mục tiêu và phạm vi

**Trong phạm vi:**
1. Danh mục **trung tâm** theo tenant: VLB, TC, SM, và thêm được về sau.
2. **Nhân viên** dùng chung trong tenant:
   - Mỗi người một hồ sơ; có tài khoản đăng nhập hay không đều được (Q2).
   - **Vị trí công việc** (giáo viên, trợ giảng, lễ tân, thư ký, kế toán, ...).
   - **Phân công** theo trung tâm và vị trí, có ngày hiệu lực, cho phép chồng thời gian.
3. **Gán role theo phạm vi**: toàn tenant (như hiện nay) hoặc theo từng trung tâm. Phạm vi nằm ở auth service (Q3).
4. Gắn **trung tâm** cho lớp, cùng **hình thức dạy** (tại trung tâm / tại nhà, Q1b). Lịch dạy, buổi dạy và KPI lấy trung tâm theo lớp.
5. Backend lọc và chặn theo trung tâm trên mọi đường đọc/ghi có phạm vi trung tâm, gồm cả truy cập theo id (chống IDOR).
6. Màn hình: quản lý trung tâm, gán role theo trung tâm, hồ sơ nhân viên và phân công, chọn trung tâm cho lớp.

**Ngoài phạm vi** (để các phase sau):
- Ca làm việc (Phase 2).
- Chấm công cho vị trí không dạy, và bước xác nhận/không xác nhận của nhân viên (Phase 3).
- Chính sách lương, thỏa thuận lương (Phase 4).
- Bảng lương theo trung tâm và phân bổ chi phí (Phase 5).
- Hợp đồng và dữ liệu cá nhân mở rộng như CCCD, địa chỉ, tài khoản ngân hàng (Phase 6).
- Phân quyền theo user (GRANT/DENY) và cấp vùng.
- Sửa collation các cột cũ (P0b): Phase 1 không thêm foreign key nào lên các cột đó, nên dời sang Phase 3, nơi cần `TimeSheets.ScheduleId → timesheetschedules.Id`.
- Thay đổi doanh thu theo trung tâm (`RevenueEntry`): xem D1-2.

**Nguyên tắc không đổi hành vi:**
- Mọi gán role hiện có được coi là **toàn tenant**. Nếu chưa ai được gán role theo trung tâm, hệ thống hoạt động giống hệt hôm nay (trừ màn hình mới).
- Đây cũng là cách tắt tính năng: bỏ các gán role theo trung tâm.

---

## 2. Điểm chạm trong code hiện tại

| Khu vực | File / thành phần | Thay đổi |
|---|---|---|
| Auth: phân quyền | `auth-service/.../authz/AuthorizationContextService.java` (`contextFor`, `holdersOf`) | Tính thêm quyền theo trung tâm; `holdersOf` nhận `centerId` tùy chọn |
| Auth: API nội bộ | `interfaces/rest/InternalAuthorizationController.java` | Response context có thêm `centerPermissions` (tương thích ngược) |
| Auth: quản trị | `interfaces/rest/TenantAdminController.java`, `RoleAdministrationService.java` (`ensureCanAssign`) | API trung tâm; gán role kèm phạm vi; luật D15 "chỉ gán được thứ mình đang giữ" áp dụng theo phạm vi |
| Auth: directory | `InternalDirectoryController.java`, `DirectoryService.java` | `GET /internal/directory/tenants/{t}/centers`; `users?permission=&centerId=` |
| Auth: catalog | `PermissionCatalog.java`, `CatalogSynchronizer.java`, `resources/authz/core-platform-catalog.json` | Đồng bộ thêm cờ `CenterScopable` |
| Auth: schema | `resources/db/migration/V8__centers_and_scoped_roles.sql` (mới) | `Centers`, `UserCenterRoles`, `Permissions.IsCenterScopable` |
| Core: catalog | `BuildingBlocks/Authorization/Catalog/CatalogDefinitions.cs` (`PermissionDefinition`), 5 catalog của module | Cờ `CenterScopable`; catalog mới `ORGANIZATION` |
| Core: context | `BuildingBlocks/Authorization/Enforcement/AuthorizationContext.cs` (`AuthorizationContextSnapshot`), `AuthServiceContextSource.cs` | Thêm `CenterPermissions` |
| Core: kiểm tra | `PermissionService.cs`, `PermissionPolicyProvider.cs`, `HighRiskCommitCheck.cs` | API phạm vi (`GetScopeAsync`, `EnsureInScopeAsync`); policy endpoint chấp nhận quyền ở bất kỳ trung tâm nào; kiểm tra lại high-risk theo trung tâm |
| Core: phạm vi request | `BuildingBlocks/Models/UserContextQuery.cs` (`IsFullAccess`), pipeline behavior mới `CenterScopeBehavior` | Thay "full access" bằng phạm vi trung tâm đã tính |
| Core: directory | `BuildingBlocks/Identity/IUserDirectory.cs`, `Infrastructure/Identity/AuthServiceUserDirectory.cs` | `GetCentersAsync`, `FindCenterAsync`; `GetByPermissionAsync(..., centerId)` |
| Core: module mới | `Modules/Organization/` | Employees, Positions, EmployeeAssignments; port `IEmployeeQueries` |
| Classroom | `ClassRoom.cs`, Create/Update/GetList/GetById/Delete handler + validator | `CenterId`, `DeliveryMode`; lọc và chặn theo phạm vi |
| Student | `GetListStudentQueryHandler.cs` (đoạn phạm vi đang comment), Create/Update/Delete | Phạm vi theo D1-4 |
| Timesheet | `GetListTimesheetQueryHandler.cs`, `TimesheetLockGuard.cs`, các handler lịch dạy (`GetListTimeSheetScheduleQueryHandler.cs` có TODO), `CloneWeek...` | Lọc theo trung tâm của lớp; ghi phải nằm trong phạm vi; ẩn tiền theo D1-5 |
| Payroll (KPI) | `KpiController` + handler, `KpiChangeRules.cs` | KPI theo lớp trong phạm vi; người duyệt được báo theo trung tâm |
| Test kiến trúc | `ModuleBoundaryTests.cs`, `PhaseTwoEnforcementTests.cs`, `CatalogArchitectureTests.cs` | Bảng mới thuộc Organization; mọi endpoint có quyền theo trung tâm phải áp phạm vi |
| Frontend | `src/features/platform-admin/` (tenant-admin, permission-matrix), `classroom/`, `teacher/api/teacherApi.ts`, `layout/AppShell.tsx`, `auth/context/AuthContext.tsx` | Màn trung tâm, gán role theo phạm vi, màn Nhân sự, chọn trung tâm cho lớp, chọn giáo viên từ Nhân sự |

---

## 3. Mô hình dữ liệu

### 3.1 Auth service (Flyway `V8`)

```sql
Centers(
  Id char(36) PK, TenantId char(36) FK tenants, Code varchar(20), Name varchar(150),
  Status varchar(20) /* ACTIVE|INACTIVE */, CreatedAt, CreatedBy, UpdatedAt, UpdatedBy, IsDeleted,
  UNIQUE(TenantId, Code))

UserCenterRoles(                       -- gán role theo trung tâm; UserRoles hiện có = toàn tenant
  UserId char(36) FK Users, RoleId char(36) FK roles, CenterId char(36) FK Centers,
  AssignedAt, AssignedBy,
  PRIMARY KEY(UserId, RoleId, CenterId))
  + trigger: user, role và center cùng một tenant (giống TR_UserRoles_SameTenant_*)

Permissions.IsCenterScopable boolean NOT NULL DEFAULT FALSE   -- đồng bộ từ catalog
```

Lý do dùng bảng riêng mà không thêm cột vào `UserRoles`:
- `UserRoles` đang là bảng nối `@ManyToMany` của JPA (`UserAccountEntity.java:72`) với khóa (UserId, RoleId), nên không thêm được cột phạm vi vào đó mà không viết lại phần gán role.
- Bảng riêng giữ nguyên ngữ nghĩa cũ: gán role ở bảng cũ vẫn là toàn tenant.

Trung tâm thuộc auth service (D1-1):
- Core cần trung tâm để lọc dữ liệu, còn auth service cần trung tâm để làm phạm vi quyền.
- Core đã phụ thuộc vào auth service, nên đặt trung tâm ở auth tránh được việc auth phải gọi ngược sang Core.
- Core tham chiếu `CenterId` giống cách đang tham chiếu `UserId`: không có foreign key, kiểm tra qua directory.

### 3.2 Core: module mới `Organization`

```text
Positions(Id, TenantId, Code varchar(30), Name varchar(100), IsTeaching bool, DisplayOrder, IsActive, audit,
          UNIQUE(TenantId, Code))
Employees(Id, TenantId, Code varchar(30), FullName varchar(150), UserId char(36) NULL, Status (Active|Inactive),
          Note varchar(500) NULL, audit,
          UNIQUE(TenantId, Code), UNIQUE(TenantId, UserId) — UserId NULL được lặp)
EmployeeAssignments(Id, TenantId, EmployeeId FK Employees, CenterId char(36), PositionId FK Positions,
          EffectiveFrom date, EffectiveTo date NULL (bao gồm ngày cuối), Note NULL, audit,
          INDEX(TenantId, CenterId, EffectiveFrom), INDEX(EmployeeId))
```

- **Vị trí không cấp quyền.**
  - `Positions` và `EmployeeAssignments` không được auth service đọc.
  - Một người là "giáo viên ở VLB" vẫn không có quyền gì cho tới khi được gán role.
- **Không trùng người.**
  - Mỗi tài khoản tối đa một hồ sơ (`UNIQUE(TenantId, UserId)`).
  - Người không có tài khoản được phân biệt bằng `Code`.
  - Khi tạo mới, cảnh báo nếu trùng `FullName` (không chặn).
- **Phân công.**
  - Cho phép nhiều phân công cùng lúc: khác trung tâm, hoặc khác vị trí.
  - Từ chối hai phân công **cùng nhân viên, cùng trung tâm, cùng vị trí** có thời gian chồng nhau.
- **Dữ liệu cá nhân ở mức tối thiểu:** họ tên, mã, liên kết tài khoản. Số điện thoại, CCCD và tài khoản ngân hàng để Phase 6, sau khi có quyết định về bảo mật.
- **Danh mục vị trí mặc định** cho mỗi tenant (qua `TenantDefaults`, D1-10):
  - TEACHER, TEACHING_ASSISTANT: `IsTeaching = true`
  - RECEPTIONIST, SECRETARY, ACCOUNTANT, SALES, CENTER_MANAGER

### 3.3 Core: Classroom

- Thêm `ClassRooms.CenterId char(36) ascii_general_ci NULL`, index `(TenantId, CenterId)`.
  - Phase 1 để NULL được, để có thể backfill dần và rollback.
  - Validator bắt buộc chọn trung tâm khi tạo hoặc sửa lớp.
  - Một migration sau (khi đã kiểm chứng không còn NULL) mới đặt NOT NULL.
- Thêm `ClassRooms.DeliveryMode int NOT NULL DEFAULT 1`: 1 = tại trung tâm, 2 = tại nhà.
  - Chỉ để hiển thị và lọc. Chưa ảnh hưởng tới đơn giá (Q1b).
- Giữ `ClassRoom.Location` làm địa chỉ hoặc phòng (chữ tự do). `LocationEnums` (VLB/TC) không còn được dùng; sẽ xóa cùng DTO không dùng `CalculationSalaryRequest.location`.
- Lịch dạy, buổi dạy và KPI **không** có cột trung tâm riêng; trung tâm lấy theo lớp.
  - Chuyển lớp sang trung tâm khác thì toàn bộ lịch sử của lớp đi theo.
  - Muốn giữ lịch sử ở trung tâm cũ (snapshot) thì để Phase 3/5, khi chấm công và bảng lương cần phân bổ chi phí.
  - Đổi trung tâm của lớp cần quyền sửa lớp ở **cả hai** trung tâm.

### 3.4 Student (D1-4)

Đề xuất: thêm `Students.CenterId` (trung tâm quản lý học sinh), NULL được trong Phase 1.
- Lý do:
  - Học sinh chưa ghi danh lớp nào vẫn phải có người quản lý.
  - Nếu suy trung tâm từ ghi danh, học sinh sẽ biến mất khỏi danh sách khi nghỉ hết lớp.
- Học sinh được ghi danh vào lớp ở trung tâm khác: người ở trung tâm của lớp thấy học sinh đó qua danh sách học sinh của lớp, nhưng không sửa được hồ sơ.

---

## 4. Phân quyền theo trung tâm

### 4.1 Cách tính quyền

```text
context(user, tenant) = {
  version,                                   -- giữ một version cho cả tenant; gán role theo trung tâm cũng tăng version
  permissions:        [mã quyền toàn tenant]   -- như hiện nay (UserRoles + ADMIN hệ thống)
  centerPermissions:  { centerId: [mã quyền] } -- từ UserCenterRoles, CHỈ các mã IsCenterScopable,
                                                  chỉ trung tâm ACTIVE của cùng tenant
}
```

- Role ADMIN hệ thống (sysadmin của tenant, Q6) chỉ gán được toàn tenant.
- Một role chứa mã không theo được trung tâm vẫn gán được ở một trung tâm (D1-11). Các mã đó không có tác dụng ở phạm vi trung tâm, và màn gán role hiện cảnh báo.
- Một hành động ở trung tâm C cần cả hành động đó và quyền `MODULE.ACCESS` của module, mỗi quyền đều được có ở toàn tenant hoặc ở C. Đây là luật "hành động chỉ có tác dụng cùng ACCESS" áp dụng theo từng trung tâm.
- `holdersOf(tenant, permission, includeAdmins, centerId?)` trả về người giữ toàn tenant cộng người giữ ở trung tâm đó. Ví dụ: yêu cầu đổi KPI của lớp ở VLB được báo cho người duyệt KPI toàn tenant và người duyệt KPI ở VLB.
- Luật D15 khi gán: gán role R ở trung tâm C chỉ được nếu người gán giữ mọi quyền theo trung tâm của R, ở toàn tenant hoặc ở C.

### 4.2 Ở Core

- **Endpoint.** `[HasPermission(X)]` cho qua nếu người dùng có X ở toàn tenant **hoặc** ở ít nhất một trung tâm (chỉ áp dụng khi X theo được trung tâm). Với X không theo được trung tâm, giữ như hiện nay.
- **Phạm vi trong handler.** `IPermissionService.GetScopeAsync(X)` trả về một trong ba:
  - `All`: có ở toàn tenant;
  - `Centers{...}`: tập trung tâm được phép;
  - `None`.
  - Pipeline behavior `CenterScopeBehavior` đưa phạm vi vào request (interface `ICenterScopedRequest`), giống cách `UserContextBehavior` điền `CurrentUserId`.
- **Đọc.** Truy vấn lọc theo `CenterId` của lớp (hoặc của học sinh) thuộc phạm vi.
  - Tham số `centerId` từ client chỉ **thu hẹp** thêm (lấy giao với phạm vi), không bao giờ mở rộng.
  - Lớp có `CenterId = NULL` chỉ người có phạm vi `All` thấy (fail closed).
- **Theo id.**
  - Bản ghi ngoài phạm vi trả **404** (D1-7), giống cách tách tenant đang trả, để không lộ bản ghi có tồn tại.
  - Lệnh ghi lên bản ghi tìm thấy nhưng ngoài phạm vi trả **403**: điều này chỉ xảy ra với dữ liệu của chính mình ở trung tâm khác, ví dụ giáo viên sửa buổi dạy của mình.
- **Ghi.** Handler đọc trung tâm của bản ghi rồi gọi `EnsureInScopeAsync(X, centerId)`.
  - Tạo mới: `CenterId` trong body phải thuộc phạm vi.
  - Đổi trung tâm: phải có quyền ở cả trung tâm cũ lẫn trung tâm mới.
- **Dữ liệu của chính mình.**
  - Giáo viên vẫn thấy và sửa buổi dạy của mình ở **mọi** trung tâm, theo luật sở hữu hiện tại trong `TimesheetLockGuard`, không phụ thuộc phạm vi trung tâm.
  - Nhờ đó giáo viên dạy nhiều trung tâm thấy đủ lịch của mình.
- **High-risk.** `HighRiskCommitCheck` kiểm tra lại cả quyền lẫn phạm vi đã dùng (trung tâm C) trước khi lưu.
- **Chống quên áp phạm vi.** Test kiến trúc mới: mọi endpoint mang quyền theo trung tâm phải gửi một request có implement `ICenterScopedRequest`. Endpoint nào thiếu thì build test fail.

### 4.3 Bảng phân loại quyền (D1-2)

✅ = theo được trung tâm. ⛔ = chỉ toàn tenant trong Phase 1.

| Module | Quyền | Phạm vi | Lý do |
|---|---|---|---|
| CLASSROOM | ACCESS, VIEW, CREATE, UPDATE, DELETE | ✅ | Lớp thuộc một trung tâm |
| STUDENT | ACCESS, VIEW, CREATE, UPDATE, DELETE | ✅ | Theo `Students.CenterId` (D1-4) |
| TIMESHEET | ACCESS, VIEW, VIEW_ALL, CREATE, UPDATE, DELETE, SCHEDULE_VIEW, SCHEDULE_MANAGE, LOCKED_EDIT | ✅ | Buổi dạy và lịch theo lớp. `VIEW_ALL` ở trung tâm C = thấy buổi của mọi giáo viên ở các lớp của C |
| TIMESHEET | CLOSING_VIEW, SUBMISSION_VIEW, PERIOD_LOCK, SUBMIT, FINALIZE, REOPEN | ⛔ | Khóa tháng là của cả tenant; nộp/chốt/mở lại là của giáo viên theo tháng, gồm buổi ở nhiều trung tâm. Chốt theo trung tâm để Phase 3 (D1-3) |
| PAYROLL | ACCESS, KPI_VIEW, KPI_MANAGE, KPI_APPROVE | ✅ | KPI theo lớp, không chứa số tiền |
| PAYROLL | KPI_CONFIG_\*, SALARY_RATE_\*, TAX_\*, PAYMENT_\* | ⛔ | Cấu hình chung và lương là dữ liệu nhạy cảm |
| PAYROLL | REVENUE_VIEW, REVENUE_MANAGE | ⛔ | Báo cáo doanh thu kèm chi phí lương theo lớp, tức lộ lương; để Phase 5 |
| NOTIFICATION | \* | ⛔ | Gửi thông báo theo trung tâm chưa có yêu cầu |
| ORGANIZATION (mới) | ACCESS, EMPLOYEE_VIEW, ASSIGNMENT_MANAGE | ✅ | Quản lý trung tâm xem nhân viên có phân công ở trung tâm mình và quản lý phân công ở trung tâm mình |
| ORGANIZATION (mới) | EMPLOYEE_MANAGE, POSITION_MANAGE | ⛔ | Hồ sơ nhân viên dùng chung nhiều trung tâm: sửa ở một trung tâm sẽ ảnh hưởng trung tâm khác |
| Auth: quản trị | `ORG_ADMIN.CENTER_VIEW/CENTER_MANAGE`, gán role theo phạm vi qua `USER_ADMIN.UPDATE` | ⛔ | Thuộc catalog của auth service |

### 4.4 Tiền trên màn Chấm công (D1-5)

- Danh sách chấm công (`GetListTimesheetQueryHandler`) hiện trả tiền từng buổi, tổng tháng và thuế phân bổ.
- Người xem có phạm vi **trung tâm** chỉ thấy một phần buổi dạy của giáo viên làm nhiều trung tâm. Tổng tiền và thuế khi đó vừa sai vừa lộ lương.
- Đề xuất:
  - người xem theo trung tâm không nhận các trường tiền (null) và thẻ tổng tháng;
  - người xem toàn tenant và chính giáo viên giữ nguyên như hiện nay.

### 4.5 Ví dụ ma trận role (chỉ để minh họa; role do bạn tạo trên màn "Ma trận phân quyền")

| Role (ví dụ) | Gán ở | Thấy / làm được |
|---|---|---|
| ADMIN (sysadmin tenant) | Toàn tenant | Mọi thứ, mọi trung tâm |
| Quản lý trung tâm | VLB | Lớp, học sinh, lịch, buổi dạy, KPI của VLB; nhân viên có phân công ở VLB. Không thấy lương, thuế, doanh thu; không chốt công |
| Quản lý trung tâm | VLB **và** TC (hai dòng gán) | Như trên, cho cả hai trung tâm |
| Giáo viên | Toàn tenant (như hiện nay) | Buổi và lịch của mình ở mọi trung tâm; nộp công |
| Kế toán | Toàn tenant | Lương, thuế, thanh toán, doanh thu |

---

## 5. Backfill dữ liệu hiện có (development; sau này lặp lại khi lên production)

Thứ tự thực hiện, mỗi bước đều chạy lại được:

1. **Tạo trung tâm** VLB, TC, SM cho tenant đang có dữ liệu.
   - Làm qua màn quản trị mới, hoặc script seed `database/setup/seed_centers.sql`.
   - Script chỉ có mã và tên, không có dữ liệu cá nhân.
2. **Ánh xạ lớp → trung tâm.**
   - Mình đưa bạn câu SQL đọc `SELECT Location, COUNT(*) FROM ClassRooms GROUP BY Location`.
   - Bạn điền bảng ánh xạ `Location → Code trung tâm` (D1-9).
   - Script `database/maintenance/assign_classrooms_to_centers.sql`:
     - chạy trong transaction, có SELECT trước và sau;
     - chỉ gán lớp có trong bảng ánh xạ;
     - in ra danh sách lớp **không ánh xạ được** (id, mã lớp), không tự đoán.
3. **Học sinh → trung tâm** (nếu chọn D1-4 = Students.CenterId):
   - học sinh chỉ có lớp ở một trung tâm: gán trung tâm đó;
   - học sinh có lớp ở nhiều trung tâm, hoặc không có lớp nào: vào danh sách chờ xử lý.
4. **Hồ sơ nhân viên cho giáo viên hiện có.**
   - Nguồn là mọi user id xuất hiện ở `ClassRooms.TeacherId`, `ClassRoomTimeSheets.TeacherId`, `timesheetschedules.TeacherId`, `TimesheetSubmissions`, `PayrollPayments` và `TeacherTaxProfiles`.
   - Làm bằng **lệnh ứng dụng** (một command quản trị có quyền `ORGANIZATION.EMPLOYEE_MANAGE`, chạy được nhiều lần), không làm bằng SQL. Lý do: họ tên phải lấy từ auth service qua directory, mà Core không được đọc bảng `users`.
   - Mỗi user được tạo một `Employee` liên kết `UserId`. Mã nhân viên sinh tự động và sửa được.
   - Phân công TEACHER ở mỗi trung tâm có lớp mà user đó dạy (giáo viên chính hoặc dạy thay). `EffectiveFrom` là ngày buổi dạy đầu tiên của họ ở trung tâm đó (D1-8); không có buổi nào thì lấy ngày tạo lớp.
   - User có trong nguồn nhưng không xác định được trung tâm vẫn có `Employee`, không có phân công, và được liệt kê ra.
5. **Nhân viên không có tài khoản** (lễ tân, thư ký, ...): người có quyền tự nhập trên màn Nhân sự. Không backfill.
6. **Gán role theo trung tâm:** không backfill. Mọi gán role hiện có vẫn là toàn tenant, nên không ai bị mất quyền.

Kiểm chứng sau backfill (người dùng chạy, chỉ đếm):
- số lớp có `CenterId` NULL;
- số học sinh có `CenterId` NULL;
- số giáo viên (theo nguồn ở bước 4) chưa có `Employee`;
- số `Employee` không có phân công nào.

---

## 6. API và giao diện

### 6.1 Auth service
- `GET/POST/PUT /api/admin/centers` (quyền `ORG_ADMIN.CENTER_VIEW/CENTER_MANAGE`). Chỉ ngừng hoạt động một trung tâm, không xóa cứng.
- `GET /api/admin/centers/active`: mọi thành viên tenant, dùng cho dropdown.
- `GET/PUT /api/admin/users/{id}/center-roles`: danh sách các cặp (roleCode, centerId). Áp dụng D15 và tăng version.
- API nội bộ:
  - `/internal/authz/context` có thêm `centerPermissions`;
  - `/internal/directory/tenants/{t}/centers`;
  - `/internal/directory/tenants/{t}/users?permission=X&centerId=C`.

### 6.2 Core
- `GET api/authorization/me` có thêm `tenantWide: [...]` và `centers: { centerId: [...] }`. Trường `permissions` giữ nguyên (hợp của tất cả) để frontend cũ không vỡ.
- `api/Organization/Positions`: GET, POST, PUT.
- `api/Organization/Employees`:
  - GET có phân trang, lọc `centerId`, `positionCode`, `onDate`, `search`;
  - GET `{id}`, POST, PUT;
  - endpoint backfill `POST api/Organization/Employees/import-teachers`.
- `api/Organization/Employees/{id}/Assignments`: GET, POST, PUT, DELETE. Chỉ phân công chưa có hiệu lực mới xóa được; phân công đang có hiệu lực thì đóng bằng `EffectiveTo`.
- `GET api/Organization/Teachers?centerId=&onDate=`: giáo viên và trợ giảng có phân công dạy, dùng để chọn giáo viên. Trả kèm cờ "phân công ở trung tâm khác" (D1-6).
- Classroom: body có thêm `centerId`, `deliveryMode`; danh sách lọc thêm theo `centerId`, `deliveryMode`.
- Các route `api/TimeSheets/...` giữ nguyên đường dẫn. Lớp, học sinh, lịch, buổi dạy và KPI nhận thêm tham số `centerId` (tùy chọn, chỉ thu hẹp phạm vi).

### 6.3 Frontend (`timesheet-management`)
- **Quản trị:**
  - tab "Trung tâm";
  - trong form user, mục "Role theo trung tâm": nhiều dòng (role, trung tâm), cảnh báo khi role chứa quyền không theo được trung tâm.
- **Trang mới "Nhân sự"**, menu gated bởi `ORGANIZATION.EMPLOYEE_VIEW`:
  - danh sách, tạo/sửa hồ sơ;
  - bảng phân công có ngày hiệu lực;
  - liên kết tài khoản (chọn từ directory).
- **Lớp:**
  - chọn trung tâm (bắt buộc) và hình thức dạy;
  - lọc theo trung tâm;
  - danh sách giáo viên lấy từ `api/Organization/Teachers` thay cho lọc theo mã role (`teacherApi.ts`).
- **Bộ chọn trung tâm ở header:**
  - hiện khi người dùng có phạm vi nhiều hơn một trung tâm;
  - gửi `centerId` cho các danh sách;
  - mặc định là "Tất cả trung tâm tôi được xem".
- Dùng lại Ant Design và các component hiện có. Không thêm thư viện.

---

## 7. Trường hợp biên

| Trường hợp | Xử lý |
|---|---|
| Giáo viên dạy ở VLB và TC | Một `Employee`, hai phân công. Giáo viên thấy mọi buổi của mình. Quản lý VLB chỉ thấy buổi ở lớp VLB, không thấy tiền (D1-5) |
| Quản lý VLB gọi `GET /Classrooms/{id lớp TC}` | 404 |
| Quản lý VLB sửa lớp, gửi `centerId = TC` trong body | 403 (cần quyền ở cả VLB và TC) |
| Quản lý VLB gửi `?centerId=TC` trên danh sách | Giao với phạm vi rỗng, trả danh sách rỗng |
| Lớp chưa có trung tâm (NULL) | Chỉ người có phạm vi toàn tenant thấy và sửa; danh sách chờ xử lý trên màn Lớp |
| Xếp giáo viên chỉ có phân công ở TC vào lớp VLB | Cho phép, có cảnh báo "trung tâm khác" (D1-6). Không chặn, để không vỡ nghiệp vụ dạy liên trung tâm |
| Xếp người không có phân công dạy nào | Phase 1 chỉ cảnh báo; chặn từ khi backfill đã kiểm chứng (bật bằng cấu hình `Organization:RequireTeachingAssignment`) |
| Trung tâm bị ngừng hoạt động | Gán role ở trung tâm đó hết tác dụng (fail closed); lớp vẫn còn, chỉ người toàn tenant thấy cho tới khi chuyển lớp |
| Tenant A gán role hay phân công vào trung tâm của tenant B | Auth: trigger cùng tenant. Core: `CenterId` được kiểm tra qua directory của tenant đang đăng nhập (`ICenterReferences`, giống `IReferencesUsers`). Kết quả 400 hoặc 403 |
| Đổi quyền theo trung tâm giữa chừng | Version tăng, Core lấy lại context (tối đa 5 giây); thao tác high-risk được kiểm tra lại trước khi lưu |
| Hai phân công cùng nhân viên, trung tâm, vị trí và chồng thời gian | 409 |
| Phân công `EffectiveTo < EffectiveFrom` | 400 |
| Hồ sơ nhân viên liên kết tài khoản đã có hồ sơ khác | 409 |
| Tài khoản bị xóa hoặc khóa | Hồ sơ nhân viên vẫn còn (lịch sử); hiện cờ "tài khoản không hoạt động" |

---

## 8. Kế hoạch test

**Regression viết trước** (P0c, trước khi sửa code):
- `SessionRatesTests`: Level × số học sinh, chặn trên ở số lớn nhất, không có đơn giá thì 0.
- Test tạo lịch và xóa lịch (hành vi hiện tại, kể cả việc xóa cứng buổi chấm công được ghi lại như đang có).

**Auth service** (JUnit, cùng bộ test hiện có của `AuthorizationContextService`):
- Gán role theo trung tâm chỉ cho mã `IsCenterScopable`.
- Trung tâm không hoạt động hoặc của tenant khác không có tác dụng.
- ADMIN không gán được theo trung tâm.
- `holdersOf` với `centerId`.
- D15 theo phạm vi.
- Gán role theo trung tâm làm tăng version.

**Core**:
- Phạm vi:
  - `GetScopeAsync` cho đủ ba trường hợp `All`, `Centers` và `None`;
  - hành động cần ACCESS ở cùng phạm vi.
- IDOR (yêu cầu bắt buộc của Phase 1), với quản lý chỉ ở trung tâm A:
  - đọc, sửa, xóa lớp, học sinh, lịch, buổi dạy và KPI của trung tâm B bằng id → 404/403;
  - truyền `centerId = B` trên danh sách → danh sách rỗng;
  - gửi `centerId = B` trong body → 403.
- Nhân viên nhiều trung tâm:
  - một hồ sơ, xuất hiện ở danh sách của cả hai trung tâm;
  - không tạo được hồ sơ thứ hai cho cùng tài khoản.
- Tenant: trung tâm của tenant B không gán được cho lớp hay phân công ở tenant A; mở rộng `TenantIsolationTests`.
- Vị trí không cấp quyền: nhân viên có phân công CENTER_MANAGER nhưng không có role → 403 trên mọi endpoint quản lý.
- Toàn tenant và nhiều trung tâm:
  - ADMIN thấy mọi trung tâm;
  - người gán ở A và C thấy A và C, không thấy B.
- Tiền: người xem theo trung tâm không nhận trường tiền; giáo viên và người toàn tenant vẫn nhận như cũ.
- Tương thích: không có gán role theo trung tâm nào thì toàn bộ test hiện có vẫn pass, không phải sửa.
- Kiến trúc:
  - bảng mới thuộc Organization;
  - không module nào đọc bảng của Organization;
  - mọi endpoint mang quyền theo trung tâm dùng `ICenterScopedRequest`;
  - catalog được export lại.
- Backfill nhân viên: chạy hai lần cho cùng kết quả; giáo viên không có lớp → hồ sơ không có phân công.

**Chạy:**
- `dotnet build Core.Platform.sln`, `dotnet test Tests/TimeSheetManagement.Tests`.
- Test của auth service (`mvn test`).
- `npm test` / vitest cho phần frontend có logic (lọc và gating).

---

## 9. Migration, triển khai và rollback

| Bước | Nội dung | Rollback |
|---|---|---|
| 1 | Auth `V8__centers_and_scoped_roles.sql`: tạo bảng mới và cột `IsCenterScopable` (DEFAULT FALSE) | Script `V8_rollback.sql` để trong `docs` (Flyway không có lệnh down): drop 2 bảng, trigger và cột. Không đụng tới bảng cũ |
| 2 | Triển khai auth service; context có thêm `centerPermissions` (rỗng) | Triển khai lại bản cũ; Core bỏ qua trường thiếu |
| 3 | Core migration `AddOrganizationAndClassroomCenter`: 3 bảng mới; `ClassRooms.CenterId` NULL, `DeliveryMode` DEFAULT 1; `Students.CenterId` NULL; index. Kèm script deploy idempotent `database/deploy/<id>_AddOrganizationAndClassroomCenter.sql`; cập nhật `live-schema.reference.txt` | `Down` drop các bảng và cột mới. Trên dev không mất gì ngoài dữ liệu mới nhập |
| 4 | Triển khai Core; export catalog (cờ `CenterScopable`, module ORGANIZATION); auth đồng bộ catalog | Bản Core cũ chạy được với schema mới vì chỉ có cột thêm, NULL được |
| 5 | Backfill (mục 5) trên development | Script lớp và học sinh có phần đảo ngược (đặt `CenterId` về NULL theo danh sách đã ghi lại); xóa dữ liệu nhân viên đã import bằng lệnh có điều kiện `CreatedBy = 'import-teachers'` |
| 6 | Frontend | Triển khai lại bản cũ |

Thứ tự triển khai là auth → Core → frontend. Không có bước nào xóa hay sửa dữ liệu cũ, ngoài việc **điền** `CenterId`.

Tương thích hai chiều:
- Core mới chạy với auth cũ: không có `centerPermissions`, nên hành vi giống hôm nay.
- Core cũ chạy với auth mới: Core bỏ qua phạm vi trung tâm. Người chỉ có role theo trung tâm không có quyền gì (fail closed).

---

## 10. Quyết định cần duyệt

| # | Quyết định | Đề xuất | Phương án khác |
|---|---|---|---|
| D1-1 | Trung tâm được quản lý ở đâu | **Auth service** (bảng `Centers`). Core tham chiếu qua directory | Core sở hữu trung tâm; auth chỉ lưu `CenterId` và không tự kiểm tra được, hoặc phải gọi ngược sang Core |
| D1-2 | Bảng phân loại quyền ở mục 4.3 | Như bảng | Cho doanh thu và chốt công theo trung tâm ngay ở Phase 1 (cần thêm `RevenueEntry.CenterId`, và cần định nghĩa chốt công theo trung tâm) |
| D1-3 | Khóa tháng, nộp, chốt, mở lại | **Giữ toàn tenant** trong Phase 1; xem lại ở Phase 3 | Quản lý trung tâm chốt từng phần: phải tách trạng thái chốt theo giáo viên × trung tâm, thay đổi lớn |
| D1-4 | Học sinh thuộc trung tâm nào | **`Students.CenterId`** (trung tâm quản lý) | Suy từ lớp đang ghi danh (học sinh không còn lớp sẽ không ai thấy, trừ người toàn tenant) |
| D1-5 | Tiền trên màn Chấm công với người xem theo trung tâm | **Ẩn** | Hiện tiền từng buổi của trung tâm mình, ẩn tổng tháng và thuế |
| D1-6 | Giáo viên dạy liên trung tâm | **Cho phép, có cảnh báo**; chưa bắt buộc phải có phân công dạy | Bắt buộc phải có phân công TEACHER/TA đang hiệu lực ở trung tâm của lớp |
| D1-7 | Truy cập bản ghi ngoài phạm vi theo id | **404** | 403 (lộ việc bản ghi tồn tại) |
| D1-8 | Ngày bắt đầu phân công khi backfill | **Ngày buổi dạy đầu tiên ở trung tâm đó** | Một ngày cố định do bạn chọn |
| D1-9 | Ánh xạ `ClassRoom.Location` → trung tâm | **Bạn điền bảng ánh xạ** từ kết quả SQL mình đưa; lớp không khớp để NULL và liệt kê | Gán mặc định một trung tâm (không khuyến nghị) |
| D1-10 | Danh mục vị trí mặc định | **Đổi 2026-12-22 (quyết định của người dùng): không tạo sẵn.** Mỗi tenant tự tạo vị trí; cờ "vị trí đi dạy" do tenant bật; import giáo viên cũ cho người chạy chọn vị trí. Cùng ngày: bỏ luôn việc code tự tạo danh mục KPI/thuế cho tenant mới (`TenantDefaults`), thay bằng script không bắt buộc `database/setup/tenant_default_catalogs.sql` | — |
| D1-11 | Role chứa quyền không theo được trung tâm mà được gán ở một trung tâm | **Cho gán, các quyền đó không có tác dụng, màn hình cảnh báo** | Từ chối gán |
| D1-12 | Hình thức dạy (tại trung tâm / tại nhà) | **Thêm ngay trong Phase 1**, chỉ để hiển thị và lọc | Để tới Phase 4 |
| D1-13 | Ai tạo và sửa hồ sơ nhân viên | **Chỉ người toàn tenant** (`EMPLOYEE_MANAGE` ⛔); quản lý trung tâm chỉ quản lý phân công ở trung tâm mình | Quản lý trung tâm cũng tạo được hồ sơ cho nhân viên mới ở trung tâm mình |

---

## 11. Thứ tự thực hiện sau khi duyệt (Gate I)

1. Viết regression test P0c; chạy toàn bộ test hiện có làm mốc.
2. Auth: V8, phân loại catalog, `contextFor`/`holdersOf`, API trung tâm và gán role theo trung tâm, test.
3. Core BuildingBlocks: context, phạm vi, policy, `CenterScopeBehavior`, kiểm tra tham chiếu trung tâm, test kiến trúc.
4. Core module Organization: entity, migration, CQRS, catalog, test.
5. Áp phạm vi lần lượt cho Classroom → Student → Timesheet (lịch, buổi dạy) → KPI, kèm test IDOR từng module.
6. Script backfill cùng hướng dẫn chạy; lệnh import giáo viên.
7. Frontend.
8. Cập nhật tài liệu: `docs/ai/development-guide.md` cùng bản tiếng Việt (`architecture.md`, `database.md`), `module-boundaries.md`, catalog JSON.
9. Báo cáo Gate I: file đã đổi, migration, kết quả test, các dòng chưa gán được trung tâm, các bước QA thủ công.

## 12. Tiêu chí hoàn thành

- [ ] Mọi test ở mục 8 pass; toàn bộ test hiện có pass mà không phải sửa ý nghĩa.
- [ ] Không có gán role theo trung tâm thì API trả kết quả giống hệt trước (so sánh trên dữ liệu dev).
- [ ] Quản lý chỉ có role ở VLB không đọc hoặc ghi được dữ liệu TC bằng mọi cách thử (id, query, body).
- [ ] Giáo viên nhiều trung tâm chỉ có một hồ sơ và thấy đủ buổi dạy của mình.
- [ ] Vị trí công việc không cấp quyền gì.
- [ ] Backfill chạy lại được nhiều lần; danh sách dòng chưa xử lý được nêu trong báo cáo.
- [ ] Migration có script deploy, có rollback, cập nhật schema reference, `has-pending-model-changes` sạch.
- [ ] Catalog JSON được export lại ở cả hai repo.
