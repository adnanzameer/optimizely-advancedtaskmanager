using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using AdvancedTaskManager.Features.AdvancedTask;
using EPiServer.Data;
using EPiServer.Notification;
using EPiServer.Notification.Internal;
using AdvancedTaskManager.Infrastructure.Helpers;
using EPiServer.Security;

namespace AdvancedTaskManager.Infrastructure.Cms
{
    public interface INotificationHandler
    {
        /// <summary>
        /// Flags a single task as having unread notifications and marks those notifications as read.
        /// Prefer <see cref="ApplyUnreadState"/> when handling a list.
        /// </summary>
        Task<ContentTask> GetNotifications(string id, ContentTask customTask, bool isContentQuery);

        /// <summary>
        /// Flags every task that has unread notifications for the current user and marks exactly those
        /// notifications as read. Uses one query for the whole list.
        /// </summary>
        Task ApplyUnreadState(IReadOnlyCollection<ContentTask> tasks, bool isContentQuery);
    }

    public class NotificationHandler : INotificationHandler
    {
        private const string ContentApprovalChannel = "epi-approval";
        private const string ChangeApprovalChannel = "epi-changeapproval";

        private readonly IUserNotificationRepository _userNotificationRepository;
        private readonly IAsyncDatabaseExecutor _databaseExecutor;
        private readonly IUIHelper _uiHelper;

        public NotificationHandler(IUserNotificationRepository userNotificationRepository, IAsyncDatabaseExecutor databaseExecutor, IUIHelper uiHelper)
        {
            _userNotificationRepository = userNotificationRepository;
            _databaseExecutor = databaseExecutor;
            _uiHelper = uiHelper;
        }

        public async Task<ContentTask> GetNotifications(string id, ContentTask customTask, bool isContentQuery)
        {
            if (!int.TryParse(id, out var key))
            {
                customTask.NotificationUnread = false;
                return customTask;
            }

            await ApplyAsync(new[] { (customTask, key) }, isContentQuery);
            return customTask;
        }

        public Task ApplyUnreadState(IReadOnlyCollection<ContentTask> tasks, bool isContentQuery)
        {
            var keyed = tasks.Select(t => (t, isContentQuery ? t.ContentReference?.ID ?? 0 : t.ApprovalId));
            return ApplyAsync(keyed.ToList(), isContentQuery);
        }

        private async Task ApplyAsync(IReadOnlyCollection<(ContentTask Task, int Key)> items, bool isContentQuery)
        {
            var userName = _uiHelper.CurrentUserName;

            foreach (var item in items)
                item.Task.NotificationUnread = false;

            if (string.IsNullOrEmpty(userName) || items.Count == 0)
                return;

            var unread = await GetUnreadNotificationsAsync(userName, isContentQuery);
            if (unread.Count == 0)
                return;

            var keys = items.Select(i => i.Key).ToHashSet();
            var toMarkAsRead = new HashSet<int>();
            var matchedKeys = new HashSet<int>();

            foreach (var (notificationId, content) in unread)
            {
                var key = isContentQuery
                    ? NotificationContentMatcher.GetContentId(content)
                    : NotificationContentMatcher.GetApprovalId(content);

                if (key.HasValue && keys.Contains(key.Value))
                {
                    matchedKeys.Add(key.Value);
                    toMarkAsRead.Add(notificationId);
                }
            }

            foreach (var item in items)
                item.Task.NotificationUnread = matchedKeys.Contains(item.Key);

            var recipient = new NotificationUser(userName);
            foreach (var notificationId in toMarkAsRead)
                await _userNotificationRepository.MarkUserNotificationAsReadAsync(recipient, notificationId);
        }

        private async Task<List<(int Id, string Content)>> GetUnreadNotificationsAsync(string userName, bool isContentQuery)
        {
            // All values that vary are passed as parameters. The remaining SQL text is constant.
            var sql = "SELECT pkID, Content FROM [tblNotificationMessage] " +
                      "WHERE Recipient = @Recipient AND Channel = @Channel AND [Read] IS NULL ";

            if (isContentQuery)
                sql += "AND Content LIKE '%status\":7%' ";

            sql += "ORDER BY Saved DESC";

            return await _databaseExecutor.ExecuteAsync(async () =>
            {
                var entries = new List<(int, string)>();

                var command = _databaseExecutor.CreateCommand();
                command.CommandText = sql;
                command.CommandType = CommandType.Text;

                var recipient = command.CreateParameter();
                recipient.ParameterName = "@Recipient";
                recipient.DbType = DbType.String;
                recipient.Value = userName;
                command.Parameters.Add(recipient);

                var channel = command.CreateParameter();
                channel.ParameterName = "@Channel";
                channel.DbType = DbType.String;
                channel.Value = isContentQuery ? ContentApprovalChannel : ChangeApprovalChannel;
                command.Parameters.Add(channel);

                await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
                while (await reader.ReadAsync().ConfigureAwait(false))
                {
                    entries.Add((Convert.ToInt32(reader["pkID"]), Convert.ToString(reader["Content"]) ?? string.Empty));
                }

                return entries;
            }).ConfigureAwait(false);
        }
    }
}