namespace Modules.WorkSchedule.Application.Messages
{
    /// <summary>User-facing texts of the WorkSchedule module (Vietnamese). Placeholders are filled with string.Format.</summary>
    public static class WorkScheduleMessages
    {
        // Time and range
        public const string TimeZoneInvalid = "Múi giờ '{0}' không hợp lệ hoặc máy chủ không có múi giờ này.";
        public const string TimeDoesNotExist = "Giờ {0} không tồn tại vào ngày {1:dd/MM/yyyy} theo múi giờ của ca (đúng lúc chuyển giờ mùa hè/đông).";
        public const string BreakTooLong = "Giờ nghỉ phải từ 0 và nhỏ hơn độ dài của ca.";
        public const string TimeOfDayInvalid = "Giờ phải nằm trong một ngày (từ 00:00 đến 23:59).";
        public const string RangeInvalid = "Khoảng ngày không hợp lệ: ngày bắt đầu phải trước hoặc bằng ngày kết thúc.";
        public const string RangeTooLong = "Chỉ xem được tối đa {0} ngày mỗi lần.";
        public const string EffectiveEndBeforeStart = "Ngày kết thúc phải từ ngày bắt đầu trở đi.";

        // Shifts
        public const string ShiftNotFound = "Không tìm thấy ca làm.";
        public const string ShiftCodeRequired = "Mã ca là bắt buộc.";
        public const string ShiftCodeInvalid = "Mã ca gồm 1-30 ký tự A-Z, 0-9 hoặc _, bắt đầu bằng chữ cái.";
        public const string ShiftCodeExists = "Mã ca '{0}' đã tồn tại.";
        public const string ShiftNameRequired = "Tên ca là bắt buộc.";
        public const string ShiftNameTooLong = "Tên ca tối đa 100 ký tự.";
        public const string ShiftTimeZoneRequired = "Chưa chọn múi giờ của ca.";
        public const string ShiftInactive = "Ca '{0}' đã ngừng sử dụng hoặc hết hiệu lực vào ngày {1:dd/MM/yyyy}.";
        public const string ShiftValidityInvalid = "Ngày hết hiệu lực của ca phải từ ngày bắt đầu hiệu lực trở đi.";
        public const string ShiftOutOfUnit = "Ca '{0}' thuộc đơn vị khác nên không dùng được ở đơn vị này.";
        public const string ShiftAllUnitsNeedTenantScope = "Ca dùng chung mọi đơn vị chỉ người có quyền trên toàn tổ chức mới tạo hoặc sửa được.";

        // Rules and entries
        public const string RuleNotFound = "Không tìm thấy quy tắc lặp.";
        public const string RuleChangedByOther = "Quy tắc vừa được người khác thay đổi. Hãy tải lại rồi sửa lại.";
        public const string RuleEnded = "Quy tắc đã kết thúc trước ngày {0:dd/MM/yyyy}.";
        public const string EntryNotFound = "Không tìm thấy buổi làm.";
        public const string EmployeeRequired = "Chưa chọn nhân viên.";
        public const string EmployeeNotFound = "Không tìm thấy nhân viên.";
        public const string EmployeeInactive = "Nhân viên '{0}' đã nghỉ việc.";
        public const string ShiftRequired = "Chưa chọn ca làm.";
        public const string UnitRequired = "Chưa chọn đơn vị làm việc.";
        public const string PositionRequired = "Chưa chọn vị trí.";
        public const string PositionNotFound = "Không tìm thấy vị trí công việc.";
        public const string PositionInactive = "Vị trí '{0}' đã ngừng sử dụng.";
        public const string DaysRequired = "Chọn ít nhất một ngày trong tuần.";
        public const string DateRequired = "Chưa chọn ngày.";
        public const string NoteTooLong = "Ghi chú tối đa 500 ký tự.";
        public const string ReasonRequired = "Phải ghi lý do.";
        public const string ReasonTooLong = "Lý do tối đa 500 ký tự.";
        public const string SourceKeyRequired = "Thiếu mã buổi làm.";
        public const string SourceKeyUnknown = "Mã buổi làm không đúng hoặc buổi này không có trong lịch.";
        public const string NotAssigned = "{0} chưa có phân công vị trí '{1}' tại đơn vị này vào ngày {2:dd/MM/yyyy}.";
        public const string OverlapsOwnShift = "{0} đã có ca làm trùng giờ: {1} ngày {2:dd/MM/yyyy}.";
        public const string AttendanceClosed = "Buổi làm này đã chốt công, hãy điều chỉnh qua chấm công.";
        public const string PastNeedsPermission = "Buổi làm ngày {0:dd/MM/yyyy} đã qua: cần quyền sửa lịch đã qua và phải ghi lý do.";
        public const string RuleHasNoMatchingDay = "Khoảng hiệu lực của quy tắc không có ngày nào khớp các thứ đã chọn.";
        public const string AlreadyCancelled = "Buổi làm đã được hủy từ trước.";

        public const string ApplyFromInPast = "Ngày áp dụng cho các quy tắc đang dùng ca này phải từ hôm nay trở đi.";
        public const string CustomHoursRequired = "Chưa chọn ca, cũng chưa nhập giờ bắt đầu và kết thúc.";
        public const string TimeFormatInvalid = "Giờ phải có dạng HH:mm, ví dụ 08:30.";
        public const string NothingToChange = "Chưa nhập gì để thay đổi.";
        public const string SameEmployee = "Buổi làm đã thuộc về nhân viên này.";
        public const string VersionRequired = "Thiếu số phiên bản của quy tắc. Hãy tải lại rồi sửa lại.";

        // Conflicts and log
        public const string TeachingConflict = "Trùng lịch dạy lớp '{0}' từ {1:hh\\:mm} đến {2:hh\\:mm}.";
        public const string ConflictNotFound = "Cảnh báo trùng này không còn nữa.";
        public const string ConflictAlreadyReviewed = "Cảnh báo này đã được xem trước đó.";

        // Reading the schedule
        public const string NoEmployeeForLogin = "Tài khoản này chưa gắn với hồ sơ nhân viên nên chưa có lịch làm việc.";
        public const string WarningEmployeeInactive = "Nhân viên đã nghỉ việc.";
        public const string WarningNotAssigned = "Nhân viên không còn phân công vị trí này ở đơn vị vào ngày này.";
        public const string WarningTeachingOverlap = "Trùng lịch dạy.";

        // Audit trail: one sentence per kind of change, and the notice the employee gets
        public const string ActionShiftCreated = "Tạo ca làm";
        public const string ActionShiftUpdated = "Sửa ca làm";
        public const string ActionRuleCreated = "Tạo quy tắc lặp";
        public const string ActionRuleEnded = "Kết thúc quy tắc lặp";
        public const string ActionRuleReplaced = "Sửa quy tắc lặp";
        public const string ActionEntryCreated = "Thêm ca làm một lần";
        public const string ActionOccurrenceCancelled = "Hủy buổi làm";
        public const string ActionOccurrenceChanged = "Đổi giờ buổi làm";
        public const string ActionOccurrenceSubstituted = "Đổi người làm";
        public const string ActionConflictReviewed = "Xác nhận đã xem cảnh báo trùng giờ dạy";
        public const string NoticeType = "WORK_SCHEDULE_CHANGED";
        public const string NoticeTitle = "Lịch làm của bạn có thay đổi";
        public const string NoticeMessage = "{0}: {1}";

        // Change log lines: what a change looked like before and after
        public const string LogSession = "{0} {1:hh\\:mm}-{2:hh\\:mm} ngày {3:dd/MM/yyyy}, {4}";
        public const string LogSessionCancelled = "{0} (đã hủy)";
        public const string LogRule = "{0} {1:hh\\:mm}-{2:hh\\:mm}, thứ {3}, từ {4:dd/MM/yyyy}{5}, {6}";
        public const string LogRuleUntil = " đến {0:dd/MM/yyyy}";
        public const string LogShift = "{0} ({1}) {2:hh\\:mm}-{3:hh\\:mm}, nghỉ {4} phút, múi giờ {5}";
    }
}
