using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace ClaimActivityPermissions;

internal sealed class SignWritingService
{
    private readonly System.Func<ICoreServerAPI?> serverApi;
    private readonly System.Func<bool> shouldLog;
    private readonly System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findClaimRuleMatchesForPosition;
    private readonly System.Func<LandClaim, IServerPlayer, bool> hasUseAccess;
    private readonly System.Action<IServerPlayer, string, string, BlockPos, string> logDenied;
    private readonly SignWritingProtectionStore protectionStore;

    public SignWritingService(
        System.Func<ICoreServerAPI?> serverApi,
        System.Func<bool> shouldLog,
        System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findClaimRuleMatchesForPosition,
        System.Func<LandClaim, IServerPlayer, bool> hasUseAccess,
        System.Action<IServerPlayer, string, string, BlockPos, string> logDenied,
        SignWritingProtectionStore protectionStore)
    {
        this.serverApi = serverApi;
        this.shouldLog = shouldLog;
        this.findClaimRuleMatchesForPosition = findClaimRuleMatchesForPosition;
        this.hasUseAccess = hasUseAccess;
        this.logDenied = logDenied;
        this.protectionStore = protectionStore;
    }

    public bool TryHandleSignPacket(BlockEntitySign sign, IPlayer player, int packetid, byte[] data)
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null || player is not IServerPlayer serverPlayer)
        {
            return true;
        }

        if (packetid != 1002)
        {
            return true;
        }

        BlockPos pos = sign.Pos;
        SignWritingActivityConfig? signWriting = null;
        ClaimActivityRule? claimRule = null;
        string blockCode = sign.Block?.Code?.ToString() ?? string.Empty;
        foreach (ClaimRuleMatch match in findClaimRuleMatchesForPosition(pos))
        {
            SignWritingActivityConfig candidate = match.Rule.Activities.SignWriting;
            if (!candidate.Enabled || !candidate.AllowEditAllowedSigns)
            {
                continue;
            }

            if (!SignWritingActivityHandler.IsAllowedBlockCode(blockCode, candidate))
            {
                continue;
            }

            signWriting = candidate;
            claimRule = match.Rule;
            break;
        }

        if (signWriting == null || claimRule == null)
        {
            return true;
        }

        bool adminWriter = IsAdminSignWriter(serverPlayer, signWriting);
        if (signWriting.ProtectAdminEditedSigns
            && protectionStore.IsProtected(pos)
            && !adminWriter)
        {
            serverPlayer.SendIngameError(
                "claimactivitypermissions-sign-protected",
                "This sign is protected by an administrator.");
            return false;
        }

        if (adminWriter && sapi.World.Claims.TryAccess(player, pos, EnumBlockAccessFlags.Use))
        {
            return true;
        }

        if (!serverPlayer.HasPrivilege(signWriting.PrivilegeCode) && !adminWriter)
        {
            logDenied(serverPlayer, "sign writing", blockCode, pos, $"missing privilege '{signWriting.PrivilegeCode}'");
            serverPlayer.SendIngameError(
                "claimactivitypermissions-sign-nopermission",
                "You do not have permission to edit signs in this claim.");
            return false;
        }

        if (signWriting.RequireUseAccess)
        {
            LandClaim[] claims = sapi.World.Claims.Get(pos) ?? Array.Empty<LandClaim>();
            if (!claims.Any(claim => hasUseAccess(claim, serverPlayer)))
            {
                logDenied(serverPlayer, "sign writing", blockCode, pos, "missing vanilla Use access");
                serverPlayer.SendIngameError(
                    "claimactivitypermissions-sign-nouse",
                    "You need use access in this claim to edit signs.");
                return false;
            }
        }

        EditSignPacket editSignPacket = SerializerUtil.Deserialize<EditSignPacket>(data);
        AccessTools.Field(typeof(BlockEntitySign), "fontSize")?.SetValue(sign, editSignPacket.FontSize);
        sign.SetText(editSignPacket.Text);
        TryReturnSignPigment(sapi, sign, serverPlayer);

        if (adminWriter && signWriting.ProtectAdminEditedSigns)
        {
            protectionStore.Protect(pos, serverPlayer, blockCode, claimRule.Name);
        }

        if (shouldLog())
        {
            sapi.Logger.Notification(
                "[ClaimActivityPermissions] {0} edited sign {1} at {2}/{3}/{4} using delegated privilege ''{5}''. Claim rule: {6}. Protected: {7}.",
                serverPlayer.PlayerName,
                blockCode,
                pos.X,
                pos.Y,
                pos.Z,
                signWriting.PrivilegeCode,
                claimRule.Name,
                protectionStore.IsProtected(pos));
        }

        return false;
    }

    public void MarkAdminEditedSignAfterVanillaSave(BlockEntitySign sign, IPlayer player, int packetid)
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null || packetid != 1002 || player is not IServerPlayer serverPlayer)
        {
            return;
        }

        SignWritingActivityConfig? signWriting = FindSignWritingConfig(sign.Pos, sign.Block?.Code?.ToString() ?? string.Empty);
        if (signWriting == null || !signWriting.Enabled || !signWriting.ProtectAdminEditedSigns)
        {
            return;
        }

        if (!IsAdminSignWriter(serverPlayer, signWriting))
        {
            return;
        }

        protectionStore.Protect(sign.Pos, serverPlayer, sign.Block?.Code?.ToString() ?? string.Empty, "vanilla-save");
    }

    private SignWritingActivityConfig? FindSignWritingConfig(BlockPos pos, string blockCode)
    {
        foreach (ClaimRuleMatch match in findClaimRuleMatchesForPosition(pos))
        {
            SignWritingActivityConfig candidate = match.Rule.Activities.SignWriting;
            if (!candidate.Enabled)
            {
                continue;
            }

            if (SignWritingActivityHandler.IsAllowedBlockCode(blockCode, candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static bool IsAdminSignWriter(IServerPlayer player, SignWritingActivityConfig signWriting)
    {
        foreach (string privilege in signWriting.AdminProtectionPrivileges)
        {
            if (!string.IsNullOrWhiteSpace(privilege) && player.HasPrivilege(privilege))
            {
                return true;
            }
        }

        return false;
    }

    private static void TryReturnSignPigment(ICoreServerAPI sapi, BlockEntitySign sign, IServerPlayer player)
    {
        if (sapi.World.Rand.NextDouble() >= 0.85)
        {
            return;
        }

        object? value = AccessTools.Field(typeof(BlockEntitySign), "tempStack")?.GetValue(sign);
        if (value is ItemStack tempStack)
        {
            player.InventoryManager.TryGiveItemstack(tempStack, false);
        }
    }
}
