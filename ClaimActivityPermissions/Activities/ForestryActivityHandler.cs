using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace ClaimActivityPermissions;

internal sealed class ForestryActivityHandler
{
    public const string ActivityCode = "forestry";

    public ActivityDecision Evaluate(ActivityBlockContext context)
    {
        if (context.AccessType != EnumBlockAccessFlags.BuildOrBreak)
        {
            return ActivityDecision.Pass;
        }

        ForestryActivityConfig? forestry = context.Rule?.Activities.Forestry
            ?? (context.Side == EnumAppSide.Client ? new ForestryActivityConfig() : null);

        if (IsAllowedBlock(context.Block, forestry, out string blockCode))
        {
            return ActivityDecision.Allow(ActivityCode, blockCode);
        }

        return IsAllowedPlacement(context.Block, context.Position, context.Player, context.World, forestry, out string placementCode)
            ? ActivityDecision.Allow(ActivityCode, placementCode, isPlacement: true)
            : ActivityDecision.Pass;
    }

    public bool IsAllowedBlock(Block block, ClaimActivityRule? claimRule, EnumAppSide side, out string blockCode)
    {
        ForestryActivityConfig? forestry = claimRule?.Activities.Forestry
            ?? (side == EnumAppSide.Client ? new ForestryActivityConfig() : null);

        return IsAllowedBlock(block, forestry, out blockCode);
    }

    public bool IsAllowedPlacement(
        Block targetBlock,
        BlockPos? pos,
        IPlayer player,
        IWorldAccessor? world,
        ClaimActivityRule? claimRule,
        EnumAppSide side,
        out string blockCode)
    {
        ForestryActivityConfig? forestry = claimRule?.Activities.Forestry
            ?? (side == EnumAppSide.Client ? new ForestryActivityConfig() : null);

        return IsAllowedPlacement(targetBlock, pos, player, world, forestry, out blockCode);
    }

    public static bool IsAllowedBlock(Block block, ForestryActivityConfig? forestry, out string blockCode)
    {
        blockCode = block.Code?.ToString() ?? string.Empty;
        if (forestry == null || !forestry.Enabled || !forestry.AllowBreakAllowedBlocks)
        {
            return false;
        }

        if (MatchesAny(blockCode, forestry.DeniedBlockCodePrefixes, forestry.DeniedBlockCodes))
        {
            return false;
        }

        return MatchesAny(blockCode, forestry.AllowedBlockCodePrefixes, forestry.AllowedBlockCodes);
    }

    public static bool IsAllowedPlacement(
        Block targetBlock,
        BlockPos? pos,
        IPlayer player,
        IWorldAccessor? world,
        ForestryActivityConfig? forestry,
        out string blockCode)
    {
        blockCode = string.Empty;
        if (forestry == null || !forestry.Enabled || !forestry.AllowPlantTreeSeeds)
        {
            return false;
        }

        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        Block? activeBlock = activeStack?.Block;
        string activeCode = activeStack?.Collectible?.Code?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(activeCode))
        {
            return false;
        }

        string treeSeedSaplingCode = GetTreeSeedSaplingCode(activeStack);
        if (!string.IsNullOrWhiteSpace(treeSeedSaplingCode))
        {
            bool canPlantOnTarget = targetBlock.Fertility > 0;
            if (!canPlantOnTarget && world != null && pos != null)
            {
                Block belowBlock = world.BlockAccessor.GetBlock(pos.DownCopy(1));
                canPlantOnTarget = belowBlock.Fertility > 0;
            }

            if (!canPlantOnTarget)
            {
                return false;
            }

            blockCode = treeSeedSaplingCode;
            if (MatchesAny(blockCode, forestry.DeniedPlantableCodePrefixes, forestry.DeniedPlantableCodes))
            {
                return false;
            }

            if (MatchesAny(blockCode, forestry.AllowedPlantableCodePrefixes, forestry.AllowedPlantableCodes))
            {
                return true;
            }

            blockCode = activeCode;
            if (MatchesAny(blockCode, forestry.DeniedPlantableCodePrefixes, forestry.DeniedPlantableCodes))
            {
                return false;
            }

            return MatchesAny(blockCode, forestry.AllowedPlantableCodePrefixes, forestry.AllowedPlantableCodes);
        }

        if (activeBlock == null || !targetBlock.IsReplacableBy(activeBlock))
        {
            return false;
        }

        blockCode = activeBlock.Code?.ToString() ?? activeCode;
        if (MatchesAny(blockCode, forestry.DeniedPlantableCodePrefixes, forestry.DeniedPlantableCodes))
        {
            return false;
        }

        if (MatchesAny(blockCode, forestry.AllowedPlantableCodePrefixes, forestry.AllowedPlantableCodes))
        {
            return true;
        }

        blockCode = activeCode;
        if (MatchesAny(blockCode, forestry.DeniedPlantableCodePrefixes, forestry.DeniedPlantableCodes))
        {
            return false;
        }

        if (MatchesAny(blockCode, forestry.AllowedPlantableCodePrefixes, forestry.AllowedPlantableCodes))
        {
            return true;
        }

        return activeBlock.EntityClass == "Sapling";
    }

    public static bool IsClientCandidateBlock(Block block)
    {
        string blockCode = block.Code?.ToString() ?? string.Empty;
        return blockCode.StartsWith("game:log-", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:debarkedlog-", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:rottenlog-", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:leaves-", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:leavesbranchy-", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:sapling-", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetTreeSeedSaplingCode(ItemStack? activeStack)
    {
        string path = activeStack?.Collectible?.Code?.Path ?? string.Empty;
        if (!path.StartsWith("treeseed-", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        string domain = activeStack?.Collectible?.Code?.Domain ?? "game";
        string treeType = path["treeseed-".Length..];
        return $"{domain}:sapling-{treeType}-free";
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
