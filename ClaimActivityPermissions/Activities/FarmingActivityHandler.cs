using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace ClaimActivityPermissions;

internal sealed class FarmingActivityHandler
{
    public bool IsAllowedUseAccess(
        Block block,
        BlockPos pos,
        IPlayer player,
        ClaimActivityRule? claimRule,
        EnumAppSide side,
        IWorldAccessor? world,
        out string action,
        out string itemCode)
    {
        action = string.Empty;
        itemCode = string.Empty;
        FarmingActivityConfig? farming = GetFarmingConfig(claimRule, side);
        if (farming == null || !farming.Enabled)
        {
            return false;
        }

        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        CollectibleObject? activeCollectible = activeStack?.Collectible;
        itemCode = activeCollectible?.Code?.ToString() ?? string.Empty;
        if (activeCollectible == null || string.IsNullOrWhiteSpace(itemCode))
        {
            return false;
        }

        if (!IsFarmlandTarget(block, pos, world))
        {
            return false;
        }

        if (farming.AllowPlantSeeds && activeCollectible is ItemPlantableSeed)
        {
            action = "plant";
            return true;
        }

        JsonObject? fertilizerProps = activeCollectible.Attributes?["fertilizerProps"];
        if (farming.AllowFertilize && fertilizerProps != null && fertilizerProps.Exists)
        {
            action = "fertilize";
            return true;
        }

        return false;
    }

    public bool IsAllowedPlacement(
        Block targetBlock,
        BlockPos pos,
        IPlayer player,
        ClaimActivityRule? claimRule,
        EnumAppSide side,
        IWorldAccessor? world,
        out string itemCode)
    {
        FarmingActivityConfig? farming = GetFarmingConfig(claimRule, side);
        if (farming == null)
        {
            itemCode = string.Empty;
            return false;
        }

        return IsAllowedPlacement(targetBlock, pos, player, farming, world, out itemCode);
    }

    public bool IsAllowedPlacement(
        Block targetBlock,
        BlockPos pos,
        IPlayer player,
        FarmingActivityConfig farming,
        IWorldAccessor? world,
        out string itemCode)
    {
        itemCode = string.Empty;
        if (!farming.Enabled || !farming.AllowPlantSeeds || world == null)
        {
            return false;
        }

        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        CollectibleObject? activeCollectible = activeStack?.Collectible;
        itemCode = activeCollectible?.Code?.ToString() ?? string.Empty;
        if (activeCollectible is not ItemPlantableSeed || string.IsNullOrWhiteSpace(itemCode))
        {
            return false;
        }

        Block? activeBlock = activeStack?.Block;
        if (activeBlock == null || !targetBlock.IsReplacableBy(activeBlock))
        {
            return false;
        }

        Block below = world.BlockAccessor.GetBlock(pos.DownCopy(1));
        string belowCode = below.Code?.ToString() ?? string.Empty;
        return MatchesAny(belowCode, farming.AllowedFarmlandCodePrefixes, Array.Empty<string>());
    }

    public bool IsFarmlandTarget(Block block, BlockPos pos, IWorldAccessor? world)
    {
        if (world == null)
        {
            return false;
        }

        if (world.BlockAccessor.GetBlockEntity(pos) is BlockEntityFarmland)
        {
            return true;
        }

        return block is BlockCrop && world.BlockAccessor.GetBlockEntity(pos.DownCopy(1)) is BlockEntityFarmland;
    }

    public bool IsAllowedCrop(
        Block block,
        BlockPos pos,
        ClaimActivityRule? claimRule,
        EnumAppSide side,
        IWorldAccessor? world,
        out string blockCode,
        out bool isRipe)
    {
        blockCode = block.Code?.ToString() ?? string.Empty;
        isRipe = false;
        if (block is not BlockCrop || block.CropProps == null)
        {
            return false;
        }

        FarmingActivityConfig? farming = claimRule?.Activities.Farming;
        if (side == EnumAppSide.Server && farming == null)
        {
            return false;
        }

        string[] prefixes = farming?.AllowedCropCodePrefixes ?? Array.Empty<string>();
        string[] exactCodes = farming?.AllowedCropCodes ?? Array.Empty<string>();
        string[] deniedPrefixes = farming?.DeniedCropCodePrefixes ?? Array.Empty<string>();
        string[] deniedCodes = farming?.DeniedCropCodes ?? Array.Empty<string>();
        if (MatchesAny(blockCode, deniedPrefixes, deniedCodes) || !MatchesAny(blockCode, prefixes, exactCodes))
        {
            return false;
        }

        if (farming?.RequireCropOnFarmland ?? true)
        {
            if (world == null)
            {
                return false;
            }

            Block below = world.BlockAccessor.GetBlock(pos.DownCopy(1));
            string belowCode = below.Code?.ToString() ?? string.Empty;
            string[] farmlandPrefixes = farming?.AllowedFarmlandCodePrefixes ?? Array.Empty<string>();
            if (!MatchesAny(belowCode, farmlandPrefixes, Array.Empty<string>()))
            {
                return false;
            }
        }

        int currentStage = GetCropStage(block);
        isRipe = currentStage >= block.CropProps.GrowthStages;

        if (side == EnumAppSide.Client)
        {
            return true;
        }

        return isRipe || (farming?.AllowBreakUnripeCrops ?? false);
    }

    private static FarmingActivityConfig? GetFarmingConfig(ClaimActivityRule? claimRule, EnumAppSide side)
    {
        return claimRule?.Activities.Farming ?? (side == EnumAppSide.Client ? new FarmingActivityConfig() : null);
    }

    private static int GetCropStage(Block block)
    {
        string lastPart = block.LastCodePart(0);
        return int.TryParse(lastPart, out int stage) ? stage : 0;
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
