using Vintagestory.API.Common;

namespace ClaimActivityPermissions;

internal enum ReinforcementRuleStatus
{
    None,
    Denied,
    Allowed
}

internal readonly record struct ReinforcementRuleDecision(
    ReinforcementRuleStatus Status,
    ClaimActivityRule? Rule,
    ReinforcementActivityConfig? Config,
    string BlockCode)
{
    public bool IsAllowed => Status == ReinforcementRuleStatus.Allowed && Rule != null && Config != null;

    public static ReinforcementRuleDecision None(string blockCode)
    {
        return new ReinforcementRuleDecision(ReinforcementRuleStatus.None, null, null, blockCode);
    }

    public static ReinforcementRuleDecision Denied(ClaimActivityRule rule, ReinforcementActivityConfig config, string blockCode)
    {
        return new ReinforcementRuleDecision(ReinforcementRuleStatus.Denied, rule, config, blockCode);
    }

    public static ReinforcementRuleDecision Allowed(ClaimActivityRule rule, ReinforcementActivityConfig config, string blockCode)
    {
        return new ReinforcementRuleDecision(ReinforcementRuleStatus.Allowed, rule, config, blockCode);
    }
}

internal sealed class ReinforcementActivityHandler
{
    public const string ActivityCode = "reinforcement";

    public ReinforcementRuleDecision Evaluate(Block block, IEnumerable<ClaimRuleMatch> matches)
    {
        string blockCode = block.Code?.ToString() ?? string.Empty;
        foreach (ClaimRuleMatch match in matches)
        {
            ReinforcementActivityConfig reinforcement = match.Rule.Activities.Reinforcement;
            if (!reinforcement.Enabled)
            {
                continue;
            }

            if (MatchesAny(blockCode, reinforcement.DeniedBlockCodePrefixes, reinforcement.DeniedBlockCodes))
            {
                return ReinforcementRuleDecision.Denied(match.Rule, reinforcement, blockCode);
            }

            if (MatchesAny(blockCode, reinforcement.AllowedBlockCodePrefixes, reinforcement.AllowedBlockCodes))
            {
                return ReinforcementRuleDecision.Allowed(match.Rule, reinforcement, blockCode);
            }
        }

        return ReinforcementRuleDecision.None(blockCode);
    }

    public bool HasEnabledRule(IEnumerable<ClaimRuleMatch> matches)
    {
        foreach (ClaimRuleMatch match in matches)
        {
            if (match.Rule.Activities.Reinforcement.Enabled)
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesAny(string code, string[] prefixes, string[] exactCodes)
    {
        foreach (string exactCode in exactCodes)
        {
            if (code.Equals(exactCode, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        foreach (string prefix in prefixes)
        {
            if (code.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
