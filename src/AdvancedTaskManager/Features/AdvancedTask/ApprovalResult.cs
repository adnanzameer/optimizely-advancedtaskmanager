using System.Collections.Generic;

namespace AdvancedTaskManager.Features.AdvancedTask
{
    public class ApprovalResult
    {
        public int Approved { get; set; }
        public int Published { get; set; }
        public int Scheduled { get; set; }
        public List<ApprovalIssue> Issues { get; } = new();
    }

    public class ApprovalIssue
    {
        public ApprovalIssue(int approvalId, string message)
        {
            ApprovalId = approvalId;
            Message = message;
        }

        public int ApprovalId { get; }
        public string Message { get; }
    }
}