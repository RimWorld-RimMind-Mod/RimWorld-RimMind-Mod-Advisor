using RimMind.Advisor.Advisor;
using RimMind.Application.Common.Interfaces.Extension;

namespace RimMind.Advisor
{
    internal sealed class AdvisorActionSkipCheck : ISkipCheck
    {
        public string Id => "advisor.action";
        public string OwnerModId => AdvisorRequestIds.OwnerModId;
        public SkipCheckKind Kind => SkipCheckKind.Action;
        public bool ShouldSkip(in SkipCheckArgs args) => !RimMindAdvisorMod.CurrentSettings.enableAdvisor;
    }
}
