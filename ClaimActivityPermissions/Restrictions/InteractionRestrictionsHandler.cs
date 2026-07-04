using Vintagestory.API.Common;

namespace ClaimActivityPermissions;

internal sealed class InteractionRestrictionsHandler
{
    private static readonly string[] DefaultClientPickupDeniedPrefixes =
    {
        "game:toolmold-",
        "game:ingotmold-",
        "fromgoldencombs:ceramicbroodpot-"
    };

    public static bool IsBlockPickupRestrictedByRule(
        string blockCode,
        ClaimActivityRule rule,
        out BlockPickupRestrictionConfig pickup)
    {
        InteractionRestrictionsConfig restrictions = rule.Activities.InteractionRestrictions;
        pickup = restrictions.BlockPickup;
        return restrictions.Enabled
            && pickup.Enabled
            && MatchesAny(blockCode, pickup.DeniedBlockCodePrefixes, pickup.DeniedBlockCodes);
    }

    public static bool IsDefaultClientPickupCandidate(Block block)
    {
        string blockCode = block.Code?.ToString() ?? string.Empty;
        return MatchesAny(blockCode, DefaultClientPickupDeniedPrefixes, Array.Empty<string>());
    }

    public static bool IsCeramicBroodPot(string blockCode)
    {
        return blockCode.StartsWith("fromgoldencombs:ceramicbroodpot-", StringComparison.OrdinalIgnoreCase);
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
