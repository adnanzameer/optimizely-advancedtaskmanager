using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AdvancedTaskManager.Infrastructure;
using AdvancedTaskManager.Infrastructure.Cms;
using AdvancedTaskManager.Infrastructure.Configuration;
using AdvancedTaskManager.Infrastructure.Helpers;
using EPiServer;
using EPiServer.Applications;
using EPiServer.Approvals;
using EPiServer.Approvals.ContentApprovals;
using EPiServer.Cms.Shell;
using EPiServer.Core;
using EPiServer.DataAbstraction;
using EPiServer.DataAccess;
using EPiServer.Framework.Localization;
using EPiServer.Framework.Modules;
using EPiServer.Logging;
using EPiServer.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AdvancedTaskManager.Features.AdvancedTask
{
    [ApiExplorerSettings(IgnoreApi = true)]
    [Authorize(Policy = Constants.PolicyName)]
    public class AdvancedTaskController : Controller
    {
        private readonly IApprovalRepository _approvalRepository;
        private readonly IUIHelper _helper;
        private readonly IContentRepository _contentRepository;
        private readonly IContentTypeRepository _contentTypeRepository;
        private readonly INotificationHandler _notificationHandler;
        private readonly IApprovalEngine _approvalEngine;
        private readonly LocalizationService _localizationService;
        private readonly IChangeTaskHelper _changeTaskHelper;
        private readonly ILanguageBranchRepository _languageBranchRepository;
        private readonly IApplicationRepository _applicationRepository;
        private readonly IApplicationResolver _applicationResolver;
        private readonly AdvancedTaskManagerOptions _configuration;
        private readonly IModuleResourceResolver _moduleResourceResolver;
        private readonly ILogger _logger;

        private const string ContentApprovalDeadlinePropertyName = "ATM_ContentApprovalDeadline";
        private const string DefaultApprovalComment = "Approved Through Advanced Task Manager";

        /// <summary>
        /// Upper limit for the number of approvals that are loaded for filtering, "select all" and bulk actions.
        /// </summary>
        private const int MaxFetchCount = 2000;

        public AdvancedTaskController(
            IApprovalRepository approvalRepository,
            IContentRepository contentRepository,
            IContentTypeRepository contentTypeRepository,
            IApprovalEngine approvalEngine,
            LocalizationService localizationService,
            IChangeTaskHelper changeTaskHelper,
            IUIHelper helper,
            ILanguageBranchRepository languageBranchRepository,
            IApplicationRepository applicationRepository,
            IApplicationResolver applicationResolver,
            IOptions<AdvancedTaskManagerOptions> options,
            INotificationHandler notificationHandler,
            IModuleResourceResolver moduleResourceResolver)
        {
            _moduleResourceResolver = moduleResourceResolver;
            _approvalRepository = approvalRepository;
            _contentRepository = contentRepository;
            _contentTypeRepository = contentTypeRepository;
            _approvalEngine = approvalEngine;
            _localizationService = localizationService;
            _changeTaskHelper = changeTaskHelper;
            _helper = helper;
            _languageBranchRepository = languageBranchRepository;
            _applicationRepository = applicationRepository;
            _applicationResolver = applicationResolver;
            _notificationHandler = notificationHandler;
            _configuration = options.Value;
            _logger = LogManager.GetLogger(typeof(AdvancedTaskController));
        }

        // ------------------------------------------------------------------ pages

        public async Task<IActionResult> Index(int? page, string? language, string? status, string? contentType, string? siteId, string? contentFilter)
        {
            var safeSiteId = TaskFilters.NormalizeText(siteId);

            if (ChangeApprovalDetector.IsInstalled)
                ViewBag.ChangeApproval = true;

            var viewModel = new AdvancedTaskIndexViewData(LanguageBranches(language), _configuration, GetSiteOptions(safeSiteId))
            {
                QueryString = HttpContext.Request.QueryString.ToString(),
                PageNumber = Math.Max(1, page ?? 1),
                SelectedStatus = TaskFilters.NormalizeStatus(status),
                SelectedContentType = TaskFilters.NormalizeContentType(contentType),
                SelectedSiteId = safeSiteId,
                ContentFilterText = TaskFilters.NormalizeText(contentFilter),
                ShowOrphanCleanup = _configuration.DeleteChangeApprovalTasks
                                    && !ChangeApprovalDetector.IsInstalled
                                    && _helper.IsAdminUser()
            };

            await ChangeApprovalModel(viewModel);

            return View(viewModel);
        }

        private async Task ChangeApprovalModel(AdvancedTaskIndexViewData viewModel)
        {
            ViewBag.Page = "contentapproval";

            var contentTaskList = await GetContentTasks(viewModel);
            viewModel.ContentTaskList = contentTaskList;

            // Administrators can publish through this tool even when none of the visible rows allow it,
            // which matters when "select all across pages" includes rows that are not on the current page.
            viewModel.HasPublishAccess = _helper.IsAdminUser() || contentTaskList.Any(x => x.CanUserPublish);
        }

        /// <summary>
        /// Lists change approval tasks. This is a read-only request: nothing is changed or removed here.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ChangeApproval(int? page)
        {
            var viewModel = new AdvancedTaskIndexViewData(LanguageBranches(string.Empty), _configuration)
            {
                QueryString = HttpContext.Request.QueryString.ToString(),
                PageNumber = Math.Max(1, page ?? 1)
            };

            ViewBag.Page = "changeapproval";

            if (!ChangeApprovalDetector.IsInstalled)
            {
                await ChangeApprovalModel(viewModel);
                return View("Index", viewModel);
            }

            ViewBag.ChangeApproval = true;
            viewModel.ContentTaskList = await GetChangeApprovalTasks(viewModel);

            return View(viewModel);
        }

        /// <summary>
        /// Aborts change approval tasks that were left behind after the EPiServer.ChangeApproval package was removed.
        /// Administrators only, opt-in through <see cref="AdvancedTaskManagerOptions.DeleteChangeApprovalTasks"/>.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CleanupChangeApprovalTasks()
        {
            if (!_helper.IsAdminUser())
                return Forbid();

            if (!_configuration.DeleteChangeApprovalTasks)
                return BadRequest(new { message = "Cleanup of change approval tasks is disabled. Set DeleteChangeApprovalTasks to true to enable it." });

            if (ChangeApprovalDetector.IsInstalled)
                return BadRequest(new { message = "EPiServer.ChangeApproval is installed, so these tasks are not orphaned." });

            const int batchSize = 100;
            var userName = _helper.CurrentUserName;
            var aborted = 0;

            for (var round = 0; round < 50; round++)
            {
                var query = new ApprovalQuery
                {
                    Status = ApprovalStatus.InReview,
                    Reference = new Uri("changeapproval:")
                };

                var batch = await _approvalRepository.ListAsync(query, 0, batchSize);
                var ids = batch.PagedResult.Where(t => t is not ContentApproval).Select(t => t.ID).ToList();
                if (ids.Count == 0)
                    break;

                await _approvalEngine.AbortAsync(ids, userName);
                aborted += ids.Count;
            }

            _logger.Information($"ATM - {userName} aborted {aborted} orphaned change approval task(s).");
            return Json(new { aborted });
        }
        // ------------------------------------------------------------------ actions

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveContentTasks([FromBody] ApprovalData approvalData)
        {
            if (approvalData == null || string.IsNullOrWhiteSpace(approvalData.TaskValues))
                return BadRequest();

            var comment = string.IsNullOrWhiteSpace(approvalData.ApprovalComment) ? DefaultApprovalComment : approvalData.ApprovalComment;

            // Normalise to UTC. A value without a time zone is treated as server local time.
            var scheduledUtc = approvalData.ScheduledPublishDate?.ToUniversalTime();

            var result = await ApproveContent(approvalData.TaskValues, comment, approvalData.PublishContent, scheduledUtc);
            return Json(result);
        }

        /// <summary>
        /// Returns all approval IDs matching the current filters, for client-side select-all-across-pages.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAllTaskIds(string? language, string? status, string? contentType, string? siteId, string? contentFilter)
        {
            var safeStatus = TaskFilters.NormalizeStatus(status);
            var safeContentType = TaskFilters.NormalizeContentType(contentType);
            var safeSiteId = TaskFilters.NormalizeText(siteId);
            var safeContentFilter = TaskFilters.NormalizeText(contentFilter);

            var selectedLanguage = LanguageBranches(language).FirstOrDefault(x => x.Selected);
            if (selectedLanguage?.Language == null)
                return Json(new { ids = Array.Empty<int>(), truncated = false });

            var query = BuildApprovalQuery(safeStatus, selectedLanguage.Language.LanguageID);
            var allFromRepo = await _approvalRepository.ListAsync(query, 0, MaxFetchCount);
            var ids = new List<int>();

            var needsContent = safeContentType.Length > 0 || safeSiteId.Length > 0 || safeContentFilter.Length > 0;

            foreach (var task in allFromRepo.PagedResult)
            {
                if (task is not ContentApproval approval) continue;

                if (needsContent)
                {
                    _contentRepository.TryGet(approval.ContentLink, out IContent? content);
                    if (content == null) continue;

                    if (safeContentType.Length > 0 && !MatchesContentType(content, safeContentType)) continue;
                    if (safeContentFilter.Length > 0 && !MatchesContentFilter(content, safeContentFilter)) continue;
                    if (safeSiteId.Length > 0 && !MatchesSite(content, safeSiteId)) continue;
                }

                ids.Add(task.ID);
            }

            return Json(new { ids, truncated = allFromRepo.TotalCount > MaxFetchCount });
        }

        /// <summary>
        /// Returns all site start pages as the top-level root nodes for the page hierarchy tree.
        /// </summary>
        [HttpGet]
        public IActionResult GetRootPages()
        {
            var result = new List<object>();

            foreach (var application in _applicationRepository.List().OrderBy(GetApplicationDisplayName))
            {
                var entryPoint = GetEntryPoint(application);
                if (ContentReference.IsNullOrEmpty(entryPoint)) continue;

                _contentRepository.TryGet(entryPoint, out PageData? startPage);
                if (startPage == null || !_helper.HasAccess(startPage, AccessLevel.Read)) continue;

                result.Add(new
                {
                    contentId = startPage.ContentLink.ID,
                    name = GetApplicationDisplayName(application),
                    hasChildren = HasChildPages(entryPoint)
                });
            }

            if (result.Count == 0 && !ContentReference.IsNullOrEmpty(ContentReference.StartPage))
            {
                _contentRepository.TryGet(ContentReference.StartPage, out PageData? startPage);
                if (startPage != null && _helper.HasAccess(startPage, AccessLevel.Read))
                    result.Add(new
                    {
                        contentId = startPage.ContentLink.ID,
                        name = startPage.Name,
                        hasChildren = HasChildPages(ContentReference.StartPage)
                    });
            }

            return Json(result);
        }

        /// <summary>
        /// Returns immediate child pages of the given parent for the page hierarchy tree.
        /// Pages the current user cannot read are left out.
        /// </summary>
        [HttpGet]
        public IActionResult GetPageChildren(int parentId, string? language)
        {
            if (parentId <= 0) return Json(Array.Empty<object>());

            IEnumerable<PageData> children;
            try
            {
                children = _contentRepository.GetChildren<PageData>(new ContentReference(parentId));
            }
            catch (Exception ex)
            {
                _logger.Warning($"ATM - Could not load children of content {parentId}", ex);
                children = Enumerable.Empty<PageData>();
            }

            var result = children
                .Where(p => _helper.HasAccess(p, AccessLevel.Read))
                .Select(p => new
                {
                    contentId = p.ContentLink.ID,
                    name = p.Name,
                    hasChildren = HasChildPages(p.ContentLink)
                })
                .ToList();

            return Json(result);
        }

        /// <summary>
        /// Approves all pending blocks and media referenced by the specified content item for the given languages.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApprovePageDependencies([FromBody] PageDependencyData data)
        {
            if (data == null || data.ContentId <= 0)
                return BadRequest();

            var comment = string.IsNullOrWhiteSpace(data.ApprovalComment) ? DefaultApprovalComment : data.ApprovalComment;

            var enabledLanguageIds = _languageBranchRepository.ListEnabled()
                .Select(l => l.LanguageID)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var selectedLanguages = data.Languages
                .Where(l => !string.IsNullOrEmpty(l) && enabledLanguageIds.Contains(l))
                .Distinct()
                .ToList();

            if (!selectedLanguages.Any())
            {
                var first = _languageBranchRepository.LoadFirstEnabledBranch();
                if (first != null) selectedLanguages.Add(first.LanguageID);
            }

            _contentRepository.TryGet(new ContentReference(data.ContentId), out IContent? content);
            if (content == null || !_helper.HasAccess(content, AccessLevel.Read))
                return Json(new { success = false, message = "Content not found." });

            var dependencyRefs = GetContentDependencies(content);
            if (!dependencyRefs.Any())
                return Json(new { success = false, message = "No block or media dependencies found for this content." });

            var dependencyIds = dependencyRefs.Select(r => r.ID).ToHashSet();
            var isAdminUser = _helper.IsAdminUser();
            var userName = _helper.CurrentUserName;
            var result = new ApprovalResult();

            foreach (var lang in selectedLanguages)
            {
                var query = new ApprovalQuery
                {
                    Status = ApprovalStatus.InReview,
                    Language = new CultureInfo(lang),
                    Reference = new Uri("content:"),
                };
                if (!isAdminUser)
                    query.Username = userName;

                var allApprovals = await _approvalRepository.ListAsync(query, 0, MaxFetchCount);

                foreach (var task in allApprovals.PagedResult)
                {
                    if (task is not ContentApproval approval) continue;
                    if (!dependencyIds.Contains(approval.ContentLink.ID)) continue;

                    await ApproveSingle(approval, comment, data.PublishContent, null, result, userName);
                }
            }

            return Json(new
            {
                success = true,
                approved = result.Approved,
                published = result.Published,
                issues = result.Issues
            });
        }

        // ------------------------------------------------------------------ approving / publishing

        private async Task<ApprovalResult> ApproveContent(string values, string approvalComment, bool publishContent, DateTime? scheduledUtc)
        {
            var result = new ApprovalResult();
            var userName = _helper.CurrentUserName;

            foreach (var approvalId in TaskFilters.ParseIds(values, MaxFetchCount))
            {
                try
                {
                    var approval = await _approvalRepository.GetAsync(approvalId);
                    if (approval is not ContentApproval contentApproval)
                    {
                        result.Issues.Add(new ApprovalIssue(approvalId, "Task not found, or it is not a content approval task."));
                        continue;
                    }

                    await ApproveSingle(contentApproval, approvalComment, publishContent, scheduledUtc, result, userName);
                }
                catch (Exception ex)
                {
                    _logger.Error($"ATM - Error approving content for approvalId: {approvalId}", ex);
                    result.Issues.Add(new ApprovalIssue(approvalId, "Unexpected error while approving. See the log for details."));
                }
            }

            return result;
        }
        /// <summary>
        /// Force approves one content approval after checking that the current user is allowed to,
        /// and optionally publishes or schedules the content.
        /// </summary>
        private async Task ApproveSingle(
            ContentApproval approval,
            string comment,
            bool publishContent,
            DateTime? scheduledUtc,
            ApprovalResult result,
            string? userName)
        {
            try
            {
                _contentRepository.TryGet(approval.ContentLink, out IContent? content);
                if (content == null)
                {
                    result.Issues.Add(new ApprovalIssue(approval.ID, "The content could not be found."));
                    return;
                }

                // Approving a whole sequence needs the configured access level (none by default; Administer matches the built-in UI).
                if (!_helper.CanUserApprove(content))
                {
                    result.Issues.Add(new ApprovalIssue(approval.ID, $"You need {_helper.RequiredApproveAccess} access to approve '{content.Name}'."));
                    return;
                }

                if (approval.Status != ApprovalStatus.Approved)
                    await _approvalEngine.ForceApproveAsync(approval.ID, userName, comment);

                result.Approved++;

                if (!publishContent)
                    return;

                if (!_helper.CanUserPublish(content))
                {
                    result.Issues.Add(new ApprovalIssue(approval.ID, $"'{content.Name}' was approved but not published: you do not have publish access."));
                    return;
                }

                // Reload: the instance loaded before the approval still carries the "awaiting approval" status,
                // which CMS only lets users with Administer access move out of.
                if (_contentRepository.TryGet(approval.ContentLink, out IContent? approvedContent) && approvedContent != null)
                    content = approvedContent;

                switch (PublishApproved(content, scheduledUtc))
                {
                    case PublishOutcome.Published:
                        result.Published++;
                        break;
                    case PublishOutcome.Scheduled:
                        result.Scheduled++;
                        break;
                    default:
                        result.Issues.Add(new ApprovalIssue(approval.ID, $"'{content.Name}' was approved but its type cannot be published from here."));
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.Error($"ATM - Error approving or publishing approvalId: {approval.ID} & contentId: {approval.ContentLink.ID}", ex);
                result.Issues.Add(new ApprovalIssue(approval.ID, "Unexpected error while approving or publishing. See the log for details."));
            }
        }

        private enum PublishOutcome
        {
            NotPublished,
            Published,
            Scheduled
        }

        /// <summary>
        /// Publishes the approved version, or schedules it when a future UTC date is given.
        /// Scheduling uses <see cref="SaveAction.Schedule"/> so the live version stays online until the start date.
        /// </summary>
        private PublishOutcome PublishApproved(IContent content, DateTime? scheduledUtc)
        {
            var clone = CreateWritableClone(content);
            if (clone == null)
                return PublishOutcome.NotPublished;

            if (scheduledUtc.HasValue && scheduledUtc.Value > DateTime.UtcNow && clone is IVersionable versionable)
            {
                versionable.StartPublish = scheduledUtc.Value;
                _contentRepository.Save(clone, SaveAction.Schedule, AccessLevel.Publish);
                return PublishOutcome.Scheduled;
            }

            _contentRepository.Save(clone, SaveAction.Publish, AccessLevel.Publish);
            return PublishOutcome.Published;
        }

        private static IContent? CreateWritableClone(IContent content)
        {
            switch (content)
            {
                case PageData page:
                    return page.CreateWritableClone();
                case BlockData block:
                    return block.CreateWritableClone() as IContent;
                case ImageData image:
                    return image.CreateWritableClone() as IContent;
                case MediaData media:
                    return media.CreateWritableClone() as IContent;
                default:
                    return null;
            }
        }

        // ------------------------------------------------------------------ querying

        private async Task<List<ContentTask>> GetContentTasks(AdvancedTaskIndexViewData model)
        {
            var selectedLanguage = model.LanguageBranchList.FirstOrDefault(x => x.Selected);
            if (selectedLanguage?.Language == null)
                return new List<ContentTask>();

            var query = BuildApprovalQuery(model.SelectedStatus, selectedLanguage.Language.LanguageID);

            var hasExtraFilters = !string.IsNullOrEmpty(model.SelectedContentType)
                                  || !string.IsNullOrEmpty(model.SelectedSiteId)
                                  || !string.IsNullOrEmpty(model.ContentFilterText);

            IEnumerable<Approval> approvals;

            if (hasExtraFilters)
            {
                var allList = await _approvalRepository.ListAsync(query, 0, MaxFetchCount);
                approvals = allList.PagedResult;
                model.ResultsTruncated = allList.TotalCount > MaxFetchCount;
                model.MaxScannedItems = MaxFetchCount;
            }
            else
            {
                var pagedList = await _approvalRepository.ListAsync(query, (model.PageNumber - 1) * model.PageSize, model.PageSize);
                approvals = pagedList.PagedResult;
                model.TotalItemsCount = Convert.ToInt32(pagedList.TotalCount);
            }

            var tasks = new List<ContentTask>();

            foreach (var task in approvals)
            {
                if (task is not ContentApproval approval) continue;

                _contentRepository.TryGet(approval.ContentLink, out IContent? content);
                if (content == null) continue;

                if (hasExtraFilters)
                {
                    if (!string.IsNullOrEmpty(model.SelectedContentType) && !MatchesContentType(content, model.SelectedContentType)) continue;
                    if (!string.IsNullOrEmpty(model.ContentFilterText) && !MatchesContentFilter(content, model.ContentFilterText)) continue;
                    if (!string.IsNullOrEmpty(model.SelectedSiteId) && !MatchesSite(content, model.SelectedSiteId)) continue;
                }

                var customTask = new ContentTask
                {
                    ApprovalId = task.ID,
                    DateTime = task.ActiveStepStarted,
                    StartedBy = task.StartedBy,
                    URL = approval.ContentLink.GetEditUrl(selectedLanguage.Language.LanguageID, _moduleResourceResolver),
                    CanUserPublish = _helper.CanUserPublish(content),
                    ContentReference = content.ContentLink,
                    ContentName = content.Name,
                    ContentType = GetTypeContent(content),
                };

                SetContentTypeAndIcon(customTask, content);
                SetDeadlineInfo(customTask, content, model);
                SetSiteInfo(customTask, content);

                tasks.Add(customTask);
            }

            if (hasExtraFilters)
            {
                model.TotalItemsCount = tasks.Count;
                tasks = tasks
                    .Skip((model.PageNumber - 1) * model.PageSize)
                    .Take(model.PageSize)
                    .ToList();
            }

            // Only the rows that are shown get their notifications flagged and marked as read.
            await _notificationHandler.ApplyUnreadState(tasks, true);
            await ApplyDisplayNames(tasks);

            return tasks;
        }

        private ApprovalQuery BuildApprovalQuery(string status, string languageId)
        {
            var approvalStatus = status == TaskFilters.StatusApproved
                ? ApprovalStatus.Approved
                : ApprovalStatus.InReview;

            var query = new ApprovalQuery
            {
                Status = approvalStatus,
                Language = new CultureInfo(languageId),
                Reference = new Uri("content:"),
            };

            if (!_helper.IsAdminUser())
                query.Username = _helper.CurrentUserName;

            return query;
        }

        private static bool MatchesContentType(IContent content, string contentType) =>
            contentType switch
            {
                "page" => content is PageData,
                "block" => content is BlockData,
                "asset" => content is ImageData || content is MediaData,
                _ => true
            };

        private static bool MatchesContentFilter(IContent content, string filter)
        {
            if (int.TryParse(filter, out var filterId))
                return content.ContentLink.ID == filterId;
            return content.Name.Contains(filter, StringComparison.OrdinalIgnoreCase);
        }

        private bool MatchesSite(IContent content, string siteName)
        {
            return string.Equals(ResolveApplication(content)?.Name, siteName, StringComparison.OrdinalIgnoreCase);
        }

        private Application? ResolveApplication(IContent content)
        {
            try
            {
                return _applicationResolver.GetByContent(content.ContentLink, false);
            }
            catch (Exception ex)
            {
                // non-critical: the site is only used for display and filtering
                _logger.Debug($"ATM - Could not resolve the site for content {content.ContentLink.ID}", ex);
                return null;
            }
        }
        private static void SetContentTypeAndIcon(ContentTask customTask, IContent content)
        {
            if (content is PageData)
            {
                customTask.Type = "Page";
                customTask.ContentIcon = "file-text";
            }
            else if (content is BlockData)
            {
                customTask.Type = "Block";
                customTask.ContentIcon = "file-text";

                if (!string.IsNullOrWhiteSpace(customTask.ContentType) && customTask.ContentType.Equals("Form container"))
                {
                    customTask.Type = "Form";
                    customTask.ContentIcon = "file";
                }
            }
            else if (content is ImageData)
            {
                customTask.Type = "Image";
                customTask.ContentIcon = "image";
            }
            else if (content is MediaData)
            {
                customTask.Type = "Media";
                customTask.ContentIcon = "youtube";

                if (!string.IsNullOrWhiteSpace(customTask.ContentType) && customTask.ContentType.Equals("Video"))
                {
                    customTask.Type = "Video";
                    customTask.ContentIcon = "film";
                }
            }
        }

        private void SetDeadlineInfo(ContentTask customTask, IContent content, AdvancedTaskIndexViewData model)
        {
            if (!model.AddContentApprovalDeadlineProperty) return;

            // Read the typed value instead of parsing ToString(), which depends on the server culture.
            if (content.Property[ContentApprovalDeadlinePropertyName]?.Value is not DateTime dateValue
                || dateValue == DateTime.MinValue
                || string.IsNullOrEmpty(customTask.Type))
                return;

            customTask.Deadline = dateValue;
            var days = DateTime.Now.CountDaysInRange(dateValue);

            if (days == 0)
                customTask.WarningColor = "red";
            else if (days > 0 && days < _configuration.WarningDays)
                customTask.WarningColor = "green";
        }

        private void SetSiteInfo(ContentTask customTask, IContent content)
        {
            var application = ResolveApplication(content);
            if (application == null) return;

            customTask.SiteName = GetApplicationDisplayName(application);
            customTask.SiteId = application.Name;
        }

        private List<ContentReference> GetContentDependencies(IContent content)
        {
            var seenIds = new HashSet<int>();
            var refs = new List<ContentReference>();

            foreach (var prop in content.Property)
            {
                try
                {
                    if (prop.Value is ContentArea area)
                    {
                        foreach (var item in area.Items)
                        {
                            if (!ContentReference.IsNullOrEmpty(item.ContentLink) && seenIds.Add(item.ContentLink.ID))
                                refs.Add(item.ContentLink);
                        }
                    }
                    else if (prop.Value is ContentReference cr && !ContentReference.IsNullOrEmpty(cr))
                    {
                        if (seenIds.Add(cr.ID))
                            refs.Add(cr);
                    }
                }
                catch (Exception ex)
                {
                    // skip properties that cannot be read
                    _logger.Debug($"ATM - Could not read property '{prop.Name}' on content {content.ContentLink.ID}", ex);
                }
            }

            var filteredRefs = new List<ContentReference>();
            foreach (var r in refs)
            {
                _contentRepository.TryGet(r, out IContent? depContent);
                if (depContent is BlockData || depContent is ImageData || depContent is MediaData)
                    filteredRefs.Add(r);
            }

            return filteredRefs;
        }

        private async Task<List<ContentTask>> GetChangeApprovalTasks(AdvancedTaskIndexViewData model)
        {
            var query = new ApprovalQuery
            {
                Status = ApprovalStatus.InReview,
                Reference = new Uri("changeapproval:")
            };

            if (!_helper.IsAdminUser())
                query.Username = _helper.CurrentUserName;

            var list = await _approvalRepository.ListAsync(query, (model.PageNumber - 1) * model.PageSize, model.PageSize);
            model.TotalItemsCount = Convert.ToInt32(list.TotalCount);

            var taskList = new List<ContentTask>();

            foreach (var task in list.PagedResult)
            {
                if (task is ContentApproval) continue;

                IContent? content = null;

                var customTask = new ContentTask
                {
                    ApprovalId = task.ID,
                    DateTime = task.ActiveStepStarted,
                    StartedBy = task.StartedBy,
                    URL = new ContentReference(task.ID).GetEditUrl(_moduleResourceResolver).Replace(".contentdata:", ".changeapproval:")
                };

                var taskDetails = await _changeTaskHelper.GetDataAsync(task.ID);
                if (taskDetails != null)
                {
                    customTask.Type = taskDetails.Type;
                    customTask.ContentName = taskDetails.Name;
                    customTask.Details = taskDetails.Details;
                }

                if (task.Reference != null && !string.IsNullOrEmpty(task.Reference.AbsolutePath))
                {
                    var pageId = task.Reference.AbsolutePath.Replace("/", "");
                    if (int.TryParse(pageId, out var contentId) && contentId != 0)
                        _contentRepository.TryGet(new ContentReference(contentId), out content);
                }

                if (content != null)
                {
                    customTask.ContentReference = content.ContentLink;
                    customTask.ContentType = GetTypeContent(content);
                }

                taskList.Add(customTask);
            }

            await _notificationHandler.ApplyUnreadState(taskList, false);
            await ApplyDisplayNames(taskList);

            return taskList;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>
        /// Shows a friendly name in the "Started by" column. Approvals store the CMS user name, which is the
        /// e-mail address (preferred_username) under Opti ID, so a display name reads much better.
        /// </summary>
        private async Task ApplyDisplayNames(IReadOnlyCollection<ContentTask> tasks)
        {
            if (tasks.Count == 0) return;

            var names = await _helper.GetDisplayNamesAsync(tasks.Select(t => t.StartedBy));
            foreach (var task in tasks)
            {
                if (!string.IsNullOrEmpty(task.StartedBy) && names.TryGetValue(task.StartedBy, out var displayName))
                    task.StartedByDisplayName = displayName;
            }
        }

        private List<SiteOption> GetSiteOptions(string selectedSiteId)
        {
            return _applicationRepository.List()
                .Where(a => a is IRoutableApplication)
                .OrderBy(GetApplicationDisplayName)
                .Select(a => new SiteOption
                {
                    SiteId = a.Name,
                    SiteName = GetApplicationDisplayName(a),
                    Selected = a.Name.Equals(selectedSiteId, StringComparison.OrdinalIgnoreCase)
                })
                .ToList();
        }

        private static string GetApplicationDisplayName(Application application) =>
            string.IsNullOrWhiteSpace(application.DisplayName) ? application.Name : application.DisplayName;

        private static ContentReference GetEntryPoint(Application application) =>
            application is IRoutableApplication routable ? routable.EntryPoint : ContentReference.EmptyReference;

        private bool HasChildPages(ContentReference parent) =>
            _contentRepository.GetChildren<PageData>(parent).Any();

        private string GetTypeContent(IContent content)
        {
            var contentName = "";

            var contentType = _contentTypeRepository.Load(content.GetType().BaseType);

            if (contentType != null)
            {
                contentName = contentType.DisplayName;
            }
            else
            {
                contentType = _contentTypeRepository.Load(content.GetType());

                if (contentType != null)
                {
                    if (!string.IsNullOrEmpty(contentType.DisplayName))
                        contentName = contentType.DisplayName;
                    else if (!string.IsNullOrEmpty(contentType.Name))
                        contentName = contentType.Name;
                }
            }

            if (string.IsNullOrWhiteSpace(contentName))
            {
                var memberInfo = content.GetType().BaseType;
                if (memberInfo != null)
                {
                    contentName = _localizationService.GetString("/contenttypes/" + memberInfo.Name.ToLower() + "/name", FallbackBehaviors.FallbackCulture);
                }
            }

            if (!string.IsNullOrWhiteSpace(contentName) && contentName.Contains("[Missing text"))
                contentName = "";

            return contentName;
        }

        private List<LanguageBranchOption> LanguageBranches(string? language)
        {
            var toReturn = new List<LanguageBranchOption>();
            var enabledLanguages = _languageBranchRepository.ListEnabled();
            var firstEnabled = _languageBranchRepository.LoadFirstEnabledBranch();

            foreach (var languageBranch in enabledLanguages)
            {
                var languageBranchOption = new LanguageBranchOption
                {
                    Language = languageBranch,
                    Selected = false
                };

                if (!string.IsNullOrEmpty(language))
                {
                    languageBranchOption.Selected = languageBranch.LanguageID.Equals(language, StringComparison.OrdinalIgnoreCase);
                }
                else if (!ContentReference.IsNullOrEmpty(ContentReference.StartPage))
                {
                    _contentRepository.TryGet<IContent>(ContentReference.StartPage, languageBranch.Culture, out var startPage);

                    if (startPage != null && startPage.IsMasterLanguageBranch())
                    {
                        languageBranchOption.Selected = true;
                    }
                    else if (firstEnabled?.LanguageID == languageBranch.LanguageID)
                    {
                        languageBranchOption.Selected = true;
                    }
                }
                else if (firstEnabled?.LanguageID == languageBranch.LanguageID)
                {
                    languageBranchOption.Selected = true;
                }

                toReturn.Add(languageBranchOption);
            }

            return toReturn;
        }
    }
}