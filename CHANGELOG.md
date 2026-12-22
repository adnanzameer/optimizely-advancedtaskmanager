# Changelog

All notable changes to this project will be documented in this file.

## [4.2.0]

### Security

- Force approving can be restricted with the new `ApproveAccess` option (see *Added*). The default keeps the earlier behaviour, where any user with access to the module can approve any approval by id, so set it to `Administer` if your approval process matters. Only content approval tasks can be approved through the endpoint.
- Fixed stored XSS: content names were assigned through `innerHTML` in the publish-warning panel, and page/language/expiration values in the Change Approval view were rendered unencoded.
- The notification lookup uses parameterised SQL (usernames with an apostrophe no longer break it) and matches content ids exactly. Before, a `LIKE` pattern with `_` also matched other content ids and marked their notifications as read.
- POST endpoints validate an antiforgery token (sent by the page as a request header).
- JSON deserialization of change approval settings no longer honours embedded type names.
- Bootstrap, jQuery and Feather icons are served from the module instead of a CDN, so the page works under a strict Content Security Policy and offline.
- The page tree only lists pages the user can read.

### Fixed

- Scheduled publishing used `SaveAction.Publish` with a future `StartPublish`, which could take live content offline until the start time. It now uses `SaveAction.Schedule`, and the chosen time is sent and handled as UTC.
- `DateTimeFormat` and `DateTimeFormatUserFriendly` options were silently ignored because the validator rejected every format.
- The pager showed up to `2 x PageSize + 1` page links; it now shows a window of 2 pages on each side of the current page.
- Content names containing `&`, `<` or quotes were shown double-encoded.
- An empty `status` query value showed a bogus active-filter badge.
- A warning is shown when filters are applied and more than 2000 tasks exist, and "select all" tells you when it was capped.
- Approving now reports which items were approved, published, scheduled or skipped instead of always answering "Ok".
- The approval deadline is read as a typed date instead of being parsed from text in the server culture.
- Startup no longer saves every content type on every start, and one failing content type no longer stops the site from starting.
- Notifications are looked up with one query per page instead of one per row, and only the rows that are shown are marked as read.

### Changed

- **Breaking default:** `DeleteChangeApprovalTasks` now defaults to `false`. Opening the Change Approval page no longer aborts tasks (a GET request must not change data). Cleanup is an explicit administrator-only `POST` (see the README).
- The site filter now uses the CMS 13 application name instead of a site GUID, and uses `IApplicationRepository` / `IApplicationResolver` instead of the obsolete site definition APIs. Bookmarked `siteId` values from 4.1.0 need updating.
- Nullable reference types are enforced for the feature code; the ported change approval files opt out explicitly.
- The add-on keeps referencing the base CMS 13 packages (13.0.0), so it stays compatible with every CMS 13 release. The vulnerability warnings for ImageSharp, System.Security.Cryptography.Pkcs and MailKit come from those EPiServer packages; sites fix them by updating their own EPiServer packages.
- `IUIHelper.GetDisplayNameForUser` and the approval command mapper are now async (no more blocking on async calls). The `GetEditUrl` extensions take an `IModuleResourceResolver` instead of using the service locator, and the unneeded lock around the dynamic data store reads is gone.
- Removed the unused `X.PagedList` dependency and the deprecated `iconUrl`.
- The sandbox database (`sandbox/Alloy/App_Data/Alloy.mdf`) is part of the repository again, so the sandbox runs right after cloning.
- `IUIHelper` gained `HasAccess`, `CanUserApprove`, `RequiredApproveAccess`, `GetDisplayNamesAsync` and `CurrentUserName`, and lost the unused `GetUserRoles`. `INotificationHandler` gained `ApplyUnreadState`.
- `AddAdvancedTaskManager(setup, configurePolicy)` accepts `null` for `configurePolicy` to use the default role-based policy. The README section *Enabling Optimizely Opti ID Authentication* is replaced by *Authentication: with or without Opti ID*: `AddAuthenticationSchemes(OptimizelyIdentityDefaults.SchemeName)` is no longer needed.

### Added

- New option `ApproveAccess`: the access a non-administrator needs on content to force approve it. `None` (default) keeps the earlier behaviour, with no check. `Administer` matches the built-in approval UI and is recommended; `Publish` and `Edit` are also available. Items the user may not approve are skipped and reported per item.
- **Opti ID support out of the box.** Access is based on the CMS edit and admin roles (`CmsPolicyOptions.EditRoles` / `AdminRoles`) instead of a fixed list of group names, so Opti ID's `Content Editors` and `Content Admins` work without a custom policy, and ASP.NET Identity sites keep working as before (`WebEditors`, `WebAdmins` and `Administrators` are still accepted). Verified against the protected modules path change Opti ID makes (`/Optimizely/` to `/ui/`).
- The *Started by* column shows display names, looked up in one call per page. Under Opti ID user names are e-mail addresses; the user name is still shown on hover.
- An expired sign-in now shows "Your sign-in has expired. Reload the page to sign in again." for page actions, both for Opti ID (redirect to the Opti ID sign-in) and for cookie authentication (401).
- The sandbox can run with Opti ID (mixed mode, credentials in user secrets) or with ASP.NET Identity.
- Administrators see a button on the Content Approval page to abort leftover change approval tasks when EPiServer.ChangeApproval is not installed and `DeleteChangeApprovalTasks` is enabled.
- Unit test project (`tests/AdvancedTaskManager.Tests`), including authorization policy tests for Opti ID and ASP.NET Identity principals.

## [4.1.0]

### Added

- **Advanced filtering** — filter the content approval task list by status (In Review / Ready to Publish), content type (Page / Block / Asset/Media), site (multi-site support), and by content ID or name.
- **Active filter badges** — when filters are applied, badge pills appear below the filter bar showing each active filter with a one-click clear action.
- **Select all across pages** — after selecting all items on the current page a banner appears offering to select all items matching the current filters across all pages, not just the visible page.
- **Scheduled publishing** — when "Publish selected content after approval" is enabled, editors can optionally schedule a future date and time for the publish to take effect.
- **Approve blocks & media on a page** — an *Approve Page Dependencies* button in the filter bar opens a modal with a lazy-loading page hierarchy tree rooted at each configured site. Editors navigate the tree (or enter a content ID directly) to select a page, choose one or more languages, and approve all pending block and media dependencies in one action. An optional *Publish approved content after approval* checkbox publishes the items immediately after approval.
- **Site column** — when multiple sites are configured the task table gains a Site column showing which site each content item belongs to.

## [4.0.0]

### Changed

- Upgraded target framework from .NET 6 to .NET 10
- Upgraded all Optimizely/EPiServer packages from CMS 12 to CMS 13 (13.0.0)
- Upgraded `X.PagedList` from 8.1.0 to 10.5.9
- Added explicit `Newtonsoft.Json` 13.0.3 package reference (no longer a transitive dependency in CMS 13)
- Replaced removed `ModuleResourceResolver.Instance` (internal API) with `IModuleResourceResolver` resolved via `ServiceLocator`
- Replaced removed `IPropertyDefinitionRepository.Save/Delete` (obsoleted as errors in CMS 13) with writable content type clone pattern via `IContentTypeRepository.Save`
- Refactored `AdvancedTaskInitialization` to use `ServiceLocator.Current.GetInstance<T>()` inside `Initialize()` (CMS 13 instantiates `IInitializableModule` before the DI container is built)
- Removed `[ServiceConfiguration]` attribute from `ChangeApprovalDynamicDataStoreFactory`; registered explicitly via `services.AddSingleton<>()`
- Replaced `@Html.CreatePlatformNavigationMenu()` / `@Html.ApplyPlatformNavigation()` with `<platform-navigation />` tag helper in shell layout
- Fixed shell layout content area width by applying `epi-pn-navigation--fixed-adjust` CSS class (CMS 13 sets `body { display: flex }`)
- Updated MSBuild targets path from `build\net6.0\` to `build\net10.0\`

### Known Limitations

- **Change Approval tab is unavailable in CMS 13.** The `EPiServer.ChangeApproval` package declares a hard dependency on `EPiServer.CMS.UI < 13.0.0` and no CMS 13-compatible version has been published. The tab will be restored automatically once Optimizely ships a compatible release.

## [3.0.0]

### Changed

- Migrated package to .NET 5.0

## [2.3.0]

### Changed

* Implemented .NET Framework 4.7.1 update, incorporating code improvements and resolving bugs.

## [2.2.0]

### Changed

* New tab and better UI for Change Approval tasks.

## [2.0.0]

### Changed

* Change Approval tasks will show along with the Content Approval tasks.
* Support for all content type tasks in CMS. Now editors can view, approve and publish, Episerver Forms, ImageData & MediaData. 
* Bug fixes for pagination and performance improvements.