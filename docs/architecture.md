# Kiến trúc

Core.Platform là một **modular monolith**: .NET 8, ASP.NET Core, MediatR (CQRS), EF Core + MySQL. Nó là business API cho chấm công, lịch dạy, lớp học, học sinh, lương/KPI/thuế và thông báo. Người dùng, vai trò và quyền thuộc **auth service** (Java), không thuộc Core.Platform.

Mục tiêu thiết kế: một module (Payroll là ứng viên đầu tiên) có thể tách thành service riêng mà **không phải viết lại code nghiệp vụ**.

## Cấu trúc solution

```text
Core.Platform/       Host: Program.cs, middleware, đăng ký MediatR và các module. Không có controller nghiệp vụ.
BuildingBlocks/      Hạ tầng dùng chung: CQRS runner, pipeline behavior, phân quyền, PagedResult, ngữ cảnh tenant/người dùng, Helpers.
SharedKernel/        Entity, enum, hợp đồng repository dùng chung (chưa tách theo module).
Domain/              Hợp đồng IUnitOfWork.
Infrastructure/      MySqlDBContext, repository, UnitOfWork, migration, AddInfrastructure(). Không tham chiếu module nào.
Modules/
  Classroom/         Lớp học
  Student/           Học sinh, ghi danh
  Timesheet/         Chấm công, lịch dạy theo tuần, chốt công tháng
  Payroll/           Khung lương, KPI, thuế, duyệt/chi lương, doanh thu, tính lương
  Organization/      Nhân viên, vị trí công việc, phân công vào đơn vị
  WorkSchedule/      Ca làm, quy tắc lặp hằng tuần và lịch làm việc của nhân viên
  Approval/          Công cụ phê duyệt nhiều cấp dùng chung (định nghĩa, phiên bản, nhiệm vụ duyệt); module nghiệp vụ gắn vào qua Approval.Contracts
  Audit/             Nhật ký thay đổi của mọi module; IAuditTrail (ở BuildingBlocks) cho module khác ghi
  Notification/      Thông báo chung và hộp thư; INotificationService cho module khác dùng
Tests/               TimeSheetManagement.Tests (xUnit): kiến trúc, schema, phân quyền, nghiệp vụ
database/            Script SQL theo mục đích (xem database.md)
docs/                Tài liệu
```

### Bên trong một module

```text
Modules/<Module>/
  Api/                         Controller (route, quyền). Không chứa logic.
  Application/
    Commands/<UseCase>/        <UseCase>Command.cs + <UseCase>CommandHandler.cs
    Queries/<UseCase>/         <UseCase>Query.cs + Handler + Result
    Validators/                Mọi validator của module, mỗi command/query một validator
    Services/                  Helper, và những gì module khác gọi (triển khai port)
    EventHandlers/             Xử lý sự kiện do module khác phát ra
    Helpers/
  Authorization/               <Module>AuthorizationCatalog: các mã quyền của module
  Contracts/                   DTO, sự kiện, interface công khai cho module khác dùng
  Infrastructure/<Module>Module.cs   Add<Module>Module(): đăng ký catalog, validator, service
```

`Architecture/ModuleBoundaryTests` kiểm tra cấu trúc này. Namespace khớp thư mục: `Modules.<Module>.Application.Commands.<UseCase>`, `Modules.<Module>.Contracts`.

## Luồng một request

```text
HTTP → Controller ([HasPermission(...)])
     → ICommandRunner / IQueryRunner (MediatR)
     → pipeline: ngữ cảnh người dùng/tenant, FluentValidation
     → Handler: đọc qua IUnitOfWork.<Repo>, stage thay đổi, phát sự kiện
     → IUnitOfWork.CompleteAsync(): kiểm tra trước khi lưu (quyền rủi ro cao), MỘT SaveChanges, rồi AfterCommit (email…)
```

- Controller **không bao giờ** dùng `IUnitOfWork` hay service trực tiếp; mọi endpoint đi qua command hoặc query.
- Repository chỉ **stage** thay đổi. `CompleteAsync()` là nơi duy nhất lưu: một lần SaveChanges, nghĩa là một transaction. Handler gọi nó **đúng một lần**, sau mọi thay đổi, kể cả thông báo nó gửi.
- Việc phải đợi lưu xong mới làm (gửi email) thì đăng ký qua `IUnitOfWork.AfterCommit`.

## Ranh giới giữa các module

Quy tắc cốt lõi: **mỗi module chỉ dùng bảng của chính nó; dữ liệu của module khác đi qua `Contracts` của module đó.** Bảng sở hữu chi tiết ở [reference/module-boundaries.md](reference/module-boundaries.md).

| Module | Bảng |
|---|---|
| Classroom | `Classrooms` |
| Student | `Students`, `StudentClasses` |
| Timesheet | `TimeSheets`, `ClassRoomTimeSheets`, `TimesheetReviews`, `TimeSheetSchedules`, `TimesheetPeriods`, `TimesheetSubmissions` |
| Payroll | `Salaries`, `KPICriterias`, `KPIScales`, `TeacherClassMonthlyKPIs`, `TaxContractTypes`, `TaxRules`, `TeacherTaxProfiles`, `PayrollPayments`, `RevenueEntries`, `KpiChangeRequests`, `PayrollAdjustments` |
| Organization | `Positions`, `Employees`, `EmployeeAssignments` |
| WorkSchedule | `WorkShifts`, `WorkScheduleRules`, `WorkScheduleEntries`, `WorkConflictReviews` |
| Approval | `ApprovalProcessSettings`, `ApprovalDefinitions`, `ApprovalDefinitionVersions`, `ApprovalLevels`, `ApprovalInstances`, `ApprovalInstanceUnits`, `ApprovalTasks`, `ApprovalTaskCandidates`, `ApprovalActions` |
| Audit | `AuditEntries` |
| Notification | `Notifications`, `Announcements` |

Tham chiếu giữa các project (không được có vòng):

```text
Timesheet ──> Classroom
Timesheet ──> Payroll ──> Classroom
Timesheet ──> Student ──> Classroom
Timesheet ──> Organization   (Organization references no module; Timesheet implements its ports ITeachingHistorySource, ITimesheetUserSource)
Audit ──> Organization   (Audit đọc IEmployeeAssignmentSource để biết nhân viên nào có tài khoản; mọi module khác ghi nhật ký qua IAuditTrail ở BuildingBlocks, không tham chiếu Audit)
Timesheet ──> WorkSchedule ──> Organization   (WorkSchedule dùng IEmployeeAssignmentSource của Organization; Timesheet implement ITeachingScheduleSource để báo trùng giờ dạy)
Approval ──> (không module nào)   (module nghiệp vụ sở hữu quy trình tham chiếu Modules.Approval.Contracts và cài IApprovalProcess + IApprovalBusinessAdapter; Gate C: Timesheet → Approval.Contracts)
Classroom, Organization, Notification, Approval: không tham chiếu module nào
```

- Một module chỉ được tham chiếu `Modules.<Khác>.Contracts`, **không bao giờ** `Application` của module khác.
- **Dữ liệu chảy ngược chiều tham chiếu** (vd. Payroll cần buổi dạy của Timesheet): module cần dữ liệu khai báo interface (port) trong `Contracts` của mình, module sở hữu dữ liệu triển khai nó. Ví dụ: `IPayrollTimesheetSource` (Payroll.Contracts) do Timesheet triển khai.
- **Một thay đổi cần lan sang module khác** (vd. xóa lớp thì kết thúc các ghi danh): module nguồn phát **sự kiện** MediatR trong `Contracts` (`ClassroomDeleted`), module kia xử lý trong `EventHandlers/`. Handler sự kiện chỉ stage thay đổi, nên mọi thứ được lưu cùng nhau trong một `CompleteAsync`.
- `ModuleBoundaryTests` giữ cho danh sách vi phạm luôn trống; bảng mới phải được gán cho một module.

Người dùng và vai trò: đọc qua `IUserDirectory`, được triển khai bằng `AuthServiceUserDirectory`. Lớp này gọi **API danh bạ nội bộ** của auth service (`/internal/directory/**`, scope `directory.read`) bằng token service-client riêng. Core.Platform **không đọc bảng của auth service**. "Ai có quyền X" được trả lời bằng đúng luật mà auth service dùng để cho phép/từ chối, nên sau này tách DB auth thì phía này không phải sửa. Auth service không trả lời thì request trả 503 (`UserDirectoryUnavailableException`), không bao giờ coi như "không có ai".

Chưa làm, và cố ý chưa làm: DbContext/schema/migration riêng cho từng module, outbox, message broker. Mọi entity vẫn ở `SharedKernel`, và các module dùng chung một `MySqlDBContext` / `IUnitOfWork`.

## Phân quyền

Chi tiết vận hành: [reference/authorization-operations.md](reference/authorization-operations.md).

- Token chỉ chứng minh **ai** đang gọi (user id + tenant). Token không chứa vai trò hay quyền.
- Quyền của mỗi người được lấy từ **ma trận quyền** của auth service, có phiên bản và cache ngắn; phiên bản được xác nhận lại tối đa mỗi 5 giây. Không có chế độ "tắt" và không còn quy tắc theo vai trò cũ.
- Mỗi module khai báo mã quyền trong `Authorization/<Module>AuthorizationCatalog.cs`, dạng `MODULE.ACTION` (vd. `CLASSROOM.VIEW`). Mỗi module có quyền `MODULE.ACCESS`; một hành động chỉ có hiệu lực khi người dùng có **cả** quyền ACCESS của module.
- Endpoint gắn `[HasPermission(<Catalog>.<Quyền>)]`. Endpoint chỉ đọc dữ liệu của chính người gọi (vd. hộp thư thông báo) có thể dùng `[AuthenticatedEndpoint]`, nhưng phải được liệt kê trong `PhaseTwoEnforcementTests.OnlyTheApprovedEndpointsNeedNoPermission`.
- **Quyền rủi ro cao** (`IsHighRisk = true` trong catalog: khóa/chốt/mở lại tháng, đổi lương, KPI…) được kiểm tra **hai lần**: trước khi chạy, và ngay trước khi lưu trong `CompleteAsync` (`HighRiskCommitCheck`). Nếu quyền bị thu hồi giữa chừng thì không lưu gì và trả 403.
- Catalog được xuất ra `docs/authorization/catalog/core-platform-catalog.json` để auth service biết các mã quyền.

| Tình huống | Phản hồi |
|---|---|
| Thiếu quyền ACCESS của module hoặc quyền hành động | 403 |
| Người dùng hoặc tenant không còn hoạt động | 401 |
| Auth service không trả lời | 503 (không có thời gian ân hạn) |

**Quyền sở hữu dữ liệu của từng người** (ngoài quyền theo module). Ví dụ bảng công: một buổi dạy thuộc về người dạy (người dạy thay nếu có, nếu không là giáo viên của lớp). Không có `TIMESHEET.VIEW_ALL` thì chỉ được thêm, sửa, xóa buổi của chính mình (403). Khóa tháng xét theo **chủ** buổi dạy (tháng đã khóa, hoặc chủ đã submit hay đã được chốt), trừ khi có `TIMESHEET.LOCKED_EDIT`. Quy tắc nằm ở `TimesheetLockGuard.EnsureCanChangeAsync`; mọi lệnh ghi bảng công phải đi qua nó. Tính năng mới có dữ liệu "của từng người" phải kiểm tra quyền sở hữu tương tự, không chỉ kiểm tra quyền module.

**Buổi dạy được trả lương khi đã xác nhận.** Giáo viên điền chi tiết buổi dạy rồi bật "Đã dạy xong" (`TimeSheets.CompletedAt`). Chỉ xác nhận được từ ngày dạy trở đi (theo giờ Việt Nam), và vẫn xác nhận muộn được cho đến khi tháng bị khóa với giáo viên đó. Buổi đã qua ngày mà chưa xác nhận là "Chưa xác nhận": vẫn hiện trong bảng công nhưng không được tính vào Earnings, Gross/Thuế/Net của tháng và bảng lương (`PayrollTimesheetSource` chỉ trả về các buổi đã xác nhận).

**KPI tháng theo lớp phải được duyệt.** Không ai đặt KPI trực tiếp. Người có `PAYROLL.KPI_MANAGE` gửi yêu cầu thay đổi (`KpiChangeRequests`). Lý do của yêu cầu chính là "Lý do đạt KPI" (bắt buộc). Người có `PAYROLL.KPI_APPROVE` (không phải chính người gửi) duyệt hoặc từ chối (khi từ chối phải ghi lý do). Chỉ khi được duyệt, KPI mới được ghi vào `TeacherClassMonthlyKPIs`, bảng mà bảng công và bảng lương đọc. Yêu cầu mới cho cùng lớp, cùng tháng sẽ thay yêu cầu còn đang chờ. Lớp đã chốt công trong tháng thì không cập nhật lại KPI được, gồm ba trường hợp: tháng đã khóa, giáo viên phụ trách hoặc giáo viên dạy lớp trong tháng (kể cả dạy thay) đã được chốt công (Finalized), hoặc đã được duyệt lương (`KpiChangeRules`). Màn hình lấy thông tin này qua `GET api/TimeSheets/KPI/Month`, cùng với danh sách người đã dạy từng lớp trong tháng. Nhờ đó bộ lọc giáo viên tìm được cả lớp mà người đó dạy thay.

**Cách ly dữ liệu theo tenant (Phase 4).** Mọi bảng nghiệp vụ có cột `TenantId`. `MySqlDBContext` tự lọc mọi truy vấn theo tenant của người đang đăng nhập (lấy từ `tenant_id` trong token; không có tenant thì không thấy gì), tự gắn tenant khi thêm dòng, và khi lưu sẽ từ chối (403): dòng của tenant khác, chuyển dòng sang tenant khác, hay khóa ngoại trỏ tới dòng của tenant khác. Handler không bao giờ tự đặt `TenantId` và không dùng `IgnoreQueryFilters`. Mã lớp, tháng chốt công và mã loại hợp đồng thuế là duy nhất **theo từng tenant**. Khung lương, tiêu chí và thang KPI, loại hợp đồng và quy tắc thuế là **của riêng từng tenant** và do tenant tự thiết lập; code không tạo sẵn gì (giá trị khởi đầu không bắt buộc: `database/setup/tenant_default_catalogs.sql`). Mã giáo viên trong request là mã người dùng bên auth service, không phải khóa ngoại của DB: lệnh nào có mã người dùng thì cài `IReferencesUsers`, và `UserReferenceBehavior` từ chối mã không thuộc tenant của người gọi (qua `IUserDirectory`, đã giới hạn theo tenant) trước khi handler chạy. Dữ liệu có sẵn được gán cho tenant sở hữu bằng `database/maintenance/assign_existing_data_to_tenant.sql` sau migration `AddTenantIsolation`; trước khi làm xong bước đó, `Security:InterimAllowedTenantIds` vẫn giới hạn tenant được dùng API.

**Khoản điều chỉnh lương** (`PayrollAdjustments`). Người duyệt lương (`PAYROLL.PAYMENT_APPROVE`) thêm được thưởng hoặc phạt khi duyệt. Người đánh dấu đã thanh toán (`PAYROLL.PAYMENT_MARK_PAID`) thêm được khoản bù thêm hoặc trừ lại, ví dụ để sửa sai sót của tháng trước. Mỗi khoản có số tiền dương (loại khoản quyết định cộng hay trừ), lý do bắt buộc, và nơi tính: **Gross** (tính lại thuế theo loại hợp đồng của giáo viên trong tháng đó) hoặc **Net** (cộng hoặc trừ sau thuế). Không sửa trực tiếp được: rút duyệt sẽ xóa mọi khoản; bỏ đánh dấu đã thanh toán sẽ xóa các khoản thêm lúc thanh toán. Thực nhận âm sẽ bị từ chối. Giáo viên thấy các khoản này cùng lý do trên thẻ tháng ở chấm công và trong thông báo "đã thanh toán". Báo cáo doanh thu tính chúng vào chi phí lương của tháng, ở dòng "Không gắn lớp".

## Lỗi và phản hồi

- Kiểm tra dữ liệu đầu vào đơn giản: **FluentValidation** (`Application/Validators/`) → 400.
- Kiểm tra cần đến DB, trong handler: ném `ArgumentException` (400), `KeyNotFoundException` (404) hoặc `DuplicateNameException` (409, dữ liệu trùng). `ErrorHandlingMiddleware` chuyển chúng thành phản hồi; message của exception là câu người dùng nhìn thấy, nên viết rõ ràng bằng tiếng Việt.
- Handler **không bao giờ** báo lỗi bằng giá trị đặc biệt (`null`, `false`, `-1`). Code cũ còn vài chỗ như vậy; sửa dần khi chạm vào.

## Hạ tầng dùng chung (`BuildingBlocks/Helpers`)

| Helper | Dùng cho |
|---|---|
| `VietnamTime` | "Hôm nay"/"bây giờ" và định dạng theo giờ Việt Nam. Ngày nghiệp vụ **không bao giờ** dùng đồng hồ của server |
| `UtcDates.AsUtc()` | Đánh dấu giá trị đọc từ MySQL là UTC |
| `MoneyFormat.Vnd` | Định dạng tiền |
| `CalendarMonth` | Tháng hợp lệ, khóa `yyyymm`, nhãn "MM/yyyy" |

Thời điểm được lưu (`CreatedDate`, `UpdatedDate`, `...At`) là **UTC**: `DateTime.UtcNow`, không bao giờ `DateTime.Now`.

## Route

Route công khai giữ tiền tố cũ `api/TimeSheets/...` (vd. `api/TimeSheets/Classrooms`) để client hiện có không bị ảnh hưởng. Module mới có thể dùng tiền tố riêng (vd. `api/Payroll/...`, `api/Announcements`).

## Đơn vị tổ chức và phạm vi quyền (HR extension, Phase 1)

- Đơn vị tổ chức là **cây** (`OrgUnits` có `ParentId`, phân loại bằng `OrgUnitTypes`: Trung tâm, Phòng ban...) do **auth service** quản lý; tenant tự khai báo, không có dữ liệu mặc định. Core đọc qua `IUserDirectory.GetOrgUnitsAsync`.
- Một vai trò gán ở một đơn vị có hiệu lực ở đơn vị đó và mọi đơn vị con đang hoạt động, chỉ với các quyền đánh dấu `IsUnitScopable` trong catalog. Quyền tính riêng theo từng đơn vị, không trộn: người ở phòng Giáo viên và phòng Truyền thông không thấy dữ liệu của nhau.
- Lớp, học viên và phân công nhân sự gắn vào một đơn vị (`OrgUnitId`), và chỉ gắn được vào đơn vị có loại đánh dấu `CanOwnData`.
- Truy vấn/lệnh trên dữ liệu thuộc đơn vị implement `IUnitScopedRequest`; `UnitScopeBehavior` gán `Scope` từ ma trận quyền. Đọc một bản ghi ngoài phạm vi: 404; ghi ngoài phạm vi: 403. Người chỉ có quyền ở đơn vị mà gọi endpoint chưa hỗ trợ phạm vi sẽ bị từ chối (fail closed).
- Người xem công theo đơn vị không thấy số tiền (`AmountsHidden`). Quyền lương, thuế, thanh toán, doanh thu, tạo/sửa hồ sơ nhân viên và vị trí chỉ cấp được trên toàn tenant.
- Dữ liệu cũ được gắn vào đơn vị bằng `database/maintenance/assign_classrooms_to_org_units.sql`.

## Nhật ký thay đổi và thông báo cho nhân viên (kế hoạch `docs/plans/03-audit-notification-plan.md`)

- **Một nhật ký chung:** module `Audit`, bảng `AuditEntries`, quyền `AUDIT.ACCESS` và `AUDIT.VIEW` (theo đơn vị: dòng nhật ký thuộc đơn vị nơi thay đổi được làm; dòng không có đơn vị chỉ người có quyền toàn tổ chức mới thấy). Chỉ đọc: `GET api/Audit/Entries`, `GET api/Audit/Modules`. Module nào cũng **không** có bảng nhật ký riêng.
- **Ghi nhật ký:** module gọi `IAuditTrail.RecordAsync(AuditRecord)` (BuildingBlocks). Lệnh chỉ đưa dòng vào unit of work của request, nên dòng nhật ký được lưu cùng giao dịch với thay đổi nghiệp vụ (một `CompleteAsync`). Module tự viết câu tóm tắt tiếng Việt (class Messages của nó) và giá trị trước/sau; Audit không hiểu nghiệp vụ.
- **Thông báo cho nhân viên:** nếu bản ghi có `SubjectEmployeeId` và `Notice`, ngay trước khi lưu `AuditNoticeFlush` gửi thông báo trong ứng dụng (không email) cho nhân viên có tài khoản, mỗi người **một** thông báo cho cả request dù có nhiều thay đổi, và không gửi cho chính người làm thay đổi.
- **Bấm thông báo mở đúng trang:** thông báo lưu `TargetRoute` và `TargetQuery`. Frontend chỉ mở các trang nằm trong danh sách cho phép của nó (`notificationTarget.ts`).
- **Lịch sử phân quyền** vẫn do auth service lưu; màn `/audit` hiển thị nó ở tab thứ hai.

## Phê duyệt nhiều cấp (Approval Management V1, Gate B)

- Module `Approval`, quyền `APPROVAL.*` (ACCESS, DEFINITION_VIEW/MANAGE/PUBLISH, PROCESS_ENABLE, TASK_ACT, MONITOR_VIEW, TASK_MANAGE; DEFINITION_PUBLISH, PROCESS_ENABLE, TASK_ACT, TASK_MANAGE là rủi ro cao). Thiết kế đầy đủ: `docs/architecture/approval-management-v1/` (tài liệu 10 là chuẩn).
- Mặc định **tắt**: chưa có `IApprovalProcess` nào đăng ký thì không thể bật; mỗi quy trình có chế độ Off/Shadow/Enforce theo tổ chức hoặc đơn vị. Phiên bản đã phát hành không bao giờ sửa; yêu cầu giữ nguyên phiên bản lúc gửi.
- Người duyệt: SPECIFIC_USER, SCOPED_ROLE (vai trò tại đơn vị, qua `IUserDirectory.GetByRolesInUnitAsync`; lỗi thư mục là 503, không bao giờ coi là "không có ai") hoặc NEAREST_UNIT_HOLDERS. Không tự gán ADMIN (trừ người dùng cấu hình rõ). Người gửi/đối tượng không tự duyệt; một người không duyệt hai cấp của cùng yêu cầu.
- Thông báo chỉ trong ứng dụng, chỉ cho đúng người được giao; không có số tiền trong snapshot, thông báo hay nhật ký. Nhật ký qua `IAuditTrail`; bảng `ApprovalActions` chỉ thêm, không sửa/xóa.
- Migration `AddApproval` (9 bảng); script `database/deploy/20261224052634_AddApproval.sql`, hoàn tác `docs/plans/04-approval-rollback.sql` (chỉ khi các bảng trống).
