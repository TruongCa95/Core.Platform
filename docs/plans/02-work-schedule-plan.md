# Phase 2 — Kế hoạch: Ca làm và lịch làm việc của nhân viên

Trạng thái: **Gate P đã được duyệt** (D2-1…D2-12 như đề xuất; Q7 = chỉ đánh dấu ngoại lệ, không làm module nghỉ phép/ngày lễ). **Gate I đã làm xong phần code và test, chờ bạn nghiệm thu** (xem báo cáo ở cuối cuộc trò chuyện). Migration `AddWorkSchedule` chưa chạy trên database thật.

Đầu vào:
- [docs/task/02-employee-work-schedule.md](../task/02-employee-work-schedule.md)
- [01-center-rbac-plan.md](01-center-rbac-plan.md) (Phase 1, đã được chấp nhận): cây đơn vị, nhân viên, vị trí, phân công, phạm vi quyền theo đơn vị
- [00-current-state-and-roadmap.md](00-current-state-and-roadmap.md), mục 2.5 (lịch dạy hiện có)

Các quyết định cần bạn chọn được đánh số **D2-x** ở mục 10. Mỗi quyết định có phương án đề xuất.

Quy tắc của dự án vẫn áp dụng: không tạo sẵn hay hard-code dữ liệu nghiệp vụ (ca làm là dữ liệu tenant tự tạo), chữ hiển thị đặt trong class hằng, auth service dùng Hibernate, handler không chứa class static nghiệp vụ.

---

## 1. Mục tiêu và phạm vi

**Trong phạm vi:**
1. **Ca làm** (shift) đặt tên, dùng lại được: giờ bắt đầu, giờ kết thúc, giờ nghỉ, ca qua đêm, múi giờ, ngày hiệu lực; thuộc toàn tenant hoặc một đơn vị.
2. **Lịch làm việc** của nhân viên:
   - Quy tắc lặp hằng tuần, có ngày hiệu lực.
   - Một người nhiều ca trong một ngày.
   - Ngoại lệ cho từng ngày: hủy ca, đổi giờ, đổi người (dạy thay/làm thay).
   - Ca làm một lần, không lặp.
3. Mỗi buổi làm có **đơn vị (nơi làm)** và **vị trí (người đó làm với tư cách gì)**. Không cần lớp học giả để tạo lịch làm.
4. Xem lịch theo ngày, tuần, tháng. Nhân viên xem lịch của mình, quản lý sửa trong phạm vi đơn vị được cấp.
5. **Cảnh báo trùng** giữa lịch làm và lịch dạy, và giữa hai ca làm của cùng một người. Không tự xóa hay tự tính tiền hai lần.
6. **Khóa nguồn ổn định** (`SourceKey`) cho mỗi buổi làm, để Phase 3 sinh "chấm công dự kiến" mà không trùng lặp.
7. Nhật ký thay đổi (audit) cho mọi sửa lịch; quy tắc sửa lịch sau khi đã có chấm công.

**Ngoài phạm vi:**
- Chấm công thực tế, xác nhận giờ làm, lương (Phase 3 trở đi).
- Quản lý nghỉ phép và ngày lễ (chưa có trong hệ thống; xem D2-9).
- Sửa hay thay thế lịch dạy hiện có. Lịch dạy giữ nguyên.

---

## 2. Điểm chạm trong code hiện tại

| Nơi | Hiện trạng | Tác động |
|---|---|---|
| `TimeSheetSchedule` (`timesheetschedules`), module Timesheet | Mỗi dòng là một buổi dạy cụ thể của một lớp; không lặp; tự tạo buổi chấm công | **Không đổi.** Chỉ thêm một cổng đọc (`ITeachingScheduleSource`) để phát hiện trùng |
| `Employee`, `EmployeeAssignment`, `Position` (module Organization, Phase 1) | Nhân viên có hoặc không có tài khoản; phân công theo đơn vị và vị trí, có ngày hiệu lực | Lịch làm tham chiếu nhân viên, đơn vị, vị trí; kiểm tra phân công qua cổng mới của Organization |
| Phạm vi đơn vị (`UnitScope`, `IUnitScopedRequest`) | Đã có, dùng cho lớp, học viên, công, KPI | Dùng lại nguyên cơ chế cho lịch làm |
| `VietnamTime`, `CalendarMonth` | Giờ nghiệp vụ mặc định là giờ Việt Nam | Ca có múi giờ riêng (D2-7); mặc định theo `VietnamTime` |
| `TimesheetPeriods`, `TimesheetSubmissions` | Khóa tháng cho công giảng dạy | **Không dùng** cho lịch làm; khóa lịch làm đi qua cổng riêng (mục 5.5) |
| Frontend `features/schedule` (`WeekTimetable`, `ScheduleCard`, `ScheduleFormModal`, `CopyWeekModal`) | Lưới tuần tự viết bằng antd, gắn với lớp học | Dùng lại phần lưới tuần; tách phần gắn với lớp ra ngoài (mục 6) |
| Nền tảng chạy nền | Không có `IHostedService`, và bộ lọc tenant khiến một job nền không có danh sách tenant để lặp | Là lý do chọn "lịch ảo + ngoại lệ" ở D2-1 |
| Nghỉ phép, ngày lễ | Không có module nào | Xem D2-9 |

---

## 3. Mô hình dữ liệu

Module mới **WorkSchedule** (`Modules/WorkSchedule`). Mọi bảng là `BaseEntity`: có `TenantId`, bị lọc theo tenant, bị chặn ghi chéo tenant. Không tạo khóa ngoại sang bảng của module khác (cùng lý do với Phase 1: collation chưa đồng nhất, và ranh giới module); kiểm tra tham chiếu trong handler.

### 3.1 `WorkShifts` — ca làm

| Cột | Ý nghĩa |
|---|---|
| `Code`, `Name` | Mã duy nhất trong tenant, tên hiển thị |
| `StartTime`, `EndTime` | Giờ địa phương của ca. `EndTime <= StartTime` nghĩa là ca **qua đêm** (kết thúc ngày hôm sau) |
| `BreakMinutes` | Giờ nghỉ không tính (từ 0, nhỏ hơn độ dài ca) |
| `TimeZoneId` | Múi giờ IANA của ca (D2-7) |
| `OrgUnitId` | Rỗng: dùng được ở mọi đơn vị (chỉ người có quyền toàn tenant quản lý). Có giá trị: dùng trong đơn vị đó và các đơn vị con |
| `ValidFrom`, `ValidTo` | Ngày hiệu lực của chính ca (rỗng: không giới hạn) |
| `IsActive` | Ngừng dùng ca mà không xóa dữ liệu cũ |

Ca là mẫu: khi gán, giờ và tên ca được **chụp lại** vào buổi làm (xem 3.3) để sửa ca về sau không làm đổi lịch đã qua.

### 3.2 `WorkScheduleRules` — quy tắc lặp hằng tuần

| Cột | Ý nghĩa |
|---|---|
| `EmployeeId`, `WorkShiftId` | Ai làm ca nào |
| `OrgUnitId`, `PositionId` | Làm ở đâu, với vị trí nào |
| `DaysOfWeek` | Các thứ trong tuần (bit Thứ Hai … Chủ Nhật) |
| `EffectiveFrom`, `EffectiveTo` | Khoảng ngày áp dụng; `EffectiveTo` rỗng: chưa kết thúc |
| `ShiftName`, `StartTime`, `EndTime`, `BreakMinutes`, `TimeZoneId` | Bản chụp của ca lúc tạo/đổi quy tắc (sửa ca về sau không đổi lịch đã có) |
| `Version` | Số phiên bản để chặn hai người sửa cùng lúc (xung đột → 409) |
| `Note`, `IsActive` | Ghi chú; xóa mềm |

Quy tắc **không bị sinh ra thành hàng loạt dòng**; buổi làm của quy tắc được tính khi cần (mục 5.1).

### 3.3 `WorkScheduleEntries` — buổi làm được lưu riêng

Chỉ lưu hai loại buổi, không lưu mọi buổi của quy tắc:
- `Origin = Manual`: ca làm một lần, không thuộc quy tắc nào.
- `Origin = Override`: ngoại lệ của một buổi do quy tắc sinh ra (hủy, đổi giờ, đổi người).

| Cột | Ý nghĩa |
|---|---|
| `SourceKey` | Khóa nguồn ổn định, duy nhất trong tenant (5.2) |
| `Origin`, `RuleId` | Loại, và quy tắc gốc nếu là ngoại lệ |
| `WorkDate` | Ngày làm theo giờ địa phương của ca (ngày bắt đầu) |
| `EmployeeId`, `SubstitutedFromEmployeeId` | Người làm; người ban đầu nếu là làm thay |
| `WorkShiftId`, `ShiftName`, `StartTime`, `EndTime`, `BreakMinutes`, `TimeZoneId` | Ca và giờ đã chụp lại; `WorkShiftId` rỗng cho ca tự do |
| `OrgUnitId`, `PositionId` | Nơi làm và vị trí |
| `Status` | `Planned` hoặc `Cancelled` |
| `CancelReason`, `Note` | Lý do hủy (bắt buộc khi hủy), ghi chú |

### 3.4 `WorkScheduleChangeLogs` — nhật ký

Mỗi thao tác tạo, sửa, hủy, đổi người hay kết thúc quy tắc ghi một dòng: ai, lúc nào (UTC), hành động, `SourceKey` hoặc `RuleId`, giá trị trước và sau (văn bản ngắn), lý do. Không sửa, không xóa dòng nhật ký.

### 3.5 `WorkConflictReviews` — đã xem cảnh báo trùng

Một dòng cho mỗi cặp (buổi làm, buổi dạy) mà người quản lý đã xem và chấp nhận: `WorkSourceKey`, `TeachingScheduleId`, người xem, thời điểm, ghi chú. Bảng này chỉ để ẩn cảnh báo đã xem (D2-5); nó **không** thay đổi lịch hay tiền công.

### 3.6 Index và ràng buộc
- `WorkShifts`: duy nhất `(TenantId, Code)`.
- `WorkScheduleRules`: index `(TenantId, EmployeeId, EffectiveFrom)`, `(TenantId, OrgUnitId)`.
- `WorkScheduleEntries`: duy nhất `(TenantId, SourceKey)`; index `(TenantId, EmployeeId, WorkDate)`, `(TenantId, OrgUnitId, WorkDate)`.
- Tất cả bảng mới gán cho module WorkSchedule trong `ModuleBoundaryTests`.

---

## 4. Phân quyền

Module `WORK_SCHEDULE` có quyền riêng (không dùng chung `TIMESHEET.SCHEDULE_*`, vì đó là lịch dạy). Quyền đánh dấu **theo đơn vị** dùng được khi vai trò gán ở một đơn vị (cơ chế Phase 1).

| Quyền | Theo đơn vị | Làm được gì |
|---|---|---|
| `WORK_SCHEDULE.ACCESS` | Có | Mở module |
| `WORK_SCHEDULE.SHIFT_VIEW` | Có | Xem ca làm |
| `WORK_SCHEDULE.SHIFT_MANAGE` | Có | Tạo, sửa, ngừng ca. Ca không gắn đơn vị chỉ người có quyền toàn tenant sửa được |
| `WORK_SCHEDULE.SCHEDULE_VIEW` | Có | Xem lịch làm của mọi người trong đơn vị |
| `WORK_SCHEDULE.SCHEDULE_MANAGE` | Có | Tạo, sửa quy tắc, thêm ca một lần, hủy, đổi giờ, đổi người |
| `WORK_SCHEDULE.EDIT_PAST` | Có | Sửa buổi đã qua (D2-8) |
| `WORK_SCHEDULE.MY_VIEW` | Không | Xem **lịch của chính mình** (nhân viên có tài khoản, gắn với hồ sơ qua `Employee.UserId`) |
| `WORK_SCHEDULE.CONFLICT_REVIEW` | Có | Xem danh sách cảnh báo trùng và đánh dấu đã xem |

Quy tắc áp dụng:
- Đọc một buổi làm ngoài phạm vi: 404. Ghi ngoài phạm vi: 403 (D1-7).
- Phạm vi của một buổi làm là **đơn vị nơi làm** (`OrgUnitId`), không phải đơn vị của nhân viên. Người có quyền ở VLB chỉ thấy và sửa các buổi làm tại VLB, kể cả khi nhân viên đó cũng làm ở TC.
- Mọi lệnh đặt đơn vị, ca, vị trí hay nhân viên đều qua kiểm tra tham chiếu cùng tenant (`IReferencesOrgUnits`, và kiểm tra nhân viên, vị trí, ca trong handler). Đơn vị phải thuộc loại cho phép gắn dữ liệu (D1-14, phương án B).
- Mọi endpoint có `[HasPermission]`; lệnh và truy vấn trên dữ liệu thuộc đơn vị dùng `IUnitScopedRequest`.
- Không quyền nào là high-risk ở Phase 2 (chưa liên quan đến tiền); sẽ xem lại ở Phase 3 khi lịch làm nuôi chấm công.

---

## 5. Sinh lịch, đối soát và ví dụ

### 5.1 Chiến lược: quy tắc + ngoại lệ, tính khi cần (D2-1, đề xuất)

Buổi làm của một quy tắc **không được lưu hàng loạt**. Khi xem một khoảng ngày, hệ thống:
1. Lấy các quy tắc có hiệu lực trong khoảng.
2. Với mỗi ngày khớp `DaysOfWeek` và nằm trong `[EffectiveFrom, EffectiveTo]`, tạo một buổi "ảo" có `SourceKey` suy ra được.
3. Thay buổi ảo bằng dòng `WorkScheduleEntries` có cùng `SourceKey` nếu có (hủy, đổi giờ, đổi người).
4. Cộng thêm các ca một lần trong khoảng.

Lý do chọn cách này:
- Không cần job nền. Hệ thống hiện không có `BackgroundService`, và bộ lọc tenant cấm `IgnoreQueryFilters`, nên job nền không có cách an toàn để liệt kê tenant.
- Không có "chân trời sinh lịch" (ví dụ chỉ sinh trước 60 ngày) khiến lịch xa bị trống.
- Sửa quy tắc có hiệu lực ngay, không phải sinh lại hay dọn dòng thừa.
- "Chạy job nhiều lần" không còn là rủi ro, vì không có job. Tính lại cùng một khoảng luôn cho cùng một kết quả.

Phương án thay thế (lưu từng buổi và chạy job sinh lịch) được trình bày ở D2-1 cùng lý do không đề xuất.

Giới hạn: một lần xem tối đa **93 ngày**; vượt thì từ chối với thông báo rõ.

### 5.2 Khóa nguồn ổn định (`SourceKey`)

| Loại buổi | `SourceKey` |
|---|---|
| Từ quy tắc | `WS:rule:{ruleId}:{yyyy-MM-dd}` (ngày địa phương của ca) |
| Ca một lần | `WS:manual:{entryId}` |

Khóa **không đổi** khi buổi bị đổi giờ hay đổi người; nó định danh "ô lịch" chứ không định danh người. Phase 3 tạo chấm công dự kiến với khóa `(SourceKey, EmployeeId)`, nên tính lại hay chạy lại không tạo bản trùng.

Sửa quy tắc **từ một ngày trở đi** (D2-2) kết thúc quy tắc cũ ở ngày trước đó và tạo quy tắc mới. Các buổi đã qua giữ khóa cũ; các buổi từ ngày đó có khóa theo quy tắc mới.

### 5.3 Phát hiện trùng

| Loại trùng | Xử lý |
|---|---|
| Hai ca làm của **cùng một người** chồng giờ | **Chặn khi lưu** (D2-4), vì trả lương hai lần là rủi ro |
| Ca làm trùng **buổi dạy** của cùng người | **Cảnh báo, có thể xem và chấp nhận** (D2-5). Không xóa, không sửa, không trừ tiền công nào |
| Làm ngoài khoảng phân công của người đó ở đơn vị và vị trí đó | Chặn khi tạo (D2-3); nếu phân công kết thúc sau khi tạo lịch thì buổi đó hiện cảnh báo, không bị xóa |

Cảnh báo trùng với lịch dạy lấy từ cổng `ITeachingScheduleSource` (định nghĩa ở `WorkSchedule.Contracts`, Timesheet hiện thực): trả các buổi dạy của một giáo viên trong khoảng. Nhân viên không có tài khoản không có buổi dạy nên không có cảnh báo loại này.

### 5.4 Ca qua đêm, múi giờ, ranh giới tháng

- Buổi làm có `WorkDate` là ngày bắt đầu theo giờ địa phương của ca. Giờ bắt đầu và kết thúc tuyệt đối (UTC) được tính từ ngày, giờ và `TimeZoneId`; ca qua đêm kết thúc vào ngày hôm sau.
- Một ca 22:00–06:00 bắt đầu ngày 31/12 thuộc tháng 12 (D2-6, tính theo ngày bắt đầu), dù kết thúc ngày 01/01.
- Quy tắc kéo dài qua nhiều tháng không cần xử lý riêng: mỗi lần xem là một khoảng ngày.
- Thời lượng kế hoạch = (kết thúc − bắt đầu) − giờ nghỉ.

### 5.5 Sửa lịch sau khi đã có chấm công

Phase 2 chưa có chấm công, nhưng khung quy tắc được đặt sẵn:
- Cổng `IWorkAttendanceLock` (ở `WorkSchedule.Contracts`) trả lời "buổi này đã có chấm công đã chốt chưa". Phase 2 đăng ký một bản trả lời "chưa bao giờ khóa"; Phase 3 thay bằng bản thật.
- Buổi đã khóa: **không sửa, không hủy, không đổi người** (trả 409 với lý do). Muốn đổi phải đi qua quy trình điều chỉnh của Phase 3.
- Buổi đã qua nhưng chưa khóa: chỉ người có `EDIT_PAST` sửa được, và bắt buộc ghi lý do (D2-8).
- Mọi thay đổi đều ghi `WorkScheduleChangeLogs`; không có thay đổi nào âm thầm.

### 5.6 Ví dụ

**A. Quy tắc hằng tuần.** Lễ tân An làm ca "Sáng" 08:00–12:00 các Thứ Hai, Tư, Sáu tại VLB từ 05/01/2026 (Thứ Hai) không có ngày kết thúc. Xem tuần 12–18/01 hiện ba buổi: Thứ Hai 12/01, Thứ Tư 14/01 và Thứ Sáu 16/01. Không có dòng nào trong `WorkScheduleEntries`.

**B. Hủy một buổi.** Quản lý hủy buổi 14/01 với lý do "An nghỉ ốm". Tạo một dòng `Override`, `SourceKey = WS:rule:{id}:2026-01-14`, `Status = Cancelled`. Các buổi 12/01 và 16/01 không đổi. Hủy lại cùng buổi là no-op (không tạo dòng thứ hai).

**C. Làm thay.** Buổi 16/01 do Bình làm thay An. Dòng `Override` cùng `SourceKey` có `EmployeeId = Bình`, `SubstitutedFromEmployeeId = An`. Lịch của An không còn buổi này; lịch của Bình có. Bình phải có phân công phù hợp ở VLB (D2-3).

**D. Sửa quy tắc từ một ngày.** Từ 01/02, An chuyển sang ca "Chiều" 13:00–17:00. Quy tắc cũ được kết thúc ngày 31/01; quy tắc mới bắt đầu 01/02. Lịch tháng 1 giữ nguyên; các ngoại lệ của tháng 1 vẫn gắn đúng quy tắc cũ.

**E. Ca qua đêm.** Bảo vệ Cường làm ca "Đêm" 22:00–06:00, Thứ Bảy. Buổi Thứ Bảy 26/12/2026 có bắt đầu 26/12 22:00 và kết thúc 27/12 06:00 (giờ địa phương), thuộc tháng của ngày 26/12. Một ca khác của Cường bắt đầu 27/12 05:00 bị chặn vì chồng giờ.

**F. Trùng lịch dạy.** Cô Dung vừa có buổi dạy lớp A 18:00–19:30 vừa được xếp ca trực 17:00–19:00 cùng ngày. Hiện cảnh báo "trùng 18:00–19:00" cho cặp này. Quản lý bấm "đã xem, chấp nhận" kèm ghi chú; cảnh báo ẩn đi. Buổi dạy, ca trực và chấm công của hai bên không đổi.

**G. Nhiều đơn vị.** Em Giang làm sáng ở VLB và chiều ở TC cùng ngày. Hai quy tắc, hai đơn vị. Quản lý VLB chỉ thấy ca sáng; quản lý TC chỉ thấy ca chiều. Hai ca không chồng giờ nên không có cảnh báo.

**H. Sửa sau khi chấm công đã chốt (từ Phase 3).** Buổi 10/01 đã có chấm công chốt. Yêu cầu hủy buổi này trả 409 "buổi này đã chốt công, hãy điều chỉnh qua chấm công". Không có dòng nhật ký thay đổi lịch nào được ghi, vì không có thay đổi.

---

## 6. API và giao diện

### 6.1 API (`api/WorkSchedule/...`, cùng kiểu với các module khác)

| Phương thức, đường dẫn | Quyền | Mô tả |
|---|---|---|
| `GET Shifts` | `SHIFT_VIEW` | Danh sách ca (lọc theo đơn vị, còn hiệu lực) |
| `POST Shifts`, `PUT Shifts/{id}` | `SHIFT_MANAGE` | Tạo, sửa ca; ngừng dùng bằng cờ `IsActive` |
| `GET Rules` | `SCHEDULE_VIEW` | Quy tắc theo nhân viên hoặc đơn vị |
| `POST Rules` | `SCHEDULE_MANAGE` | Tạo quy tắc lặp |
| `PUT Rules/{id}` | `SCHEDULE_MANAGE` | Sửa từ một ngày trở đi (`applyFrom`) |
| `POST Rules/{id}/End` | `SCHEDULE_MANAGE` | Kết thúc quy tắc từ một ngày |
| `POST Entries` | `SCHEDULE_MANAGE` | Thêm ca một lần |
| `POST Occurrences/Cancel`, `/Change`, `/Substitute` | `SCHEDULE_MANAGE` | Hủy, đổi giờ, đổi người một buổi (thân yêu cầu có `sourceKey`) |
| `GET Occurrences?from&to&employeeId&orgUnitId` | `SCHEDULE_VIEW` | Lịch đã tính của nhiều người (tối đa 93 ngày) |
| `GET My?from&to` | `MY_VIEW` | Lịch của chính mình |
| `GET Conflicts?from&to&orgUnitId` | `CONFLICT_REVIEW` | Cảnh báo trùng |
| `POST Conflicts/Review` | `CONFLICT_REVIEW` | Đánh dấu đã xem một cảnh báo |
| `GET ChangeLog?...` | `SCHEDULE_VIEW` | Nhật ký thay đổi (phân trang) |

Vài quy ước: ngày gửi lên là ngày địa phương, giờ gửi lên dạng `HH:mm`; kết quả trả cả giờ địa phương và mốc UTC. Mọi lỗi nghiệp vụ trả thông báo tiếng Việt từ class hằng `WorkScheduleMessages`.

### 6.2 Giao diện (frontend)

Tuyến mới **`/work-schedule`** ("Lịch làm việc"), đăng ký ở bốn nơi theo quy ước (route, `routeModules.ts`, `NAV_ITEMS`, tài liệu):
- Tab **Lịch**: chuyển ngày, tuần, tháng; lọc theo đơn vị (cây đơn vị) và nhân viên; dùng lại lưới tuần hiện có sau khi tách phần gắn lớp học; thao tác: thêm ca một lần, hủy, đổi giờ, đổi người.
- Tab **Quy tắc lặp**: danh sách và form (nhân viên, ca, đơn vị, vị trí, các thứ, ngày hiệu lực); sửa từ một ngày.
- Tab **Ca làm**: danh sách và form ca.
- Tab **Cảnh báo trùng**: danh sách cặp trùng, nút "đã xem" kèm ghi chú.
- Tab **Nhật ký**: ai đã đổi gì, khi nào.
- Trang **Lịch của tôi** cho nhân viên có tài khoản (hoặc tab riêng ẩn theo quyền `MY_VIEW`).

Ẩn hay hiện theo quyền chỉ là tiện lợi; backend quyết định từng cuộc gọi.

---

## 7. Trường hợp biên

- Lịch trống: trả danh sách rỗng, không lỗi.
- Quy tắc không có ngày nào khớp trong khoảng (ví dụ chọn Thứ Bảy nhưng khoảng hiệu lực chỉ có ngày trong tuần): vẫn lưu được, lịch rỗng; cảnh báo nhẹ trên form.
- `EffectiveTo` nhỏ hơn `EffectiveFrom`: từ chối.
- Ca bị ngừng dùng hoặc hết hiệu lực: không gán thêm được; các quy tắc đang dùng ca đó vẫn chạy bằng giờ đã chụp lại (quy tắc lưu tham chiếu ca; xem thêm D2-12).
- Nhân viên bị ngừng (`Inactive`) hoặc phân công kết thúc: các buổi từ ngày đó hiện cảnh báo, không bị xóa.
- Đơn vị bị ngừng hoạt động: không tạo lịch mới ở đó; lịch cũ vẫn xem được.
- Đổi người sang người đã có ca chồng giờ: chặn (D2-4).
- Hủy buổi đã hủy, hoặc đổi người sang chính người đó: không làm gì, không ghi nhật ký.
- Quy tắc bị sửa đồng thời bởi hai người: dùng cột phiên bản; người sau nhận lỗi 409 và phải tải lại.
- Khoảng xem lớn hơn 93 ngày hoặc `from > to`: từ chối.
- Giờ mùa hè/đông (nếu tenant chọn múi giờ có chuyển giờ): giờ UTC được tính bằng `TimeZoneInfo`; ca nằm trong khoảng "giờ không tồn tại" bị từ chối khi lưu.
- Nhân viên không có tài khoản: có lịch như mọi người, do quản lý quản lý; không có "Lịch của tôi".

---

## 8. Kế hoạch test

**Backend (xUnit):**
- Mở rộng quy tắc: thứ trong tuần, ranh giới tháng và năm, `EffectiveFrom/To`, nhiều ca một ngày, tuần không có buổi.
- Ca qua đêm, ngày bắt đầu và ngày kết thúc, thuộc tháng của ngày bắt đầu, ví dụ E.
- Múi giờ: tính UTC, ngày địa phương khác ngày UTC, giờ không tồn tại.
- Ngoại lệ: hủy, đổi giờ, đổi người, hủy lặp lại không tạo trùng, `SourceKey` không đổi khi đổi người.
- Sửa quy tắc từ một ngày: quy tắc cũ kết thúc, quy tắc mới bắt đầu, ngoại lệ cũ vẫn gắn đúng.
- Tính lại cùng một khoảng nhiều lần cho cùng kết quả (thay cho "chạy job lặp").
- Trùng làm-làm bị chặn, trùng làm-dạy chỉ cảnh báo, cảnh báo đã xem bị ẩn, lịch dạy không bị đổi.
- Phân công: tạo khi chưa có phân công bị từ chối; phân công kết thúc sau đó chỉ sinh cảnh báo.
- Phân quyền: đọc và ghi ngoài phạm vi (404 và 403), quyền theo đơn vị, người chỉ có quyền ở một đơn vị không thấy buổi của đơn vị khác dù cùng nhân viên, `MY_VIEW` chỉ thấy lịch của mình, cô lập tenant.
- Khóa chấm công: buổi bị khóa trả 409; buổi quá khứ cần `EDIT_PAST`; mọi thay đổi có nhật ký.
- Kiến trúc: bảng mới gán cho module; WorkSchedule chỉ tham chiếu `Contracts` của module khác; mọi endpoint có `[HasPermission]`; catalog xuất ra JSON và khớp với auth service.
- Test tích hợp MySQL (chạy khi có `TEST_MYSQL_CONNECTION`): migration, ràng buộc duy nhất, truy vấn khoảng ngày.
- Hồi quy: toàn bộ test hiện có (lịch dạy, công, khóa tháng, lương) phải qua nguyên vẹn.

**Frontend (Vitest, `model/`):** tính tuần, tháng và vị trí khối trên lưới, ca qua đêm cắt đôi hai ngày khi vẽ, nhóm cảnh báo, gắn nhãn tiếng Việt.

---

## 9. Migration, triển khai và rollback

- Một migration EF `AddWorkSchedule` tạo 5 bảng mới và index; **không đổi bảng cũ**, không backfill, không dữ liệu mặc định. Script triển khai idempotent ở `database/deploy/`; cập nhật `live-schema.reference.txt`.
- Catalog quyền: thêm module `WORK_SCHEDULE`, xuất lại JSON (Core và bản sao ở auth service). Auth service tự đồng bộ catalog khi khởi động; **không cần migration Flyway mới**.
- Vai trò hiện có không tự có quyền mới. Quản trị viên cấp quyền trên màn "Ma trận phân quyền".
- Rollback: `docs/plans/02-work-schedule-rollback.sql` xóa 5 bảng mới và dòng lịch sử migration; vì Phase 2 không đổi bảng cũ nên rollback không mất dữ liệu cũ. Quyền `WORK_SCHEDULE.*` còn lại trong catalog của auth service chỉ là mục không có endpoint tương ứng (vô hại), và được dọn bằng cách xuất lại catalog ở bản Core cũ.
- Mình sẽ không chạy migration trên database thật; mình chuẩn bị script và hướng dẫn.

---

## 10. Quyết định cần duyệt

| # | Câu hỏi | Đề xuất |
|---|---|---|
| **D2-1** | Cách có lịch cho những ngày tới | **Quy tắc + ngoại lệ, tính khi cần** (mục 5.1), không job nền. Thay thế: lưu từng buổi và chạy job sinh lịch hằng ngày; không đề xuất vì hệ thống chưa có job nền, job sẽ cần cách liệt kê tenant ngoài bộ lọc tenant, lịch xa bị trống, và sửa quy tắc phải sinh lại và dọn dòng |
| **D2-2** | Sửa quy tắc | **Sửa từ một ngày trở đi** = kết thúc quy tắc cũ rồi tạo quy tắc mới (giữ lịch sử). Thay thế: sửa tại chỗ (làm đổi cả quá khứ, không đề xuất) |
| **D2-3** | Làm khi chưa có phân công (nhân viên, đơn vị, vị trí) | **Chặn khi tạo**; phân công kết thúc về sau chỉ cảnh báo. Thay thế: chỉ cảnh báo |
| **D2-4** | Hai ca làm của cùng một người chồng giờ | **Chặn khi lưu** |
| **D2-5** | Ca làm trùng buổi dạy | **Cảnh báo, ghi nhận "đã xem" (bảng `WorkConflictReviews`)**, không đổi lịch hay tiền. Thay thế: chỉ cảnh báo, không lưu việc đã xem (cảnh báo hiện lại mỗi lần) |
| **D2-6** | Ca qua đêm thuộc tháng nào | **Tháng của ngày bắt đầu** |
| **D2-7** | Múi giờ | **`TimeZoneId` bắt buộc trên mỗi ca**, giao diện điền sẵn giờ Việt Nam (`VietnamTime`); không có danh sách múi giờ cứng ngoài danh sách của hệ điều hành. Thay thế: cả hệ thống chỉ dùng giờ Việt Nam (đơn giản hơn, nhưng chưa đáp ứng "time zone" trong yêu cầu) |
| **D2-8** | Sửa buổi đã qua (chưa khóa) | **Cần quyền `EDIT_PAST` và ghi lý do**. Buổi đã khóa chấm công: không sửa |
| **D2-9** | Nghỉ phép và ngày lễ | **Không làm module nghỉ phép** (hệ thống chưa có). Chỉ có ngoại lệ "hủy buổi" kèm lý do tự do; định nghĩa ranh giới để về sau cắm nguồn nghỉ phép. **Câu Q7 (nghỉ phép/ngày lễ hiện quản lý ở đâu) vẫn chưa được trả lời; mình cần câu trả lời nếu bạn muốn làm khác đề xuất** |
| **D2-10** | Ai xem được lịch của mình | Nhân viên **có tài khoản** (qua `Employee.UserId`) với quyền `MY_VIEW`; nhân viên không có tài khoản do quản lý quản lý và xuất lịch ở các phase sau |
| **D2-11** | Phạm vi lặp | **Chỉ lặp hằng tuần** (mọi tuần), xem tối đa 93 ngày một lần. Lặp cách tuần là mở rộng nhỏ về sau nếu cần |
| **D2-12** | Quy tắc đang dùng một ca bị sửa giờ | **Quy tắc chụp lại giờ của ca lúc tạo**; sửa ca không tự đổi quy tắc cũ (cần chọn "áp dụng cho các quy tắc đang dùng" mới đổi, từ một ngày trở đi). Thay thế: quy tắc luôn đi theo ca hiện tại (đổi cả lịch cũ, không đề xuất) |

**Câu hỏi mở cần bạn trả lời (không có đề xuất mặc định hợp lý):**
- **Q7:** nghỉ phép và ngày lễ hiện quản lý ở đâu (hệ thống khác, Excel), và có cần làm module nghỉ phép riêng không, hay chỉ đánh dấu ngoại lệ trên lịch (D2-9)?

---

## 11. Thứ tự thực hiện sau khi duyệt (Gate I)

1. Entity, enum, `DbContext`, migration, script triển khai, cập nhật `live-schema.reference.txt`, cập nhật `ModuleBoundaryTests`.
2. Catalog quyền `WORK_SCHEDULE`, xuất JSON; cổng `IEmployeeAssignmentSource` ở Organization và `ITeachingScheduleSource` ở Timesheet; cổng `IWorkAttendanceLock` với bản mặc định.
3. Logic tính lịch (mở rộng quy tắc, ngoại lệ, ca qua đêm, múi giờ) dưới dạng dịch vụ inject được, kèm test.
4. Lệnh và truy vấn: ca, quy tắc, ca một lần, ngoại lệ, xem lịch, lịch của tôi, cảnh báo trùng, nhật ký.
5. Controller, `WorkScheduleMessages`, kiểm tra bảo mật và cô lập tenant.
6. Giao diện `/work-schedule` và "Lịch của tôi", tách phần lưới tuần dùng chung khỏi lịch dạy, kiểm tra không ảnh hưởng `/dashboard`.
7. Tài liệu (tiếng Việt và `docs/ai/development-guide.md`), rollback script, chạy `dotnet build`, `dotnet test`, `./mvnw test`, `tsc`, `lint`, `npm test`.
8. **Báo cáo Gate I**: minh họa tạo, sửa, xem ca và phân quyền, kết quả hồi quy. **DỪNG chờ bạn chấp nhận** trước khi sang Phase 3.

---

## 12. Tiêu chí hoàn thành

- Tạo, sửa, ngừng ca; tạo quy tắc lặp, ca một lần, hủy, đổi giờ, đổi người; xem ngày, tuần, tháng; "Lịch của tôi" hoạt động.
- Mỗi buổi có `SourceKey` ổn định; tính lại không tạo bản trùng.
- Cảnh báo trùng lịch dạy hoạt động; chặn trùng làm-làm; không tự xóa hay tính tiền hai lần.
- Quyền theo đơn vị đúng: không đọc hay ghi chéo đơn vị; cô lập tenant; mọi endpoint có `[HasPermission]`.
- Mọi thay đổi có nhật ký; buổi đã khóa không đổi được.
- Lịch dạy và toàn bộ test hiện có chạy nguyên vẹn; `dotnet build`, `dotnet test`, `./mvnw test`, `tsc`, `lint`, `npm test` đều qua.
- Migration idempotent, có rollback; không đụng bảng cũ.
- Tài liệu cập nhật; không còn dữ liệu nghiệp vụ hard-code; chữ hiển thị đều nằm trong class hằng.
