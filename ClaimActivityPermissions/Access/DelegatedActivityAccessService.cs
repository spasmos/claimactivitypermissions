using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ClaimActivityPermissions;

internal sealed class DelegatedActivityAccessService
{
    private const string NoUseAccessClaimant = "custommessage-claimactivitypermissions-nouse";

    private readonly System.Func<ICoreServerAPI?> serverApi;
    private readonly System.Func<bool> shouldLog;
    private readonly System.Func<LandClaim?, BlockPos, IServerPlayer, bool> hasUseAccess;

    public DelegatedActivityAccessService(
        System.Func<ICoreServerAPI?> serverApi,
        System.Func<bool> shouldLog,
        System.Func<LandClaim?, BlockPos, IServerPlayer, bool> hasUseAccess)
    {
        this.serverApi = serverApi;
        this.shouldLog = shouldLog;
        this.hasUseAccess = hasUseAccess;
    }

    public bool TryAuthorize(
        IServerPlayer player,
        BlockPos pos,
        string activity,
        string code,
        string privilegeCode,
        bool requireUseAccess,
        bool logDenied,
        ref string claimant,
        LandClaim? claim)
    {
        if (!player.HasPrivilege(privilegeCode))
        {
            if (logDenied)
            {
                LogDenied(player, activity, code, pos, $"missing privilege '{privilegeCode}'");
            }

            return false;
        }

        if (requireUseAccess && !hasUseAccess(claim, pos, player))
        {
            if (logDenied)
            {
                LogDenied(player, activity, code, pos, "missing vanilla Use access in claim");
            }

            claimant = NoUseAccessClaimant;
            return false;
        }

        return true;
    }

    public void LogDenied(IServerPlayer player, string activity, string code, BlockPos pos, string reason)
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null || !shouldLog())
        {
            return;
        }

        sapi.Logger.Notification(
            "[ClaimActivityPermissions] Denied delegated {0} for {1} on {2} at {3}/{4}/{5}: {6}.",
            activity,
            player.PlayerName,
            code,
            pos.X,
            pos.Y,
            pos.Z,
            reason);
    }

    public void LogGranted(IServerPlayer player, string activity, string code, BlockPos pos, string privilegeCode, string? ruleName)
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null || !shouldLog())
        {
            return;
        }

        sapi.Logger.Notification(
            "[ClaimActivityPermissions] {0} performed delegated {1} on {2} at {3}/{4}/{5} using privilege ''{6}''. Claim rule: {7}.",
            player.PlayerName,
            activity,
            code,
            pos.X,
            pos.Y,
            pos.Z,
            privilegeCode,
            ruleName ?? "unknown");
    }
}
