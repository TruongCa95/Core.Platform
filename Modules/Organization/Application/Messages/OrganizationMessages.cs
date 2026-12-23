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
        public const string AssignmentStartedCannotDelete =
            "Phân công đã bắt đầu thì không xóa được; hãy đặt ngày kết thúc để giữ lịch sử.";

        public const string ImportPositionRequired = "Hãy chọn vị trí sẽ gán cho các giáo viên được nhập.";
    }
}
