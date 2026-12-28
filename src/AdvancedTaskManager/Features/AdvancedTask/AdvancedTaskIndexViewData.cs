using System.Collections.Generic;
using System.Linq;
using System.Web;
using AdvancedTaskManager.Infrastructure.Configuration;
using AdvancedTaskManager.Infrastructure.Helpers;
using EPiServer.DataAbstraction;

namespace AdvancedTaskManager.Features.AdvancedTask
{
    public class AdvancedTaskIndexViewData
    {
        public AdvancedTaskIndexViewData(List<LanguageBranchOption> languageBranchList, AdvancedTaskManagerOptions configuration)
            : this(languageBranchList, configuration, new List<SiteOption>())
        {
        }

        public AdvancedTaskIndexViewData(List<LanguageBranchOption> languageBranchList, AdvancedTaskManagerOptions configuration, List<SiteOption> siteList)
        {
            LanguageBranchList = languageBranchList;
            SiteList = siteList ?? new List<SiteOption>();

            SelectedLanguageText = "Select";

            if (languageBranchList != null && languageBranchList.Any())
            {
                var selectedLanguage = languageBranchList.FirstOrDefault(x => x.Selected);

                if (selectedLanguage?.Language != null)
                {
                    SelectedLanguageText = selectedLanguage.Language.Name;
                }
            }

            HasPublishAccess = false;

            ContentTaskList = new List<ContentTask>();

            PageNumber = 1;

            AddContentApprovalDeadlineProperty = !configuration.DeleteContentApprovalDeadlineProperty && configuration.AddContentApprovalDeadlineProperty;

            PageSize = configuration.PageSize is > 1 and <= 200 ? configuration.PageSize : 30;

            DateTimeFormat = Extensions.TryGetValidDateFormat(configuration.DateTimeFormat) ?? "yyyy-MM-dd HH:mm";

            DateTimeFormatUserFriendly = Extensions.TryGetValidDateFormat(configuration.DateTimeFormatUserFriendly) ?? "MMM dd, yyyy, h:mm:ss tt";
        }

        public string DateTimeFormat { get; set; }

        public string DateTimeFormatUserFriendly { get; set; }

        /// <summary>Number of page links shown on each side of the current page.</summary>
        public const int PageWindow = 2;

        /// <summary>True when more tasks exist than the maximum number the filters can scan.</summary>
        /// <summary>
        /// True when an administrator should be offered the cleanup of orphaned change approval tasks.
        /// </summary>
        public bool ShowOrphanCleanup { get; set; }

        public bool ResultsTruncated { get; set; }

        /// <summary>The maximum number of tasks scanned when filters are applied.</summary>
        public int MaxScannedItems { get; set; }

        /// <summary>
        /// Page links to render. A value of 0 is a gap (ellipsis).
        /// </summary>
        public IEnumerable<int> Pages
        {
            get
            {
                var list = new List<int> { 1 };
                if (PageNumber - PageWindow - 1 > 1)
                {
                    list.Add(0);
                }
                for (var i = PageNumber - PageWindow; i <= PageNumber + PageWindow; i++)
                {
                    if (i > 1 && i < TotalPagesCount)
                    {
                        list.Add(i);
                    }
                }
                if (PageNumber + PageWindow + 1 < TotalPagesCount)
                {
                    list.Add(0);
                }
                if (TotalPagesCount > 1)
                {
                    list.Add(TotalPagesCount);
                }
                return list;
            }
        }

        public int TotalPagesCount => (TotalItemsCount - 1) / PageSize + 1;

        public int MaxIndexOfItem
        {
            get
            {
                if (PageNumber * PageSize <= TotalItemsCount)
                {
                    return PageNumber * PageSize;
                }

                return TotalItemsCount;
            }
        }

        public int MinIndexOfItem
        {
            get
            {
                if (TotalItemsCount <= 0)
                {
                    return 0;
                }

                return (PageNumber - 1) * PageSize + 1;
            }
        }

        public int PageSize { get; set; }

        public int PageNumber { get; set; }

        public List<ContentTask> ContentTaskList { get; set; }

        public int TotalItemsCount { get; set; }

        public bool HasPublishAccess { get; set; }

        public string TaskValues { get; set; } = string.Empty;

        public string QueryString { get; set; } = string.Empty;

        // ---- Filter state ----

        public string SelectedStatus { get; set; } = TaskFilters.StatusInReview;

        public string StatusDisplayText => SelectedStatus == TaskFilters.StatusApproved ? "Ready to Publish" : "In Review";

        public string SelectedContentType { get; set; } = "";

        public string ContentTypeDisplayText => SelectedContentType switch
        {
            "page" => "Page",
            "block" => "Block",
            "asset" => "Asset / Media",
            _ => "All Types"
        };

        public string SelectedSiteId { get; set; } = "";

        public List<SiteOption> SiteList { get; set; }

        public string SiteDisplayText
        {
            get
            {
                var selected = SiteList?.FirstOrDefault(s => s.Selected);
                return selected != null ? selected.SiteName : "All Sites";
            }
        }

        public string ContentFilterText { get; set; } = "";

        public bool HasActiveFilters =>
            SelectedStatus != TaskFilters.StatusInReview ||
            !string.IsNullOrEmpty(SelectedContentType) ||
            !string.IsNullOrEmpty(SelectedSiteId) ||
            !string.IsNullOrEmpty(ContentFilterText);

        // ---- URL helpers ----

        public string PageUrl(int page)
        {
            var qs = HttpUtility.ParseQueryString(QueryString);
            qs["page"] = page.ToString();
            return $"?{qs}";
        }

        public string LanguageUrl(string language)
        {
            var qs = HttpUtility.ParseQueryString(QueryString);
            qs["language"] = language;
            qs.Remove("page");
            return $"?{qs}";
        }

        public string FilterUrl(string key, string value)
        {
            var qs = HttpUtility.ParseQueryString(QueryString);
            if (string.IsNullOrEmpty(value))
                qs.Remove(key);
            else
                qs[key] = value;
            qs.Remove("page");
            return $"?{qs}";
        }

        public bool AddContentApprovalDeadlineProperty { get; set; }

        public List<LanguageBranchOption> LanguageBranchList { get; set; }

        public string SelectedLanguageText { get; set; }
    }

    public class LanguageBranchOption
    {
        public LanguageBranch? Language { get; set; }
        public bool Selected { get; set; }
    }

    public class SiteOption
    {
        /// <summary>The application (site) name, which uniquely identifies it in CMS 13.</summary>
        public string SiteId { get; set; } = string.Empty;
        public string SiteName { get; set; } = string.Empty;
        public bool Selected { get; set; }
    }
}
