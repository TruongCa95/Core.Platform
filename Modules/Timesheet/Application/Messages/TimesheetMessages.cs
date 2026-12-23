namespace Modules.Timesheet.Application.Messages
{
    /// <summary>User-facing texts of the Timesheet module (Vietnamese). Placeholders are filled with string.Format.</summary>
    public static class TimesheetMessages
    {
        public const string OnlyOwnSessions =
            "Bạn chỉ được thêm, sửa hoặc xóa buổi dạy của chính mình (buổi bạn dạy, kể cả dạy thay).";

        /// <summary>{0} month, {1} year.</summary>
        public const string MonthLocked =
            "Timesheet tháng {0}/{1} đã bị khóa, bạn không thể chỉnh sửa. Hãy liên hệ admin nếu cần thay đổi.";

        /// <summary>{0} month, {1} year.</summary>
        public const string OwnMonthSubmitted =
            "Bạn đã submit timesheet tháng {0}/{1} nên không chỉnh sửa được nữa. Hãy liên hệ admin để mở lại nếu cần thay đổi.";

        /// <summary>{0} month, {1} year.</summary>
        public const string OwnerMonthSubmitted =
            "Giáo viên của buổi dạy đã submit timesheet tháng {0}/{1} nên không chỉnh sửa được nữa. Hãy mở lại tháng cho giáo viên trước nếu cần thay đổi.";

        public const string SessionOutsideUnits = "Buổi dạy thuộc lớp của đơn vị mà bạn không được phân quyền.";
    }
}
