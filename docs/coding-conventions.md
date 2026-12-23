# Quy ước viết code

Mục tiêu: code mà người khác (và AI) đọc một lần là hiểu, và tách được một module ra service riêng mà không phải viết lại. Code mới và code đang sửa phải theo quy ước này. Không sửa hàng loạt code cũ nếu không có lý do.

## Ngôn ngữ

- **Tên** (kiểu, hàm, biến, file), **comment** và **doc comment** viết bằng tiếng Anh.
- **Message lỗi trả cho người dùng** (`ArgumentException`, `KeyNotFoundException`, `WithMessage(...)` của validator) viết bằng tiếng Việt có dấu, rõ ràng, nói được người dùng cần làm gì.
- Tài liệu cho người đọc ở `docs/` (tiếng Việt); bản cho AI ở `docs/ai/` (tiếng Anh). Hai bản phải nói cùng một điều.

## Tổ chức file

- **Mỗi file một kiểu**, tên file trùng tên kiểu.
- Namespace khớp thư mục: `Modules.<Module>.Application.Commands.<UseCase>`, `Modules.<Module>.Contracts`, …
- Thư mục `Application/` của module chỉ có: `Commands/<UseCase>/`, `Queries/<UseCase>/`, `Validators/`, `Services/`, `EventHandlers/`, `Helpers/`. `ModuleBoundaryTests` kiểm tra điều này.

## Đặt tên

| Loại | Quy ước | Ví dụ |
|---|---|---|
| Command | `<Động từ><Đối tượng>Command` | `CreateClassroomCommand` |
| Handler | `<Tên command/query>Handler` | `CreateClassroomCommandHandler` |
| Query | `Get<...>Query`, kết quả `Get<...>QueryResult` | `GetListClassroomQuery`, `GetListClassroomQueryResult` |
| Validator | `<Tên command/query>Validator` | `UpdateClassroomCommandValidator` |
| Sự kiện | Thì quá khứ, trong `Contracts` | `ClassroomLevelChanged`, `ClassroomDeleted` |
| Port (interface cho module khác) | `I<Danh từ>Queries` / `I<...>Source` | `IClassroomQueries`, `IPayrollTimesheetSource` |
| Catalog quyền | `<Module>AuthorizationCatalog`, mã `MODULE.ACTION` (chữ hoa, `_`) | `PAYROLL.TAX_MANAGE` |
| Controller | `<Tài nguyên số nhiều>Controller` | `ClassroomsController` |
| Field private | `_camelCase` | `_unitOfWork` |
| Async | Hậu tố `Async` cho phương thức tự viết | `GetSessionsAsync` |

## C#

- Bật nullable; xử lý `null` một cách tường minh. Không dùng `!` để bịt cảnh báo.
- Command, query, DTO và sự kiện là kiểu đơn giản (property có `get; set;`, hoặc `record`). Không đặt logic trong đó.
- Ưu tiên `sealed` cho class mới (handler, validator, service) nếu không cần kế thừa.
- Truyền `CancellationToken` xuống các lời gọi async khi có thể.
- Không `async void`, không `.Result` hay `.Wait()`.
- Dùng `IOptions<T>` cho cấu hình; không đọc `IConfiguration` rải rác trong handler.

## Handler và Unit of Work

- Controller chỉ gửi command/query qua `ICommandRunner` / `IQueryRunner`.
- Handler đọc và stage thay đổi qua `IUnitOfWork`, rồi gọi `CompleteAsync()` **đúng một lần, ở cuối**. Repository không bao giờ tự lưu.
- Việc phải chờ lưu thành công (email, gọi hệ thống ngoài) đăng ký qua `IUnitOfWork.AfterCommit`.
- Query không lưu gì, và trả về DTO/Result, không trả entity của EF.
- Service chỉ giữ lại cho những gì **module khác** gọi (`INotificationService`, `ITaxService`, `IMonthlyPayrollCalculator`). Logic của một use case nằm trong handler của nó.

## Kiểm tra dữ liệu và lỗi

| Loại kiểm tra | Ở đâu | Kết quả |
|---|---|---|
| Đầu vào đơn giản (bắt buộc, độ dài, khoảng giá trị, định dạng) | FluentValidation trong `Validators/` | 400 |
| Dữ liệu không hợp lệ theo trạng thái DB | Handler: `throw new ArgumentException("…")` | 400 |
| Không tìm thấy | Handler: `throw new KeyNotFoundException("…")` | 404 |
| Trùng dữ liệu | Handler: `throw new DuplicateNameException("…")` | 409 |
| Thiếu quyền | `[HasPermission]`, `HighRiskCommitCheck` | 403 |

- **Không báo lỗi bằng giá trị đặc biệt** (`null`, `false`, `-1`, `Guid.Empty`).
- Không bắt exception rồi bỏ qua. Chỉ bắt khi xử lý được thật, hoặc để chuyển sang exception có nghĩa hơn.
- Không trả stack trace hay chi tiết nội bộ cho client; `ErrorHandlingMiddleware` lo việc này.

## Ngày giờ và tiền

- Thời điểm lưu (`CreatedDate`, `UpdatedDate`, `...At`) là **UTC**: `DateTime.UtcNow`. **Không bao giờ** `DateTime.Now`.
- Giá trị đọc từ MySQL đánh dấu UTC bằng `UtcDates.AsUtc()`.
- "Hôm nay", "tháng này" theo nghiệp vụ dùng `VietnamTime`, vì server có thể chạy ở múi giờ khác.
- Tháng dùng `CalendarMonth` (tháng hợp lệ, khóa `yyyymm`, nhãn "MM/yyyy").
- Tiền dùng `decimal`, không dùng `double`/`float`; định dạng bằng `MoneyFormat.Vnd`.

## Ranh giới module

- Một module chỉ dùng bảng của mình, và chỉ tham chiếu `Contracts` của module khác.
- Cần dữ liệu ngược chiều tham chiếu thì dùng port; cần lan thay đổi thì dùng sự kiện. Xem [architecture.md](architecture.md#ranh-giới-giữa-các-module).
- `Infrastructure` không tham chiếu module nào. Mỗi module chỉ đăng ký những gì của mình trong `Add<Module>Module()`; MediatR được đăng ký một lần ở host.
- Helper dùng chung (giờ Việt Nam, UTC, tiền, tháng) nằm ở `BuildingBlocks/Helpers`. Dùng chúng, không viết lại.

## Bảo mật

- Mọi endpoint có `[HasPermission]`. `[AuthenticatedEndpoint]` chỉ dùng cho dữ liệu của chính người gọi, và phải được duyệt trong `PhaseTwoEnforcementTests`.
- Thao tác rủi ro cao (tiền, lương, KPI, khóa/chốt/mở tháng, quản trị) đánh dấu `IsHighRisk = true` trong catalog.
- Không bao giờ tin `TenantId` hay `UserId` từ request body; lấy từ ngữ cảnh người dùng (`ICurrentUserService` / pipeline).
- Không commit secret, mật khẩu, chuỗi kết nối thật, dump DB hay dữ liệu cá nhân. Secret đặt trong user-secrets hoặc biến môi trường.
- Không ghi log token, mật khẩu hay dữ liệu cá nhân.
- HTML do người dùng nhập (nội dung thông báo) phải được làm sạch trước khi lưu hay hiển thị (xem `AnnouncementHtmlTests`).

## Hiệu năng

- Truy vấn danh sách có phân trang (`PagedResult<T>`); không tải cả bảng lên bộ nhớ để lọc.
- Tránh N+1: lấy dữ liệu liên quan trong một truy vấn, hoặc gom id rồi truy vấn một lần.
- Cột được lọc hoặc join thường xuyên phải có index (khai báo `HasIndex` và có trong migration).

## Không ghi cứng dữ liệu nghiệp vụ (áp dụng cho cả Core, auth service và frontend)

- Danh mục và thiết lập nghiệp vụ (trung tâm, vị trí công việc, loại, hình thức, đơn giá, tiêu chí và thang KPI, loại hợp đồng thuế, ...) là **dữ liệu**: lưu trong DB theo từng tenant, quản lý trên màn hình, đọc qua API. Không tạo sẵn chúng từ code, và không viết logic phụ thuộc vào mã hay tên của một mục cụ thể (dùng một cờ/trường do tenant tự đặt, ví dụ `Position.IsTeaching`, hoặc để người dùng chọn).
- Chỉ ghi cứng những gì các service phải thống nhất để làm việc với nhau: mã quyền và mã module của catalog (endpoint kiểm tra, đồng bộ sang DB của auth service), đường dẫn và tên trường API, scope OAuth và tên claim trong token, giá trị enum thuộc hợp đồng API hoặc máy trạng thái của quy trình (Submitted/Finalized, ...).
- Dữ liệu khởi đầu (nếu cần) là script SQL chạy lại được trong `database/setup/` (ví dụ `tenant_default_catalogs.sql`): muốn thì chạy cho một tenant, không thì thiết lập tay. Ứng dụng không tự tạo gì khi tenant bắt đầu dùng.
- Các giá trị đang ghi cứng có sẵn (hệ số KPI trong `CalculationSalaryService.CalculateKi`, mức 2% `TaxPlan.Fallback`) sẽ được chuyển thành dữ liệu ở phase động tới chúng, sau khi người dùng quyết định cách làm; không tự ý đổi cách tính lương.

## Text và message (áp dụng cho cả ba repo)

- Text người dùng nhìn thấy (message lỗi, message kiểm tra dữ liệu, tiêu đề và nội dung thông báo, nhãn trả về cho giao diện) không viết thẳng trong class nghiệp vụ (handler, service, validator, behavior, entity). Chúng là hằng số trong class message: `Modules/<Module>/Application/Messages/<Module>Messages.cs` cho từng module, `BuildingBlocks/Messages/SharedMessages.cs` cho phần dùng chung. Text có giá trị thay vào thì dùng placeholder (`string.Format`), không nối chuỗi trong code nghiệp vụ.
- Template log kỹ thuật (tiếng Anh, cho lập trình viên) được để tại chỗ ghi log.
- Code mới và code đang sửa phải theo; text viết thẳng có sẵn được chuyển khi động tới class đó.

## Comment

- Comment giải thích **vì sao**, không kể lại code làm gì.
- Kiểu và phương thức public có ý nghĩa không hiển nhiên thì có `/// <summary>` một hai câu.
- Không để code bị comment lại.

## Test

- xUnit trong `Tests/TimeSheetManagement.Tests`. Test kiến trúc (`Architecture/`) và phân quyền (`Authorization/`) phải luôn qua.
- Logic tiền, lương, thuế, KPI, khóa tháng: bắt buộc có test cho trường hợp thường và trường hợp biên.
- Test cần MySQL dùng `MySqlTestDatabase` (`TEST_MYSQL_CONNECTION` hoặc Docker) và được đánh dấu `[SkippableFact]`.

## Git

- Một thay đổi, một mục đích. Không trộn refactor lớn với tính năng mới.
- Trước khi đẩy code: `dotnet build` và `dotnet test`.
- Đổi cấu trúc hay quy ước thì cập nhật `docs/` (tiếng Việt) và `docs/ai/` (tiếng Anh) trong cùng thay đổi.
