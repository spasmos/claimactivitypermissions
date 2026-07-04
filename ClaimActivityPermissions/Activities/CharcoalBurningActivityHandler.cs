using Vintagestory.API.Common;

namespace ClaimActivityPermissions;

internal sealed class CharcoalBurningActivityHandler
{
    public const string ActivityCode = "charcoal burning";

    public ActivityDecision Evaluate(ActivityBlockContext context)
    {
        if (context.AccessType != EnumBlockAccessFlags.BuildOrBreak && context.AccessType != EnumBlockAccessFlags.Use)
        {
            return ActivityDecision.Pass;
        }

        CharcoalBurningActivityConfig? charcoalBurning = context.Rule?.Activities.CharcoalBurning
            ?? (context.Side == EnumAppSide.Client ? new CharcoalBurningActivityConfig() : null);

        if (IsAllowedBlock(context.Block, charcoalBurning, out string blockCode))
        {
            return ActivityDecision.Allow(ActivityCode, blockCode);
        }

        return IsAllowedItem(context.Player, charcoalBurning, out string itemCode)
            ? ActivityDecision.Allow(ActivityCode, itemCode, isPlacement: true)
            : ActivityDecision.Pass;
    }

    public bool IsAllowedBlock(Block block, ClaimActivityRule? claimRule, EnumAppSide side, out string blockCode)
    {
        CharcoalBurningActivityConfig? charcoalBurning = claimRule?.Activities.CharcoalBurning
            ?? (side == EnumAppSide.Client ? new CharcoalBurningActivityConfig() : null);

        return IsAllowedBlock(block, charcoalBurning, out blockCode);
    }

    public static bool IsAllowedBlock(Block block, CharcoalBurningActivityConfig? charcoalBurning, out string blockCode)
    {
        blockCode = block.Code?.ToString() ?? string.Empty;
        if (charcoalBurning == null || !charcoalBurning.Enabled)
        {
            return false;
        }

        if (MatchesAny(blockCode, charcoalBurning.DeniedBlockCodePrefixes, charcoalBurning.DeniedBlockCodes))
        {
            return false;
        }

        return MatchesAny(blockCode, charcoalBurning.AllowedBlockCodePrefixes, charcoalBurning.AllowedBlockCodes);
    }

    public static bool IsAllowedItem(IPlayer player, CharcoalBurningActivityConfig? charcoalBurning, out string code)
    {
        code = string.Empty;
        if (charcoalBurning == null || !charcoalBurning.Enabled || !charcoalBurning.AllowPlaceAllowedItems)
        {
            return false;
        }

        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        code = activeStack?.Collectible?.Code?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        if (MatchesAny(code, charcoalBurning.DeniedItemCodePrefixes, charcoalBurning.DeniedItemCodes))
        {
            return false;
        }

        return MatchesAny(code, charcoalBurning.AllowedItemCodePrefixes, charcoalBurning.AllowedItemCodes);
    }

    public static bool IsClientCandidateBlock(Block block)
    {
        string blockCode = block.Code?.ToString() ?? string.Empty;
        return blockCode.StartsWith("game:firewoodpile", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:charcoalpit", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:charcoalpile-", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:packeddirt", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsClientCandidateActiveCode(IPlayer player)
    {
        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        string code = activeStack?.Collectible?.Code?.ToString() ?? string.Empty;
        return code.StartsWith("game:firewood", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("game:packeddirt", StringComparison.OrdinalIgnoreCase)
            || code.StartsWith("game:soil-", StringComparison.OrdinalIgnoreCase);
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
