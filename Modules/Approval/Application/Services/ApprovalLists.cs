namespace Modules.Approval.Application.Services
{
    /// <summary>The comma separated lists stored in single columns (ordered user ids, role codes).</summary>
    public static class ApprovalLists
    {
        public static IReadOnlyList<string> Split(string? value) =>
            string.IsNullOrWhiteSpace(value)
                ? Array.Empty<string>()
                : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        public static IReadOnlyList<Guid> SplitGuids(string? value) =>
            Split(value).Select(s => Guid.TryParse(s, out var id) ? id : Guid.Empty).Where(id => id != Guid.Empty).ToList();

        public static string Join(IEnumerable<string> values) => string.Join(',', values);

        public static string Join(IEnumerable<Guid> values) => string.Join(',', values.Select(v => v.ToString("D")));
    }
}
