// Ported change approval code: 'not found' is expressed as null throughout.
// Nullable reference types are intentionally not enforced in this file.
#nullable disable
using System;
using System.Linq;
using System.Linq.Expressions;

namespace AdvancedTaskManager.Infrastructure.Cms.ChangeApproval
{
    /// <summary>
    /// Reads and writes change approval command metadata. The dynamic data store is thread safe,
    /// so no additional locking is needed.
    /// </summary>
    public class DefaultCommandMetaDataRepository : ICommandMetaDataRepository
    {
        private const string StoreName = "EPiServer.ChangeApproval.Core.Internal.CommandMetaData";
        private readonly ChangeApprovalDynamicDataStoreFactory _changeApprovalDynamicDataStoreFactory;

        public DefaultCommandMetaDataRepository(
          ChangeApprovalDynamicDataStoreFactory changeApprovalDynamicDataStoreFactory)
        {
            _changeApprovalDynamicDataStoreFactory = changeApprovalDynamicDataStoreFactory;
        }

        public CommandMetaData GetByApprovalId(int approvalId)
        {
            var store = _changeApprovalDynamicDataStoreFactory.GetStore(StoreName);
            if (store == null)
                return null;

            return store.Items<CommandMetaData>().SingleOrDefault((Expression<Func<CommandMetaData, bool>>)(command => command.ApprovalId == approvalId));
        }

        public CommandMetaData GetByCommandId(Guid commandId)
        {
            var store = _changeApprovalDynamicDataStoreFactory.GetStore(StoreName);
            if (store == null)
                return null;

            return store.Items<CommandMetaData>().SingleOrDefault((Expression<Func<CommandMetaData, bool>>)(command => command.CommandId == commandId));
        }

        public Guid Save(CommandMetaData commandMetaData)
        {
            var store = _changeApprovalDynamicDataStoreFactory.GetStore(StoreName);
            if (store == null)
                return Guid.Empty;

            var identity = store.Save(commandMetaData);
            return identity == null ? Guid.Empty : identity.ExternalId;
        }
    }
}
