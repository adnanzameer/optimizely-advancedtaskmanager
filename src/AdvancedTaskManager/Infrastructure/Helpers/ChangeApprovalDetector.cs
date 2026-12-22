using System;
using System.Linq;

namespace AdvancedTaskManager.Infrastructure.Helpers
{
    /// <summary>
    /// Detects whether the EPiServer.ChangeApproval package is present. A positive result is cached
    /// for the lifetime of the process, so the loaded assemblies are not scanned on every request.
    /// </summary>
    public static class ChangeApprovalDetector
    {
        private static volatile bool _installed;

        public static bool IsInstalled
        {
            get
            {
                if (_installed)
                    return true;

                _installed = AppDomain.CurrentDomain.GetAssemblies()
                    .Any(a => a.GetName().Name?.StartsWith("EPiServer.ChangeApproval", StringComparison.Ordinal) == true);

                return _installed;
            }
        }
    }
}