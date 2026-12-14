using System;
using System.Collections.Generic;
using RimMind.Application.Common.Interfaces.Tools;
using RimMind.Application.Common.Models.Tools;
using RimMind.Application.Features.Tools;
using RimMind.Domain.Agent.Policies;
using RimMind.Domain.Enums;
using RimMind.Domain.ValueObjects;
using RimMind.Presentation.Api;
using Verse;

namespace RimMind.Advisor.Advisor
{
    internal static class AdvisorToolRiskResolver
    {
        public static RiskLevel Resolve(string? toolName, ToolCallArgs? args = null)
        {
            if (string.IsNullOrWhiteSpace(toolName))
            {
                return RiskLevel.Low;
            }

            if (TryParseToolName(toolName!, out var mechanismId, out var operation))
            {
                try
                {
                    var mechanism = RimMindAPI.ToolSet.Mechanisms?.FindById(mechanismId);
                    if (mechanism != null)
                    {
                        return MapMechanismRisk(mechanism.GetRiskForOperation(operation));
                    }
                }
                catch (Exception ex)
                {
                    RimMindErrors.Warn(
                        $"[RimMind-Advisor] Mechanism risk lookup failed for '{toolName}'; failing closed to Critical: {ex.Message}",
                        ex);
                    return RiskLevel.Critical;
                }
            }

            try
            {
                var policy = RimMindAPI.ToolSet.ClassifyPolicy(toolName, args);
                if (policy.HasValue)
                {
                    if (policy.Value.RequiresApproval)
                    {
                        return RiskLevel.Critical;
                    }
                    if (policy.Value.Domain.HasValue)
                    {
                        return AutonomyDomainRiskMapper.MapToRisk(policy.Value.Domain.Value);
                    }
                    return policy.Value.Risk;
                }
            }
            catch (Exception ex)
            {
                RimMindErrors.Warn(
                    $"[RimMind-Advisor] Policy risk classification failed for '{toolName}'; failing closed to Critical: {ex.Message}",
                    ex);
                return RiskLevel.Critical;
            }

            if (TryGetAutonomyDomain(toolName, args, out var domain))
            {
                return AutonomyDomainRiskMapper.MapToRisk(domain);
            }

            try
            {
                var manifest = RimMindAPI.ToolSet.Registry?.FindById(toolName!)?.Definition?.Manifest;
                if (manifest != null)
                {
                    if (manifest.RequiresApproval)
                    {
                        return RiskLevel.Critical;
                    }
                    return manifest.RiskLevel;
                }
            }
            catch (Exception ex)
            {
                RimMindErrors.Warn(
                    $"[RimMind-Advisor] Manifest risk lookup failed for '{toolName}'; failing closed to Critical: {ex.Message}",
                    ex);
                return RiskLevel.Critical;
            }

            return RiskLevel.Low;
        }

        public static AutonomyDomain? ResolveAutonomyDomain(string? toolName, ToolCallArgs? args = null)
        {
            if (string.IsNullOrWhiteSpace(toolName))
            {
                return null;
            }

            try
            {
                var policy = RimMindAPI.ToolSet.ClassifyPolicy(toolName!, args);
                if (policy.HasValue)
                {
                    if (policy.Value.Domain.HasValue)
                    {
                        return policy.Value.Domain.Value;
                    }
                    if (!string.IsNullOrWhiteSpace(policy.Value.DomainId) &&
                        Enum.TryParse<AutonomyDomain>(policy.Value.DomainId, ignoreCase: true, out var parsedDomain))
                    {
                        return parsedDomain;
                    }
                }
            }
            catch (Exception ex)
            {
                RimMindErrors.Warn(
                    $"[RimMind-Advisor] Policy domain classification failed for '{toolName}'; failing closed to HighRiskOperations: {ex.Message}",
                    ex);
                return AutonomyDomain.HighRiskOperations;
            }

            try
            {
                var manifest = RimMindAPI.ToolSet.Registry?.FindById(toolName!)?.Definition?.Manifest;
                if (manifest != null)
                {
                    if (manifest.DefaultDomain.HasValue)
                    {
                        return manifest.DefaultDomain.Value;
                    }
                    if (!string.IsNullOrWhiteSpace(manifest.AutonomyDomainId) &&
                        Enum.TryParse<AutonomyDomain>(manifest.AutonomyDomainId, ignoreCase: true, out var manifestDomain))
                    {
                        return manifestDomain;
                    }
                }
            }
            catch (Exception ex)
            {
                RimMindErrors.Warn(
                    $"[RimMind-Advisor] Manifest domain lookup failed for '{toolName}'; failing closed to HighRiskOperations: {ex.Message}",
                    ex);
                return AutonomyDomain.HighRiskOperations;
            }

            if (TryParseToolName(toolName!, out var mechanismId, out var operation) &&
                operation != MechanismOperationType.Query &&
                operation != MechanismOperationType.List &&
                operation != MechanismOperationType.Watch)
            {
                if (mechanismId.StartsWith("pawn.", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(mechanismId, "pawn", StringComparison.OrdinalIgnoreCase))
                {
                    return AutonomyDomain.EmergencySurvival;
                }
                if (mechanismId.StartsWith("map.", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(mechanismId, "map", StringComparison.OrdinalIgnoreCase))
                {
                    return AutonomyDomain.ResourceMarking;
                }
                if (mechanismId.StartsWith("world.", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(mechanismId, "world", StringComparison.OrdinalIgnoreCase))
                {
                    return AutonomyDomain.HighRiskOperations;
                }
            }

            return null;
        }

        public static bool TryGetAutonomyDomain(string? toolName, out AutonomyDomain domain)
            => TryGetAutonomyDomain(toolName, null, out domain);

        public static bool TryGetAutonomyDomain(string? toolName, ToolCallArgs? args, out AutonomyDomain domain)
        {
            var resolved = ResolveAutonomyDomain(toolName, args);
            if (resolved.HasValue)
            {
                domain = resolved.Value;
                return true;
            }

            domain = default;
            return false;
        }

        public static bool RequiresAutonomyApproval(Pawn? pawn, string? toolName, ToolCallArgs? args = null)
        {
            if (string.IsNullOrWhiteSpace(toolName))
            {
                return false;
            }

            if (TryGetAutonomyDomain(toolName, args, out var domain))
            {
                try
                {
                    if (RimMindAPI.Autonomy.RequiresApproval(pawn, domain))
                    {
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    RimMindErrors.Warn(
                        $"[RimMind-Advisor] Autonomy approval check failed for '{toolName}' ({domain}); failing closed (approval required): {ex.Message}",
                        ex);
                    return true;
                }
            }

            try
            {
                var policy = RimMindAPI.ToolSet.ClassifyPolicy(toolName!, args);
                if (policy.HasValue && policy.Value.RequiresApproval)
                {
                    return true;
                }

                var manifest = RimMindAPI.ToolSet.Registry?.FindById(toolName!)?.Definition?.Manifest;
                if (manifest != null && manifest.RequiresApproval)
                {
                    return true;
                }
            }
            catch (Exception ex)
            {
                RimMindErrors.Warn(
                    $"[RimMind-Advisor] Policy/manifest approval lookup failed for '{toolName}'; failing closed (approval required): {ex.Message}",
                    ex);
                return true;
            }

            return false;
        }

        public static bool IsAutonomyForbidden(Pawn? pawn, string? toolName, ToolCallArgs? args = null)
        {
            if (string.IsNullOrWhiteSpace(toolName))
            {
                return false;
            }

            if (TryGetAutonomyDomain(toolName, args, out var domain))
            {
                try
                {
                    return RimMindAPI.Autonomy.GetLevel(pawn, domain) == AutonomyLevel.Disabled;
                }
                catch (Exception ex)
                {
                    RimMindErrors.Warn(
                        $"[RimMind-Advisor] Autonomy level lookup failed for '{toolName}' ({domain}); failing closed (forbidden): {ex.Message}",
                        ex);
                    return true;
                }
            }

            return false;
        }

        public static bool ShouldSkipAction(string? toolName, Pawn? pawn = null, ToolCallArgs? args = null)
        {
            if (string.IsNullOrWhiteSpace(toolName))
            {
                return true;
            }

            try
            {
                if (RimMindAPI.Ext.ShouldSkipAction(toolName!))
                {
                    return true;
                }
            }
            catch (Exception ex)
            {
                RimMindErrors.Warn(
                    $"[RimMind-Advisor] Skip-action check failed for '{toolName}'; failing closed (skip): {ex.Message}",
                    ex);
                return true;
            }

            if (IsAutonomyForbidden(pawn, toolName, args))
            {
                return true;
            }

            return false;
        }

        private static RiskLevel MapMechanismRisk(MechanismRisk mechanismRisk) =>
            mechanismRisk switch
            {
                MechanismRisk.Safe => RiskLevel.Low,
                MechanismRisk.Moderate => RiskLevel.Medium,
                MechanismRisk.Dangerous => RiskLevel.High,
                _ => RiskLevel.Low
            };

        private static bool TryParseToolName(
            string toolName,
            out string mechanismId,
            out MechanismOperationType operation)
        {
            mechanismId = string.Empty;
            operation = default;

            if (string.IsNullOrWhiteSpace(toolName))
            {
                return false;
            }

            var lastDotIndex = toolName.LastIndexOf('.');
            if (lastDotIndex <= 0 || lastDotIndex == toolName.Length - 1)
            {
                return false;
            }

            mechanismId = toolName.Substring(0, lastDotIndex);
            var suffix = toolName.Substring(lastDotIndex + 1);
            var resolvedOperation = ResolveOperation(suffix);
            if (!resolvedOperation.HasValue)
            {
                return false;
            }

            operation = resolvedOperation.Value;
            return true;
        }

        private static readonly Dictionary<string, MechanismOperationType> OperationSuffixMap
            = new Dictionary<string, MechanismOperationType>(StringComparer.OrdinalIgnoreCase)
            {
                { "query", MechanismOperationType.Query },
                { "list", MechanismOperationType.List },
                { "watch", MechanismOperationType.Watch },
                { "set", MechanismOperationType.Set },
                { "add", MechanismOperationType.Add },
                { "remove", MechanismOperationType.Remove },
                { "toggle", MechanismOperationType.Toggle },
                { "trigger", MechanismOperationType.Trigger },
            };

        internal static MechanismOperationType? ResolveOperation(string suffix)
        {
            if (string.IsNullOrEmpty(suffix))
            {
                return null;
            }

            return OperationSuffixMap.TryGetValue(suffix, out var operation)
                ? operation
                : (MechanismOperationType?)null;
        }
    }
}
