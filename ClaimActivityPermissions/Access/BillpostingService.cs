using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ClaimActivityPermissions;

internal sealed class BillpostingService
{
    private readonly System.Func<ICoreServerAPI?> serverApi;
    private readonly System.Func<bool> shouldLog;
    private readonly System.Func<IEnumerable<LandClaim>, IEnumerable<ClaimRuleMatch>> findClaimRuleMatches;

    public BillpostingService(
        System.Func<ICoreServerAPI?> serverApi,
        System.Func<bool> shouldLog,
        System.Func<IEnumerable<LandClaim>, IEnumerable<ClaimRuleMatch>> findClaimRuleMatches)
    {
        this.serverApi = serverApi;
        this.shouldLog = shouldLog;
        this.findClaimRuleMatches = findClaimRuleMatches;
    }

    public bool TryHandleBillposting(
        object billpostableBehavior,
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        ref EnumHandHandling handHandling,
        ref EnumHandling handling)
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null || byEntity is not EntityPlayer entityPlayer || entityPlayer.Player is not IServerPlayer player)
        {
            return true;
        }

        if (!byEntity.Controls.CtrlKey || slot.Itemstack == null || blockSel.Face == null)
        {
            return true;
        }

        if (!blockSel.Face.IsHorizontal)
        {
            return true;
        }

        BlockPos pos = blockSel.Position;
        LandClaim[] claims = sapi.World.Claims.Get(pos) ?? Array.Empty<LandClaim>();
        if (claims.Length == 0)
        {
            return true;
        }

        if (sapi.World.Claims.TestAccess(player, pos, EnumBlockAccessFlags.BuildOrBreak) == EnumWorldAccessResponse.Granted)
        {
            return true;
        }

        string entityCode = AccessTools.Field(billpostableBehavior.GetType(), "entityCode")?.GetValue(billpostableBehavior) as string ?? string.Empty;
        if (string.IsNullOrWhiteSpace(entityCode))
        {
            return PreventBillposting(player, ref handHandling, ref handling, "This parchment cannot be posted here.");
        }

        ClaimActivityRule? claimRule = null;
        MaintenanceActivityConfig? maintenance = null;
        foreach (ClaimRuleMatch match in findClaimRuleMatches(claims))
        {
            MaintenanceActivityConfig candidate = match.Rule.Activities.Maintenance;
            if (!candidate.Enabled || !candidate.AllowBillposting)
            {
                continue;
            }

            if (!MatchesAnyExact(entityCode, candidate.AllowedBillpostingEntityCodes))
            {
                continue;
            }

            claimRule = match.Rule;
            maintenance = candidate;
            break;
        }

        if (maintenance == null || !maintenance.Enabled || !maintenance.AllowBillposting)
        {
            return PreventBillposting(player, ref handHandling, ref handling, "Billposting is not enabled for delegated maintenance in this claim.");
        }

        if (!player.HasPrivilege(maintenance.PrivilegeCode))
        {
            return PreventBillposting(player, ref handHandling, ref handling, "You do not have permission to post parchments in this claim.");
        }

        if (maintenance.RequireUseAccess && sapi.World.Claims.TestAccess(player, pos, EnumBlockAccessFlags.Use) != EnumWorldAccessResponse.Granted)
        {
            return PreventBillposting(player, ref handHandling, ref handling, "You need use access in this claim to post parchments.");
        }

        float yOffset = 0f;
        object? yOffsetValue = AccessTools.Field(billpostableBehavior.GetType(), "yOffset")?.GetValue(billpostableBehavior);
        if (yOffsetValue is float yOffsetFloat)
        {
            yOffset = yOffsetFloat;
        }

        EntityProperties? entityType = sapi.World.GetEntityType(new AssetLocation(entityCode));
        if (entityType == null)
        {
            return PreventBillposting(player, ref handHandling, ref handling, "This billposting entity type could not be found.");
        }

        Entity billpost = sapi.World.ClassRegistry.CreateEntity(entityType);
        billpost.Pos.SetPos(blockSel.FullPosition.AddCopy(new Vec3f(0f, yOffset, 0f)));
        billpost.Pos.Yaw = (float)blockSel.Face.HorizontalAngleIndex * GameMath.PIHALF;
        sapi.World.SpawnEntity(billpost);

        TreeAttribute watched = (TreeAttribute)billpost.WatchedAttributes;
        watched.SetString("text", slot.Itemstack.Attributes.GetString("text", string.Empty));
        watched.SetString("title", slot.Itemstack.Attributes.GetString("title", string.Empty));
        watched.SetString("signedby", slot.Itemstack.Attributes.GetString("signedby", string.Empty));
        watched.SetString("signedbyuid", slot.Itemstack.Attributes.GetString("signedbyuid", string.Empty));

        ItemStack dropStack = slot.TakeOut(1);
        watched.SetItemstack("billpostdropstack", dropStack.Clone());
        watched.SetBytes("billpostdropstackbytes", dropStack.ToBytes());
        billpost.WatchedAttributes.MarkAllDirty();

        handHandling = EnumHandHandling.PreventDefault;
        handling = EnumHandling.PreventDefault;

        if (shouldLog())
        {
            sapi.Logger.Notification(
                "[ClaimActivityPermissions] {0} posted {1} at {2}/{3}/{4} using delegated maintenance privilege '{5}'. Claim rule: {6}.",
                player.PlayerName,
                entityCode,
                pos.X,
                pos.Y,
                pos.Z,
                maintenance.PrivilegeCode,
                claimRule?.Name ?? "unknown");
        }

        return false;
    }

    private static bool PreventBillposting(IServerPlayer player, ref EnumHandHandling handHandling, ref EnumHandling handling, string message)
    {
        player.SendIngameError("claimactivitypermissions-billposting", message);
        handHandling = EnumHandHandling.PreventDefault;
        handling = EnumHandling.PreventDefault;
        return false;
    }

    private static bool MatchesAnyExact(string code, IEnumerable<string> exactCodes)
    {
        foreach (string exact in exactCodes)
        {
            if (code.Equals(exact, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
