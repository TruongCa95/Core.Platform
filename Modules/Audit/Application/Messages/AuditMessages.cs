namespace Modules.Audit.Application.Messages
{
    /// <summary>User-facing texts of the Audit module (Vietnamese).</summary>
    public static class AuditMessages
    {
        public const string RangeInvalid = "Khoảng ngày không hợp lệ: ngày bắt đầu phải trước hoặc bằng ngày kết thúc.";
        public const string RangeTooLong = "Chỉ xem được tối đa {0} ngày mỗi lần.";
        public const string UnknownActor = "Không rõ";

        /// <summary>Several changes of one request for the same person are told as one notification.</summary>
        public const string MergedNotice = "Có {0} thay đổi liên quan đến bạn. Bấm để xem.";
    }
}
