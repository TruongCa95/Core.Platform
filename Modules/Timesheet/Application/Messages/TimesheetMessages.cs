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

        public const string AdminOnly = "Chỉ admin mới được thực hiện thao tác này.";

        // Month closing. {0} month, {1} year unless noted.
        public const string TeacherAccountUnknown = "Không xác định được tài khoản giáo viên.";
        public const string MonthAlreadySubmitted = "Timesheet tháng {0}/{1} đã được gửi, không thể gửi lại.";
        public const string ClosingDateNotSet = "Admin chưa đặt ngày chốt công tháng {0}/{1} nên chưa thể submit.";
        public const string ReopenBlockedPaid = "Lương tháng {0}/{1} của giáo viên này đã được thanh toán nên không mở lại được.";
        public const string ReopenBlockedApproved = "Lương tháng {0}/{1} của giáo viên này đã được duyệt. Hãy hủy duyệt trong Báo cáo lương trước khi mở lại.";

        // Notices of month closing (the type codes stay in the handlers: they are part of the notification contract).
        public const string NoticeReopenedTitle = "Timesheet tháng {0}/{1} đã được mở lại";
        public const string NoticeReopenedBody = "Admin đã mở lại timesheet tháng {0}/{1} để bạn chỉnh sửa. Sau khi sửa xong hãy bấm Submitted lại.";
        public const string NoticeFinalizedTitle = "Đã chốt công tháng {0}/{1}";
        public const string NoticeFinalizedBody = "Admin đã chốt công timesheet tháng {0}/{1} của bạn.";
        /// <summary>{0} teacher, {1} month, {2} year.</summary>
        public const string NoticePayrollReadyTitle = "Lương tháng {1}/{2} của {0} chờ duyệt";
        public const string NoticePayrollReadyBody = "Đã chốt công tháng {1}/{2} của {0}. Vui lòng xem lại trong Báo cáo lương và bấm Approve để chuyển thanh toán.";
        /// <summary>{0} teacher, {1} month, {2} year.</summary>
        public const string NoticeSubmittedTitle = "{0} đã submit timesheet tháng {1}/{2}";
        public const string NoticeSubmittedBody = "{0} đã rà soát và gửi timesheet tháng {1}/{2}. Vui lòng kiểm tra và chốt công.";
        public const string NoticeLockedTitle = "Timesheet tháng {0}/{1} đã khóa";
        public const string NoticeLockedBody = "Admin đã khóa timesheet tháng {0}/{1}, bạn không thể chỉnh sửa nữa. Hãy xem lại các timesheet đã khai báo và bấm Submitted nếu mọi thứ đã đúng.";
        /// <summary>{0} month, {1} year, {2} closing date.</summary>
        public const string NoticeLockDateTitle = "Đã có ngày chốt công tháng {0}/{1}: {2}";
        public const string NoticeLockDateBody = "Admin đặt ngày chốt công tháng {0}/{1} là {2}. Từ bây giờ hãy rà soát timesheet, chỉnh sửa nếu cần rồi bấm Submitted trước thời điểm này. Sau khi submit (hoặc khi tới hạn) bạn sẽ không chỉnh sửa được nữa.";

        // Audit trail: one sentence per kind of change. {0} teacher, {1} month, {2} year.
        public const string AuditSubmitted = "{0} đã submit timesheet tháng {1}/{2}.";
        public const string AuditFinalized = "Chốt công tháng {1}/{2} của {0}.";
        public const string AuditReopened = "Mở lại timesheet tháng {1}/{2} của {0}.";
        public const string AuditStatusState = "Trạng thái: {0}";
        public const string AuditStatusNone = "chưa gửi";
        public const string AuditUnknownTeacher = "giáo viên";
        /// <summary>{0} month, {1} year, {2} date and time.</summary>
        public const string AuditPeriodLockSet = "Đặt ngày chốt công tháng {0}/{1}: {2}.";
        public const string AuditPeriodLockCleared = "Bỏ ngày chốt công tháng {0}/{1}.";
        public const string AuditPeriodLockState = "Ngày chốt: {0}";
        public const string AuditPeriodLockNone = "chưa đặt";
        public const string AuditMonthKey = "{0}:{1}-{2:00}";
        public const string AuditPeriodKey = "{0}-{1:00}";

        // Month approval (Approval Management V1). {0} month, {1} year unless noted.
        public const string ApprovalProcessName = "Duyệt chốt công tháng";
        public const string ApprovalOnBehalfReasonUnavailable = "Giáo viên không thể tự submit";
        public const string ApprovalOnBehalfReasonOther = "Lý do khác";
        public const string ApprovalFlowNotEnabled = "Chưa bật luồng duyệt cho chốt công tháng {0}/{1} nên không thể gửi thay.";
        public const string ApprovalOnBehalfBeforeClosing = "Chỉ gửi thay sau ngày chốt công tháng {0}/{1}.";
        public const string ApprovalOnBehalfUnitsOutOfScope = "Bạn không được gửi thay cho tất cả đơn vị liên quan đến tháng {0}/{1} của giáo viên này.";
        public const string ApprovalOnBehalfSelf = "Hãy dùng chức năng submit thông thường cho tháng của chính bạn.";
        public const string ApprovalActive = "Tháng {0}/{1} của giáo viên này đang trong luồng duyệt nên không thể chốt trực tiếp.";
        public const string ApprovalSubjectMissing = "Không xác định được giáo viên của yêu cầu duyệt.";
        public const string ApprovalSnapshotTitle = "Chốt công tháng {1}/{2} của {0}";
        public const string ApprovalSnapshotConfirmed = "confirmedSessions";
        public const string ApprovalSnapshotUnconfirmed = "unconfirmedSessions";
        public const string ApprovalSnapshotClasses = "classes";
        public const string ApprovalNotSubmitted = "Tháng này không còn ở trạng thái đã submit nên không thể áp dụng kết quả duyệt.";
        public const string ApprovalRevisionChanged = "Timesheet của tháng này đã thay đổi sau khi gửi duyệt. Hãy mở lại tháng và gửi duyệt lại.";
        public const string ApprovalPaymentExists = "Lương tháng này đã được duyệt hoặc thanh toán nên không thể áp dụng kết quả duyệt.";
        public const string ApprovalIncomplete = "Yêu cầu chưa được duyệt đủ các cấp.";
        public const string ApprovalFinalizeReason = "qua luồng duyệt";
        public const string ApprovalRouteMonth = "/timesheets";
        public const string ApprovalReopenReason = "Admin đã mở lại tháng";
        public const string ApprovalOnBehalfReasonInvalid = "Hãy chọn lý do gửi thay (tối đa 40 ký tự).";
        public const string ApprovalOnBehalfNoteTooLong = "Ghi chú tối đa 500 ký tự.";
        public const string ApprovalRejectedReason = "Bị từ chối trong luồng duyệt";
        public const string AuditOnBehalf = "{2} gửi duyệt thay cho {0} (tháng {1}).";
    }
}
