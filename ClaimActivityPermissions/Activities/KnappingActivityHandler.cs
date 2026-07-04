using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace ClaimActivityPermissions;

internal sealed class KnappingActivityHandler
{
    public const string ActivityCode = "knapping";

    public ActivityDecision Evaluate(ActivityBlockContext context)
    {
        if (context.AccessType != EnumBlockAccessFlags.BuildOrBreak && context.AccessType != EnumBlockAccessFlags.Use)
        {
            return ActivityDecision.Pass;
        }

        return IsAllowedAccess(
            context.Block,
            context.Player,
            context.Rule,
            allowBaseMaterialPlacement: true,
            context.Side,
            context.World,
            out string blockOrItemCode)
            ? ActivityDecision.Allow(ActivityCode, blockOrItemCode)
            : ActivityDecision.Pass;
    }

    public bool IsAllowedAccess(
        Block block,
        IPlayer player,
        ClaimActivityRule? claimRule,
        bool allowBaseMaterialPlacement,
        EnumAppSide side,
        IWorldAccessor? world,
        out string blockOrItemCode)
    {
        blockOrItemCode = block.Code?.ToString() ?? string.Empty;
        KnappingActivityConfig? knapping = GetKnappingConfig(claimRule, side);
        if (knapping == null || !knapping.Enabled || !knapping.AllowKnapping)
        {
            return false;
        }

        if (MatchesAny(blockOrItemCode, knapping.DeniedBlockCodePrefixes, knapping.DeniedBlockCodes))
        {
            return false;
        }

        if (MatchesAny(blockOrItemCode, knapping.AllowedBlockCodePrefixes, knapping.AllowedBlockCodes))
        {
            return true;
        }

        if (!allowBaseMaterialPlacement || !CanBecomeKnappingSurface(block, world))
        {
            return false;
        }

        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        string activeCode = activeStack?.Collectible?.Code?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(activeCode))
        {
            return false;
        }

        if (MatchesAny(activeCode, knapping.DeniedBaseMaterialCodePrefixes, knapping.DeniedBaseMaterialCodes))
        {
            return false;
        }

        if (!MatchesAny(activeCode, knapping.AllowedBaseMaterialCodePrefixes, knapping.AllowedBaseMaterialCodes))
        {
            return false;
        }

        JsonObject? attributes = activeStack?.Collectible?.Attributes;
        if (attributes == null || !attributes["knappable"].AsBool(false))
        {
            return false;
        }

        blockOrItemCode = activeCode;
        return true;
    }

    private static bool CanBecomeKnappingSurface(Block block, IWorldAccessor? world)
    {
        Block? knappingSurface = world?.GetBlock(new AssetLocation("knappingsurface"));
        return knappingSurface != null && block.IsReplacableBy(knappingSurface);
    }

    private static KnappingActivityConfig? GetKnappingConfig(ClaimActivityRule? claimRule, EnumAppSide side)
    {
        return claimRule?.Activities.Knapping ?? (side == EnumAppSide.Client ? new KnappingActivityConfig() : null);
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
