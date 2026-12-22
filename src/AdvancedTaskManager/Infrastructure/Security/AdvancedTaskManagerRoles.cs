using System;
using System.Collections.Generic;
using System.Linq;
using EPiServer.Authorization;

namespace AdvancedTaskManager.Infrastructure.Security
{
    /// <summary>
    /// Works out which roles may use the add-on and which roles count as administrators.
    /// </summary>
    /// <remarks>
    /// The roles come from <see cref="CmsPolicyOptions"/>, the same lists CMS uses for its own edit and admin UI.
    /// That makes the add-on independent of the identity provider:
    /// <list type="bullet">
    /// <item>With ASP.NET Identity (or another provider) the virtual roles <c>CmsEditors</c> and <c>CmsAdmins</c>
    /// are mapped from local groups such as <c>WebEditors</c> and <c>WebAdmins</c>.</item>
    /// <item>With Opti ID the roles <c>Content Editors</c> and <c>Content Admins</c> are mapped to the same virtual roles.</item>
    /// </list>
    /// CMS adds the mapped virtual roles as role claims on the signed-in user, so a plain role check works in both setups.
    /// The legacy group names are kept so existing sites that relied on them keep working.
    /// </remarks>
    public static class AdvancedTaskManagerRoles
    {
        private static readonly string[] DefaultEditRoles = { Roles.CmsEditors, Roles.CmsAdmins };
        private static readonly string[] DefaultAdminRoles = { Roles.CmsAdmins };

        private static readonly string[] LegacyEditRoles = { Roles.WebEditors, Roles.WebAdmins, Roles.Administrators };
        private static readonly string[] LegacyAdminRoles = { Roles.WebAdmins, Roles.Administrators };

        /// <summary>Roles allowed to open the add-on: CMS edit roles, CMS admin roles and the legacy groups.</summary>
        public static IReadOnlyList<string> GetEditorRoles(CmsPolicyOptions? options)
        {
            return Combine(
                OrDefault(options?.EditRoles, DefaultEditRoles),
                OrDefault(options?.AdminRoles, DefaultAdminRoles),
                LegacyEditRoles);
        }

        /// <summary>Roles treated as administrators: CMS admin roles and the legacy admin groups.</summary>
        public static IReadOnlyList<string> GetAdminRoles(CmsPolicyOptions? options)
        {
            return Combine(OrDefault(options?.AdminRoles, DefaultAdminRoles), LegacyAdminRoles);
        }

        private static IEnumerable<string> OrDefault(IEnumerable<string>? configured, IEnumerable<string> fallback)
        {
            var roles = configured?.Where(r => !string.IsNullOrWhiteSpace(r)).ToList();
            return roles is { Count: > 0 } ? roles : fallback;
        }

        private static IReadOnlyList<string> Combine(params IEnumerable<string>[] sources)
        {
            return sources
                .SelectMany(s => s)
                .Select(r => r.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}