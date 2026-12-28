using System;
using System.Linq;
using AdvancedTaskManager.Infrastructure.Configuration;
using EPiServer.Core;
using EPiServer.DataAbstraction;
using EPiServer.Framework;
using EPiServer.Framework.Initialization;
using EPiServer.Logging;
using EPiServer.ServiceLocation;
using Microsoft.Extensions.Options;

namespace AdvancedTaskManager.Infrastructure.Initialization
{
    [InitializableModule]
    [ModuleDependency(typeof(EPiServer.Web.InitializationModule))]
    public class AdvancedTaskInitialization : IInitializableModule
    {
        private const string ContentApprovalDeadlinePropertyName = "ATM_ContentApprovalDeadline";
        private const string PropertyHelpText = "Content approval deadline property for Advanced Task Manager";
        private const string PropertyEditCaption = "Content approval deadline";
        private const int PropertyFieldOrder = 100;

        private static readonly ILogger Logger = LogManager.GetLogger(typeof(AdvancedTaskInitialization));

        public void Initialize(InitializationEngine context)
        {
            var configuration = ServiceLocator.Current.GetInstance<IOptions<AdvancedTaskManagerOptions>>().Value;
            var contentTypeRepository = ServiceLocator.Current.GetInstance<IContentTypeRepository>();
            var tabDefinitionRepository = ServiceLocator.Current.GetInstance<ITabDefinitionRepository>();
            var propertyDefinitionTypeRepository = ServiceLocator.Current.GetInstance<IPropertyDefinitionTypeRepository>();

            foreach (var contentType in contentTypeRepository.List().Where(x => x.IsAvailable))
            {
                try
                {
                    if (configuration.DeleteContentApprovalDeadlineProperty)
                        DeletePropertyDefinition(contentTypeRepository, contentType);
                    else
                        CreateUpdatePropertyDefinition(
                            contentTypeRepository,
                            tabDefinitionRepository,
                            propertyDefinitionTypeRepository,
                            contentType,
                            configuration.AddContentApprovalDeadlineProperty);
                }
                catch (Exception ex)
                {
                    // One misbehaving content type must not stop the site from starting.
                    Logger.Error($"ATM - Could not update the content approval deadline property for content type '{contentType.Name}'", ex);
                }
            }
        }

        private static PropertyDefinition? FindDefinition(ContentType contentType)
        {
            return contentType.PropertyDefinitions
                .FirstOrDefault(x => x.Name.Equals(ContentApprovalDeadlinePropertyName, StringComparison.OrdinalIgnoreCase));
        }

        private static void CreateUpdatePropertyDefinition(
            IContentTypeRepository contentTypeRepository,
            ITabDefinitionRepository tabDefinitionRepository,
            IPropertyDefinitionTypeRepository propertyDefinitionTypeRepository,
            ContentType contentType,
            bool addProperty)
        {
            var existing = FindDefinition(contentType);

            if (existing == null)
            {
                if (!addProperty) return;

                var writable = contentType.CreateWritableClone() as ContentType;
                if (writable == null) return;

                writable.PropertyDefinitions.Add(new PropertyDefinition
                {
                    ContentTypeID = writable.ID,
                    DisplayEditUI = true,
                    DefaultValueType = DefaultValueType.None,
                    Name = ContentApprovalDeadlinePropertyName,
                    EditCaption = PropertyEditCaption,
                    HelpText = PropertyHelpText,
                    FieldOrder = PropertyFieldOrder,
                    Type = propertyDefinitionTypeRepository.Load(typeof(PropertyDate)),
                    Tab = tabDefinitionRepository.Load(SystemTabNames.Settings)
                });

                contentTypeRepository.Save(writable);
                return;
            }

            // Only touch (and save) the content type when something actually differs.
            var upToDate = existing.DisplayEditUI == addProperty
                           && existing.EditCaption == PropertyEditCaption
                           && existing.HelpText == PropertyHelpText
                           && existing.FieldOrder == PropertyFieldOrder
                           && string.Equals(existing.Tab?.Name, SystemTabNames.Settings, StringComparison.OrdinalIgnoreCase);

            if (upToDate) return;

            var writableContentType = contentType.CreateWritableClone() as ContentType;
            var definition = writableContentType == null ? null : FindDefinition(writableContentType);
            if (writableContentType == null || definition == null) return;

            definition.DisplayEditUI = addProperty;
            definition.EditCaption = PropertyEditCaption;
            definition.HelpText = PropertyHelpText;
            definition.FieldOrder = PropertyFieldOrder;
            definition.Tab = tabDefinitionRepository.Load(SystemTabNames.Settings);

            contentTypeRepository.Save(writableContentType);
        }

        private static void DeletePropertyDefinition(IContentTypeRepository contentTypeRepository, ContentType contentType)
        {
            if (FindDefinition(contentType) == null) return;

            var writable = contentType.CreateWritableClone() as ContentType;
            var definition = writable == null ? null : FindDefinition(writable);
            if (writable == null || definition == null) return;

            writable.PropertyDefinitions.Remove(definition);
            contentTypeRepository.Save(writable);
        }

        public void Uninitialize(InitializationEngine context)
        {
            // Nothing to clean up.
        }
    }
}