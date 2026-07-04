using Vintagestory.API.Common;

namespace ClaimActivityPermissions;

internal sealed class SignWritingActivityHandler
{
    public const string ActivityCode = "sign writing";

    public ActivityDecision Evaluate(ActivityBlockContext context)
    {
        if (context.AccessType != EnumBlockAccessFlags.Use)
        {
            return ActivityDecision.Pass;
        }

        SignWritingActivityConfig? signWriting = context.Rule?.Activities.SignWriting
            ?? (context.Side == EnumAppSide.Client ? new SignWritingActivityConfig() : null);

        return IsAllowedBlock(context.Block, signWriting, out string blockCode)
            ? ActivityDecision.Allow(ActivityCode, blockCode)
            : ActivityDecision.Pass;
    }

    public static bool IsAllowedBlock(Block block, SignWritingActivityConfig? signWriting, out string blockCode)
    {
        blockCode = block.Code?.ToString() ?? string.Empty;
        return IsAllowedBlockCode(blockCode, signWriting);
    }

    public static bool IsAllowedBlockCode(string blockCode, SignWritingActivityConfig? signWriting)
    {
        if (signWriting == null || !signWriting.Enabled || string.IsNullOrWhiteSpace(blockCode))
        {
            return false;
        }

        if (MatchesAny(blockCode, signWriting.DeniedBlockCodePrefixes, signWriting.DeniedBlockCodes))
        {
            return false;
        }

        return MatchesAny(blockCode, signWriting.AllowedBlockCodePrefixes, signWriting.AllowedBlockCodes);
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
