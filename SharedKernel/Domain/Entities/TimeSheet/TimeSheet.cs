using Domain.Entities;

namespace Domain.Entities.TimeSheet
{
    public class TimeSheet : BaseEntity
    {
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public DateTime Date { get; set; }

        /// <summary>
        /// When the teacher confirmed the session as taught ("đã dạy xong"), UTC; null until then. Only confirmed
        /// sessions are paid: one whose day has passed without it is "chưa xác nhận" and left out of earnings.
        /// </summary>
        public DateTime? CompletedAt { get; set; }

        /// <summary>Username of who confirmed the session.</summary>
        public string CompletedBy { get; set; } = string.Empty;
    }
}
