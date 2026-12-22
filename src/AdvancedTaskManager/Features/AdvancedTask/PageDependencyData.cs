namespace AdvancedTaskManager.Features.AdvancedTask
{
    public class PageDependencyData
    {
        public int ContentId { get; set; }
        public string[] Languages { get; set; } = System.Array.Empty<string>();
        public string ApprovalComment { get; set; } = string.Empty;
        public bool PublishContent { get; set; }
    }
}