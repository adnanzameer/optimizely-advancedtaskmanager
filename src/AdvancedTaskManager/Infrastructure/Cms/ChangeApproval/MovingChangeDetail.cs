// Ported change approval code: 'not found' is expressed as null throughout.
// Nullable reference types are intentionally not enforced in this file.
#nullable disable
using System;
using System.Collections.Generic;
using System.Net;
using AdvancedTaskManager.Features.AdvancedTask;
using EPiServer;
using EPiServer.Core;
using EPiServer.Logging;
using Newtonsoft.Json;

namespace AdvancedTaskManager.Infrastructure.Cms.ChangeApproval
{
    public interface IMovingChangeDetail
    {
        IEnumerable<IContentChangeDetails> GetMovingChangeDetails(ChangeTaskViewModel byCommandId);
    }

    public class MovingChangeDetail : IMovingChangeDetail
    {
        private readonly ILogger _logger;

        private readonly IContentLoader _contentLoader;

        public MovingChangeDetail(IContentLoader contentLoader)
        {
            _contentLoader = contentLoader;
            _logger = LogManager.GetLogger(typeof(MovingChangeDetail));
        }


        #region moving

        public IEnumerable<IContentChangeDetails> GetMovingChangeDetails(ChangeTaskViewModel byCommandId)
        {

            if (byCommandId == null)
                return null;
            var contentChangeDetailsList = new List<IContentChangeDetails>();
            try
            {
                var movingPayLoad1 = JsonConvert.DeserializeObject<MovingPayLoad>(byCommandId.CurrentSettingsJson);
                var movingPayLoad2 = JsonConvert.DeserializeObject<MovingPayLoad>(byCommandId.NewSettingsJson);

                var content1 = GetContentPathString(movingPayLoad1.Destination);
                var content2 = GetContentPathString(movingPayLoad2.Destination);
                contentChangeDetailsList.Add(new ContentChangeDetails()
                {
                    Name = "Path",
                    OldValue = content1,
                    NewValue = content2
                });
            }
            catch (Exception ex)
            {
                _logger.Error(ex.Message, ex);
            }
            return contentChangeDetailsList;
        }

        private string GetContentPathString(ContentReference contentReference)
        {
            // Retrieve the content
            var content = _contentLoader.Get<IContent>(contentReference);

            // Get the content path including all its parents
            var contentPath = GetContentPath(content);

            return contentPath;
        }

        private string GetContentPath(IContent content)
        {
            // Content names are editor controlled and the result is rendered as HTML, so every name is encoded.
            var parentReference = content.ParentLink;

            var path = WebUtility.HtmlEncode(content.Name);

            while (!ContentReference.IsNullOrEmpty(parentReference) && parentReference.ID != ContentReference.RootPage.ID)
            {
                var parentContent = _contentLoader.Get<IContent>(parentReference);

                path = $"{WebUtility.HtmlEncode(parentContent.Name)} &gt; {path}";

                // Move up to the parent
                parentReference = parentContent.ParentLink;
            }

            return path + " &gt;";
        }

        #endregion
    }
}
