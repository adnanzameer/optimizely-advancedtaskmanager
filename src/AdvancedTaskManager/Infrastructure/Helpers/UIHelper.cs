using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EPiServer.Authorization;
using EPiServer.Core;
using EPiServer.Notification;
using EPiServer.Security;

namespace AdvancedTaskManager.Infrastructure.Helpers
{
    public interface IUIHelper
    {
        string? GetDisplayNameForUser(string? senderUsername);
        bool CanUserPublish<T>(T content) where T : IContent;
        bool HasAccess(IContent content, AccessLevel level);
        bool CanUserApprove(IContent content);
        Task<List<string>> GetUserRoles();
        bool IsAdminUser();
    }

    public class UIHelper : IUIHelper
    {
        private readonly QueryableNotificationUserService _queryableNotificationUserService;
        private readonly SecurityEntityProvider _securityEntityProvider;
        public UIHelper(QueryableNotificationUserService queryableNotificationUserService, SecurityEntityProvider securityEntityProvider)
        {
            _queryableNotificationUserService = queryableNotificationUserService;
            _securityEntityProvider = securityEntityProvider;
        }

        public string? GetDisplayNameForUser(string? senderUsername)
        {
            if (string.IsNullOrEmpty(senderUsername))
                return null;
            var result = _queryableNotificationUserService.GetAsync(senderUsername).ConfigureAwait(false).GetAwaiter().GetResult();

            if (result == null)
                return null;

            if (PrincipalAccessor.Current.Identity != null)
            {
                var name = PrincipalAccessor.Current.Identity.Name;
                if (result.UserName.Equals(name, StringComparison.OrdinalIgnoreCase))
                    return "You";
            }

            return !string.IsNullOrEmpty(result.DisplayName) ? result.DisplayName : result.UserName;
        }

        public async Task<List<string>> GetUserRoles()
        {
            if (PrincipalAccessor.Current.Identity != null)
            {
                var name = PrincipalAccessor.Current.Identity.Name;
                var roles = await _securityEntityProvider.GetRolesForUserAsync(name);
                return roles.ToList();
            }

            return new List<string>();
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
        /// Force approving a whole approval sequence requires Administer access on the content
        /// (same rule as the built-in approval UI). Administrators are always allowed.
        /// </summary>
        public bool CanUserApprove(IContent content)
        {
            return IsAdminUser() || HasAccess(content, AccessLevel.Administer);
        }

        public bool IsAdminUser() => PrincipalAccessor.Current.IsInRole(Roles.Administrators) || PrincipalAccessor.Current.IsInRole(Roles.WebAdmins) || PrincipalAccessor.Current.IsInRole(Roles.CmsAdmins);
    }
}