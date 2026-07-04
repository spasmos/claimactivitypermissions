using Vintagestory.API.Common;

namespace ClaimActivityPermissions;

internal sealed class PitKilnWorkActivityHandler
{
    public const string ActivityCode = "pit kiln work";

    public ActivityDecision Evaluate(ActivityBlockContext context)
    {
        if (context.AccessType != EnumBlockAccessFlags.BuildOrBreak && context.AccessType != EnumBlockAccessFlags.Use)
        {
            return ActivityDecision.Pass;
        }

        PitKilnWorkActivityConfig? pitKilnWork = context.Rule?.Activities.PitKilnWork
            ?? (context.Side == EnumAppSide.Client ? new PitKilnWorkActivityConfig() : null);

        if (IsAllowedBlock(context.Block, pitKilnWork, out string blockCode))
        {
            return ActivityDecision.Allow(ActivityCode, blockCode);
        }

        return IsAllowedItem(context.Player, pitKilnWork, out string itemCode)
            ? ActivityDecision.Allow(ActivityCode, itemCode, isPlacement: true)
            : ActivityDecision.Pass;
    }

    public bool IsAllowedBlock(Block block, ClaimActivityRule? claimRule, EnumAppSide side, out string blockCode)
    {
        PitKilnWorkActivityConfig? pitKilnWork = claimRule?.Activities.PitKilnWork
            ?? (side == EnumAppSide.Client ? new PitKilnWorkActivityConfig() : null);

        return IsAllowedBlock(block, pitKilnWork, out blockCode);
    }

    public bool IsAllowedAccess(Block block, IPlayer player, ClaimActivityRule? claimRule, EnumAppSide side, out string code)
    {
        PitKilnWorkActivityConfig? pitKilnWork = claimRule?.Activities.PitKilnWork
            ?? (side == EnumAppSide.Client ? new PitKilnWorkActivityConfig() : null);

        if (IsAllowedBlock(block, pitKilnWork, out code))
        {
            return true;
        }

        return IsAllowedItem(player, pitKilnWork, out code);
    }

    public static bool IsAllowedBlock(Block block, PitKilnWorkActivityConfig? pitKilnWork, out string blockCode)
    {
        blockCode = block.Code?.ToString() ?? string.Empty;
        if (pitKilnWork == null || !pitKilnWork.Enabled)
        {
            return false;
        }

        if (MatchesAny(blockCode, pitKilnWork.DeniedBlockCodePrefixes, pitKilnWork.DeniedBlockCodes))
        {
            return false;
        }

        return MatchesAny(blockCode, pitKilnWork.AllowedBlockCodePrefixes, pitKilnWork.AllowedBlockCodes);
    }

    public static bool IsAllowedItem(IPlayer player, PitKilnWorkActivityConfig? pitKilnWork, out string code)
    {
        code = string.Empty;
        if (pitKilnWork == null || !pitKilnWork.Enabled || !pitKilnWork.AllowPlaceAllowedItems)
        {
            return false;
        }

        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        code = activeStack?.Collectible?.Code?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        if (MatchesAny(code, pitKilnWork.DeniedItemCodePrefixes, pitKilnWork.DeniedItemCodes))
        {
            return false;
        }

        return MatchesAny(code, pitKilnWork.AllowedItemCodePrefixes, pitKilnWork.AllowedItemCodes);
    }

    public static bool IsClientCandidateBlock(Block block)
    {
        string blockCode = block.Code?.ToString() ?? string.Empty;
        return blockCode.StartsWith("game:pitkiln", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:firepit-construct", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:bloomerybase-", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:bloomerychimney", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsClientCandidateActiveCode(IPlayer player)
    {
        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        string code = activeStack?.Collectible?.Code?.ToString() ?? string.Empty;
        return code.StartsWith("game:drygrass", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("game:firewood", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("game:stick", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("game:rawbrick-", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("game:clay-", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("game:clayworkitem-", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("game:bloomerybase-", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("game:bloomerychimney", StringComparison.OrdinalIgnoreCase)
            || code.Contains("raw", StringComparison.OrdinalIgnoreCase);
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
