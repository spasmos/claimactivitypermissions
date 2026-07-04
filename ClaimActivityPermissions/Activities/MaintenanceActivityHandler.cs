using Vintagestory.API.Common;

namespace ClaimActivityPermissions;

internal sealed class MaintenanceActivityHandler
{
    public const string ActivityCode = "maintenance";

    public ActivityDecision Evaluate(ActivityBlockContext context)
    {
        if (context.AccessType != EnumBlockAccessFlags.BuildOrBreak && context.AccessType != EnumBlockAccessFlags.Use)
        {
            return ActivityDecision.Pass;
        }

        MaintenanceActivityConfig? maintenance = context.Rule?.Activities.Maintenance
            ?? (context.Side == EnumAppSide.Client ? new MaintenanceActivityConfig() : null);

        if (IsAllowedBlock(context.Block, maintenance, out string blockCode))
        {
            return ActivityDecision.Allow(ActivityCode, blockCode);
        }

        return context.AccessType == EnumBlockAccessFlags.BuildOrBreak
            && IsAllowedPlacement(context.Block, context.Player, maintenance, out string placementCode)
                ? ActivityDecision.Allow(ActivityCode, placementCode, isPlacement: true)
                : ActivityDecision.Pass;
    }

    public bool IsAllowedBlock(Block block, ClaimActivityRule? claimRule, EnumAppSide side, out string blockCode)
    {
        MaintenanceActivityConfig? maintenance = claimRule?.Activities.Maintenance
            ?? (side == EnumAppSide.Client ? new MaintenanceActivityConfig() : null);

        return IsAllowedBlock(block, maintenance, out blockCode);
    }

    public bool IsAllowedPlacement(Block targetBlock, IPlayer player, ClaimActivityRule? claimRule, EnumAppSide side, out string blockCode)
    {
        MaintenanceActivityConfig? maintenance = claimRule?.Activities.Maintenance
            ?? (side == EnumAppSide.Client ? new MaintenanceActivityConfig() : null);

        return IsAllowedPlacement(targetBlock, player, maintenance, out blockCode);
    }

    public static bool IsAllowedBlock(Block block, MaintenanceActivityConfig? maintenance, out string blockCode)
    {
        blockCode = block.Code?.ToString() ?? string.Empty;
        if (maintenance == null || !maintenance.Enabled)
        {
            return false;
        }

        if (MatchesAny(blockCode, maintenance.DeniedBlockCodePrefixes, maintenance.DeniedBlockCodes))
        {
            return false;
        }

        return MatchesAny(blockCode, maintenance.AllowedBlockCodePrefixes, maintenance.AllowedBlockCodes);
    }

    public static bool IsAllowedHeldItemPlacement(IPlayer player, MaintenanceActivityConfig? maintenance, out string itemCode)
    {
        itemCode = string.Empty;
        if (maintenance == null || !maintenance.Enabled || !IsLikelyHeldItemPlacementIntent(player))
        {
            return false;
        }

        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        itemCode = activeStack?.Collectible?.Code?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return false;
        }

        if (MatchesAny(itemCode, maintenance.DeniedHeldItemCodePrefixes, maintenance.DeniedHeldItemCodes))
        {
            return false;
        }

        return MatchesAny(itemCode, maintenance.AllowedHeldItemCodePrefixes, maintenance.AllowedHeldItemCodes);
    }

    public static bool IsAllowedBlockCode(string blockCode, MaintenanceActivityConfig? maintenance)
    {
        if (maintenance == null || !maintenance.Enabled || string.IsNullOrWhiteSpace(blockCode))
        {
            return false;
        }

        if (MatchesAny(blockCode, maintenance.DeniedBlockCodePrefixes, maintenance.DeniedBlockCodes))
        {
            return false;
        }

        return MatchesAny(blockCode, maintenance.AllowedBlockCodePrefixes, maintenance.AllowedBlockCodes);
    }

    public static bool IsAllowedPlacement(Block targetBlock, IPlayer player, MaintenanceActivityConfig? maintenance, out string blockCode)
    {
        blockCode = string.Empty;
        if (maintenance == null || !maintenance.Enabled)
        {
            return false;
        }

        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        string activeCode = activeStack?.Collectible?.Code?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(activeCode))
        {
            return false;
        }

        Block? activeBlock = activeStack?.Block;
        if (activeBlock == null)
        {
            return IsAllowedHeldItemPlacement(player, maintenance, out blockCode)
                && IsHeldItemTargetAllowed(blockCode, targetBlock, maintenance);
        }

        if (!targetBlock.IsReplacableBy(activeBlock))
        {
            return false;
        }

        blockCode = activeBlock.Code?.ToString() ?? activeCode;
        if (MatchesAny(blockCode, maintenance.DeniedBlockCodePrefixes, maintenance.DeniedBlockCodes))
        {
            return false;
        }

        if (MatchesAny(blockCode, maintenance.AllowedBlockCodePrefixes, maintenance.AllowedBlockCodes))
        {
            return true;
        }

        blockCode = activeCode;
        if (MatchesAny(blockCode, maintenance.DeniedBlockCodePrefixes, maintenance.DeniedBlockCodes))
        {
            return false;
        }

        return MatchesAny(blockCode, maintenance.AllowedBlockCodePrefixes, maintenance.AllowedBlockCodes);
    }

    private static bool IsLikelyHeldItemPlacementIntent(IPlayer player)
    {
        EntityControls? controls = player.Entity?.Controls;
        return controls?.RightMouseDown == true && controls.LeftMouseDown != true;
    }

    public static bool IsHeldItemTargetAllowed(string itemCode, Block targetBlock, MaintenanceActivityConfig? maintenance)
    {
        if (maintenance == null || string.IsNullOrWhiteSpace(itemCode))
        {
            return true;
        }

        foreach (HeldItemPlacementTargetRestrictionConfig restriction in maintenance.HeldItemPlacementTargetRestrictions)
        {
            if (!MatchesAny(itemCode, restriction.HeldItemCodePrefixes, restriction.HeldItemCodes))
            {
                continue;
            }

            string targetBlockCode = targetBlock.Code?.ToString() ?? string.Empty;
            return MatchesAny(
                targetBlockCode,
                restriction.AllowedTargetBlockCodePrefixes,
                restriction.AllowedTargetBlockCodes);
        }

        return true;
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
