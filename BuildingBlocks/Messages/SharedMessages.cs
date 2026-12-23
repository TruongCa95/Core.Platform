namespace BuildingBlocks.Messages
{
    /// <summary>
    /// User-facing texts of the shared pipeline (Vietnamese). Business classes never write such texts inline: each
    /// module keeps its own in <c>Modules/&lt;Module&gt;/Application/Messages/&lt;Module&gt;Messages.cs</c>, the shared
    /// pipeline here (rule: docs/ai/development-guide.md, "Texts and messages").
    /// </summary>
    public static class SharedMessages
    {
        public const string TenantUnknown = "Không xác định được đơn vị của bạn.";

        public const string OrgUnitUnusable =
            "Đơn vị được chọn không tồn tại, đã ngừng hoạt động hoặc loại đơn vị đó không được gắn dữ liệu. Hãy chọn đơn vị khác.";
    }
}
