namespace AdvancedTaskManager.Infrastructure.Cms.ChangeApproval
{
    public class ContentChangeDetails : IContentChangeDetails
    {
        public string Name { get; set; } = string.Empty;

        public object? OldValue { get; set; }

        public object? NewValue { get; set; }
    }
}