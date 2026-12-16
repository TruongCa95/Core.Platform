# Phân tích: role động, phân cấp, quyền riêng theo user, và "ai là giáo viên"

Trạng thái: **bản phân tích để quyết định.** Ngày 16/12/2026. **R4 đã làm xong (16/12/2026):** .NET đọc danh bạ qua API nội bộ của auth service, không còn đọc bảng auth. Các phần còn lại chưa triển khai.
Phạm vi: auth service (Identity.Auth, Java), Core.Platform (.NET), frontend (timesheet-management).

## 1. Yêu cầu

1. **Role động.** Sau này sẽ có thêm Director, Vice Director… mà không phải sửa code.
2. **Phân cấp trong role.** Các role có thứ bậc với nhau.
3. **Quyền riêng theo user.** Hai người cùng role nhưng có quyền khác nhau.
4. Hệ quả của (1): không thể dùng **tên role** để biết ai là giáo viên.

## 2. Hiện trạng

| Khía cạnh | Hiện tại | Nơi trong code |
|---|---|---|
| Tạo role | **Đã động.** Tenant tự tạo, đổi tên, xóa role và tick quyền trên màn "Ma trận phân quyền". Role `ADMIN` là role hệ thống, luôn có mọi quyền. | `RoleAdministrationService` (Java) |
| Quyền hiệu lực | **Hợp** các quyền của mọi role user đang giữ. Không có quyền riêng theo user, không có "tước quyền". | `AuthorizationContextService.contextFor` (Java) |
| Ai quản lý được ai | Chỉ quản lý được user mà **tập quyền là tập con** của quyền mình. Chỉ gán hay gỡ được role mà mình có **đủ mọi quyền** của role đó. | `ensureCanManageUser`, `ensureCanAssign` |
| Cấp quyền | Chỉ cấp hay thu hồi được quyền **mình đang có** (D15). Quyền rủi ro cao được kiểm tra hai lần. | `guardChange`, `HighRiskCommitCheck` (.NET) |
| Phạm vi dữ liệu | Chỉ có một mức nhị phân: `TIMESHEET.VIEW_ALL` (xem của mọi người) hoặc chỉ của mình. | Các handler Timesheet |
| Thay đổi quyền có hiệu lực | Tối đa sau 5 giây (policy version); mọi thay đổi có audit. | `PolicyVersionService`, `PermissionAuditLogs` |
| "Ai là giáo viên" | **Không thống nhất**, xem mục 6. | |

**Phát hiện quan trọng (đã xử lý ngày 16/12/2026, xem R4):** trước đây quyền hiệu lực được tính ở **hai nơi độc lập**:
- Java, `AuthorizationContextService`: dùng cho mọi quyết định cho phép hay từ chối.
- .NET, `Infrastructure/Identity/UserDirectory.GetByPermissionAsync`: một câu SQL đọc thẳng bảng `userroles`/`rolepermissions` để trả lời "ai có quyền X" (danh sách chốt công, người nhận thông báo duyệt lương…).

Mọi thay đổi về cách tính quyền (quyền riêng theo user, kế thừa role…) **phải sửa cả hai nơi cùng lúc**, nếu không hai service sẽ trả lời khác nhau. Cách bền vững là để .NET hỏi auth service qua API nội bộ, thay cho câu SQL. Hướng này đã được quyết định trước đó (khi tách DB auth) nhưng đang hoãn; các thay đổi dưới đây là lý do tốt để làm nó sớm hơn.

## 3. Vấn đề A: "phân cấp" nghĩa là gì?

"Phân cấp" có thể hiểu theo ba nghĩa khác nhau, có thể dùng nhiều nghĩa cùng lúc.

### A1. Kế thừa quyền giữa các role

Role có "role cha": Director ⊇ Vice Director ⊇ Teacher. Role con có quyền gì thì role cha tự có theo.

- **Cách làm:** thêm `Roles.ParentRoleId`. Quyền hiệu lực của một role bằng quyền của nó cộng quyền của mọi role con. Phải chặn vòng lặp.
- **Ưu:** sửa quyền một chỗ thì lan lên các cấp trên.
- **Nhược:**
  - Thay đổi **lan ngầm**: tick thêm một quyền cho Teacher là Director cũng có ngay, người sửa dễ không để ý.
  - Màn ma trận phải tách quyền "có sẵn" khỏi quyền "kế thừa".
  - Kiểm tra D15 và audit phức tạp hơn.
  - Thực tế ít khi cấp trên cần **đúng mọi** quyền của cấp dưới. Ví dụ Director không cần "submit bảng công của mình".
- **Chi phí:** trung bình, ở cả Java và câu SQL .NET.
- **Đề xuất:** **không làm.** Thay bằng chức năng "Tạo role từ role có sẵn" (sao chép quyền một lần), vừa rõ ràng vừa không gây thay đổi ngầm.

### A2. Cấp bậc quản lý (level)

Mỗi role có một số cấp, ví dụ Director 100, Vice Director 80, Manager 60, Teacher 20. Người có cấp cao hơn mới quản lý được người cấp thấp hơn.

- **Cách làm:** thêm `Roles.Level` (số nguyên). Cấp của user bằng cấp cao nhất trong các role user giữ. Luật mới: được tạo, sửa, khóa, đặt lại mật khẩu cho user, hay gán role, khi **cấp mình cao hơn hẳn** cấp của user hoặc role đó. Luật này **thêm vào** luật tập con hiện tại, không thay thế.
- **Ưu:**
  - Giải quyết đúng chuyện "Vice Director không được sửa Director", kể cả khi hai người có tập quyền gần giống nhau.
  - Đơn giản, dễ giải thích.
  - Hiện chỉ có luật tập con thì hai người cùng quyền vẫn đặt lại mật khẩu được cho nhau; luật cấp bậc chặn được trường hợp này.
- **Nhược:** thêm một khái niệm cho admin phải hiểu, và phải quyết định cách xử lý role cũ (mặc định cấp 0, riêng `ADMIN` là tối đa).
- **Chi phí:** thấp, gần như chỉ ở auth service và màn quản trị.
- **Đề xuất:** **làm**, nếu "phân cấp" của bạn là thứ bậc quản lý.

### A3. Phạm vi dữ liệu (data scope)

Cùng một quyền nhưng thấy dữ liệu rộng hẹp khác nhau: **của mình / của nhóm hay cơ sở / toàn đơn vị.** Ví dụ Vice Director chỉ xem lương của cơ sở mình, Director xem toàn bộ.

- **Cách làm:** như mục 4.4 của bản thiết kế gốc (`RoleDataScopes`: `OWN`, `UNIT`, `ALL`).
- **Điều kiện tiên quyết:** hệ thống **chưa có** khái niệm "cơ sở", "bộ phận" hay "nhóm". Lớp học chỉ có trường `Location` dạng chữ. Phải thêm thực thể đơn vị tổ chức, gán lớp và người dùng vào đó, rồi mọi truy vấn phải lọc theo nó. Đây là việc lớn nhất trong cả bản này.
- **Đề xuất:** **chưa làm**, cho tới khi thật sự có nhu cầu "mỗi người chỉ thấy cơ sở của mình". Trong lúc chờ, tiếp tục mô hình `*_VIEW_ALL` hiện có (của mình hoặc tất cả).

## 4. Vấn đề B: quyền riêng theo user

### Các phương án

| Phương án | Mô tả | Ưu | Nhược |
|---|---|---|---|
| **B1. Chỉ cấp thêm** | User được cộng thêm quyền ngoài role | Đơn giản; không có xung đột | Muốn bớt một quyền thì phải tạo role mới, sinh ra nhiều role gần giống nhau |
| **B2. Cấp thêm và tước bớt** | User được cộng thêm, **hoặc** bị tước một quyền của role | Đáp ứng đúng "cùng role khác quyền"; không phải tạo role phụ | Cần luật ưu tiên rõ ràng, và màn hình hiển thị phải rõ |
| B3. Một role riêng cho mỗi user | Tạo role "ẩn" cho từng người | Không đổi mô hình | Bùng nổ số role; khó quản lý và audit; **không nên** |

### Đề xuất: B2, với luật như sau

```text
Quyền hiệu lực = (hợp quyền của các role  ∪  quyền cấp thêm cho user)  −  quyền bị tước của user
```

1. **Tước thắng cấp.** Một quyền vừa được cấp qua role, vừa bị tước riêng thì tính là **không có**.
2. **Quyền ACCESS vẫn bắt buộc.** Tước `MODULE.ACCESS` là tắt cả module với người đó, dù họ có các quyền hành động. Đây là luật hiện tại, giữ nguyên.
3. **Role `ADMIN` hệ thống không bị tước.** Không cho tạo ghi đè trên người giữ `ADMIN`, để luôn còn ít nhất một quản trị viên đầy đủ.
4. **Luật D15 áp dụng cho ghi đè.** Chỉ cấp thêm hay tước được quyền **mình đang có**, và chỉ trên user mình **được phép quản lý** (luật tập con, cộng luật cấp bậc nếu làm A2).
5. **Cấp thêm một quyền rủi ro cao cũng là thao tác rủi ro cao:** kiểm tra hai lần, ghi audit.
6. **Có thời hạn (tùy chọn).** `ExpiresAt` dùng cho ủy quyền tạm, ví dụ Vice Director được duyệt lương thay trong hai tuần Director nghỉ. Hết hạn thì tự mất hiệu lực, không cần ai nhớ thu hồi.
7. **Bắt buộc ghi lý do** cho mỗi ghi đè, để audit và để người sau hiểu vì sao người này khác role của họ.
8. Mọi thay đổi tăng policy version (hiệu lực trong 5 giây) và ghi `PermissionAuditLogs`, như thay đổi role hiện nay.

Bản thiết kế gốc (mục "Effective grant semantics") yêu cầu: chưa làm "tước quyền" ở phiên bản đầu, và **phải định nghĩa luật ưu tiên trước khi viết code** nếu cần. Các luật 1–8 ở trên chính là phần định nghĩa đó, cần bạn duyệt.

### Dữ liệu (auth service)

```text
UserPermissionOverrides
  Id, TenantId, UserId, PermissionId,
  Effect      GRANT | DENY
  Reason      bắt buộc
  ExpiresAt   null = vĩnh viễn
  CreatedBy, CreatedAt
  UNIQUE (UserId, PermissionId)    -- một user chỉ có một ghi đè cho mỗi quyền
  Ràng buộc: user và tenant khớp nhau (giống trigger UserRoles_SameTenant hiện có)
```

### Giao diện

Ở màn quản trị user, thêm tab "Quyền của người này". Mỗi quyền là một dòng có ba trạng thái:
- **Theo role** (mặc định): cho biết đến từ role nào.
- **Cấp thêm** (xanh): kèm lý do và ngày hết hạn.
- **Tước** (đỏ): kèm lý do.

Ma trận role giữ nguyên như hiện tại. Thêm một biểu tượng cạnh tên user nào có ghi đè, để admin biết người đó "khác role".

## 5. Vấn đề C: ai là giáo viên?

### Hiện trạng: ba nơi, ba cách

| Nơi | Cách xác định |
|---|---|
| Dropdown chọn giáo viên (frontend) | Role mã `TEACHER` hoặc `TEACHING_ASSISTANT` |
| Danh sách chốt công (backend) | Có quyền `TIMESHEET.SUBMIT` |
| Bảng lương (backend) | Có buổi dạy trong tháng, không xét role |

Với role động và quyền theo user, cách "theo tên role" chắc chắn sai: role "GV Part-time" do tenant tự tạo sẽ không được nhận ra.

### Các phương án

| Phương án | Ưu | Nhược |
|---|---|---|
| C1. Theo mã role (hiện tại) | Đã có | Sai khi role động; bỏ qua quyền riêng theo user |
| C2. Theo quyền `TIMESHEET.SUBMIT` | Không thêm quyền mới; backend đã dùng | Gộp hai ý nghĩa ("được phân công dạy" và "tự submit bảng công") vào một quyền. Ví dụ trợ giảng dạy nhưng không tự submit thì không làm được |
| **C3. Một quyền "năng lực" riêng `TIMESHEET.TEACH`** ("Được phân công giảng dạy") | Đúng nghĩa; tự hoạt động với role động **và** với quyền riêng theo user; không phụ thuộc tên role | Thêm một quyền vào catalog; phải tick quyền này cho các role giáo viên hiện có (có thể làm bằng migration dữ liệu) |
| C4. Cờ `IsTeaching` trên role | Dễ hiểu với admin | Thêm một khái niệm song song với quyền; không áp dụng được cho quyền riêng theo user |

### Đề xuất: C3

- Danh sách giáo viên ở mọi nơi bằng "những ai có `TIMESHEET.TEACH`": dropdown, chốt công, gán giáo viên cho lớp, dạy thay.
- Auth service thêm `GET /api/admin/users/directory?permission=TIMESHEET.TEACH` (danh bạ đồng nghiệp, không có thông tin liên lạc) để frontend không phải đoán từ tên role.
- Backend kiểm tra: gán giáo viên cho lớp, hay ghi người dạy thay, thì người đó phải có `TIMESHEET.TEACH`.
- Bảng lương không đổi: vẫn tính cho ai thật sự có buổi dạy.
- Danh sách chốt công: dùng `TIMESHEET.TEACH`, nhưng nút "Submit" vẫn cần `TIMESHEET.SUBMIT`.

## 6. Tác động theo từng phần (cho bộ đề xuất A2 + B2 + C3)

| Phần | Thay đổi |
|---|---|
| **Auth service (Java)** | Migration Flyway: `Roles.Level`, bảng `UserPermissionOverrides`, quyền `TIMESHEET.TEACH` (qua catalog). Sửa `AuthorizationContextService.contextFor` (công thức mục 4). Sửa luật quản trị: cấp bậc, và ghi đè chịu D15. API: CRUD ghi đè theo user, lọc `/admin/users/directory?permission=`. Cập nhật màn ma trận (`matrix`) để trả về cấp bậc. Test cho mọi luật ở mục 4. |
| **Core.Platform (.NET)** | Catalog: thêm `TIMESHEET.TEACH`. Danh bạ đã đi qua API nội bộ (R4), nên ghi đè theo user tự có hiệu lực ở .NET mà không cần sửa gì thêm. Danh sách chốt công và kiểm tra khi gán giáo viên dùng `TIMESHEET.TEACH`. |
| **Frontend** | Màn quản trị user: tab quyền ba trạng thái, cấp bậc role trong ma trận. Danh sách giáo viên lấy theo quyền thay vì tên role (thay `isTeachingStaff`). |
| **Dữ liệu** | Gán `TIMESHEET.TEACH` cho các role `TEACHER`, `TEACHING_ASSISTANT` hiện có; cấp bậc mặc định cho role cũ (`ADMIN` tối đa). |

## 7. Lộ trình đề xuất

Mỗi phase dừng lại để bạn duyệt, như các phase phân quyền trước.

| Phase | Nội dung | Phụ thuộc | Ước lượng |
|---|---|---|---|
| **R1** | Quyền `TIMESHEET.TEACH`, lọc user theo quyền, chuyển mọi danh sách giáo viên sang dùng nó | Không | Nhỏ |
| **R2** | Quyền riêng theo user (B2) ở auth service + màn quản trị. Chỉ cần sửa `contextFor` và `holdersOf` (cùng một file Java) | R1 nên xong trước, để danh sách giáo viên tự phản ánh ghi đè | Vừa |
| **R3** | Cấp bậc role (A2) | Độc lập, có thể làm song song R2 | Nhỏ |
| **R4** ✅ | Thay câu SQL `UserDirectory` bằng API nội bộ của auth service. **Đã làm trước tiên (16/12/2026)**, theo quyết định của bạn, nên R2 chỉ còn phải sửa một nơi tính quyền | Không | Vừa |
| R5 (sau) | Phạm vi dữ liệu theo đơn vị (A3) | Cần mô hình "cơ sở/bộ phận" trước | Lớn |

## 8. Rủi ro và cách giảm

| Rủi ro | Cách giảm |
|---|---|
| Hai nơi tính quyền lệch nhau (Java và SQL .NET) | **Đã loại bỏ** nhờ R4: chỉ còn `contextFor` và `holdersOf` trong `AuthorizationContextService` (Java), có test đối chiếu hai hàm với nhau |
| Ghi đè tích lũy, không ai nhớ vì sao một người "khác role" | Bắt buộc lý do; có hạn dùng; biểu tượng cảnh báo trên danh sách user; audit |
| Leo thang quyền qua ghi đè | Áp dụng D15 và luật quản lý user; quyền rủi ro cao kiểm tra hai lần; không ghi đè trên `ADMIN` |
| Admin hiểu nhầm cấp bậc với quyền | Màn quản trị giải thích rõ: cấp bậc quyết định **ai quản lý ai**, quyền quyết định **làm được gì** |
| Mất người giữ quyền quan trọng sau khi tước | Giữ luật "luôn còn ít nhất một ADMIN"; không tước được trên `ADMIN` |

## 9. Cần bạn quyết định

1. **"Phân cấp"** là A1 (kế thừa quyền), A2 (cấp bậc quản lý), A3 (phạm vi dữ liệu), hay kết hợp? Đề xuất: **A2 ngay**, A3 khi có nhu cầu theo cơ sở, **không** làm A1.
2. **Quyền theo user:** B1 (chỉ cấp thêm) hay B2 (cấp thêm và tước bớt)? Đề xuất: **B2** với luật 1–8 ở mục 4.
3. **Có cần thời hạn (`ExpiresAt`) cho ghi đè** (ủy quyền tạm) không?
4. **Ai là giáo viên:** C2 (`TIMESHEET.SUBMIT`) hay C3 (quyền `TIMESHEET.TEACH` mới)? Đề xuất: **C3**.
5. ~~**`UserDirectory`** trong .NET: sửa câu SQL hay chuyển sang API nội bộ?~~ **Đã quyết và đã làm:** API nội bộ (R4).
6. **Thứ tự phase:** bắt đầu bằng R1 như đề xuất?
