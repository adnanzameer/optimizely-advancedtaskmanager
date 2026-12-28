using System.Security.Claims;
using AdvancedTaskManager.Infrastructure;
using AdvancedTaskManager.Infrastructure.Configuration;
using EPiServer.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AdvancedTaskManager.Tests;

/// <summary>
/// Runs the add-on's authorization policy through the real ASP.NET Core authorization service,
/// with principals shaped the way each identity provider produces them.
/// </summary>
public class AuthorizationPolicyTests
{
    // Opti ID: name claim "preferred_username", role claim "role", authentication type "oid".
    private static ClaimsPrincipal OptiIdUser(params string[] roles) =>
        User("oid", "preferred_username", "role", "jane@example.com", roles);

    // ASP.NET Identity: standard claim types.
    private static ClaimsPrincipal AspNetIdentityUser(params string[] roles) =>
        User("Identity.Application", ClaimTypes.Name, ClaimTypes.Role, "jane", roles);

    private static ClaimsPrincipal User(string authType, string nameType, string roleType, string name, string[] roles)
    {
        var claims = new List<Claim> { new(nameType, name) };
        claims.AddRange(roles.Select(r => new Claim(roleType, r)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, authType, nameType, roleType));
    }

    private static async Task<bool> IsAuthorized(ClaimsPrincipal user, Action<IServiceCollection>? configure = null, Action<AuthorizationPolicyBuilder>? customPolicy = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        configure?.Invoke(services);
        services.AddAdvancedTaskManager(_ => { }, customPolicy);

        using var provider = services.BuildServiceProvider();
        var result = await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, Constants.PolicyName);
        return result.Succeeded;
    }

    [Fact]
    public async Task Opti_id_content_editor_is_allowed()
    {
        // CMS maps "Content Editors" to the virtual role CmsEditors and adds it as a role claim.
        Assert.True(await IsAuthorized(OptiIdUser("Content Editors", "CmsEditors")));
    }

    [Fact]
    public async Task Opti_id_content_admin_is_allowed()
    {
        Assert.True(await IsAuthorized(OptiIdUser("Content Admins", "CmsAdmins")));
    }

    [Fact]
    public async Task Opti_id_user_without_a_cms_role_is_denied()
    {
        Assert.False(await IsAuthorized(OptiIdUser("Everyone", "Authenticated")));
    }

    [Theory]
    [InlineData("WebEditors")]
    [InlineData("WebAdmins")]
    [InlineData("CmsEditors")]
    [InlineData("Administrators")]
    public async Task Asp_net_identity_editor_groups_are_allowed(string role)
    {
        Assert.True(await IsAuthorized(AspNetIdentityUser(role)));
    }

    [Fact]
    public async Task Site_specific_cms_edit_roles_are_honoured()
    {
        Action<IServiceCollection> configure = s => s.Configure<CmsPolicyOptions>(o => o.EditRoles = new List<string> { "Authors" });

        Assert.True(await IsAuthorized(AspNetIdentityUser("Authors"), configure));
        Assert.False(await IsAuthorized(AspNetIdentityUser("Authors")));
    }

    [Fact]
    public async Task A_custom_policy_replaces_the_default()
    {
        Action<AuthorizationPolicyBuilder> onlyReviewers = p => p.RequireRole("Reviewers");

        Assert.True(await IsAuthorized(OptiIdUser("Reviewers"), customPolicy: onlyReviewers));
        Assert.False(await IsAuthorized(OptiIdUser("Content Editors", "CmsEditors"), customPolicy: onlyReviewers));
    }

    [Fact]
    public async Task Anonymous_user_is_denied()
    {
        Assert.False(await IsAuthorized(new ClaimsPrincipal(new ClaimsIdentity())));
    }
}