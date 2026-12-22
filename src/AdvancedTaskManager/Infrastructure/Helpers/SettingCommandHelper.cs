namespace AdvancedTaskManager.Infrastructure.Helpers
{
    /// <summary>
    /// Wraps text in HTML. The text is NOT encoded here: callers must HTML-encode any user controlled value first.
    /// </summary>
    public static class SettingCommandHelper
    {
        public static string Fade(this string text)
        {
            return !string.IsNullOrEmpty(text) ? $"<span class='epi-changeapproval-faded'>{text}</span>" : "";
        }

        public static string Bold(this string text)
        {
            return !string.IsNullOrEmpty(text) ? $"<strong>{text}</strong>" : "";
        }

        public static string Strikethrough(this string text)
        {
            return !string.IsNullOrEmpty(text) ? $"<del>{text}</del>" : "";
        }
    }
}