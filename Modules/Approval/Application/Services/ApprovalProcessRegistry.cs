using Modules.Approval.Contracts;

namespace Modules.Approval.Application.Services
{
    /// <summary>
    /// The registered processes and their adapters (one pair per owning module, added in DI). With none registered nothing
    /// can be configured to run: a mode is refused for an unknown process type.
    /// </summary>
    public sealed class ApprovalProcessRegistry
    {
        private readonly IReadOnlyDictionary<string, IApprovalProcess> _processes;
        private readonly IReadOnlyDictionary<string, IApprovalBusinessAdapter> _adapters;

        public ApprovalProcessRegistry(IEnumerable<IApprovalProcess> processes, IEnumerable<IApprovalBusinessAdapter> adapters)
        {
            _processes = processes.GroupBy(p => p.ProcessType, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            _adapters = adapters.GroupBy(a => a.ProcessType, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        }

        public IReadOnlyList<IApprovalProcess> Processes => _processes.Values.OrderBy(p => p.ProcessType, StringComparer.Ordinal).ToList();

        public IApprovalProcess? Find(string processType) => _processes.TryGetValue(processType, out var process) ? process : null;

        public IApprovalBusinessAdapter? FindAdapter(string processType) => _adapters.TryGetValue(processType, out var adapter) ? adapter : null;

        /// <summary>A process can run only when both its metadata and its adapter are registered.</summary>
        public bool IsRunnable(string processType) => _processes.ContainsKey(processType) && _adapters.ContainsKey(processType);
    }
}
