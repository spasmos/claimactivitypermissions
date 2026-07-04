using Vintagestory.API.Common;

namespace ClaimActivityPermissions;

internal sealed class ForagingActivityHandler
{
    public const string ActivityCode = "foraging";

    public ActivityDecision Evaluate(ActivityBlockContext context)
    {
        if (context.AccessType != EnumBlockAccessFlags.BuildOrBreak)
        {
            return ActivityDecision.Pass;
        }

        ForagingActivityConfig? foraging = context.Rule?.Activities.Foraging
            ?? (context.Side == EnumAppSide.Client ? new ForagingActivityConfig() : null);

        return IsAllowedBlock(context.Block, foraging, out string blockCode)
            ? ActivityDecision.Allow(ActivityCode, blockCode)
            : ActivityDecision.Pass;
    }

    public bool IsAllowedBlock(Block block, ClaimActivityRule? claimRule, EnumAppSide side, out string blockCode)
    {
        ForagingActivityConfig? foraging = claimRule?.Activities.Foraging
            ?? (side == EnumAppSide.Client ? new ForagingActivityConfig() : null);

        return IsAllowedBlock(block, foraging, out blockCode);
    }

    public static bool IsAllowedBlock(Block block, ForagingActivityConfig? foraging, out string blockCode)
    {
        blockCode = block.Code?.ToString() ?? string.Empty;
        if (foraging == null || !foraging.Enabled || !foraging.AllowBreakAllowedBlocks)
        {
            return false;
        }

        if (MatchesAny(blockCode, foraging.DeniedBlockCodePrefixes, foraging.DeniedBlockCodes))
        {
            return false;
        }

        return MatchesAny(blockCode, foraging.AllowedBlockCodePrefixes, foraging.AllowedBlockCodes);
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
