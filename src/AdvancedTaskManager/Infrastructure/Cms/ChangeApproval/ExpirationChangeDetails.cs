// Ported change approval code: 'not found' is expressed as null throughout.
// Nullable reference types are intentionally not enforced in this file.
#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using AdvancedTaskManager.Features.AdvancedTask;
using EPiServer.Logging;
using Newtonsoft.Json;

namespace AdvancedTaskManager.Infrastructure.Cms.ChangeApproval
{
    public interface IExpirationChangeDetails
    {
        IEnumerable<IContentChangeDetails> GetExpirationCommandChangeDetails(ChangeTaskViewModel model);
    }

    public class ExpirationChangeDetails : IExpirationChangeDetails
    {
        private readonly ILogger _logger;

        public ExpirationChangeDetails()
        {
            _logger = LogManager.GetLogger(typeof(ExpirationChangeDetails));
        }

        public IEnumerable<IContentChangeDetails> GetExpirationCommandChangeDetails(ChangeTaskViewModel model)
        {
            var interceptPropertyList = new List<string>() { "PageStopPublish", "PageArchiveLink" };
            var contentChangeDetailsList = new List<IContentChangeDetails>();

            try
            {
                var dictionary1 = JsonConvert.DeserializeObject<IDictionary<string, object>>(model.CurrentSettingsJson);
                var dictionary2 = JsonConvert.DeserializeObject<IDictionary<string, object>>(model.NewSettingsJson);
                foreach (var interceptProperty in interceptPropertyList)
                {
                    if (dictionary1.ContainsKey(interceptProperty))
                    {
                        var oldValue = dictionary1[interceptProperty];
                        dictionary2.TryGetValue(interceptProperty, out var newValue);

                        var item = new ContentChangeDetails
                        {
                            Name = GetExpirationDateSettingCommand(interceptProperty.ToLowerInvariant()),
                            OldValue = FormatValue(oldValue),
                            NewValue = FormatValue(newValue)
                        };

                        contentChangeDetailsList.Add(item);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex.Message, ex);
            }
            return contentChangeDetailsList;
        }

        private static string FormatValue(object value)
        {
            return value switch
            {
                null => string.Empty,
                DateTime dateTime => dateTime.ToString("MMM dd, yyyy, h:mm:ss tt", CultureInfo.InvariantCulture),
                _ => WebUtility.HtmlEncode(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty)
            };
        }

        static string GetExpirationDateSettingCommand(string interceptProperty)
        {
            switch (interceptProperty.ToLowerInvariant())
            {
                case "pagearchivelink":
                    return "Archive to";
                case "pagestoppublish":
                    return "Expiration date";
                default:
                    return "[Location is no longer available]";
            }
        }
    }
}
