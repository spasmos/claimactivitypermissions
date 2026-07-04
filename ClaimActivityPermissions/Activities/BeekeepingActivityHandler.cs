using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace ClaimActivityPermissions;

internal sealed class BeekeepingActivityHandler
{
    public const string ActivityCode = "beekeeping";

    public ActivityDecision Evaluate(ActivityBlockContext context)
    {
        if (context.AccessType != EnumBlockAccessFlags.BuildOrBreak && context.AccessType != EnumBlockAccessFlags.Use)
        {
            return ActivityDecision.Pass;
        }

        BeekeepingActivityConfig? beekeeping = context.Rule?.Activities.Beekeeping
            ?? (context.Side == EnumAppSide.Client ? new BeekeepingActivityConfig() : null);

        if (IsAllowedBlock(context.Block, beekeeping, out string blockCode))
        {
            return ActivityDecision.Allow(ActivityCode, blockCode);
        }

        return context.AccessType == EnumBlockAccessFlags.BuildOrBreak
            && IsAllowedPlacement(context.Block, context.Position, context.Player, context.World, beekeeping, out string placementCode)
                ? ActivityDecision.Allow(ActivityCode, placementCode, isPlacement: true)
                : ActivityDecision.Pass;
    }

    public bool IsAllowedBlock(Block block, ClaimActivityRule? claimRule, EnumAppSide side, out string blockCode)
    {
        BeekeepingActivityConfig? beekeeping = claimRule?.Activities.Beekeeping
            ?? (side == EnumAppSide.Client ? new BeekeepingActivityConfig() : null);

        return IsAllowedBlock(block, beekeeping, out blockCode);
    }

    public static bool IsAllowedBlock(Block block, BeekeepingActivityConfig? beekeeping, out string blockCode)
    {
        blockCode = block.Code?.ToString() ?? string.Empty;
        if (beekeeping == null || !beekeeping.Enabled)
        {
            return false;
        }

        if (MatchesAny(blockCode, beekeeping.DeniedHiveBlockCodePrefixes, beekeeping.DeniedHiveBlockCodes))
        {
            return false;
        }

        return MatchesAny(blockCode, beekeeping.AllowedHiveBlockCodePrefixes, beekeeping.AllowedHiveBlockCodes);
    }

    public static bool IsAllowedPlacement(
        Block targetBlock,
        BlockPos? pos,
        IPlayer player,
        IWorldAccessor? world,
        BeekeepingActivityConfig? beekeeping,
        out string blockCode)
    {
        blockCode = string.Empty;
        if (beekeeping == null || !beekeeping.Enabled || !beekeeping.AllowPlaceAllowedBlocks)
        {
            return false;
        }

        if (!IsAllowedSupport(targetBlock, beekeeping))
        {
            if (world == null || pos == null)
            {
                return false;
            }

            Block belowBlock = world.BlockAccessor.GetBlock(pos.DownCopy(1));
            if (!IsAllowedSupport(belowBlock, beekeeping))
            {
                return false;
            }
        }

        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        Block? activeBlock = activeStack?.Block;
        string activeCode = activeStack?.Collectible?.Code?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(activeCode))
        {
            return false;
        }

        if (activeBlock != null)
        {
            blockCode = activeBlock.Code?.ToString() ?? activeCode;
            if (MatchesAny(blockCode, beekeeping.DeniedHiveBlockCodePrefixes, beekeeping.DeniedHiveBlockCodes))
            {
                return false;
            }

            if (MatchesAny(blockCode, beekeeping.AllowedHiveBlockCodePrefixes, beekeeping.AllowedHiveBlockCodes))
            {
                return true;
            }
        }

        blockCode = activeCode;
        if (MatchesAny(blockCode, beekeeping.DeniedHiveBlockCodePrefixes, beekeeping.DeniedHiveBlockCodes))
        {
            return false;
        }

        return MatchesAny(blockCode, beekeeping.AllowedHiveBlockCodePrefixes, beekeeping.AllowedHiveBlockCodes);
    }

    private static bool IsAllowedSupport(Block block, BeekeepingActivityConfig beekeeping)
    {
        string blockCode = block.Code?.ToString() ?? string.Empty;
        return MatchesAny(blockCode, beekeeping.AllowedSupportBlockCodePrefixes, beekeeping.AllowedSupportBlockCodes);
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
