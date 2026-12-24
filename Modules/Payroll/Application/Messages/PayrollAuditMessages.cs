namespace Modules.Payroll.Application.Messages
{
    /// <summary>Audit-trail texts of the Payroll module (Vietnamese): one sentence per kind of change. Placeholders are filled with string.Format.</summary>
    public static class PayrollAuditMessages
    {
        // Pay of a teacher for a month. {0} teacher, {1} month, {2} year.
        public const string PaymentApproved = "Duyệt lương tháng {1}/{2} của {0}.";
        public const string PaymentPaid = "Đánh dấu đã thanh toán lương tháng {1}/{2} của {0}.";
        public const string PaymentRevoked = "Hủy duyệt lương tháng {1}/{2} của {0}.";
        public const string PaymentPaidUndone = "Hủy đánh dấu thanh toán lương tháng {1}/{2} của {0}.";
        public const string UnknownTeacher = "giáo viên";

        /// <summary>{0} state, {1} gross, {2} tax, {3} net.</summary>
        public const string PaymentState = "{0}: gross {1}; thuế {2}; thực nhận {3}";
        public const string StateApproved = "Đã duyệt";
        public const string StatePaid = "Đã thanh toán";
        public const string StateWaiting = "Chờ duyệt";
        public const string AdjustmentsPrefix = "Điều chỉnh: ";
        public const string AdjustmentsSeparator = "; ";

        // KPI of a class for a month. {0} class code, {1} month, {2} year.
        public const string KpiRequested = "Đề nghị đổi KPI lớp {0} tháng {1}/{2}.";
        public const string KpiApproved = "Duyệt đổi KPI lớp {0} tháng {1}/{2}.";
        public const string KpiRejected = "Từ chối đổi KPI lớp {0} tháng {1}/{2}.";
        public const string KpiState = "KPI {0}";
        public const string KpiUnset = "chưa đặt";

        // Catalogs set up by the tenant. {0} kind of thing, {1} its name.
        public const string CatalogCreated = "Tạo {0} {1}.";
        public const string CatalogUpdated = "Sửa {0} {1}.";
        public const string CatalogDeleted = "Xóa {0} {1}.";
        public const string FieldFormat = "{0} {1}";
        public const string FieldSeparator = "; ";
        public const string Yes = "có";
        public const string No = "không";
    }
}
