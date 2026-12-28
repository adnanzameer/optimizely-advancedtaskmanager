using EPiServer.Security;

namespace Alloy.Business.Security;

/// <summary>
/// Used only when the sandbox runs with Opti ID next to ASP.NET Identity (mixed mode).
/// Returns users and roles from both providers, so Opti ID users and roles can be picked when setting access rights
/// and approval reviewers, and CMS can validate an Opti ID reviewer's role membership.
/// Taken from "Use Opti ID with a separate site-visitor authentication scheme" in the CMS 13 documentation.
/// </summary>
public class CombinedSecurityEntityProvider : SecurityEntityProvider
{
    private readonly SecurityEntityProvider _inner;
    private readonly SynchronizingRolesSecurityEntityProvider _synchronizing;

    public CombinedSecurityEntityProvider(SecurityEntityProvider inner, SynchronizingRolesSecurityEntityProvider synchronizing)
    {
        _inner = inner;
        _synchronizing = synchronizing;
    }

    public override async Task<IEnumerable<string>> GetRolesForUserAsync(string userName)
    {
        if (_inner is SynchronizingRolesSecurityEntityProvider)
            return await _synchronizing.GetRolesForUserAsync(userName);

        var results = await Task.WhenAll(
            _synchronizing.GetRolesForUserAsync(userName),
            _inner.GetRolesForUserAsync(userName));

        return results.SelectMany(x => x);
    }

    public override async Task<(IEnumerable<string> users, int totalCount)> FindUsersInRoleAsync(string roleName, string usernameToMatch, int startIndex, int maxRows)
    {
        if (_inner is SynchronizingRolesSecurityEntityProvider)
            return await _synchronizing.FindUsersInRoleAsync(roleName, usernameToMatch, startIndex, maxRows);

        var results = await Task.WhenAll(
            _synchronizing.FindUsersInRoleAsync(roleName, usernameToMatch, startIndex, maxRows),
            _inner.FindUsersInRoleAsync(roleName, usernameToMatch, startIndex, maxRows));

        return (results.SelectMany(x => x.users), results.Sum(x => x.totalCount));
    }

    public override async Task<IEnumerable<SecurityEntity>> SearchAsync(string partOfValue, string claimType)
    {
        return (await SearchAsync(partOfValue, claimType, 0, int.MaxValue)).entities;
    }

    public override async Task<(IEnumerable<SecurityEntity> entities, int totalCount)> SearchAsync(string partOfValue, string claimType, int startIndex, int maxRows)
    {
        if (_inner is SynchronizingRolesSecurityEntityProvider)
            return await _synchronizing.SearchAsync(partOfValue, claimType, startIndex, maxRows);

        var results = await Task.WhenAll(
            _synchronizing.SearchAsync(partOfValue, claimType, startIndex, maxRows),
            _inner.SearchAsync(partOfValue, claimType, startIndex, maxRows));

        return (results.SelectMany(x => x.entities), results.Sum(x => x.totalCount));
    }
}