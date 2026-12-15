using RimMind.Advisor.Advisor;
using RimMind.Advisor.Comps;
using RimMind.Advisor.Settings;
using RimMind.Application.Common.Interfaces.Extension;
using RimMind.Presentation;
using RimMind.Presentation.Api;
using RimMind.Presentation.Settings;
using Verse;

namespace RimMind.Advisor
{
    public class RimMindAdvisorMod : RimMindSubmodBase<RimMindAdvisorSettings>
    {
        public RimMindAdvisorMod(ModContentPack content) : base(content)
        {
            RimMindAPI.GameEvents.RegisterHumanlikeComp<CompProperties_AIAdvisor>(OwnerModId);

            RimMindAPI.Extensions<ISettingsTab>().Register(new AdvisorSettingsTab());
            RimMindAPI.Extensions<IToggleBehavior>().Register(new AdvisorToggleBehavior(CurrentSettings));
            RimMindAPI.Extensions<IModCooldown>().Register(new AdvisorModCooldown(CurrentSettings));
            RimMindAPI.Extensions<ISkipCheck>().Register(new AdvisorActionSkipCheck());
            AdvisorProviderRegistrar.RegisterAll();

            Log.Message("[RimMind-Advisor] Initialized.");
        }
    }
}
