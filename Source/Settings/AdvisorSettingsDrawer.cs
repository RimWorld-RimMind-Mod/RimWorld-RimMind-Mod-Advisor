using RimMind.Advisor.Comps;
using RimMind.Domain.Enums;
using RimMind.Presentation.Api;
using RimMind.Presentation.UI;
using UnityEngine;
using Verse;

namespace RimMind.Advisor.Settings
{
    internal static class AdvisorSettingsDrawer
    {
        private static Vector2 _scrollPos = Vector2.zero;
        private static float _measuredHeight = 760f;

        internal static void Draw(Rect inRect)
        {
            SettingsUIDrawer.DrawScrollableSettingsPage(
                inRect,
                ref _scrollPos,
                ref _measuredHeight,
                DrawContent,
                onReset: ResetToDefaults,
                onDirtySave: () => RimMindAdvisorMod.CurrentSettings.Write());
        }

        private static void DrawContent(Listing_Standard listing)
        {
            listing.CheckboxLabeled(
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.EnableAdvisor", "Enable AI Advisor System"),
                ref RimMindAdvisorMod.CurrentSettings.enableAdvisor,
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.EnableAdvisor.Desc", "When enabled, AI will choose the next action for colonists based on their state and personality."));
            listing.CheckboxLabeled(
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.EnableLegacyJsonFallback", "Enable legacy JSON fallback"),
                ref RimMindAdvisorMod.CurrentSettings.enableLegacyJsonFallback,
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.EnableLegacyJsonFallback.Desc", "Allow text JSON advice to be parsed into tool calls for old prompts. New prompts should use native ToolCall only."));

            SettingsUIDrawer.DrawSectionHeader(listing, RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.TriggerSources", "Trigger Sources"));
            listing.CheckboxLabeled(
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.EnableIdleTrigger", "Trigger on Colonist Idle"),
                ref RimMindAdvisorMod.CurrentSettings.enableIdleTrigger,
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.EnableIdleTrigger.Desc", "When a colonist has no work, AI will proactively choose their next action."));
            if (RimMindAdvisorMod.CurrentSettings.enableIdleTrigger)
            {
                string scanTicks = $"{RimMindAdvisorMod.CurrentSettings.pawnScanIntervalTicks}";
                string scanSecs = $"{RimMindAdvisorMod.CurrentSettings.pawnScanIntervalTicks / 60f:F1}";
                string scanTip = RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.PawnScanInterval.Desc", "Frequency of scanning for idle colonists. Lower values are more responsive but have higher performance cost.");
                listing.LabelWithTooltip(
                    "  " + RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.PawnScanInterval", "Pawn Scan Interval: {0} ticks (~{1}s)", scanTicks, scanSecs),
                    scanTip);
                float rawScan = listing.SliderWithTooltip(RimMindAdvisorMod.CurrentSettings.pawnScanIntervalTicks, 600f, 6000f, scanTip);
                RimMindAdvisorMod.CurrentSettings.pawnScanIntervalTicks = Mathf.RoundToInt(rawScan / 100f) * 100;
            }
            listing.CheckboxLabeled(
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.EnableMoodTrigger", "Trigger on Low Mood"),
                ref RimMindAdvisorMod.CurrentSettings.enableMoodTrigger,
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.EnableMoodTrigger.Desc", "When a colonist's mood is too low, AI will prioritize actions that improve their mood."));
            if (RimMindAdvisorMod.CurrentSettings.enableMoodTrigger)
            {
                string moodPct = $"{RimMindAdvisorMod.CurrentSettings.moodThreshold * 100:F0}";
                string moodTip = RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.MoodThreshold.Desc", "Triggers AI advisor when a colonist's mood falls below this percentage.");
                listing.LabelWithTooltip(
                    "  " + RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.MoodThreshold", "Mood Trigger Threshold: {0}%", moodPct),
                    moodTip);
                RimMindAdvisorMod.CurrentSettings.moodThreshold = listing.SliderWithTooltip(RimMindAdvisorMod.CurrentSettings.moodThreshold, 0.25f, 0.6f, moodTip);
            }
            if (!RimMindAdvisorMod.CurrentSettings.enableIdleTrigger && !RimMindAdvisorMod.CurrentSettings.enableMoodTrigger)
            {
                GUI.color = Color.yellow;
                listing.Label(RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.NoTriggerWarning", "Warning: No trigger source enabled. AI Advisor will not activate automatically."));
                GUI.color = Color.white;
            }

            SettingsUIDrawer.DrawSectionHeader(listing, RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.Section.Display", "Display"));
            listing.CheckboxLabeled(
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.ShowThoughtBubble", "Show AI Decision Bubble"),
                ref RimMindAdvisorMod.CurrentSettings.showThoughtBubble,
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.ShowThoughtBubble.Desc", "Display the AI's reasoning for choosing an action above the colonist."));
            listing.Label(RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.CustomPrompt", "Custom System Prompt (inserted after system messages)"));
            RimMindAdvisorMod.CurrentSettings.advisorCustomPrompt = listing.TextEntry(RimMindAdvisorMod.CurrentSettings.advisorCustomPrompt, 5);

            SettingsUIDrawer.DrawSectionHeader(listing, RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.Section.Request", "Request Settings"));
            string cooldownHours = $"{RimMindAdvisorMod.CurrentSettings.requestCooldownTicks / 2500f:F1}";
            string cooldownTicks = $"{RimMindAdvisorMod.CurrentSettings.requestCooldownTicks}";
            string cooldownTip = RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.RequestCooldown.Desc", "Minimum interval between AI requests for the same colonist.");
            listing.LabelWithTooltip(
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.RequestCooldown", "Request Cooldown: {0} game hours ({1} ticks)", cooldownHours, cooldownTicks),
                cooldownTip);
            float rawCooldown = listing.SliderWithTooltip(RimMindAdvisorMod.CurrentSettings.requestCooldownTicks, 3500f, 72000f, cooldownTip);
            RimMindAdvisorMod.CurrentSettings.requestCooldownTicks = Mathf.RoundToInt(rawCooldown / 500f) * 500;

            string maxConcTip = RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.MaxConcurrent.Desc", "Maximum number of simultaneous AI requests. Higher values improve responsiveness but increase API costs.");
            listing.LabelWithTooltip(
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.MaxConcurrent", "Max Concurrent Requests: {0}", $"{RimMindAdvisorMod.CurrentSettings.maxConcurrentRequests}"),
                maxConcTip);
            RimMindAdvisorMod.CurrentSettings.maxConcurrentRequests = Mathf.RoundToInt(
                listing.SliderWithTooltip(RimMindAdvisorMod.CurrentSettings.maxConcurrentRequests, 1f, 5f, maxConcTip));

            string expireTip = RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.RequestExpire.Desc", "Approval floating window expiry time. Requests not responded to within this time are automatically dismissed.");
            listing.LabelWithTooltip(
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.RequestExpire", "Approval request expiry: {0} game days", $"{RimMindAdvisorMod.CurrentSettings.requestExpireTicks / 60000f:F2}"),
                expireTip);
            float rawExpire = listing.SliderWithTooltip(RimMindAdvisorMod.CurrentSettings.requestExpireTicks, 3600f, 120000f, expireTip);
            RimMindAdvisorMod.CurrentSettings.requestExpireTicks = Mathf.RoundToInt(rawExpire / 1500f) * 1500;

            SettingsUIDrawer.DrawSectionHeader(listing, RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.Section.Approval", "Approval & Blocking"));
            listing.CheckboxLabeled(
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.EnableRequestSystem", "Enable request system (colonist requests require player approval)"),
                ref RimMindAdvisorMod.CurrentSettings.enableRequestSystem,
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.EnableRequestSystem.Desc", "When enabled, colonists can proactively submit action requests that require player approval before execution."));
            listing.CheckboxLabeled(
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.EnableRiskApproval", "Enable risk blocking (high-risk actions require player approval)"),
                ref RimMindAdvisorMod.CurrentSettings.enableRiskApproval,
                RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.EnableRiskApproval.Desc", "When enabled, actions at or above the risk threshold are automatically blocked and require player approval."));
            if (!RimMindAdvisorMod.CurrentSettings.enableRequestSystem && RimMindAdvisorMod.CurrentSettings.enableRiskApproval)
            {
                GUI.color = Color.yellow;
                listing.Label(RimMindAPI.Text.TrOr(
                    "RimMind.Advisor.Settings.RiskWithoutApprovalWarning",
                    "Warning: Approval system is off. Actions requiring approval will be blocked automatically without showing an approval card."));
                GUI.color = Color.white;
            }
            if (RimMindAdvisorMod.CurrentSettings.enableRiskApproval)
            {
                string currentLabel = AdvisorPromptHelper.RiskTag(RimMindAdvisorMod.CurrentSettings.autoBlockRiskLevel);
                string riskTip = RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.AutoBlockRiskLevel.Desc", "Actions at or above this risk level are automatically blocked and require player approval.");
                listing.LabelWithTooltip(
                    RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.AutoBlockRiskLevel", "Auto-block risk level threshold: {0}", currentLabel),
                    riskTip);
                int riskVal = Mathf.RoundToInt(listing.SliderWithTooltip((float)RimMindAdvisorMod.CurrentSettings.autoBlockRiskLevel, 0f, 3f, riskTip));
                RimMindAdvisorMod.CurrentSettings.autoBlockRiskLevel = (RiskLevel)Mathf.Clamp(riskVal, 0, 3);
            }

            if (Current.ProgramState == ProgramState.Playing && Find.CurrentMap != null)
            {
                var colonists = RimMindPawnLookup.GetSpawnedColonistsSafe(Find.CurrentMap);
                if (colonists.Count > 0)
                {
                    SettingsUIDrawer.DrawSectionHeader(listing, RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.Section.ColonistFilter", "Per-Colonist AI Advisor Control"));
                    string colonistTip = RimMindAPI.Text.TrOr("RimMind.Advisor.Settings.ColonistFilter.Tip", "Uncheck to ignore this colonist so AI Advisor will not automatically assign actions to them.");
                    for (int i = 0; i < colonists.Count; i++)
                    {
                        Pawn p = colonists[i];
                        if (!RimMindPawnLookup.IsActiveSpawnedColonist(p)) continue;
                        var comp = p.TryGetComp<CompAIAdvisor>();
                        if (comp == null) continue;
                        bool enabled = comp.IsEnabled;
                        listing.CheckboxLabeled("  " + p.LabelShortCap, ref enabled, colonistTip);
                        comp.IsEnabled = enabled;
                    }
                }
            }
        }

        private static void ResetToDefaults()
        {
            RimMindAdvisorMod.CurrentSettings.enableAdvisor = true;
            RimMindAdvisorMod.CurrentSettings.enableLegacyJsonFallback = false;
            RimMindAdvisorMod.CurrentSettings.showThoughtBubble = true;
            RimMindAdvisorMod.CurrentSettings.enableIdleTrigger = true;
            RimMindAdvisorMod.CurrentSettings.enableMoodTrigger = true;
            RimMindAdvisorMod.CurrentSettings.requestCooldownTicks = 5000;
            RimMindAdvisorMod.CurrentSettings.macroCheckChance = 0.35f;
            RimMindAdvisorMod.CurrentSettings.maxConcurrentRequests = 3;
            RimMindAdvisorMod.CurrentSettings.pawnScanIntervalTicks = 3600;
            RimMindAdvisorMod.CurrentSettings.moodThreshold = 0.3f;
            RimMindAdvisorMod.CurrentSettings.requestExpireTicks = 30000;
            RimMindAdvisorMod.CurrentSettings.enableRequestSystem = true;
            RimMindAdvisorMod.CurrentSettings.enableRiskApproval = true;
            RimMindAdvisorMod.CurrentSettings.autoBlockRiskLevel = RiskLevel.High;
            RimMindAdvisorMod.CurrentSettings.advisorCustomPrompt = string.Empty;
        }
    }
}
