using Vintagestory.API.Common;

namespace ClaimActivityPermissions;

internal sealed class ToolsmithingActivityHandler
{
    public const string ActivityCode = "toolsmithing";

    public ActivityDecision Evaluate(ActivityBlockContext context)
    {
        if (context.AccessType != EnumBlockAccessFlags.BuildOrBreak && context.AccessType != EnumBlockAccessFlags.Use)
        {
            return ActivityDecision.Pass;
        }

        return IsAllowedBlock(context.Block, context.Rule, context.Side, out string blockCode)
            ? ActivityDecision.Allow(ActivityCode, blockCode)
            : ActivityDecision.Pass;
    }

    public bool IsAllowedBlock(Block block, ClaimActivityRule? claimRule, EnumAppSide side, out string blockCode)
    {
        ToolsmithingActivityConfig? toolsmithing = claimRule?.Activities.Toolsmithing
            ?? (side == EnumAppSide.Client ? new ToolsmithingActivityConfig() : null);

        return IsAllowedBlock(block, toolsmithing, out blockCode);
    }

    public static bool IsAllowedBlock(Block block, ToolsmithingActivityConfig? toolsmithing, out string blockCode)
    {
        blockCode = block.Code?.ToString() ?? string.Empty;
        if (toolsmithing == null || !toolsmithing.Enabled)
        {
            return false;
        }

        if (MatchesAny(blockCode, toolsmithing.DeniedBlockCodePrefixes, toolsmithing.DeniedBlockCodes))
        {
            return false;
        }

        return MatchesAny(blockCode, toolsmithing.AllowedBlockCodePrefixes, toolsmithing.AllowedBlockCodes);
    }

    public static bool IsClientCandidateBlock(Block block)
    {
        return ToolsmithCompatibility.IsClientCandidateBlock(block);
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
