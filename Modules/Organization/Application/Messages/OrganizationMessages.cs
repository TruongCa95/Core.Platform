namespace Modules.Organization.Application.Messages
{
    /// <summary>User-facing texts of the Organization module (Vietnamese). Placeholders are filled with string.Format.</summary>
    public static class OrganizationMessages
    {
        public const string PositionNotFound = "Không tìm thấy vị trí công việc.";
        public const string PositionCodeExists = "Mã vị trí '{0}' đã tồn tại.";
        public const string PositionCodeRequired = "Mã vị trí là bắt buộc.";
        public const string PositionCodeInvalid = "Mã vị trí gồm 1-30 ký tự A-Z, 0-9 hoặc _, bắt đầu bằng chữ cái.";
        public const string PositionNameRequired = "Tên vị trí là bắt buộc.";
        public const string PositionNameTooLong = "Tên vị trí tối đa 100 ký tự.";
        public const string PositionInactive = "Vị trí công việc đã ngừng sử dụng.";

        public const string EmployeeNotFound = "Không tìm thấy nhân viên.";
        public const string EmployeeCodeExists = "Mã nhân viên '{0}' đã tồn tại.";
        public const string EmployeeCodeRequired = "Mã nhân viên là bắt buộc.";
        public const string EmployeeCodeTooLong = "Mã nhân viên tối đa 30 ký tự.";
        public const string EmployeeNameRequired = "Họ tên là bắt buộc.";
        public const string EmployeeNameTooLong = "Họ tên tối đa 150 ký tự.";
        public const string EmployeeNoteTooLong = "Ghi chú tối đa 500 ký tự.";
        public const string EmployeeStatusInvalid = "Trạng thái nhân viên không hợp lệ.";
        public const string LoginAlreadyLinked = "Tài khoản này đã gắn với nhân viên khác ({0}).";

        public const string AssignmentNotFound = "Không tìm thấy phân công.";
        public const string AssignmentEmployeeRequired = "Chưa chọn nhân viên.";
        public const string AssignmentOrgUnitRequired = "Chưa chọn đơn vị.";
        public const string AssignmentPositionRequired = "Chưa chọn vị trí.";
        public const string AssignmentStartRequired = "Chưa chọn ngày bắt đầu.";
        public const string AssignmentEndBeforeStart = "Ngày kết thúc phải từ ngày bắt đầu trở đi.";
        public const string AssignmentOverlaps = "Nhân viên đã có phân công cùng vị trí ở đơn vị này trong khoảng thời gian chồng lên.";
        public const string AssignmentOverlapsBranch =
            "Nhân viên đã có phân công cùng vị trí ở đơn vị cha hoặc đơn vị con của đơn vị này trong khoảng thời gian chồng lên.";
        public const string AssignmentStartedCannotDelete =
            "Phân công đã bắt đầu thì không xóa được; hãy đặt ngày kết thúc để giữ lịch sử.";

        public const string ImportPositionRequired = "Hãy chọn vị trí sẽ gán cho các giáo viên được nhập.";

        // Audit trail: one sentence per kind of change
        public const string AuditPositionCreated = "Tạo vị trí công việc {0} ({1}).";
        public const string AuditPositionUpdated = "Sửa vị trí công việc {0} ({1}).";
        public const string AuditPositionState = "Mã {0}; tên {1}; {2}; thứ tự {3}; {4}";
        public const string AuditTeachingYes = "tính là giảng dạy";
        public const string AuditTeachingNo = "không tính là giảng dạy";
        public const string AuditActiveYes = "đang dùng";
        public const string AuditActiveNo = "ngừng dùng";

        public const string AuditEmployeeCreated = "Thêm nhân viên {0} - {1}.";
        public const string AuditEmployeeUpdated = "Sửa thông tin nhân viên {0} - {1}.";
        public const string AuditEmployeeState = "Mã {0}; họ tên {1}; trạng thái {2}; {3}";
        public const string AuditLoginLinked = "có tài khoản";
        public const string AuditLoginNone = "không có tài khoản";

        public const string AuditAssignmentCreated = "Phân công {0} giữ vị trí {1} từ {2:dd/MM/yyyy}.";
        public const string AuditAssignmentUpdated = "Sửa phân công của {0} (vị trí {1}).";
        public const string AuditAssignmentEnded = "Kết thúc phân công của {0} (vị trí {1}) vào {2:dd/MM/yyyy}.";
        public const string AuditAssignmentDeleted = "Xóa phân công của {0} (vị trí {1}).";
        public const string AuditAssignmentState = "Vị trí {0}; từ {1:dd/MM/yyyy}; đến {2}";
        public const string AuditAssignmentOpenEnded = "chưa kết thúc";
        public const string AuditAssignmentDateFormat = "dd/MM/yyyy";
        public const string AuditImported = "Nhập {0} giáo viên từ lịch sử dạy ({1} phân công).";

        public const string NoticeType = "ASSIGNMENT_CHANGED";
        public const string NoticeTitle = "Phân công của bạn có thay đổi";
    }
}
