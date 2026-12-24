namespace Modules.Payroll.Application.Messages
{
    /// <summary>
    /// User-facing texts of the Payroll module's pay-approval and KPI-change handlers (Vietnamese). Placeholders are filled with
    /// string.Format. Texts of the audit trail are in <see cref="PayrollAuditMessages"/>.
    /// </summary>
    public static class PayrollMessages
    {
        // Approval and payment of pay. {0} month, {1} year unless noted.
        public const string AlreadyApproved = "Đã được duyệt trước đó.";
        public const string TimesheetNotSubmitted = "Giáo viên chưa submit bảng công tháng này.";
        public const string ApprovalInProgress = "Chốt công tháng này đang trong luồng phê duyệt nên chưa thể duyệt lương.";
        public const string NoSessionsInMonth = "Không có buổi dạy nào trong tháng.";
        public const string NotApprovedYet = "Chưa được duyệt thanh toán.";
        public const string AlreadyMarkedPaid = "Đã được đánh dấu thanh toán trước đó.";
        public const string CannotRevokePaid = "Lương tháng này đã được thanh toán. Hãy hủy đánh dấu \"Đã thanh toán\" trước khi hủy duyệt.";
        public const string NotMarkedPaid = "Lương tháng này chưa được đánh dấu thanh toán.";

        /// <summary>{0} month, {1} year, {2} number of teachers.</summary>
        public const string NoticeApprovedTitle = "Đã duyệt lương tháng {0}/{1} cho {2} giáo viên";
        /// <summary>{0} approver, {1} month, {2} year, {3} number of teachers.</summary>
        public const string NoticeApprovedBody =
            "{0} đã duyệt thanh toán lương tháng {1}/{2} cho {3} giáo viên. Vui lòng thanh toán và đánh dấu \"Đã thanh toán\" trong Báo cáo lương.";
        public const string NoticePaidTitle = "Lương tháng {0}/{1} đã được thanh toán";
        /// <summary>{0} month, {1} year, {2} paid date, {3} net amount.</summary>
        public const string NoticePaidBody = "Lương tháng {0}/{1} của bạn đã được thanh toán ngày {2:dd/MM/yyyy}: thực nhận {3}.";
        /// <summary>{0} the list of adjustments.</summary>
        public const string NoticePaidAdjustments = " Các khoản điều chỉnh: {0}.";
        public const string AdjustmentsSeparator = "; ";

        // KPI changes. {0} class code, {1} month, {2} year unless noted.
        public const string KpiNoChange = "KPI và lý do đạt KPI không thay đổi so với hiện tại.";
        public const string KpiRequestNotFound = "Không tìm thấy yêu cầu thay đổi KPI.";
        public const string KpiRequestHandled = "Yêu cầu này đã được xử lý hoặc đã được thay bằng yêu cầu mới hơn.";
        public const string KpiCannotApproveOwn = "Bạn không thể tự duyệt yêu cầu thay đổi KPI của chính mình.";
        public const string KpiCannotHandleOwn = "Bạn không thể tự xử lý yêu cầu thay đổi KPI của chính mình.";
        public const string KpiDefaultSuffix = "{0} (mặc định)";

        public const string NoticeKpiRequestedTitle = "Yêu cầu duyệt KPI lớp {0} tháng {1}/{2}";
        /// <summary>{0} requester, {1} class code, {2} month, {3} year, {4} from, {5} to, {6} reason.</summary>
        public const string NoticeKpiRequestedBody =
            "{0} đề nghị đổi KPI lớp {1} tháng {2}/{3} từ {4} sang {5}. Lý do: {6}. Vui lòng duyệt trong màn hình KPI tháng theo lớp.";
        public const string NoticeKpiApprovedTitle = "KPI lớp {0} tháng {1}/{2} đã được duyệt";
        /// <summary>{0} reviewer, {1} class code, {2} month, {3} year, {4} new KPI.</summary>
        public const string NoticeKpiApprovedBody = "{0} đã duyệt đổi KPI lớp {1} tháng {2}/{3} sang {4}.";
        /// <summary>{0} the reviewer's note.</summary>
        public const string NoticeKpiApprovedNote = " Ghi chú: {0}";
        public const string NoticeKpiRejectedTitle = "Yêu cầu đổi KPI lớp {0} tháng {1}/{2} bị từ chối";
        /// <summary>{0} reviewer, {1} class code, {2} month, {3} year, {4} requested KPI, {5} reason.</summary>
        public const string NoticeKpiRejectedBody = "{0} đã từ chối đổi KPI lớp {1} tháng {2}/{3} sang {4}. Lý do: {5}";
    }
}
