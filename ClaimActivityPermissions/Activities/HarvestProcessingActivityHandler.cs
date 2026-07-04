using Vintagestory.API.Common;

namespace ClaimActivityPermissions;

internal sealed class HarvestProcessingActivityHandler
{
    public const string ActivityCode = "harvest processing";

    public ActivityDecision Evaluate(ActivityBlockContext context)
    {
        if (context.AccessType != EnumBlockAccessFlags.BuildOrBreak && context.AccessType != EnumBlockAccessFlags.Use)
        {
            return ActivityDecision.Pass;
        }

        HarvestProcessingActivityConfig? harvestProcessing = context.Rule?.Activities.HarvestProcessing
            ?? (context.Side == EnumAppSide.Client ? new HarvestProcessingActivityConfig() : null);

        if (context.AccessType == EnumBlockAccessFlags.BuildOrBreak
            && IsAllowedGroundStorablePlacement(context.Block, context.Player, harvestProcessing, out string itemCode))
        {
            return ActivityDecision.Allow(ActivityCode, itemCode, isPlacement: true);
        }

        return IsAllowedStorageBlock(context.Block, harvestProcessing, out string storageCode)
            ? ActivityDecision.Allow(ActivityCode, storageCode)
            : ActivityDecision.Pass;
    }

    public static bool IsAllowedStorageBlock(Block block, HarvestProcessingActivityConfig? harvestProcessing, out string blockCode)
    {
        blockCode = block.Code?.ToString() ?? string.Empty;
        if (harvestProcessing == null || !harvestProcessing.Enabled)
        {
            return false;
        }

        if (MatchesAny(blockCode, harvestProcessing.DeniedStorageBlockCodePrefixes, harvestProcessing.DeniedStorageBlockCodes))
        {
            return false;
        }

        return MatchesAny(blockCode, harvestProcessing.AllowedStorageBlockCodePrefixes, harvestProcessing.AllowedStorageBlockCodes);
    }

    public static bool IsAllowedGroundStorablePlacement(Block targetBlock, IPlayer player, HarvestProcessingActivityConfig? harvestProcessing, out string itemCode)
    {
        itemCode = string.Empty;
        if (harvestProcessing == null || !harvestProcessing.Enabled || !harvestProcessing.AllowPlaceGroundStorables)
        {
            return false;
        }

        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        itemCode = activeStack?.Collectible?.Code?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return false;
        }

        if (MatchesAny(itemCode, harvestProcessing.DeniedHeldItemCodePrefixes, harvestProcessing.DeniedHeldItemCodes))
        {
            return false;
        }

        if (!MatchesAny(itemCode, harvestProcessing.AllowedHeldItemCodePrefixes, harvestProcessing.AllowedHeldItemCodes))
        {
            return false;
        }

        if (IsAllowedStorageBlock(targetBlock, harvestProcessing, out _))
        {
            return true;
        }

        return IsAllowedSupportBlock(targetBlock, harvestProcessing);
    }

    public static bool IsClientCandidateBlock(Block block)
    {
        string blockCode = block.Code?.ToString() ?? string.Empty;
        return blockCode.Equals("artofgrowing:haystorage", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("artofgrowing:haystorage-", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsClientCandidateActiveCode(IPlayer player)
    {
        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        string code = activeStack?.Collectible?.Code?.ToString() ?? string.Empty;
        return code.StartsWith("artofgrowing:grainbundle-", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("artofgrowing:flaxbundle-", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAllowedSupportBlock(Block targetBlock, HarvestProcessingActivityConfig harvestProcessing)
    {
        if (harvestProcessing.AllowedSupportBlockCodePrefixes.Length == 0
            && harvestProcessing.AllowedSupportBlockCodes.Length == 0)
        {
            return true;
        }

        string blockCode = targetBlock.Code?.ToString() ?? string.Empty;
        return MatchesAny(blockCode, harvestProcessing.AllowedSupportBlockCodePrefixes, harvestProcessing.AllowedSupportBlockCodes);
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
