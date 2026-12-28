using System;

namespace AdvancedTaskManager.Features.AdvancedTask
{
    public class ApprovalData
    {
        public string TaskValues { get; set; } = string.Empty;
        public string ApprovalComment { get; set; } = string.Empty;
        public bool PublishContent { get; set; }

        /// <summary>
        /// Optional future publish date. Expected as an ISO 8601 UTC value (e.g. 2026-12-31T09:00:00Z).
        /// A value without a time zone is interpreted as server local time.
        /// </summary>
        public DateTime? ScheduledPublishDate { get; set; }
    }
}