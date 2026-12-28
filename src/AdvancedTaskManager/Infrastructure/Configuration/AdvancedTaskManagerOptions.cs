using EPiServer.Security;

namespace AdvancedTaskManager.Infrastructure.Configuration
{
    /// <summary>
    /// The access right a user needs on a content item to force approve its approval sequence.
    /// Administrators can always approve.
    /// </summary>
    public enum ApproveAccessRequirement
    {
        /// <summary>
        /// No extra check: anyone who can open the add-on can approve any task. This is the behaviour of
        /// earlier versions and the default. Prefer <see cref="Administer"/> if your approval process matters.
        /// </summary>
        None = 0,

        /// <summary>Administer access. Same rule as the built-in approval UI.</summary>
        Administer = 1,

        /// <summary>Publish access. Anyone who can publish the content can also approve it.</summary>
        Publish = 2,

        /// <summary>Edit access. Anyone who can edit the content can also approve it.</summary>
        Edit = 3
    }

    public static class ApproveAccessRequirementExtensions
    {
        /// <summary>The CMS access level to check, or <c>null</c> when no check is wanted.</summary>
        public static AccessLevel? ToAccessLevel(this ApproveAccessRequirement requirement)
        {
            return requirement switch
            {
                ApproveAccessRequirement.Administer => AccessLevel.Administer,
                ApproveAccessRequirement.Publish => AccessLevel.Publish,
                ApproveAccessRequirement.Edit => AccessLevel.Edit,
                _ => null
            };
        }
    }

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

        /// <summary>
        /// The access right a non-administrator needs on a content item to force approve it.
        /// <see cref="ApproveAccessRequirement.None"/> (default) keeps the behaviour of earlier versions: no check.
        /// <see cref="ApproveAccessRequirement.Administer"/> matches the built-in approval UI and is recommended.
        /// </summary>
        public ApproveAccessRequirement ApproveAccess { get; set; } = ApproveAccessRequirement.None;
    }
}
