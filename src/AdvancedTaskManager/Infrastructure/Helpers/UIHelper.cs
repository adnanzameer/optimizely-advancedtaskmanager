using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AdvancedTaskManager.Infrastructure.Configuration;
using AdvancedTaskManager.Infrastructure.Security;
using EPiServer.Authorization;
using EPiServer.Core;
using EPiServer.Logging;
using EPiServer.Notification;
using EPiServer.Security;
using Microsoft.Extensions.Options;

namespace AdvancedTaskManager.Infrastructure.Helpers
{
    public interface IUIHelper
    {
        Task<string?> GetDisplayNameForUserAsync(string? senderUsername);

        /// <summary>
        /// Looks up display names for several users in one call. Users that cannot be found map to their user name.
        /// The current user maps to "You".
        /// </summary>
        Task<IReadOnlyDictionary<string, string>> GetDisplayNamesAsync(IEnumerable<string?> userNames);

        bool CanUserPublish<T>(T content) where T : IContent;
        bool HasAccess(IContent content, AccessLevel level);
        bool CanUserApprove(IContent content);
        /// <summary>The access level a non-administrator needs to force approve content, or null when no check is configured.</summary>
        AccessLevel? RequiredApproveAccess { get; }
        bool IsAdminUser();

        /// <summary>The user name CMS uses for the signed-in user (the Opti ID <c>preferred_username</c> claim under Opti ID, which CMS uses as the identity name).</summary>
        string? CurrentUserName { get; }
    }

    public class UIHelper : IUIHelper
    {
        private const string CurrentUserDisplayName = "You";
        private static readonly ILogger Logger = LogManager.GetLogger(typeof(UIHelper));

        private readonly QueryableNotificationUserService _queryableNotificationUserService;
        private readonly IReadOnlyList<string> _adminRoles;
        private readonly AccessLevel? _requiredApproveAccess;

        public UIHelper(QueryableNotificationUserService queryableNotificationUserService, IOptions<CmsPolicyOptions> cmsPolicyOptions, IOptions<AdvancedTaskManagerOptions> options)
        {
            _queryableNotificationUserService = queryableNotificationUserService;
            _adminRoles = AdvancedTaskManagerRoles.GetAdminRoles(cmsPolicyOptions.Value);
            _requiredApproveAccess = options.Value.ApproveAccess.ToAccessLevel();
        }

        public string? CurrentUserName => PrincipalAccessor.Current?.Identity?.Name;

        public async Task<string?> GetDisplayNameForUserAsync(string? senderUsername)
        {
            if (string.IsNullOrEmpty(senderUsername))
                return null;

            var result = await _queryableNotificationUserService.GetAsync(senderUsername);
            if (result == null)
                return null;

            return ToDisplayName(result.UserName, result.DisplayName);
        }

        public async Task<IReadOnlyDictionary<string, string>> GetDisplayNamesAsync(IEnumerable<string?> userNames)
        {
            var names = userNames
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var map = names.ToDictionary(n => n, n => IsCurrentUser(n) ? CurrentUserDisplayName : n, StringComparer.OrdinalIgnoreCase);
            if (names.Count == 0)
                return map;

            try
            {
                // One lookup for the whole page. Under Opti ID this reads the synchronized users table,
                // with ASP.NET Identity it reads the identity store.
                var users = await _queryableNotificationUserService.GetAsync(names);
                foreach (var user in users ?? Enumerable.Empty<INotificationUser>())
                {
                    if (user?.UserName != null && map.ContainsKey(user.UserName))
                        map[user.UserName] = ToDisplayName(user.UserName, user.DisplayName);
                }
            }
            catch (Exception ex)
            {
                // Display names are cosmetic: fall back to the user names when the lookup fails.
                Logger.Warning("ATM - Could not look up display names, showing user names instead.", ex);
            }

            return map;
        }

        public bool CanUserPublish<T>(T content) where T : IContent
        {
            return HasAccess(content, AccessLevel.Publish);
        }

        public bool HasAccess(IContent content, AccessLevel level)
        {
            if (content is ISecurable securedContent)
            {
                var descriptor = securedContent.GetSecurityDescriptor();

                return descriptor.HasAccess(PrincipalAccessor.Current, level);
            }

            return false;
        }

        /// <summary>
        /// Force approving a whole approval sequence requires the configured access level on the content (none by default,
        /// Administer matches the built-in approval UI). Administrators are always allowed.
        /// </summary>
        public AccessLevel? RequiredApproveAccess => _requiredApproveAccess;

        public bool CanUserApprove(IContent content)
        {
            return IsAdminUser() || _requiredApproveAccess is not { } required || HasAccess(content, required);
        }

        /// <summary>
        /// True for members of the CMS admin roles (<c>CmsAdmins</c>, which Opti ID maps from <c>Content Admins</c>)
        /// or the legacy <c>WebAdmins</c> / <c>Administrators</c> groups.
        /// </summary>
        public bool IsAdminUser()
        {
            var principal = PrincipalAccessor.Current;
            return principal != null && _adminRoles.Any(principal.IsInRole);
        }

        private string ToDisplayName(string userName, string? displayName)
        {
            if (IsCurrentUser(userName))
                return CurrentUserDisplayName;

            return !string.IsNullOrWhiteSpace(displayName) ? displayName : userName;
        }

        private bool IsCurrentUser(string userName)
        {
            var current = CurrentUserName;
            return !string.IsNullOrEmpty(current) && userName.Equals(current, StringComparison.OrdinalIgnoreCase);
        }
    }
}