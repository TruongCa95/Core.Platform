using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Messages
{
    /// <summary>User-facing texts of the Approval module (Vietnamese). Never money in any text.</summary>
    public static class ApprovalMessages
    {
        // Lookups and states
        public const string InstanceNotFound = "Không tìm thấy yêu cầu phê duyệt.";
        public const string TaskNotFound = "Không tìm thấy công việc phê duyệt.";
        public const string DefinitionNotFound = "Không tìm thấy quy trình phê duyệt.";
        public const string VersionNotFound = "Không tìm thấy phiên bản của quy trình.";
        public const string TaskNotOpen = "Công việc phê duyệt này không còn chờ xử lý.";
        public const string StaleTask = "Công việc đã thay đổi bởi người khác. Hãy tải lại rồi thử lại.";
        public const string StaleInstance = "Yêu cầu đã thay đổi bởi người khác. Hãy tải lại rồi thử lại.";
        public const string StaleRevision = "Dữ liệu đã thay đổi kể từ khi gửi duyệt. Hãy từ chối để người gửi gửi lại.";
        public const string InstanceNotActive = "Yêu cầu này không còn đang xử lý.";
        public const string NotApplyFailed = "Yêu cầu không ở trạng thái áp dụng thất bại.";
        public const string NotACandidate = "Bạn không phải người được giao duyệt công việc này.";
        public const string NotEligibleNow = "Bạn không còn đủ điều kiện duyệt công việc này; quyền duyệt đã được thu hồi.";
        public const string ReasonRequired = "Vui lòng nhập lý do.";
        public const string ReasonTooLong = "Lý do tối đa 500 ký tự.";

        // Start
        public const string ProcessNotRegistered = "Quy trình này chưa được đăng ký.";
        public const string NotEnabled = "Luồng phê duyệt chưa được bật cho quy trình này.";
        public const string AlreadyActive = "Đang có một yêu cầu phê duyệt chưa kết thúc cho dữ liệu này.";
        public const string NoPublishedBinding = "Chưa có quy trình phê duyệt nào được phát hành cho trường hợp này. Hãy liên hệ quản trị.";
        public const string SelfSubmitNotAllowed = "Quy trình không cho phép tự gửi duyệt.";
        public const string OnBehalfNotAllowed = "Quy trình không cho phép gửi duyệt thay.";
        public const string OnBehalfNeedsSubject = "Gửi duyệt thay cần chỉ rõ người khác với bạn.";
        public const string OnBehalfReasonInvalid = "Lý do gửi thay không hợp lệ.";
        public const string OnBehalfNoteRequired = "Vui lòng nhập ghi chú cho việc gửi thay.";

        // Assign, units, apply
        public const string CannotAssignSelf = "Bạn không thể tự giao việc duyệt cho chính mình.";
        public const string AssigneeNotEligible = "Người được chọn không đủ điều kiện duyệt (quyền duyệt tại mọi đơn vị liên quan).";
        public const string AssigneeSeparation = "Người được chọn là người gửi, đối tượng của yêu cầu hoặc đã duyệt cấp khác nên không được duyệt cấp này.";
        public const string UnitsUnresolvedAssign = "Chưa xác định đơn vị của yêu cầu. Hãy đặt đơn vị trước khi giao việc.";
        public const string UnitsCount = "Chọn từ 1 đến {0} đơn vị.";
        public const string UnitsChangedRemoved = "Đơn vị của yêu cầu đã được đặt lại.";
        public const string ClosedByOtherCandidate = "Người khác đã xử lý công việc này.";
        public const string ApplyRefusedDefault = "Dữ liệu nghiệp vụ không còn phù hợp để áp dụng kết quả phê duyệt.";

        // Definitions and settings
        public const string DefinitionExists = "Đã có quy trình phê duyệt cho phạm vi này.";
        public const string DraftExists = "Quy trình đã có một bản nháp. Hãy sửa hoặc bỏ bản nháp đó trước.";
        public const string VersionImmutable = "Phiên bản đã phát hành hoặc ngừng dùng không thể sửa. Hãy sao chép thành bản nháp.";
        public const string VersionNotDraft = "Chỉ phiên bản nháp mới được phát hành.";
        public const string VersionNotPublished = "Chỉ phiên bản đang phát hành mới được ngừng dùng.";
        public const string StaleDefinition = "Phiên bản đã thay đổi bởi người khác. Hãy tải lại rồi thử lại.";
        public const string CopyNeedsPublished = "Chỉ sao chép được từ phiên bản đã phát hành hoặc ngừng dùng.";
        public const string RetireWhileEnabled = "Không thể ngừng dùng quy trình mặc định khi quy trình đang được bật. Hãy tắt trước.";
        public const string UnitOverrideNotAllowed = "Quy trình này không cho phép cấu hình riêng theo đơn vị.";
        public const string ModeNeedsPeriod = "Chế độ Áp dụng cần chọn tháng bắt đầu.";
        public const string ModePeriodInvalid = "Khoảng tháng áp dụng không hợp lệ.";
        public const string ModeNeedsBinding = "Chưa có quy trình đã phát hành cho phạm vi này nên không thể bật chế độ Áp dụng.";
        public const string PublishWarningsNeedAck = "Có cảnh báo khi mô phỏng cần xác nhận trước khi phát hành: {0}";
        public const string PublishErrors = "Không thể phát hành: {0}";
        public const string StepKeyDuplicate = "Mã bước bị trùng.";

        // Publish validation
        public const string PublishNoLevels = "Quy trình cần ít nhất một cấp duyệt.";
        public const string PublishOrderGaps = "Thứ tự các cấp phải liên tục từ 1.";
        public const string PublishDuplicateStepKey = "Mã bước của các cấp bị trùng.";
        public const string PublishOnBehalfUnsupported = "Quy trình này không hỗ trợ gửi duyệt thay.";
        public const string PublishOnBehalfReasons = "Lý do gửi thay phải thuộc danh sách quy trình hỗ trợ.";
        public const string PublishNobodyCanSubmit = "Phải cho phép tự gửi hoặc gửi thay.";
        public const string PublishUnitOverrideUnsupported = "Quy trình này không cho phép cấu hình riêng theo đơn vị.";
        public const string PublishLevelPrefix = "Cấp \"{0}\": {1}";
        public const string PublishLabelInvalid = "tên cấp bắt buộc, tối đa 100 ký tự.";
        public const string PublishScopeNotAllowed = "phạm vi không được quy trình hỗ trợ.";
        public const string PublishUnitInactive = "đơn vị được chọn không tồn tại hoặc đã ngừng hoạt động.";
        public const string PublishPoolCapRange = "giới hạn nhóm phải từ 1 đến {0}.";
        public const string PublishTieBreakNeedsUsers = "chọn theo thứ tự chỉ dùng cho cấp chọn người cụ thể.";
        public const string PublishUsersRange = "cần từ 1 đến {0} người, không trùng.";
        public const string PublishUserUnknown = "có người không thuộc đơn vị của bạn.";
        public const string PublishPoolAboveCap = "số người vượt giới hạn nhóm.";
        public const string PublishUserNotEligible = "có người không có quyền duyệt tại phạm vi của cấp.";
        public const string PublishRolesRequired = "cần chọn ít nhất một vai trò.";
        public const string PublishRoleUnknown = "có vai trò không tồn tại.";
        public const string PublishResolverUnknown = "bộ tìm người duyệt chưa được đăng ký.";
        public const string PublishSameSoleUser = "Cùng một người là người duyệt duy nhất của hai cấp; một người không thể duyệt hai cấp.";
        public const string PublishSampleBlocked = "Cấp \"{0}\" không tìm được người duyệt ({1}) với một mẫu mô phỏng.";

        // Validators
        public const string IdRequired = "Thiếu mã.";
        public const string ProcessTypeRequired = "Thiếu loại quy trình.";
        public const string NameRequired = "Tên bắt buộc, tối đa 150 ký tự.";
        public const string IdempotencyKeyRequired = "Thiếu khóa chống gửi trùng (tối đa 40 ký tự).";
        public const string VersionTokenRequired = "Thiếu số phiên bản để kiểm tra thay đổi đồng thời.";
        public const string LevelsTooMany = "Tối đa 10 cấp duyệt.";
        public const string LevelInvalid = "Cấp duyệt chưa hợp lệ: tên bắt buộc (tối đa 100 ký tự), tối đa 10 người, giới hạn nhóm từ 1 đến 50.";
        public const string MonthInvalid = "Tháng hoặc năm không hợp lệ.";
        public const string ModeInvalid = "Chế độ không hợp lệ.";
        public const string UserRequired = "Thiếu người được chọn.";
        public const string PageInvalid = "Trang hoặc kích thước trang không hợp lệ.";
        public const string SamplesTooMany = "Tối đa 20 mẫu mô phỏng.";

        // Notices (no amounts)
        public const string NoticeTaskAssignedTitle = "Có yêu cầu cần bạn duyệt ({0})";
        public const string NoticeTaskAssignedBody = "Yêu cầu của {0}, tháng {1}/{2}, đang chờ bạn duyệt ở cấp \"{3}\".";
        public const string NoticeRejectedTitle = "Yêu cầu duyệt tháng {0}/{1} bị từ chối";
        public const string NoticeRejectedBody = "Yêu cầu của {0}, tháng {1}/{2}, bị từ chối ở cấp \"{3}\". Lý do: {4}";
        public const string NoticeNeedsAssignmentTitle = "Cần chỉ định người duyệt ({0})";
        public const string NoticeNeedsAssignmentBody = "Yêu cầu của {0}, tháng {1}/{2}, chưa có người duyệt ở cấp \"{3}\".";
        public const string NoticeApplyFailedTitle = "Không áp dụng được kết quả phê duyệt";
        public const string NoticeApplyFailedBody = "Yêu cầu của {0}, tháng {1}/{2}, đã duyệt đủ cấp nhưng chưa áp dụng được. {3}";
        public const string NoticeSubmittedOnBehalfTitle = "Có người gửi duyệt thay bạn";
        public const string NoticeSubmittedOnBehalfBody = "Một người đã gửi duyệt tháng {0}/{1} thay cho bạn.";

        // Audit
        public const string AuditInstanceSummary = "{0}: {1}, tháng {2}/{3}, cấp \"{4}\"";
        public const string AuditDefinitionCreated = "Tạo quy trình phê duyệt \"{0}\"";
        public const string AuditDraftSaved = "Lưu bản nháp {0} của quy trình \"{1}\"";
        public const string AuditVersionCopied = "Sao chép phiên bản {0} của quy trình \"{1}\" thành bản nháp";
        public const string AuditVersionPublished = "Phát hành phiên bản {0} của quy trình \"{1}\"";
        public const string AuditVersionRetired = "Ngừng dùng phiên bản {0} của quy trình \"{1}\"";
        public const string AuditModeChanged = "Đổi chế độ của quy trình {0} ({1}) thành {2}";
        public const string AuditScopeTenant = "toàn đơn vị";
        public const string AuditScopeUnit = "một đơn vị";

        public static string AuditActionText(string action) => action switch
        {
            ApprovalAuditActions.Submitted => "Gửi duyệt",
            ApprovalAuditActions.Approved => "Duyệt",
            ApprovalAuditActions.Rejected => "Từ chối",
            ApprovalAuditActions.Assigned => "Giao người duyệt",
            ApprovalAuditActions.UnitsSet => "Đặt đơn vị",
            ApprovalAuditActions.Blocked => "Chưa có người duyệt",
            ApprovalAuditActions.Cancelled => "Hủy yêu cầu",
            ApprovalAuditActions.Invalidated => "Vô hiệu kết quả duyệt",
            ApprovalAuditActions.ApplySucceeded => "Áp dụng kết quả duyệt",
            ApprovalAuditActions.ApplyFailed => "Áp dụng thất bại",
            ApprovalAuditActions.ApplyRetried => "Thử áp dụng lại",
            ApprovalAuditActions.RejectedBack => "Trả về người gửi",
            _ => action
        };
    }
}
