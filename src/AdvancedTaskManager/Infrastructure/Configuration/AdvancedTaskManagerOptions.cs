namespace AdvancedTaskManager.Infrastructure.Configuration
{
    public class AdvancedTaskManagerOptions
    {
        public int WarningDays { get; set; } = 4;
        public int PageSize { get; set; } = 30;
        /// <summary>
        /// Allows administrators to remove orphaned change approval tasks (tasks left behind when the
        /// EPiServer.ChangeApproval package is uninstalled) through the cleanup endpoint. Disabled by default.
        /// </summary>
        public bool DeleteChangeApprovalTasks { get; set; } = false;
        public bool DeleteContentApprovalDeadlineProperty { get; set; } = false;
        public bool AddContentApprovalDeadlineProperty { get; set; } = false;
        public string DateTimeFormat { get; set; } = "yyyy-MM-dd HH:mm";
        public string DateTimeFormatUserFriendly { get; set; } = "MMM dd, yyyy, h:mm:ss tt";
    }
}