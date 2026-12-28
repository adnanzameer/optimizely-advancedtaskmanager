# Advanced Task Manager for Optimizely

## Description
[![Platform](https://img.shields.io/badge/Platform-.NET%2010-blue.svg?style=flat)](https://docs.microsoft.com/en-us/dotnet/)
[![Platform](https://img.shields.io/badge/Optimizely-%2013-blue.svg?style=flat)](http://world.optimizely.com/cms/)

The **Advanced Task Manager for Optimizely** provides CMS editors with enhanced oversight of administration tasks related to Awaiting Review in Content Approval processes. Change Approval support is available on CMS 12 only (see [CMS 12 Support](#cms-12-support)).

## Features

- **Advanced filtering:** Filter tasks by status, content type, site, and by content ID or name.
- **Select all across pages:** Select every item matching the current filters, not just those visible on the current page.
- **Approve entire approval sequence:** Approve the entire approval sequence in bulk or against individual tasks.
- **Publish content after approval:** Publish selected content immediately after approval, with rights-aware handling when only some items can be published.
- **Scheduled publishing:** Optionally schedule a future date and time for approved content to go live instead of publishing immediately.
- **Approve blocks & media on a page:** Open a modal from the filter bar, navigate the page hierarchy tree to pick a page, and approve all pending blocks and media it references in one action — with an optional publish step.
- **Task ordering:** Sort the task list by name, content type, type, submission date, started-by user, or deadline.
- **Deadline field:** Optional date/time property on pages and blocks that highlights time-sensitive tasks in the list with warning and danger states.
- **User notifications:** Tasks with unread notifications are highlighted automatically and marked as read on open.


## Installation 

To install the Advanced Task Manager, begin by adding the NuGet package using [Optimizely NuGet](https://nuget.optimizely.com/):

```
dotnet add package AdvancedTaskManager
```

## Configuration

Add the AdvancedTaskManager handler in the `Startup.cs` within the `ConfigureServices` method. Here's an example with all available configurations:

```C#
public void ConfigureServices(IServiceCollection services)
{
    
    services.AddAdvancedTaskManager(o =>
    {
        o.DeleteChangeApprovalTasks = true; //Default false. Enables the admin-only cleanup of orphaned change approval tasks (see below)
        o.PageSize = 10; //Default 30
        o.AddContentApprovalDeadlineProperty = true; //Default false
        o.DeleteContentApprovalDeadlineProperty = true; //Default false
        o.WarningDays = 4; //Default 4;
        o.ApproveAccess = ApproveAccessRequirement.Administer; //Default None (as in earlier versions: no check). Access a non-administrator needs to force approve: None, Administer (recommended), Publish or Edit (see Who Can Approve)
        o.DateTimeFormat = "yyyy-MM-dd HH:mm"; //Default "yyyy-MM-dd HH:mm";
        o.DateTimeFormatUserFriendly = "MMM dd, yyyy, h:mm:ss tt"; //Default "MMM dd, yyyy, h:mm:ss tt";
    });

    OR

    services.AddAdvancedTaskManager();
    
...
}
```

In addition, the configuration can be read from the `appsettings.json`:

```Json
"AdvancedTaskManager": {
    "PageSize": 10,
    "WarningDays": 4,
    "DeleteChangeApprovalTasks": false,
    "ApproveAccess": "Administer",
    "AddContentApprovalDeadlineProperty": true,
    "DeleteContentApprovalDeadlineProperty": true,
    "DateTimeFormat": "yyyy-MM-dd HH:mm",
    "DateTimeFormatUserFriendly": "MMM dd, yyyy, h:mm:ss tt"
}
```

The settings specified in the `appsettings.json` file will take precedence over any configurations defined in the Startup.


### Integrating Advanced Task Manager into the CMS

This solution incorporates an implementation of the `IMenuProvider`, guaranteeing the inclusion of the Advanced Task Manager administration pages in the CMS Admin menu titled `Adv. Task Manager.` No additional action is required, as Optimizely CMS will automatically scan and activate all instances of the `IMenuProvider`.

### Authentication: with or without Opti ID

The add-on works with [Opti ID](https://docs.optimizely.com/opti-id/docs/configure-opti-id-for-cms-13), with ASP.NET Identity, and with mixed setups (Opti ID for editors, ASP.NET Identity for site visitors). No add-on specific configuration is needed in any of them.

**Who can open the add-on**

Access follows the roles CMS itself uses for the edit and admin UI, `EditRoles` and `AdminRoles` in `CmsPolicyOptions` (by default the virtual roles `CmsEditors` and `CmsAdmins`). The legacy groups `WebEditors`, `WebAdmins` and `Administrators` are also accepted.

| Setup | Editors (can open the add-on) | Administrators (admin-only features) |
|---|---|---|
| Opti ID | `Content Editors`, `Content Admins` (mapped by Opti ID to `CmsEditors` / `CmsAdmins`) | `Content Admins` |
| ASP.NET Identity | Groups mapped to `CmsEditors` / `CmsAdmins`, plus `WebEditors`, `WebAdmins`, `Administrators` | Groups mapped to `CmsAdmins`, plus `WebAdmins`, `Administrators` |

If you changed `EditRoles` or `AdminRoles` (for example in `appsettings.json` under `EPiServer:Cms`), the add-on uses your values. Administrators can approve any task and see the cleanup of orphaned change approval tasks. By default there is no extra check for non-administrators; set `ApproveAccess` to `Administer` to require **Administer** access to the content to force approve it (see [Who Can Approve](#who-can-approve)).

**Where it lives**

The add-on is a protected module, so open it from the **Adv. Task Manager** menu instead of bookmarking a fixed URL. Its address follows the protected modules root path, which Opti ID changes:

- Without Opti ID: `/Optimizely/AdvancedTaskManager/...`
- With Opti ID: `/ui/AdvancedTaskManager/...`

Opti ID automatically authenticates every request under the protected modules path, so you do not need `OptimizelyIdentityOptions.AdditionalPaths` or `AddAuthenticationSchemes(...)` for the add-on. If an older setup added `policy.AddAuthenticationSchemes(OptimizelyIdentityDefaults.SchemeName)`, you can remove it; it does no harm.

**Things to check with Opti ID**

- **Synchronize users and roles.** Use the **User Synchronization** tool in Settings. CMS needs the synchronized users and roles for approval reviewers and access rights, and the add-on uses them to show display names instead of e-mail addresses in the *Started by* column.
- **Mixed mode (ASP.NET Identity for visitors, Opti ID for editors).** Follow [Use Opti ID with a separate site-visitor authentication scheme](https://docs.optimizely.com/cms-13/docs/use-opti-id-with-separate-visitor-authentication). Register `AddCmsAspNetIdentity<TUser>()` before `AddOptimizelyIdentity()`, remove your own `CmsEditors` / `CmsAdmins` mappings, and combine the `SecurityEntityProvider`s so CMS can resolve Opti ID reviewers' roles. The [sandbox](#sandbox-app) shows a working example.
- **Expired sign-in.** If the sign-in expires while the page is open, actions show *"Your sign-in has expired. Reload the page to sign in again."* instead of failing silently. This works for both Opti ID and cookie authentication.

**Custom access policy**

To limit the add-on to specific roles, pass your own policy. It replaces the default:

```C#
services.AddAdvancedTaskManager(o => { },
    policy =>
    {
        // For example: administrators only (Content Admins in Opti ID)
        policy.RequireRole(Roles.CmsAdmins);
    });
```
 ## Overview
Presently, the User notifications and Tasks (Awaiting Review) are disjointed, offering only fundamental information and limited control to the editors.

![Tasks pane](assets/docsimages/1-task-pane.png)

![Dashboard](assets/docsimages/2-dashboard.png)

![User Notification](assets/docsimages/3-notifications.png)

This project has two goals:

* **Empower editors:** Build a more versatile Approval Sequence tool for Content and Change Awaiting Review tasks, offering editors deeper insights.

* **Streamline approver workflow:** Combine user notifications with tasks within a single interface, allowing approvers to efficiently handle tasks individually or in bulk.

By default, Change Approval is integrated into the Approval Sequence in Optimizely CMS. Therefore, Advanced Task Manager seamlessly incorporates content approval tasks. If the [Change Approval](https://nuget.optimizely.com/package/?id=EPiServer.ChangeApproval) NuGet package is installed, the tool will automatically display two tabs in the left-side menu:

* Content Approval
* Change Approval (CMS 12 only — see [Requirements](#requirements))

![Advanced Task Manager - Content Approval](assets/docsimages/content-approval.png)

![Advanced Task Manager - Change Approval](assets/docsimages/change-approval.png)

The tool furnishes the Editor with the following information regarding the task:


### Content Approval

* Name
* Content type
* Type
* Submitted (UTC)
* Started by

The list of current features are as follows:
* [Advanced filtering](#advanced-filtering)
* [Select all across pages](#select-all-across-pages)
* [Approve entire approval sequence](#approve-entire-approval-sequence-content-approval-only)
* [Publish content after approval](#publish-content-after-approval)
* [Scheduled publishing](#scheduled-publishing)
* [Approve blocks & media on a page](#approve-blocks--media-on-a-page)
* [Deadline field for content approval](#deadline-field-for-content-approval-sequence-optional)
* [User Notifications Linked to the Task](#user-notifications-linked-to-the-task)
* [Task ordering](#task-ordering)

Some features are disabled by default, but you can decide which ones are enabled by configuring options in `startup.cs` or `appsettings.json`.

### Advanced Filtering

The filter bar above the task list lets editors narrow down content approval tasks using any combination of:

- **Language** — filter by a specific language branch (existing behaviour).
- **Status** — show tasks that are *In Review* (default) or *Ready to Publish* (approved but not yet published).
- **Type** — show only *Pages*, *Blocks*, or *Assets / Media*.
- **Site** — in multi-site solutions, filter tasks to a specific site. The site dropdown is hidden on single-site installations.
- **Content search** — enter a content ID (integer) or part of the content name to find a specific item.

When one or more filters are active, badge pills appear below the filter bar. Each badge links directly to clearing that individual filter, and a **Clear all** link removes every filter at once. Navigating to a different page or language always resets pagination to page 1.

![Advanced Filtering](assets/docsimages/filtering.png)

### Select All Across Pages

Checking the header checkbox selects all items visible on the current page. When there are more results than the configured page size, a banner appears:

> All 30 items on this page are selected. **Select all N items matching current filters.**

![Select all pages](assets/docsimages/select-all-pages.png)

Clicking that link calls the server and loads every matching approval ID into the selection, across all pages. The approval action then covers the complete set. To start over, a **Clear selection** link is shown in the same banner.

![All pages selected](assets/docsimages/all-pages-selected.png)

### Approve Entire Approval Sequence (Content Approval Only)
The tool prompts the editor to approve the entire Content Approval Sequence for single or multiple contents. A comment in the comment field is mandatory.
 
![Approve entire approval sequence](assets/docsimages/content-approval-approve.png)

![Approve entire model](assets/docsimages/content-approval-model.png)
### Who Can Approve

Approving here is a **force approve** of the whole approval sequence, which skips the normal review steps. Who may do it is controlled by the `ApproveAccess` option:

| `ApproveAccess` | Who can approve |
|---|---|
| `None` (default) | Anyone who can open the add-on, as in earlier versions. No check per content item. |
| `Administer` (recommended) | Administrators, and users with **Administer** access to the content. This is the same rule as the built-in approval UI. |
| `Publish` | Administrators, and users with **Publish** access to the content. |
| `Edit` | Administrators, and users with **Edit** access to the content. |

Administrators (`CmsAdmins`, `WebAdmins`, `Administrators`) can always approve. With `None` there is no restriction, so any editor who can open the add-on can approve any task, also ones they cannot see. If your approval process matters, set `ApproveAccess` to `Administer`.

Items you cannot approve are skipped and listed in a message after the action (for example "You need Administer access to approve 'Alloy Plan'"), together with any item that was approved but could not be published.

```Json
"AdvancedTaskManager": {
    "ApproveAccess": "Administer"
}
```

### Publish Content After Approval

If the editor possesses publishing rights for content approval, the option to `Publish selected content after approval` will be enabled, allowing the editor to publish the content post-approval.

If the editor holds publishing rights for only some of the content after approving all, only the content the editor can publish will be processed. Warning messages will be displayed for content that the editor cannot publish.

![Publish content after approval](assets/docsimages/content-approval-no-rights-publish.png)

![Publish content after approval](assets/docsimages/content-approval-approve-publish.png)

![Publish content after approval](assets/docsimages/content-approval-publish-model.png)

### Scheduled Publishing

When the **Publish selected content after approval** option is checked, an additional **Schedule publishing for a specific date and time** checkbox becomes available. Enabling it reveals a date/time picker. The selected datetime is sent alongside the approval request; The date is sent as a UTC instant, the version is saved with `SaveAction.Schedule` and `StartPublish` set to that time, so the currently published version stays online and the new version goes live automatically at that moment.

![Schedule](assets/docsimages/schedule.png)

### Approve Blocks & Media on a Page

An **Approve Page Dependencies** button sits in the filter bar above the task list. Clicking it opens a modal that lets editors approve all pending blocks and media files referenced by a specific page in a single action.

**How to use:**

1. Click the **Approve Page Dependencies** button in the filter bar.
2. Navigate the **page hierarchy tree** to find and select the target page. The tree lazy-loads child pages as you expand nodes.
3. Select one or more **languages** to process.
4. Optionally edit the approval comment.
5. Optionally check **Publish approved content after approval** to publish the blocks and media immediately after approving them (only shown when the current user has publish rights).
6. Click **Approve Dependencies**. A spinner is shown while the request is in progress.

![Approve Blocks & Media on a Page](assets/docsimages/approve-block-media-page.png)

The system inspects all `ContentArea` and `ContentReference` property values on the selected page, identifies any blocks and media currently awaiting approval for the chosen languages, and approves (and optionally publishes) them all. The number of items approved is shown inline. If any items were approved the page refreshes automatically after 1.5 seconds.

### Deadline Field for Content Approval Sequence (Optional)

![Deadline field for the approval sequence](assets/docsimages/change-approval-deadline.png)

The deadline property is a date/time attribute enabling editors to assign priority to content (Page or Block). This prioritization ensures that Approvers are informed about the urgency before approval.

By default, the functionality of the deadline property is deactivated and can be activated (if needed) by incorporating the following option in `startup.cs` or in `appsettings.json`.

```C#
services.AddAdvancedTaskManager(o =>
{
    o.AddContentApprovalDeadlineProperty = true;
});
```

```Json
"AdvancedTaskManager": {
    "AddContentApprovalDeadlineProperty":  true
}
```

By enabling the `Content approval deadline` The property `Content approval deadline` will be added in all PageTyes and BlockTypes under `Settings` Tab.

![Enable approval sequence deadline](assets/docsimages/deadline-property.png)

The deadline property within the tool operates in three states:

* **Warning**

The `Warning `state, highlighted in green, alerts approvers to tasks requiring prompt attention for approval. By default, the Warning state spans a duration of 4 days. This implies that if the content deadline is within 4 days, the `deadline row`` will be highlighted in green.

To customize the duration of the `Warning` state, you can adjust the settings by Configuring option in the `startup.cs` or in `appsettings.json`.

```C#
services.AddAdvancedTaskManager(o =>
{
    o.WarningDays = 8;
});
```

```Json
"AdvancedTaskManager": {
    "WarningDays":  8
}
```

* **Danger**

The `Danger` state, highlighted in red, indicates that the deadline date/time has already passed.

* **Normal**

The `Normal` state is not associated with any specific color, signifying that there is still ample time for Approvers to prioritize the task.

If you set the `AddContentApprovalDeadlineProperty` option in the `startup.cs` or `appsettings.json` to false, it will hide the property and tab from the CMS editor UI.
 
If you wish to remove the property from the CMS, include the following option in the `startup.cs` or `appsettings.json:

```C#
services.AddAdvancedTaskManager(o =>
{
    o.DeleteContentApprovalDeadlineProperty = true;
});
```

```Json
"AdvancedTaskManager": {
    "DeleteContentApprovalDeadlineProperty":  true
}
```

Please note that the **AddContentApprovalDeadlineProperty** will only trigger if **DeleteContentApprovalDeadlineProperty** element is set to **false**.

### User Notifications Linked to the Task
 
![User notification with task](assets/docsimages/notification.png)
 
The tool facilitates the reading of user notifications linked to the task, enhancing the usefulness of the notification icon, rather than accumulating notifications.

Upon the editors opening or refreshing the tool, tasks with unread notifications are highlighted, and the notifications are subsequently marked as read automatically. This ensures that in the editor notification section, the notifications will be acknowledged as read.

### Task ordering

The tool gives editors an option to sort through all the tasks with status Awaiting Review by the following columns:
* Order tasks by name
* Order tasks by content type
* Order tasks by type
* Order tasks by time/date
* Order tasks by a user who submitted the request
* Order task by the deadline

![Sort](assets/docsimages/sort.png)

### Cleaning up orphaned change approval tasks

If the `EPiServer.ChangeApproval` package is removed, its in-review tasks stay behind. Opening the Change Approval page never changes anything. To abort those tasks, set `DeleteChangeApprovalTasks` to `true` and, as an administrator, use the **Abort leftover change approval tasks** button on the Content Approval page. It is shown only when the package is missing. The button sends an antiforgery-protected `POST` to `<module url>/AdvancedTask/CleanupChangeApprovalTasks`, where `<module url>` is `/Optimizely/AdvancedTaskManager` without Opti ID and `/ui/AdvancedTaskManager` with it. The call is refused while the package is installed.

## Information for Change Approval Tasks *(CMS 12 only)*

> **Note:** The `EPiServer.ChangeApproval` package is not compatible with CMS 13. The Change Approval tab is unavailable until Optimizely publishes a CMS 13-compatible version. For full Change Approval support use the [CMS 12 branch](https://github.com/adnanzameer/optimizely-advancedtaskmanager/tree/CMS12).

The table row for change approval task information functions as an accordion. Clicking on the row will reveal (or hide) the details of the change approval task.

There are four types of Change approval tasks:

### Security Setting Change

![Securty setting change](assets/docsimages/security-change-approval.png)

### Moving Content Change
 
 ![Moving content change](assets/docsimages/moving-change-approval.png)

### Language Setting Change
 
 ![Language setting change](assets/docsimages/language-change-approval.png)

### Expiration Date Setting Change
 
 ![Expiration date setting change](assets/docsimages/expire-change-approval.png)

# Sandbox App
The sandbox application serves as a testing polygon for evaluating new features and addressing bug fixes in the package.

The sandbox runs on a LocalDB database (`sandbox/Alloy/App_Data/Alloy.mdf`) that is part of the repository, so it works right after cloning. Changes you make while testing (approving, publishing) change this file; reset it with `git checkout -- sandbox/Alloy/App_Data`.

## Running with or without Opti ID

By default the sandbox signs editors in with ASP.NET Identity, using the accounts below.

To try it with Opti ID, add the credentials for your CMS instance from the Opti ID Admin Center to [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), so they are never committed:

```
cd sandbox/Alloy
dotnet user-secrets set "EPiServer:Cms:OptimizelyIdentity:InstanceId" "<instance id>"
dotnet user-secrets set "EPiServer:Cms:OptimizelyIdentity:ClientId" "<client id>"
dotnet user-secrets set "EPiServer:Cms:OptimizelyIdentity:ClientSecret" "<client secret>"
```

When `ClientId` has a value, the sandbox starts in mixed mode. Editors sign in with Opti ID (the CMS UI moves to `/ui/cms`), site visitors keep ASP.NET Identity, and the local `CmsEditors` / `CmsAdmins` mappings are switched off. Your Opti ID user needs the `Content Editors` or `Content Admins` role for the instance. Run **User Synchronization** in Settings once after signing in. To go back, run `dotnet user-secrets clear`.

## ASP.NET Identity accounts

**ADMIN**

Username: sysadmin

Password: Sandbox#123

**EDITOR**

Username: editor

Password: Sandbox#123

**AUTHOR**

Username: author

Password: Sandbox#123

## Contributing

If you can help please do so by contributing to the package! Reach out package maintainer for additional details if needed.

## Feature requests

If you have new ideas or feature requests that can make this tool even more useful for you or the community, please feel free to open a new issue at the following link.

https://github.com/adnanzameer/optimizely-advancedtaskmanager/issues


## CMS 12 Support

For Optimizely CMS 12 / .NET 6, use version 3.x of this package https://github.com/adnanzameer/optimizely-advancedtaskmanager/tree/CMS12.

## Optimizely (Episerver) CMS 11 Support

Visit the repository: [AdvancedTaskManager on GitHub](https://github.com/adnanzameer/AdvancedTaskManager)

## Changelog

[Changelog](CHANGELOG.md)
