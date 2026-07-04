using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ClaimActivityPermissions;

internal sealed class InteractionRestrictionService
{
    private static readonly string[] DefaultBlockPickupBypassPrivileges = { "root", "controlserver" };

    private readonly System.Func<ICoreAPI?> coreApi;
    private readonly System.Func<ICoreServerAPI?> serverApi;
    private readonly System.Func<bool> shouldLog;
    private readonly System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findClaimRuleMatchesForPosition;
    private readonly System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findClientClaimRuleMatchesForPosition;

    public InteractionRestrictionService(
        System.Func<ICoreAPI?> coreApi,
        System.Func<ICoreServerAPI?> serverApi,
        System.Func<bool> shouldLog,
        System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findClaimRuleMatchesForPosition,
        System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findClientClaimRuleMatchesForPosition)
    {
        this.coreApi = coreApi;
        this.serverApi = serverApi;
        this.shouldLog = shouldLog;
        this.findClaimRuleMatchesForPosition = findClaimRuleMatchesForPosition;
        this.findClientClaimRuleMatchesForPosition = findClientClaimRuleMatchesForPosition;
    }

    public bool TryDenyConfiguredBlockPickup(IPlayer player, BlockPos pos, Block block)
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null || player is not IServerPlayer serverPlayer)
        {
            return false;
        }

        string blockCode = block.Code?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(blockCode))
        {
            return false;
        }

        foreach (ClaimRuleMatch match in findClaimRuleMatchesForPosition(pos))
        {
            if (!InteractionRestrictionsHandler.IsBlockPickupRestrictedByRule(blockCode, match.Rule, out BlockPickupRestrictionConfig pickup))
            {
                continue;
            }

            if (HasAnyPrivilege(serverPlayer, pickup.BypassPrivileges))
            {
                if (shouldLog())
                {
                    sapi.Logger.Notification(
                        "[ClaimActivityPermissions] {0} bypassed pickup restriction for {1} at {2}/{3}/{4}. Claim rule: {5}.",
                        serverPlayer.PlayerName,
                        blockCode,
                        pos.X,
                        pos.Y,
                        pos.Z,
                        match.Rule.Name);
                }

                return false;
            }

            serverPlayer.SendIngameError(
                "claimactivitypermissionsblockedpickup",
                "This object cannot be picked up here.");

            if (shouldLog())
            {
                sapi.Logger.Notification(
                    "[ClaimActivityPermissions] Denied pickup of {0} for {1} at {2}/{3}/{4}. Claim rule: {5}.",
                    blockCode,
                    serverPlayer.PlayerName,
                    pos.X,
                    pos.Y,
                    pos.Z,
                    match.Rule.Name);
            }

            return true;
        }

        return false;
    }

    public bool ShouldBlockClientPickupPrediction(IPlayer player, BlockPos pos, Block block)
    {
        ICoreAPI? api = coreApi();
        if (api?.Side != EnumAppSide.Client || player == null || pos == null)
        {
            return false;
        }

        string blockCode = block.Code?.ToString() ?? string.Empty;
        if (!InteractionRestrictionsHandler.IsDefaultClientPickupCandidate(block))
        {
            return false;
        }

        if (InteractionRestrictionsHandler.IsCeramicBroodPot(blockCode))
        {
            return !HasAnyPrivilege(player, DefaultBlockPickupBypassPrivileges);
        }

        foreach (ClaimRuleMatch match in findClientClaimRuleMatchesForPosition(pos))
        {
            if (InteractionRestrictionsHandler.IsBlockPickupRestrictedByRule(blockCode, match.Rule, out _))
            {
                return true;
            }
        }

        return !api.World.Claims.TryAccess(player, pos, EnumBlockAccessFlags.BuildOrBreak);
    }

    public static bool IsWholeCeramicBroodPotPickupAttempt(object blockEntity, IPlayer player)
    {
        if (player.InventoryManager?.ActiveHotbarSlot?.Empty != true)
        {
            return false;
        }

        var inventoryField = AccessTools.Field(blockEntity.GetType(), "inv");
        if (inventoryField?.GetValue(blockEntity) is not InventoryBase inventory || inventory.Count <= 0)
        {
            return false;
        }

        return inventory[0].Empty;
    }

    private static bool HasAnyPrivilege(IServerPlayer player, string[] privileges)
    {
        foreach (string privilege in privileges)
        {
            if (!string.IsNullOrWhiteSpace(privilege) && player.HasPrivilege(privilege))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasAnyPrivilege(IPlayer player, string[] privileges)
    {
        foreach (string privilege in privileges)
        {
            if (!string.IsNullOrWhiteSpace(privilege) && player.HasPrivilege(privilege))
            {
                return true;
            }
        }

        return false;
    }
}
