using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace ClaimActivityPermissions;

internal sealed class ReinforcementService
{
    private readonly ReinforcementActivityHandler reinforcementHandler = new();
    private readonly System.Func<ICoreServerAPI?> serverApi;
    private readonly System.Func<bool> shouldLog;
    private readonly System.Func<IEnumerable<LandClaim>, IEnumerable<ClaimRuleMatch>> findClaimRuleMatches;

    public ReinforcementService(
        System.Func<ICoreServerAPI?> serverApi,
        System.Func<bool> shouldLog,
        System.Func<IEnumerable<LandClaim>, IEnumerable<ClaimRuleMatch>> findClaimRuleMatches)
    {
        this.serverApi = serverApi;
        this.shouldLog = shouldLog;
        this.findClaimRuleMatches = findClaimRuleMatches;
    }

    public bool TryHandleClaimReinforcement(
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        ref EnumHandHandling handling)
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null || byEntity is not EntityPlayer entityPlayer || entityPlayer.Player is not IServerPlayer player)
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

        Block block = sapi.World.BlockAccessor.GetBlock(pos);
        List<ClaimRuleMatch> claimRuleMatches = findClaimRuleMatches(claims).ToList();
        ReinforcementRuleDecision reinforcementDecision = reinforcementHandler.Evaluate(block, claimRuleMatches);
        if (reinforcementDecision.Status == ReinforcementRuleStatus.Denied)
        {
            player.SendIngameError("claimactivitypermissions-reinforcement-block", "This block type cannot be reinforced with delegated permissions.");
            handling = EnumHandHandling.PreventDefault;
            return false;
        }

        if (!reinforcementDecision.IsAllowed)
        {
            if (reinforcementHandler.HasEnabledRule(claimRuleMatches))
            {
                player.SendIngameError("claimactivitypermissions-reinforcement-block", "This block type cannot be reinforced with delegated permissions.");
                handling = EnumHandHandling.PreventDefault;
                return false;
            }

            return true;
        }

        string blockCode = reinforcementDecision.BlockCode;
        ClaimActivityRule? claimRule = reinforcementDecision.Rule;
        ReinforcementActivityConfig reinforcement = reinforcementDecision.Config!;
        if (!player.HasPrivilege(reinforcement.PrivilegeCode))
        {
            return true;
        }

        if (reinforcement.RequireUseAccess && sapi.World.Claims.TestAccess(player, pos, EnumBlockAccessFlags.Use) != EnumWorldAccessResponse.Granted)
        {
            player.SendIngameError("claimactivitypermissions-reinforcement-nouse", "You need use access in this claim to reinforce this block.");
            handling = EnumHandHandling.PreventDefault;
            return false;
        }

        if (!block.HasBehavior<BlockBehaviorReinforcable>(false))
        {
            player.SendIngameError("notreinforcable", "This block can not be reinforced!");
            handling = EnumHandHandling.PreventDefault;
            return false;
        }

        ModSystemBlockReinforcement reinforcementSystem = sapi.ModLoader.GetModSystem<ModSystemBlockReinforcement>(true);
        ItemSlot reinforcementMaterialSlot = reinforcementSystem.FindResourceForReinforcing(player);
        if (reinforcementMaterialSlot == null)
        {
            handling = EnumHandHandling.PreventDefault;
            return false;
        }

        JsonObject? reinforcementStrength = reinforcementMaterialSlot.Itemstack?.ItemAttributes?["reinforcementStrength"];
        int strength = reinforcementStrength?.AsInt(0) ?? 0;
        int toolMode = slot.Itemstack?.Attributes.GetInt("toolMode", 0) ?? 0;
        int groupUid = 0;
        PlayerGroupMembership[] groups = player.GetGroups();
        if (toolMode > 0 && toolMode - 1 < groups.Length)
        {
            groupUid = groups[toolMode - 1].GroupUid;
        }

        bool strengthened = groupUid > 0
            ? reinforcementSystem.StrengthenBlock(pos, player, strength, groupUid)
            : reinforcementSystem.StrengthenBlock(pos, player, strength);

        if (!strengthened)
        {
            player.SendIngameError("alreadyreinforced", "Cannot reinforce block, it's already reinforced!");
            handling = EnumHandHandling.PreventDefault;
            return false;
        }

        reinforcementMaterialSlot.TakeOut(1);
        reinforcementMaterialSlot.MarkDirty();
        sapi.World.PlaySoundAt(new AssetLocation("sounds/tool/reinforce"), pos, 0.0, null, true, 32f, 1f);
        handling = EnumHandHandling.PreventDefault;

        if (shouldLog())
        {
            sapi.Logger.Notification(
                "[ClaimActivityPermissions] {0} reinforced {1} at {2}/{3}/{4} using delegated privilege '{5}'. Claim rule: {6}.",
                player.PlayerName,
                blockCode,
                pos.X,
                pos.Y,
                pos.Z,
                reinforcement.PrivilegeCode,
                claimRule?.Name ?? "unknown");
        }

        return false;
    }
}
