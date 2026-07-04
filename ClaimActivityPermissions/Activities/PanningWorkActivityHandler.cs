using Vintagestory.API.Common;

namespace ClaimActivityPermissions;

internal sealed class PanningWorkActivityHandler
{
    public const string ActivityCode = "panning work";

    public ActivityDecision Evaluate(ActivityBlockContext context)
    {
        if (context.AccessType != EnumBlockAccessFlags.BuildOrBreak && context.AccessType != EnumBlockAccessFlags.Use)
        {
            return ActivityDecision.Pass;
        }

        PanningWorkActivityConfig? panningWork = context.Rule?.Activities.PanningWork
            ?? (context.Side == EnumAppSide.Client ? new PanningWorkActivityConfig() : null);

        if (IsAllowedPanTarget(context.Block, context.Player, panningWork, out string targetCode))
        {
            return ActivityDecision.Allow(ActivityCode, targetCode);
        }

        if (IsAllowedBlock(context.Block, panningWork, out string blockCode))
        {
            return ActivityDecision.Allow(ActivityCode, blockCode);
        }

        return IsAllowedPlacement(context.Block, context.Player, panningWork, out string itemCode)
            ? ActivityDecision.Allow(ActivityCode, itemCode, isPlacement: true)
            : ActivityDecision.Pass;
    }

    public static bool IsAllowedBlock(Block block, PanningWorkActivityConfig? panningWork, out string blockCode)
    {
        blockCode = block.Code?.ToString() ?? string.Empty;
        if (panningWork == null || !panningWork.Enabled)
        {
            return false;
        }

        if (panningWork.RequirePannableAttribute && block.Attributes?["pannable"].AsBool(false) != true)
        {
            return false;
        }

        if (MatchesAny(blockCode, panningWork.DeniedBlockCodePrefixes, panningWork.DeniedBlockCodes))
        {
            return false;
        }

        return MatchesAny(blockCode, panningWork.AllowedBlockCodePrefixes, panningWork.AllowedBlockCodes);
    }

    public static bool IsAllowedPlacement(Block targetBlock, IPlayer player, PanningWorkActivityConfig? panningWork, out string itemCode)
    {
        itemCode = string.Empty;
        if (panningWork == null || !panningWork.Enabled)
        {
            return false;
        }

        Block? activeBlock = player.InventoryManager?.ActiveHotbarSlot?.Itemstack?.Block;
        if (activeBlock == null)
        {
            return false;
        }

        if (!targetBlock.IsReplacableBy(activeBlock))
        {
            return false;
        }

        return IsAllowedBlock(activeBlock, panningWork, out itemCode);
    }

    public static bool IsClientCandidateBlock(Block block)
    {
        return block.Attributes?["pannable"].AsBool(false) == true
            || IsClientCandidateCode(block.Code?.ToString() ?? string.Empty);
    }

    public static bool IsClientCandidateActivePlacementCode(IPlayer player)
    {
        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        return activeStack?.Block?.Attributes?["pannable"].AsBool(false) == true
            || IsClientCandidateCode(activeStack?.Collectible?.Code?.ToString() ?? string.Empty)
            || IsClientCandidateCode(activeStack?.Block?.Code?.ToString() ?? string.Empty);
    }

    public static bool IsClientCandidateUse(Block targetBlock, IPlayer player)
    {
        if (HasPan(player) && IsNotLeftClickBreak(player))
        {
            return IsClientCandidateBlock(targetBlock)
                || IsClientCandidatePanTargetBlock(targetBlock);
        }

        return IsClientCandidateBlock(targetBlock);
    }

    public static bool IsAllowedPanTarget(Block targetBlock, IPlayer player, PanningWorkActivityConfig? panningWork, out string targetCode)
    {
        targetCode = targetBlock.Code?.ToString() ?? string.Empty;
        if (panningWork == null || !panningWork.Enabled)
        {
            return false;
        }

        if (!HasPan(player) || !IsNotLeftClickBreak(player))
        {
            return false;
        }

        return IsAllowedPanTargetCode(targetCode, panningWork);
    }

    public static bool IsAllowedPanTargetCode(string targetCode, PanningWorkActivityConfig? panningWork)
    {
        return panningWork?.Enabled == true
            && MatchesAny(targetCode, panningWork.AllowedPanTargetBlockCodePrefixes, panningWork.AllowedPanTargetBlockCodes);
    }

    private static bool HasPan(IPlayer player)
    {
        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        return IsPan(activeStack);
    }

    private static bool IsNotLeftClickBreak(IPlayer player)
    {
        EntityControls? controls = player.Entity?.Controls;
        return controls?.LeftMouseDown != true;
    }

    private static bool IsClientCandidatePanTargetBlock(Block block)
    {
        string code = block.Code?.ToString() ?? string.Empty;
        return code.StartsWith("game:woodenpath-", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("game:planks-", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsPan(ItemStack? stack)
    {
        string code = stack?.Collectible?.Code?.ToString() ?? string.Empty;
        if (!code.StartsWith("game:pan-", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!string.Equals(stack?.Collectible?.GetType().Name, "BlockPan", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return true;
    }

    private static bool IsClientCandidateCode(string code)
    {
        return code.StartsWith("game:sand-", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("game:sandwavy-", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("game:gravel-", StringComparison.OrdinalIgnoreCase)
            || code.Equals("game:bonysoil", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("game:bonysoil-", StringComparison.OrdinalIgnoreCase);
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
