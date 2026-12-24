using System.Text.Json;
using Modules.Approval.Contracts;

namespace Modules.Approval.Application.Services
{
    /// <summary>The safe snapshot stored on an instance: the subject's name, a title and counts. Never money.</summary>
    public static class ApprovalSnapshotJson
    {
        private const int MaxLength = 2000;

        public static string Write(ApprovalSubject subject, ApprovalSnapshot snapshot)
        {
            var json = JsonSerializer.Serialize(new { name = subject.DisplayName, title = snapshot.Title, counts = snapshot.Counts });
            return json.Length <= MaxLength ? json : JsonSerializer.Serialize(new { name = subject.DisplayName, title = snapshot.Title });
        }

        public static string ReadName(string json) => Read(json, "name");

        public static string ReadTitle(string json) => Read(json, "title");

        public static IReadOnlyDictionary<string, int> ReadCounts(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (!doc.RootElement.TryGetProperty("counts", out var counts) || counts.ValueKind != JsonValueKind.Object) return new Dictionary<string, int>();
                return counts.EnumerateObject().Where(p => p.Value.TryGetInt32(out _)).ToDictionary(p => p.Name, p => p.Value.GetInt32());
            }
            catch (JsonException)
            {
                return new Dictionary<string, int>();
            }
        }

        private static string Read(string json, string property)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                return doc.RootElement.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
            }
            catch (JsonException)
            {
                return string.Empty;
            }
        }
    }
}
