using System;
using System.Text.RegularExpressions;

namespace AdvancedTaskManager.Infrastructure.Cms
{
    /// <summary>
    /// Extracts the content or approval an internal CMS notification refers to from its JSON payload.
    /// Matching is done in memory so no user input is ever concatenated into SQL.
    /// </summary>
    public static class NotificationContentMatcher
    {
        private static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(250);

        // "contentLink":"123_456"  ->  123
        private static readonly Regex ContentLinkPattern = new(
            "\"contentLink\"\\s*:\\s*\"(?<id>\\d+)_",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            MatchTimeout);

        // "ApprovalID": 123,  ->  123
        private static readonly Regex ApprovalIdPattern = new(
            "\"ApprovalID\"\\s*:\\s*(?<id>\\d+)\\s*[,}]",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            MatchTimeout);

        public static int? GetContentId(string? notificationContent) => Extract(ContentLinkPattern, notificationContent);

        public static int? GetApprovalId(string? notificationContent) => Extract(ApprovalIdPattern, notificationContent);

        private static int? Extract(Regex pattern, string? input)
        {
            if (string.IsNullOrEmpty(input)) return null;

            try
            {
                var match = pattern.Match(input);
                return match.Success && int.TryParse(match.Groups["id"].Value, out var id) ? id : null;
            }
            catch (RegexMatchTimeoutException)
            {
                return null;
            }
        }
    }
}