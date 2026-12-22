using AdvancedTaskManager.Infrastructure.Security;
using EPiServer.Authorization;
using Xunit;

namespace AdvancedTaskManager.Tests;

public class AdvancedTaskManagerRolesTests
{
    [Fact]
    public void Defaults_cover_the_cms_virtual_roles_and_the_legacy_groups()
    {
        // CmsEditors / CmsAdmins are what Opti ID maps "Content Editors" / "Content Admins" to,
        // and what ASP.NET Identity sites map WebEditors / WebAdmins to.
        var editors = AdvancedTaskManagerRoles.GetEditorRoles(null);

        Assert.Contains("CmsEditors", editors);
        Assert.Contains("CmsAdmins", editors);
        Assert.Contains("WebEditors", editors);
        Assert.Contains("WebAdmins", editors);
        Assert.Contains("Administrators", editors);
    }

    [Fact]
    public void Admin_roles_do_not_include_editor_roles()
    {
        var admins = AdvancedTaskManagerRoles.GetAdminRoles(new CmsPolicyOptions());

        Assert.Contains("CmsAdmins", admins);
        Assert.Contains("WebAdmins", admins);
        Assert.Contains("Administrators", admins);
        Assert.DoesNotContain("CmsEditors", admins);
        Assert.DoesNotContain("WebEditors", admins);
    }

    [Fact]
    public void Custom_cms_roles_are_honoured()
    {
        var options = new CmsPolicyOptions
        {
            EditRoles = new List<string> { "Authors", "CmsEditors" },
            AdminRoles = new List<string> { "SiteOwners" }
        };

        var editors = AdvancedTaskManagerRoles.GetEditorRoles(options);
        var admins = AdvancedTaskManagerRoles.GetAdminRoles(options);

        Assert.Contains("Authors", editors);
        Assert.Contains("SiteOwners", editors);
        Assert.Contains("SiteOwners", admins);
        Assert.DoesNotContain("Authors", admins);
    }

    [Fact]
    public void Empty_or_blank_configuration_falls_back_to_the_defaults()
    {
        var options = new CmsPolicyOptions
        {
            EditRoles = new List<string>(),
            AdminRoles = new List<string> { " ", "" }
        };

        Assert.Contains("CmsEditors", AdvancedTaskManagerRoles.GetEditorRoles(options));
        Assert.Contains("CmsAdmins", AdvancedTaskManagerRoles.GetAdminRoles(options));
    }

    [Fact]
    public void Roles_are_distinct_ignoring_case()
    {
        var options = new CmsPolicyOptions
        {
            EditRoles = new List<string> { "cmseditors", "CmsEditors", "WEBADMINS" },
            AdminRoles = new List<string> { "CmsAdmins" }
        };

        var editors = AdvancedTaskManagerRoles.GetEditorRoles(options);

        Assert.Equal(editors.Count, editors.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }
}