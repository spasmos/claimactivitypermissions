using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ClaimActivityPermissions;

internal sealed class MaintenancePlacementService
{
    private readonly HashSet<string> temporaryMaintenancePlacementAccess = new();
    private readonly System.Func<ICoreAPI?> coreApi;
    private readonly System.Func<ICoreServerAPI?> serverApi;
    private readonly System.Func<bool> shouldLog;
    private readonly System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findClaimRuleMatchesForPosition;
    private readonly System.Func<LandClaim?, BlockPos, IServerPlayer, bool> hasUseAccess;
    private readonly System.Action<IServerPlayer, string, string, BlockPos, string> logDenied;

    public MaintenancePlacementService(
        System.Func<ICoreAPI?> coreApi,
        System.Func<ICoreServerAPI?> serverApi,
        System.Func<bool> shouldLog,
        System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findClaimRuleMatchesForPosition,
        System.Func<LandClaim?, BlockPos, IServerPlayer, bool> hasUseAccess,
        System.Action<IServerPlayer, string, string, BlockPos, string> logDenied)
    {
        this.coreApi = coreApi;
        this.serverApi = serverApi;
        this.shouldLog = shouldLog;
        this.findClaimRuleMatchesForPosition = findClaimRuleMatchesForPosition;
        this.hasUseAccess = hasUseAccess;
        this.logDenied = logDenied;
    }

    public string BeginTemporaryMaintenancePlacementAccess(
        IWorldAccessor world,
        IPlayer player,
        ItemStack itemstack,
        BlockSelection blockSel)
    {
        if (coreApi() == null || player == null || blockSel == null || itemstack?.Block == null)
        {
            return string.Empty;
        }

        string blockCode = itemstack.Block.Code?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(blockCode))
        {
            return string.Empty;
        }

        if (world.Side == EnumAppSide.Client)
        {
            MaintenanceActivityConfig clientMaintenance = new();
            if (!MaintenanceActivityHandler.IsAllowedBlockCode(blockCode, clientMaintenance))
            {
                return string.Empty;
            }

            string clientKey = GetTemporaryMaintenancePlacementAccessKey(player, blockSel.Position);
            temporaryMaintenancePlacementAccess.Add(clientKey);
            return clientKey;
        }

        ICoreServerAPI? sapi = serverApi();
        if (sapi == null || player is not IServerPlayer serverPlayer)
        {
            return string.Empty;
        }

        foreach (ClaimRuleMatch match in findClaimRuleMatchesForPosition(blockSel.Position))
        {
            MaintenanceActivityConfig maintenance = match.Rule.Activities.Maintenance;
            if (!MaintenanceActivityHandler.IsAllowedBlockCode(blockCode, maintenance))
            {
                continue;
            }

            if (!maintenance.AllowBreakAllowedBlocks)
            {
                continue;
            }

            if (!serverPlayer.HasPrivilege(maintenance.PrivilegeCode))
            {
                logDenied(
                    serverPlayer,
                    "maintenance placement",
                    blockCode,
                    blockSel.Position,
                    $"missing privilege '{maintenance.PrivilegeCode}'");
                continue;
            }

            if (maintenance.RequireUseAccess && !hasUseAccess(match.Claim, blockSel.Position, serverPlayer))
            {
                logDenied(
                    serverPlayer,
                    "maintenance placement",
                    blockCode,
                    blockSel.Position,
                    "missing vanilla Use access in claim");
                continue;
            }

            string key = GetTemporaryMaintenancePlacementAccessKey(player, blockSel.Position);
            temporaryMaintenancePlacementAccess.Add(key);

            if (shouldLog())
            {
                sapi.Logger.Notification(
                    "[ClaimActivityPermissions] {0} prepared maintenance placement for {1} at {2}/{3}/{4} using delegated privilege ''{5}''. Claim rule: {6}.",
                    serverPlayer.PlayerName,
                    blockCode,
                    blockSel.Position.X,
                    blockSel.Position.Y,
                    blockSel.Position.Z,
                    maintenance.PrivilegeCode,
                    match.Rule.Name);
            }

            return key;
        }

        return string.Empty;
    }

    public bool TryAuthorizeHeldItemPlacement(
        IPlayer player,
        BlockPos pos,
        ItemStack itemstack,
        out bool allow)
    {
        allow = true;
        if (coreApi() == null || itemstack == null)
        {
            return false;
        }

        ICoreServerAPI? sapi = serverApi();
        if (sapi == null || player is not IServerPlayer serverPlayer)
        {
            return false;
        }

        if (sapi.World.Claims.TestAccess(serverPlayer, pos, EnumBlockAccessFlags.BuildOrBreak) == EnumWorldAccessResponse.Granted)
        {
            return false;
        }

        LandClaim[] claimsAtPosition = sapi.World.Claims.Get(pos) ?? Array.Empty<LandClaim>();
        if (claimsAtPosition.Length == 0)
        {
            return false;
        }

        allow = false;
        List<ClaimRuleMatch> matches = findClaimRuleMatchesForPosition(pos).ToList();
        if (matches.Count == 0)
        {
            return true;
        }

        foreach (ClaimRuleMatch match in matches)
        {
            MaintenanceActivityConfig maintenance = match.Rule.Activities.Maintenance;
            if (!MaintenanceActivityHandler.IsAllowedHeldItemPlacement(player, maintenance, out string itemCode))
            {
                continue;
            }

            Block targetBlock = sapi.World.BlockAccessor.GetBlock(pos);
            if (!MaintenanceActivityHandler.IsHeldItemTargetAllowed(itemCode, targetBlock, maintenance))
            {
                logDenied(
                    serverPlayer,
                    "maintenance held item placement",
                    itemCode,
                    pos,
                    $"target block '{targetBlock.Code}' is not allowed");
                continue;
            }

            if (!maintenance.AllowBreakAllowedBlocks)
            {
                continue;
            }

            if (!serverPlayer.HasPrivilege(maintenance.PrivilegeCode))
            {
                logDenied(
                    serverPlayer,
                    "maintenance held item placement",
                    itemCode,
                    pos,
                    $"missing privilege '{maintenance.PrivilegeCode}'");
                continue;
            }

            if (maintenance.RequireUseAccess && !hasUseAccess(match.Claim, pos, serverPlayer))
            {
                logDenied(
                    serverPlayer,
                    "maintenance held item placement",
                    itemCode,
                    pos,
                    "missing vanilla Use access in claim");
                continue;
            }

            allow = true;

            if (shouldLog())
            {
                sapi.Logger.Notification(
                    "[ClaimActivityPermissions] {0} performed delegated maintenance held item placement for {1} at {2}/{3}/{4} using privilege ''{5}''. Claim rule: {6}.",
                    serverPlayer.PlayerName,
                    itemCode,
                    pos.X,
                    pos.Y,
                    pos.Z,
                    maintenance.PrivilegeCode,
                    match.Rule.Name);
            }

            return true;
        }

        return true;
    }

    public void EndTemporaryMaintenancePlacementAccess(string key)
    {
        temporaryMaintenancePlacementAccess.Remove(key);
    }

    public bool HasTemporaryMaintenancePlacementAccess(IPlayer player, BlockPos pos)
    {
        return temporaryMaintenancePlacementAccess.Contains(GetTemporaryMaintenancePlacementAccessKey(player, pos));
    }

    private static string GetTemporaryMaintenancePlacementAccessKey(IPlayer player, BlockPos pos)
    {
        return $"{player.PlayerUID}:{pos.X}:{pos.Y}:{pos.Z}";
    }
}
