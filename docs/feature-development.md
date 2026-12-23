# Phát triển một tính năng

Đọc [architecture.md](architecture.md) và [coding-conventions.md](coding-conventions.md) trước. Mẫu tốt để làm theo là module **Classroom** (nhỏ, đủ các phần) và **Payroll** (port giữa module, quyền rủi ro cao, tính toán có test).

## 0. Trước khi viết code

- **Module nào sở hữu dữ liệu?** Tính năng thuộc về module sở hữu bảng nó ghi vào. Nếu cần dữ liệu của module khác, dùng `Contracts` của module đó (xem bước 6).
- **Quyền nào?** Ai được xem, ai được làm; thao tác có thuộc loại rủi ro cao không (tiền, khóa hay chốt tháng, xóa hàng loạt)?
- **Có đổi schema không?** Nếu có, cần một migration (bước 7).

## 1. Command hoặc query

Mỗi use case một thư mục: `Application/Commands/<UseCase>/` hoặc `Application/Queries/<UseCase>/`, mỗi kiểu một file cùng tên.

```csharp
// Modules/Classroom/Application/Commands/ArchiveClassroom/ArchiveClassroomCommand.cs
using MediatR;

namespace Modules.Classroom.Application.Commands.ArchiveClassroom;

public sealed class ArchiveClassroomCommand : IRequest<Unit>
{
    public Guid Id { get; set; }
}
```

## 2. Validator

Kiểm tra đầu vào **không cần DB** đặt trong `Application/Validators/<UseCase>CommandValidator.cs`. Pipeline (`ValidationBehavior`) tự chạy nó trước handler và trả 400.

```csharp
public sealed class ArchiveClassroomCommandValidator : AbstractValidator<ArchiveClassroomCommand>
{
    public ArchiveClassroomCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Thiếu lớp học.");
    }
}
```

## 3. Handler

```csharp
public sealed class ArchiveClassroomCommandHandler : IRequestHandler<ArchiveClassroomCommand, Unit>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPublisher _publisher;

    public ArchiveClassroomCommandHandler(IUnitOfWork unitOfWork, IPublisher publisher)
    {
        _unitOfWork = unitOfWork;
        _publisher = publisher;
    }

    public async Task<Unit> Handle(ArchiveClassroomCommand request, CancellationToken cancellationToken)
    {
        var classroom = await _unitOfWork.Classrooms.GetOne(x => x.IsActive && x.Id == request.Id)
            ?? throw new KeyNotFoundException("Không tìm thấy lớp học.");            // 404, không trả false

        classroom.IsActive = false;
        classroom.UpdatedDate = DateTime.UtcNow;                                   // UTC, không dùng DateTime.Now
        await _unitOfWork.Classrooms.UpdateAsync(classroom);                       // chỉ stage

        await _publisher.Publish(new ClassroomDeleted(classroom.Id), cancellationToken); // module khác stage thay đổi của nó

        await _unitOfWork.CompleteAsync();                                         // lưu MỘT lần, cuối cùng
        return Unit.Value;
    }
}
```

Quy tắc:
- Kiểm tra cần DB thì ném `ArgumentException` (400), `KeyNotFoundException` (404) hoặc `DuplicateNameException` (409). Message là câu người dùng nhìn thấy.
- Gọi `CompleteAsync()` **đúng một lần**, sau mọi thay đổi. Việc phải chờ lưu xong (email) thì đăng ký qua `IUnitOfWork.AfterCommit`.
- "Hôm nay" theo nghiệp vụ dùng `VietnamTime`; tiền dùng `MoneyFormat.Vnd`; tháng dùng `CalendarMonth`.
- Query không gọi `CompleteAsync()`, và trả về **Result/DTO**, không trả entity.

> **Cẩn thận:** `GetAll()` chỉ để đọc (không theo dõi thay đổi). Sửa một bản ghi nạp bằng `GetAll()` rồi `CompleteAsync()` sẽ **không lưu gì** mà không báo lỗi. Muốn sửa, nạp bằng `GetByIdAsync` hoặc `GetListByCondition(...)` (có theo dõi), hoặc gọi `UpdateAsync`. Test handler bằng bản giả trong bộ nhớ không phát hiện được lỗi này; hãy test việc sửa trên unit of work thật (EF in-memory), như `Organization/SaveAssignmentTests`.

## 4. Quyền

Thêm mã quyền vào catalog của module:

```csharp
// Modules/Classroom/Authorization/ClassroomAuthorizationCatalog.cs
[Permission("Archive a classroom.")]
public const string Archive = ModuleCode + Separator + "ARCHIVE";

// Thao tác rủi ro cao: kiểm tra lại ngay trước khi lưu
[Permission("Change a salary rate.", IsHighRisk = true)]
public const string SalaryRateManage = ModuleCode + Separator + "SALARY_RATE_MANAGE";
```

Sau đó:
1. Chạy `UPDATE_AUTHZ_CATALOG=1 dotnet test --filter CatalogExportTests` để cập nhật `docs/authorization/catalog/core-platform-catalog.json` và bản sao bên auth service. Commit cả hai.
2. Khởi động lại auth service để nó đồng bộ catalog.
3. Cấp quyền mới cho các vai trò trên màn **Quản trị hệ thống → Ma trận phân quyền**. Vai trò ADMIN tự có mọi quyền.
4. Thêm mô tả tiếng Việt của quyền ở frontend (`permissionCatalogVi.ts`) nếu cần.

## 5. Endpoint

```csharp
[HttpPost("{id}/archive")]
[HasPermission(ClassroomAuthorizationCatalog.Archive)]
public async Task<IActionResult> Archive([FromRoute] Guid id)
{
    await _command.Send(new ArchiveClassroomCommand { Id = id });
    return NoContent();
}
```

- Controller chỉ map HTTP sang command/query: không logic, không `IUnitOfWork`, không gọi service.
- Mọi endpoint phải có `[HasPermission]`. Ngoại lệ duy nhất: endpoint chỉ đọc dữ liệu của chính người gọi, dùng `[AuthenticatedEndpoint]` và phải được thêm vào danh sách trong `PhaseTwoEnforcementTests`.

## 6. Dùng dữ liệu của module khác

- **Module mình tham chiếu được module kia** (theo sơ đồ trong architecture.md): dùng interface trong `Contracts` của module kia, ví dụ `IClassroomQueries`.
- **Phải đi ngược chiều tham chiếu:** khai báo port trong `Contracts` của **module mình** (vd. `IPayrollTimesheetSource` trong Payroll.Contracts), module sở hữu dữ liệu triển khai nó trong `Application/Services/` và đăng ký trong `Add<Module>Module()`.
- **Một thay đổi cần lan sang module khác:** phát sự kiện trong `Contracts` (vd. `ClassroomLevelChanged`); module kia xử lý trong `Application/EventHandlers/`.
- **Không bao giờ** đọc hay ghi bảng của module khác qua `IUnitOfWork`. `ModuleBoundaryTests` sẽ báo lỗi.

## 7. Bảng hoặc cột mới

1. Thêm hoặc sửa entity trong `SharedKernel`, cấu hình trong `MySqlDBContext`, thêm repository vào `IUnitOfWork` nếu là bảng mới.
2. Gán bảng mới cho module sở hữu trong `ModuleBoundaryTests`, và cập nhật [reference/module-boundaries.md](reference/module-boundaries.md).
3. Tạo migration và script triển khai, cập nhật `live-schema.reference.txt`: làm theo [database.md](database.md).

## 8. Đăng ký và test

- Validator được nạp tự động trong assembly của module. Service hoặc port mới thì đăng ký trong `Modules/<Module>/Infrastructure/<Module>Module.cs`.
- Viết test cho handler có logic, đặc biệt là tiền, lương, thuế, KPI và quy tắc khóa tháng (xem `Tests/.../Payroll`, `TimesheetLockRulesTests`).
- Chạy `dotnet build` và `dotnet test`.

## 9. Ghi nhật ký thay đổi

Thay đổi dữ liệu mà người dùng cần truy vết (lịch, phân công, lương...) phải được ghi bằng `IAuditTrail.RecordAsync` trong cùng handler, **trước** `CompleteAsync`. Không tạo bảng nhật ký riêng cho module. Điền `Module`, `EntityType`, `Action`, `Summary` (câu tiếng Việt lấy từ class Messages của module), `OrgUnitId` (để phân quyền xem theo đơn vị). Nếu thay đổi ảnh hưởng một nhân viên có tài khoản, điền thêm `SubjectEmployeeId` và `Notice` (kèm `TargetRoute`; trang đích phải có trong danh sách cho phép ở frontend).

## Checklist trước khi tạo PR

- [ ] Use case nằm trong `Commands/<UseCase>/` hoặc `Queries/<UseCase>/`, mỗi kiểu một file; validator ở `Validators/`.
- [ ] Controller chỉ gửi command/query; có `[HasPermission]` (hoặc `[AuthenticatedEndpoint]` đã được duyệt).
- [ ] Handler gọi `CompleteAsync()` một lần; lỗi được ném bằng exception, không trả giá trị đặc biệt.
- [ ] Không đọc bảng của module khác; chỉ tham chiếu `Contracts` của module khác.
- [ ] Thời điểm lưu ở UTC; ngày nghiệp vụ theo `VietnamTime`.
- [ ] Quyền mới đã có trong catalog, đã xuất JSON, đã đánh dấu `IsHighRisk` nếu cần.
- [ ] Thay đổi cần truy vết đã được ghi qua `IAuditTrail` (không tạo bảng nhật ký riêng).
- [ ] Đổi schema thì có migration, script triển khai, và `live-schema.reference.txt` đã cập nhật.
- [ ] `dotnet build` và `dotnet test` đều qua; tài liệu (bản Việt và bản Anh) đã cập nhật nếu đổi quy tắc.
