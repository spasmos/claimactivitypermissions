using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace ClaimActivityPermissions;

internal sealed class DirectTryAccessService
{
    private readonly System.Func<ICoreAPI?> api;
    private readonly System.Func<ICoreServerAPI?> serverApi;
    private readonly System.Func<bool> shouldLog;
    private readonly System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findClaimRuleMatches;
    private readonly System.Func<IPlayer, BlockPos, bool> hasTemporaryMaintenancePlacementAccess;
    private readonly ClientAccessPredictionService clientAccessPredictionService;
    private readonly ActivityPermissionEngine activityEngine;
    private readonly DelegatedActivityAccessService delegatedAccess;
    private readonly FarmingActivityHandler farmingHandler;

    public DirectTryAccessService(
        System.Func<ICoreAPI?> api,
        System.Func<ICoreServerAPI?> serverApi,
        System.Func<bool> shouldLog,
        System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findClaimRuleMatches,
        System.Func<IPlayer, BlockPos, bool> hasTemporaryMaintenancePlacementAccess,
        ClientAccessPredictionService clientAccessPredictionService,
        ActivityPermissionEngine activityEngine,
        DelegatedActivityAccessService delegatedAccess,
        FarmingActivityHandler farmingHandler)
    {
        this.api = api;
        this.serverApi = serverApi;
        this.shouldLog = shouldLog;
        this.findClaimRuleMatches = findClaimRuleMatches;
        this.hasTemporaryMaintenancePlacementAccess = hasTemporaryMaintenancePlacementAccess;
        this.clientAccessPredictionService = clientAccessPredictionService;
        this.activityEngine = activityEngine;
        this.delegatedAccess = delegatedAccess;
        this.farmingHandler = farmingHandler;
    }

    public bool TryGrant(
        IPlayer player,
        BlockPos pos,
        EnumBlockAccessFlags accessFlag,
        ref bool result)
    {
        ICoreAPI? coreApi = api();
        if (coreApi == null)
        {
            return true;
        }

        bool isBreakAccess = accessFlag == EnumBlockAccessFlags.BuildOrBreak;
        bool isUseAccess = accessFlag == EnumBlockAccessFlags.Use;
        if (!isBreakAccess && !isUseAccess)
        {
            return true;
        }

        if (isBreakAccess && hasTemporaryMaintenancePlacementAccess(player, pos))
        {
            result = true;
            return false;
        }

        Block block = coreApi.World.BlockAccessor.GetBlock(pos);
        if (coreApi.Side == EnumAppSide.Client)
        {
            if (clientAccessPredictionService.TryGrant(player, pos, block, accessFlag, out _))
            {
                result = true;
                return false;
            }

            return true;
        }

        if (serverApi() == null || player is not IServerPlayer serverPlayer)
        {
            return true;
        }

        List<ClaimRuleMatch> claimRuleMatches = findClaimRuleMatches(pos).ToList();
        if (claimRuleMatches.Count == 0)
        {
            return true;
        }

        if (isBreakAccess && TryGrantActiveLiquidSpillAccess(serverPlayer, pos, claimRuleMatches, ref result))
        {
            return false;
        }

        if (TryGrantDirectFarmingAccess(player, serverPlayer, pos, block, claimRuleMatches, isBreakAccess, isUseAccess, ref result))
        {
            return false;
        }

        if (TryGrantDirectEvaluatedActivityAccess(
            player,
            serverPlayer,
            pos,
            block,
            claimRuleMatches,
            accessFlag,
            isBreakAccess,
            isUseAccess,
            ref result,
            DelegatedActivityKind.Knapping,
            DelegatedActivityKind.Maintenance,
            DelegatedActivityKind.Beekeeping,
            DelegatedActivityKind.Toolsmithing,
            DelegatedActivityKind.PitKilnWork,
            DelegatedActivityKind.CharcoalBurning,
            DelegatedActivityKind.PanningWork,
            DelegatedActivityKind.HarvestProcessing))
        {
            return false;
        }

        if (isBreakAccess
            && TryGrantDirectEvaluatedActivityAccess(
                player,
                serverPlayer,
                pos,
                block,
                claimRuleMatches,
                accessFlag,
                isBreakAccess,
                isUseAccess,
                ref result,
                DelegatedActivityKind.Foraging,
                DelegatedActivityKind.Forestry))
        {
            return false;
        }

        return true;
    }

    private bool TryGrantActiveLiquidSpillAccess(
        IServerPlayer serverPlayer,
        BlockPos pos,
        IReadOnlyList<ClaimRuleMatch> claimRuleMatches,
        ref bool result)
    {
        if (serverPlayer.Entity?.Controls.CtrlKey != true || serverPlayer.Entity.Controls.ShiftKey)
        {
            return false;
        }

        ItemStack? activeStack = serverPlayer.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        if (activeStack?.Collectible is not BlockLiquidContainerBase container)
        {
            return false;
        }

        ItemStack? content = container.GetContent(activeStack);
        WaterTightContainableProps? props = container.GetContentProps(activeStack);
        if (content == null
            || container.GetCurrentLitres(activeStack) <= 0
            || props?.AllowSpill != true
            || props.WhenSpilled == null)
        {
            return false;
        }

        string code = activeStack.Block?.Code?.ToString()
            ?? activeStack.Collectible?.Code?.ToString()
            ?? "liquid-container";

        foreach (ClaimRuleMatch match in claimRuleMatches)
        {
            MaintenanceActivityConfig maintenance = match.Rule.Activities.Maintenance;
            if (!maintenance.Enabled || !maintenance.AllowBreakAllowedBlocks)
            {
                continue;
            }

            string claimant = string.Empty;
            if (!delegatedAccess.TryAuthorize(
                serverPlayer,
                pos,
                "maintenance",
                code,
                maintenance.PrivilegeCode,
                maintenance.RequireUseAccess,
                true,
                ref claimant,
                match.Claim))
            {
                continue;
            }

            LogDirectGranted(serverPlayer, "maintenance liquid spill", code, pos, maintenance.PrivilegeCode, match.Rule.Name);
            result = true;
            return true;
        }

        return false;
    }

    private bool TryGrantDirectFarmingAccess(
        IPlayer player,
        IServerPlayer serverPlayer,
        BlockPos pos,
        Block block,
        IReadOnlyList<ClaimRuleMatch> claimRuleMatches,
        bool isBreakAccess,
        bool isUseAccess,
        ref bool result)
    {
        ICoreAPI? coreApi = api();
        foreach (ClaimRuleMatch match in claimRuleMatches)
        {
            string farmingCode = string.Empty;
            bool isRipe = false;
            string farmingAction = string.Empty;
            bool isCropAccess = isBreakAccess && farmingHandler.IsAllowedCrop(block, pos, match.Rule, EnumAppSide.Server, coreApi?.World, out farmingCode, out isRipe);
            bool isPlantAccess = isBreakAccess && farmingHandler.IsAllowedPlacement(block, pos, player, match.Rule, EnumAppSide.Server, coreApi?.World, out farmingCode);
            bool isUseFarmingAccess = isUseAccess && farmingHandler.IsAllowedUseAccess(block, pos, player, match.Rule, EnumAppSide.Server, coreApi?.World, out farmingAction, out farmingCode);
            if (!isCropAccess && !isPlantAccess && !isUseFarmingAccess)
            {
                continue;
            }

            FarmingActivityConfig farming = match.Rule.Activities.Farming;
            if (isCropAccess && isRipe && !farming.AllowHarvestRipeCrops)
            {
                continue;
            }

            if (isCropAccess && !isRipe && !farming.AllowBreakUnripeCrops)
            {
                continue;
            }

            if (isPlantAccess && !farming.AllowPlantSeeds)
            {
                continue;
            }

            if (isUseFarmingAccess && farmingAction == "plant" && !farming.AllowPlantSeeds)
            {
                continue;
            }

            if (isUseFarmingAccess && farmingAction == "fertilize" && !farming.AllowFertilize)
            {
                continue;
            }

            string claimant = string.Empty;
            if (!delegatedAccess.TryAuthorize(
                serverPlayer,
                pos,
                "farming",
                farmingCode,
                farming.PrivilegeCode,
                farming.RequireUseAccess,
                true,
                ref claimant,
                match.Claim))
            {
                continue;
            }

            delegatedAccess.LogGranted(serverPlayer, "farming", farmingCode, pos, farming.PrivilegeCode, match.Rule.Name);
            result = true;
            return true;
        }

        return false;
    }

    private bool TryGrantDirectEvaluatedActivityAccess(
        IPlayer player,
        IServerPlayer serverPlayer,
        BlockPos pos,
        Block block,
        IReadOnlyList<ClaimRuleMatch> claimRuleMatches,
        EnumBlockAccessFlags accessFlag,
        bool isBreakAccess,
        bool isUseAccess,
        ref bool result,
        params DelegatedActivityKind[] orderedKinds)
    {
        foreach (DelegatedActivityKind kind in orderedKinds)
        {
            if (TryGrantDirectEvaluatedActivityAccess(kind, player, serverPlayer, pos, block, claimRuleMatches, accessFlag, isBreakAccess, isUseAccess, ref result))
            {
                return true;
            }
        }

        return false;
    }

    private bool TryGrantDirectEvaluatedActivityAccess(
        DelegatedActivityKind kind,
        IPlayer player,
        IServerPlayer serverPlayer,
        BlockPos pos,
        Block block,
        IReadOnlyList<ClaimRuleMatch> claimRuleMatches,
        EnumBlockAccessFlags accessFlag,
        bool isBreakAccess,
        bool isUseAccess,
        ref bool result)
    {
        ICoreAPI? coreApi = api();
        foreach (ClaimRuleMatch match in claimRuleMatches)
        {
            if (!activityEngine.TryEvaluateActivity(
                kind,
                player,
                pos,
                block,
                match,
                accessFlag,
                coreApi?.Side ?? EnumAppSide.Server,
                coreApi?.World,
                out ActivityRuleEvaluation evaluation))
            {
                continue;
            }

            if (TryGrantDirectEvaluatedActivityAccess(serverPlayer, pos, evaluation, isBreakAccess, isUseAccess, ref result))
            {
                return true;
            }
        }

        return false;
    }

    private bool TryGrantDirectEvaluatedActivityAccess(
        IServerPlayer serverPlayer,
        BlockPos pos,
        ActivityRuleEvaluation evaluation,
        bool isBreakAccess,
        bool isUseAccess,
        ref bool result)
    {
        ClaimActivityRule rule = evaluation.Match.Rule;
        string blockCode = evaluation.Decision.TargetCode;

        return evaluation.Kind switch
        {
            DelegatedActivityKind.Maintenance => TryGrantDirectActivityAccess(
                serverPlayer,
                pos,
                evaluation.Match,
                "maintenance",
                blockCode,
                rule.Activities.Maintenance.PrivilegeCode,
                rule.Activities.Maintenance.RequireUseAccess,
                rule.Activities.Maintenance.AllowBreakAllowedBlocks,
                rule.Activities.Maintenance.AllowUseAllowedBlocks,
                isBreakAccess,
                isUseAccess,
                ref result),

            DelegatedActivityKind.Knapping => TryGrantDirectActivityAccess(
                serverPlayer,
                pos,
                evaluation.Match,
                "knapping",
                blockCode,
                rule.Activities.Knapping.PrivilegeCode,
                rule.Activities.Knapping.RequireUseAccess,
                true,
                true,
                isBreakAccess,
                isUseAccess,
                ref result),

            DelegatedActivityKind.Beekeeping => TryGrantDirectActivityAccess(
                serverPlayer,
                pos,
                evaluation.Match,
                "beekeeping",
                blockCode,
                rule.Activities.Beekeeping.PrivilegeCode,
                rule.Activities.Beekeeping.RequireUseAccess,
                rule.Activities.Beekeeping.AllowBreakAllowedBlocks
                    || (evaluation.Decision.IsPlacement && rule.Activities.Beekeeping.AllowPlaceAllowedBlocks),
                rule.Activities.Beekeeping.AllowUseAllowedBlocks,
                isBreakAccess,
                isUseAccess,
                ref result),

            DelegatedActivityKind.Toolsmithing => TryGrantDirectActivityAccess(
                serverPlayer,
                pos,
                evaluation.Match,
                "toolsmithing",
                blockCode,
                rule.Activities.Toolsmithing.PrivilegeCode,
                rule.Activities.Toolsmithing.RequireUseAccess,
                rule.Activities.Toolsmithing.AllowBreakAllowedBlocks
                    || rule.Activities.Toolsmithing.AllowInternalBuildOrBreakAccess,
                rule.Activities.Toolsmithing.AllowUseAllowedBlocks,
                isBreakAccess,
                isUseAccess,
                ref result),

            DelegatedActivityKind.PitKilnWork => TryGrantDirectActivityAccess(
                serverPlayer,
                pos,
                evaluation.Match,
                "pit kiln work",
                blockCode,
                rule.Activities.PitKilnWork.PrivilegeCode,
                rule.Activities.PitKilnWork.RequireUseAccess,
                rule.Activities.PitKilnWork.AllowBreakAllowedBlocks,
                rule.Activities.PitKilnWork.AllowUseAllowedBlocks,
                isBreakAccess,
                isUseAccess,
                ref result),

            DelegatedActivityKind.CharcoalBurning => TryGrantDirectActivityAccess(
                serverPlayer,
                pos,
                evaluation.Match,
                "charcoal burning",
                blockCode,
                rule.Activities.CharcoalBurning.PrivilegeCode,
                rule.Activities.CharcoalBurning.RequireUseAccess,
                rule.Activities.CharcoalBurning.AllowBreakAllowedBlocks,
                rule.Activities.CharcoalBurning.AllowUseAllowedBlocks,
                isBreakAccess,
                isUseAccess,
                ref result),

            DelegatedActivityKind.PanningWork => TryGrantDirectActivityAccess(
                serverPlayer,
                pos,
                evaluation.Match,
                "panning work",
                blockCode,
                rule.Activities.PanningWork.PrivilegeCode,
                rule.Activities.PanningWork.RequireUseAccess,
                PanningWorkActivityHandler.IsAllowedPanTargetCode(blockCode, rule.Activities.PanningWork)
                    || (evaluation.Decision.IsPlacement
                    ? rule.Activities.PanningWork.AllowPlaceAllowedBlocks
                    : rule.Activities.PanningWork.AllowBreakAllowedBlocks),
                PanningWorkActivityHandler.IsAllowedPanTargetCode(blockCode, rule.Activities.PanningWork)
                    || rule.Activities.PanningWork.AllowUseAllowedBlocks,
                isBreakAccess,
                isUseAccess,
                ref result),

            DelegatedActivityKind.HarvestProcessing => TryGrantDirectActivityAccess(
                serverPlayer,
                pos,
                evaluation.Match,
                "harvest processing",
                blockCode,
                rule.Activities.HarvestProcessing.PrivilegeCode,
                rule.Activities.HarvestProcessing.RequireUseAccess,
                evaluation.Decision.IsPlacement
                    ? rule.Activities.HarvestProcessing.AllowPlaceGroundStorables
                    : rule.Activities.HarvestProcessing.AllowBreakGroundStorage,
                rule.Activities.HarvestProcessing.AllowUseGroundStorage,
                isBreakAccess,
                isUseAccess,
                ref result),

            DelegatedActivityKind.Foraging => TryGrantDirectActivityAccess(
                serverPlayer,
                pos,
                evaluation.Match,
                "foraging",
                blockCode,
                rule.Activities.Foraging.PrivilegeCode,
                rule.Activities.Foraging.RequireUseAccess,
                rule.Activities.Foraging.AllowBreakAllowedBlocks,
                false,
                isBreakAccess,
                isUseAccess,
                ref result),

            DelegatedActivityKind.Forestry => TryGrantDirectActivityAccess(
                serverPlayer,
                pos,
                evaluation.Match,
                "forestry",
                blockCode,
                rule.Activities.Forestry.PrivilegeCode,
                rule.Activities.Forestry.RequireUseAccess,
                evaluation.Decision.IsPlacement
                    ? rule.Activities.Forestry.AllowPlantTreeSeeds
                    : rule.Activities.Forestry.AllowBreakAllowedBlocks,
                false,
                isBreakAccess,
                isUseAccess,
                ref result),

            _ => false
        };
    }

    private bool TryGrantDirectActivityAccess(
        IServerPlayer serverPlayer,
        BlockPos pos,
        ClaimRuleMatch match,
        string activity,
        string blockCode,
        string privilegeCode,
        bool requireUseAccess,
        bool allowBreakAccess,
        bool allowUseAccess,
        bool isBreakAccess,
        bool isUseAccess,
        ref bool result)
    {
        if (isBreakAccess && !allowBreakAccess)
        {
            return false;
        }

        if (isUseAccess && !allowUseAccess)
        {
            return false;
        }

        string claimant = string.Empty;
        if (!delegatedAccess.TryAuthorize(
            serverPlayer,
            pos,
            activity,
            blockCode,
            privilegeCode,
            requireUseAccess,
            true,
            ref claimant,
            match.Claim))
        {
            return false;
        }

        LogDirectGranted(serverPlayer, activity, blockCode, pos, privilegeCode, match.Rule.Name);
        result = true;
        return true;
    }

    private void LogDirectGranted(IServerPlayer player, string activity, string code, BlockPos pos, string privilegeCode, string? ruleName)
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null || !shouldLog())
        {
            return;
        }

        sapi.Logger.Notification(
            "[ClaimActivityPermissions] {0} passed direct TryAccess {1} for {2} at {3}/{4}/{5} using delegated privilege ''{6}''. Claim rule: {7}.",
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
