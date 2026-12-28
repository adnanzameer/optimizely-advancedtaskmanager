using System;
using EPiServer.Core;

namespace AdvancedTaskManager.Features.AdvancedTask
{
    public class ChangeTaskViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public int ApprovalID { get; set; }

        public ContentReference AppliedOnContentLink
        {
            get => ContentReference.TryParse(AppliedOnContent, out var result) ? result : ContentReference.EmptyReference;
            set => AppliedOnContent = ContentReference.IsNullOrEmpty(value) ? string.Empty : value.ToReferenceWithoutVersion().ToString();
        }

        public string AppliedOnContent { get; set; } = string.Empty;

        public string CurrentSettingsJson { get; set; } = string.Empty;

        public string NewSettingsJson { get; set; } = string.Empty;

        public string CreatedBy { get; set; } = string.Empty;

        public string ChangedBy { get; set; } = string.Empty;

        public DateTime Saved { get; set; }

        public bool CanExecute { get; set; }

        public string AppliedOnLanguageBranch { get; set; } = string.Empty;

        public int Status { get; set; }

        public string TypeIdentifier { get; set; } = string.Empty;

        public bool IsCurrentUserInActiveStepReviewerList { get; set; }

        public bool IsCommandDataValid { get; set; }

        public bool CanUserActOnHisOwnChanges { get; set; }
    }
}