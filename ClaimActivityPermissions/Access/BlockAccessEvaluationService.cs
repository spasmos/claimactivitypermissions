using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ClaimActivityPermissions;

internal sealed class BlockAccessEvaluationService
{
    private readonly System.Func<ICoreAPI?> api;
    private readonly System.Func<ICoreServerAPI?> serverApi;
    private readonly System.Func<bool> shouldLog;
    private readonly System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findClaimRuleMatchesForPosition;
    private readonly System.Func<LandClaim, BlockPos, IEnumerable<ClaimRuleMatch>> findClaimRuleMatches;
    private readonly System.Func<LandClaim?, BlockPos, IServerPlayer, bool> hasUseAccess;
    private readonly ClientAccessPredictionService clientAccessPredictionService;
    private readonly ActivityPermissionEngine activityEngine;
    private readonly DelegatedActivityAccessService delegatedAccess;
    private readonly FarmingActivityHandler farmingHandler;

    public BlockAccessEvaluationService(
        System.Func<ICoreAPI?> api,
        System.Func<ICoreServerAPI?> serverApi,
        System.Func<bool> shouldLog,
        System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findClaimRuleMatchesForPosition,
        System.Func<LandClaim, BlockPos, IEnumerable<ClaimRuleMatch>> findClaimRuleMatches,
        System.Func<LandClaim?, BlockPos, IServerPlayer, bool> hasUseAccess,
        ClientAccessPredictionService clientAccessPredictionService,
        ActivityPermissionEngine activityEngine,
        DelegatedActivityAccessService delegatedAccess,
        FarmingActivityHandler farmingHandler)
    {
        this.api = api;
        this.serverApi = serverApi;
        this.shouldLog = shouldLog;
        this.findClaimRuleMatchesForPosition = findClaimRuleMatchesForPosition;
        this.findClaimRuleMatches = findClaimRuleMatches;
        this.hasUseAccess = hasUseAccess;
        this.clientAccessPredictionService = clientAccessPredictionService;
        this.activityEngine = activityEngine;
        this.delegatedAccess = delegatedAccess;
        this.farmingHandler = farmingHandler;
    }

    public EnumWorldAccessResponse Evaluate(
        IPlayer player,
        BlockSelection blockSel,
        EnumBlockAccessFlags accessType,
        ref string claimant,
        EnumWorldAccessResponse response,
        LandClaim? claim)
    {
        ICoreAPI? coreApi = api();
        if (coreApi == null || blockSel == null)
        {
            return response;
        }

        if (response != EnumWorldAccessResponse.LandClaimed && response != EnumWorldAccessResponse.NoPrivilege)
        {
            return response;
        }

        if (accessType != EnumBlockAccessFlags.BuildOrBreak && accessType != EnumBlockAccessFlags.Use)
        {
            return response;
        }

        BlockPos pos = blockSel.Position;
        Block block = coreApi.World.BlockAccessor.GetBlock(pos);
        if (clientAccessPredictionService.TryGrant(player, pos, block, accessType, out claimant))
        {
            return EnumWorldAccessResponse.Granted;
        }

        List<ClaimRuleMatch> claimRules = claim == null
            ? findClaimRuleMatchesForPosition(pos).ToList()
            : findClaimRuleMatches(claim, pos).ToList();

        return accessType == EnumBlockAccessFlags.Use
            ? EvaluateUse(player, pos, block, claimRules, ref claimant, response)
            : EvaluateBuildOrBreak(player, pos, block, claimRules, ref claimant, response);
    }

    private EnumWorldAccessResponse EvaluateUse(
        IPlayer player,
        BlockPos pos,
        Block block,
        IEnumerable<ClaimRuleMatch> claimRules,
        ref string claimant,
        EnumWorldAccessResponse response)
    {
        ICoreAPI? coreApi = api();
        foreach (ClaimRuleMatch match in claimRules)
        {
            if (farmingHandler.IsAllowedUseAccess(block, pos, player, match.Rule, coreApi?.Side ?? EnumAppSide.Server, coreApi?.World, out string farmingUseAction, out string farmingUseCode))
            {
                return HandleFarmingUseAccess(player, pos, match.Claim, match.Rule, farmingUseAction, farmingUseCode, ref claimant, response);
            }

            if (activityEngine.TryEvaluateUse(
                player,
                pos,
                block,
                new[] { match },
                coreApi?.Side ?? EnumAppSide.Server,
                coreApi?.World,
                out ActivityRuleEvaluation evaluation))
            {
                return HandleActivityUseEvaluation(player, pos, evaluation, ref claimant, response);
            }
        }

        return response;
    }

    private EnumWorldAccessResponse EvaluateBuildOrBreak(
        IPlayer player,
        BlockPos pos,
        Block block,
        IEnumerable<ClaimRuleMatch> claimRules,
        ref string claimant,
        EnumWorldAccessResponse response)
    {
        ICoreAPI? coreApi = api();
        foreach (ClaimRuleMatch match in claimRules)
        {
            if (farmingHandler.IsAllowedCrop(block, pos, match.Rule, coreApi?.Side ?? EnumAppSide.Server, coreApi?.World, out string cropCode, out bool isRipe))
            {
                return HandleFarmingAccess(player, pos, match.Claim, match.Rule, cropCode, isRipe, ref claimant, response);
            }

            if (farmingHandler.IsAllowedPlacement(block, pos, player, match.Rule, coreApi?.Side ?? EnumAppSide.Server, coreApi?.World, out string farmingPlacementCode))
            {
                return HandleFarmingUseAccess(player, pos, match.Claim, match.Rule, "plant", farmingPlacementCode, ref claimant, response);
            }

            if (activityEngine.TryEvaluateBuildOrBreak(
                player,
                pos,
                block,
                new[] { match },
                coreApi?.Side ?? EnumAppSide.Server,
                coreApi?.World,
                out ActivityRuleEvaluation evaluation))
            {
                return HandleActivityBuildOrBreakEvaluation(player, pos, evaluation, ref claimant, response);
            }
        }

        return response;
    }

    private EnumWorldAccessResponse HandleActivityUseEvaluation(
        IPlayer player,
        BlockPos pos,
        ActivityRuleEvaluation evaluation,
        ref string claimant,
        EnumWorldAccessResponse response)
    {
        ClaimActivityRule rule = evaluation.Match.Rule;
        string targetCode = evaluation.Decision.TargetCode;
        return evaluation.Kind switch
        {
            DelegatedActivityKind.Maintenance => HandleMaintenanceUseAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.Knapping => HandleKnappingAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.Toolsmithing => HandleToolsmithingUseAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.PitKilnWork => HandlePitKilnWorkUseAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.CharcoalBurning => HandleCharcoalBurningUseAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.PanningWork => HandlePanningWorkUseAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.HarvestProcessing => HandleHarvestProcessingUseAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.Beekeeping => HandleBeekeepingUseAccess(player, pos, rule, targetCode, ref claimant, response),
            _ => response
        };
    }

    private EnumWorldAccessResponse HandleActivityBuildOrBreakEvaluation(
        IPlayer player,
        BlockPos pos,
        ActivityRuleEvaluation evaluation,
        ref string claimant,
        EnumWorldAccessResponse response)
    {
        ClaimActivityRule rule = evaluation.Match.Rule;
        string targetCode = evaluation.Decision.TargetCode;
        return evaluation.Kind switch
        {
            DelegatedActivityKind.Maintenance => HandleMaintenanceAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.Knapping => HandleKnappingAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.Foraging => HandleForagingAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.Forestry => HandleForestryAccess(player, pos, rule, targetCode, ref claimant, response, evaluation.Decision.IsPlacement),
            DelegatedActivityKind.Beekeeping => HandleBeekeepingAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.Toolsmithing => HandleToolsmithingAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.PitKilnWork => HandlePitKilnWorkAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.CharcoalBurning => HandleCharcoalBurningAccess(player, pos, rule, targetCode, ref claimant, response),
            DelegatedActivityKind.PanningWork => HandlePanningWorkAccess(player, pos, rule, targetCode, ref claimant, response, evaluation.Decision.IsPlacement),
            DelegatedActivityKind.HarvestProcessing => HandleHarvestProcessingAccess(player, pos, rule, targetCode, ref claimant, response, evaluation.Decision.IsPlacement),
            _ => response
        };
    }

    private EnumWorldAccessResponse HandleFarmingUseAccess(
        IPlayer player,
        BlockPos pos,
        LandClaim? claim,
        ClaimActivityRule? claimRule,
        string action,
        string itemCode,
        ref string claimant,
        EnumWorldAccessResponse response)
    {
        if (IsClient)
        {
            return EnumWorldAccessResponse.Granted;
        }

        if (serverApi() == null || player is not IServerPlayer serverPlayer)
        {
            return response;
        }

        FarmingActivityConfig? farming = claimRule?.Activities.Farming;
        if (farming == null || !farming.Enabled)
        {
            return response;
        }

        if (action == "plant" && !farming.AllowPlantSeeds)
        {
            return response;
        }

        if (action == "fertilize" && !farming.AllowFertilize)
        {
            return response;
        }

        if (!Authorize(serverPlayer, pos, "farming", itemCode, farming.PrivilegeCode, farming.RequireUseAccess, true, ref claimant, claim))
        {
            return response;
        }

        LogFarmingUse(serverPlayer, action, itemCode, pos, farming.PrivilegeCode, claim);
        return EnumWorldAccessResponse.Granted;
    }

    private EnumWorldAccessResponse HandleFarmingAccess(
        IPlayer player,
        BlockPos pos,
        LandClaim? claim,
        ClaimActivityRule? claimRule,
        string blockCode,
        bool isRipe,
        ref string claimant,
        EnumWorldAccessResponse response)
    {
        if (IsClient)
        {
            return EnumWorldAccessResponse.Granted;
        }

        if (serverApi() == null || player is not IServerPlayer serverPlayer)
        {
            return response;
        }

        FarmingActivityConfig? farming = claimRule?.Activities.Farming;
        if (farming == null || !farming.Enabled)
        {
            return response;
        }

        if (isRipe && !farming.AllowHarvestRipeCrops)
        {
            return response;
        }

        if (!isRipe && !farming.AllowBreakUnripeCrops)
        {
            return response;
        }

        if (!Authorize(serverPlayer, pos, "farming", blockCode, farming.PrivilegeCode, farming.RequireUseAccess, true, ref claimant, claim))
        {
            return response;
        }

        LogFarmingBreak(serverPlayer, isRipe, blockCode, pos, farming.PrivilegeCode, claim);
        return EnumWorldAccessResponse.Granted;
    }

    private EnumWorldAccessResponse HandleForagingAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        if (IsClient)
        {
            return EnumWorldAccessResponse.Granted;
        }

        if (serverApi() == null || player is not IServerPlayer serverPlayer)
        {
            return response;
        }

        ForagingActivityConfig? foraging = claimRule?.Activities.Foraging;
        if (foraging == null || !foraging.Enabled || !foraging.AllowBreakAllowedBlocks)
        {
            return response;
        }

        if (!Authorize(serverPlayer, pos, "foraging", blockCode, foraging.PrivilegeCode, foraging.RequireUseAccess && claimRule != null, false, ref claimant, null))
        {
            return response;
        }

        LogActivity(serverPlayer, "foraged", "foraging", blockCode, pos, foraging.PrivilegeCode, claimRule?.Name);
        return EnumWorldAccessResponse.Granted;
    }

    private EnumWorldAccessResponse HandleKnappingAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        if (IsClient)
        {
            return EnumWorldAccessResponse.Granted;
        }

        if (serverApi() == null || player is not IServerPlayer serverPlayer)
        {
            return response;
        }

        KnappingActivityConfig? knapping = claimRule?.Activities.Knapping;
        if (knapping == null || !knapping.Enabled || !knapping.AllowKnapping)
        {
            return response;
        }

        if (!Authorize(serverPlayer, pos, "knapping", blockCode, knapping.PrivilegeCode, knapping.RequireUseAccess, true, ref claimant, null))
        {
            return response;
        }

        LogActivity(serverPlayer, "performed knapping on", "knapping", blockCode, pos, knapping.PrivilegeCode, claimRule?.Name);
        return EnumWorldAccessResponse.Granted;
    }

    private EnumWorldAccessResponse HandleMaintenanceAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        MaintenanceActivityConfig? maintenance = claimRule?.Activities.Maintenance;
        return HandleConfigurableActivity(player, pos, claimRule, blockCode, "maintenance", "performed maintenance on", maintenance?.PrivilegeCode, maintenance?.RequireUseAccess, maintenance?.Enabled == true && maintenance.AllowBreakAllowedBlocks, false, ref claimant, response);
    }

    private EnumWorldAccessResponse HandleMaintenanceUseAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        MaintenanceActivityConfig? maintenance = claimRule?.Activities.Maintenance;
        return HandleConfigurableActivity(player, pos, claimRule, blockCode, "maintenance", "used maintenance block", maintenance?.PrivilegeCode, maintenance?.RequireUseAccess, maintenance?.Enabled == true && maintenance.AllowUseAllowedBlocks, false, ref claimant, response);
    }

    private EnumWorldAccessResponse HandleToolsmithingAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        ToolsmithingActivityConfig? toolsmithing = claimRule?.Activities.Toolsmithing;
        return HandleConfigurableActivity(player, pos, claimRule, blockCode, "toolsmithing", "performed toolsmithing maintenance on", toolsmithing?.PrivilegeCode, toolsmithing?.RequireUseAccess, toolsmithing?.Enabled == true && toolsmithing.AllowBreakAllowedBlocks, true, ref claimant, response);
    }

    private EnumWorldAccessResponse HandleToolsmithingUseAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        ToolsmithingActivityConfig? toolsmithing = claimRule?.Activities.Toolsmithing;
        return HandleConfigurableActivity(player, pos, claimRule, blockCode, "toolsmithing", "used toolsmithing block", toolsmithing?.PrivilegeCode, toolsmithing?.RequireUseAccess, toolsmithing?.Enabled == true && toolsmithing.AllowUseAllowedBlocks, true, ref claimant, response);
    }

    private EnumWorldAccessResponse HandlePitKilnWorkAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        PitKilnWorkActivityConfig? pitKilnWork = claimRule?.Activities.PitKilnWork;
        return HandleGrantedActivity(player, pos, claimRule, blockCode, "pit kiln work", pitKilnWork?.PrivilegeCode, pitKilnWork?.RequireUseAccess, pitKilnWork?.Enabled == true && pitKilnWork.AllowBreakAllowedBlocks, ref claimant, response);
    }

    private EnumWorldAccessResponse HandlePitKilnWorkUseAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        PitKilnWorkActivityConfig? pitKilnWork = claimRule?.Activities.PitKilnWork;
        return HandleGrantedActivity(player, pos, claimRule, blockCode, "pit kiln work", pitKilnWork?.PrivilegeCode, pitKilnWork?.RequireUseAccess, pitKilnWork?.Enabled == true && pitKilnWork.AllowUseAllowedBlocks, ref claimant, response);
    }

    private EnumWorldAccessResponse HandleCharcoalBurningAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        CharcoalBurningActivityConfig? charcoalBurning = claimRule?.Activities.CharcoalBurning;
        return HandleGrantedActivity(player, pos, claimRule, blockCode, "charcoal burning", charcoalBurning?.PrivilegeCode, charcoalBurning?.RequireUseAccess, charcoalBurning?.Enabled == true && charcoalBurning.AllowBreakAllowedBlocks, ref claimant, response);
    }

    private EnumWorldAccessResponse HandleCharcoalBurningUseAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        CharcoalBurningActivityConfig? charcoalBurning = claimRule?.Activities.CharcoalBurning;
        return HandleGrantedActivity(player, pos, claimRule, blockCode, "charcoal burning", charcoalBurning?.PrivilegeCode, charcoalBurning?.RequireUseAccess, charcoalBurning?.Enabled == true && charcoalBurning.AllowUseAllowedBlocks, ref claimant, response);
    }

    private EnumWorldAccessResponse HandlePanningWorkAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response, bool isPlacement)
    {
        PanningWorkActivityConfig? panningWork = claimRule?.Activities.PanningWork;
        return HandleGrantedActivity(
            player,
            pos,
            claimRule,
            blockCode,
            "panning work",
            panningWork?.PrivilegeCode,
            panningWork?.RequireUseAccess,
            panningWork?.Enabled == true && (isPlacement ? panningWork.AllowPlaceAllowedBlocks : panningWork.AllowBreakAllowedBlocks),
            ref claimant,
            response);
    }

    private EnumWorldAccessResponse HandlePanningWorkUseAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        PanningWorkActivityConfig? panningWork = claimRule?.Activities.PanningWork;
        bool isPanTarget = PanningWorkActivityHandler.IsAllowedPanTargetCode(blockCode, panningWork);
        bool allowedByConfig = panningWork?.Enabled == true && (isPanTarget || panningWork.AllowUseAllowedBlocks);
        return HandleGrantedActivity(player, pos, claimRule, blockCode, "panning work", panningWork?.PrivilegeCode, panningWork?.RequireUseAccess, allowedByConfig, ref claimant, response);
    }

    private EnumWorldAccessResponse HandleHarvestProcessingAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response, bool isPlacement)
    {
        HarvestProcessingActivityConfig? harvestProcessing = claimRule?.Activities.HarvestProcessing;
        bool allowedByConfig = harvestProcessing?.Enabled == true
            && (isPlacement ? harvestProcessing.AllowPlaceGroundStorables : harvestProcessing.AllowBreakGroundStorage);

        return HandleGrantedActivity(player, pos, claimRule, blockCode, "harvest processing", harvestProcessing?.PrivilegeCode, harvestProcessing?.RequireUseAccess, allowedByConfig, ref claimant, response);
    }

    private EnumWorldAccessResponse HandleHarvestProcessingUseAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        HarvestProcessingActivityConfig? harvestProcessing = claimRule?.Activities.HarvestProcessing;
        return HandleGrantedActivity(player, pos, claimRule, blockCode, "harvest processing", harvestProcessing?.PrivilegeCode, harvestProcessing?.RequireUseAccess, harvestProcessing?.Enabled == true && harvestProcessing.AllowUseGroundStorage, ref claimant, response);
    }

    private EnumWorldAccessResponse HandleForestryAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response, bool isPlacement = false)
    {
        if (IsClient)
        {
            return EnumWorldAccessResponse.Granted;
        }

        if (serverApi() == null || player is not IServerPlayer serverPlayer)
        {
            return response;
        }

        ForestryActivityConfig? forestry = claimRule?.Activities.Forestry;
        if (forestry == null || !forestry.Enabled)
        {
            return response;
        }

        if (isPlacement && !forestry.AllowPlantTreeSeeds)
        {
            return response;
        }

        if (!isPlacement && !forestry.AllowBreakAllowedBlocks)
        {
            return response;
        }

        if (!Authorize(serverPlayer, pos, "forestry", blockCode, forestry.PrivilegeCode, forestry.RequireUseAccess, false, ref claimant, null))
        {
            return response;
        }

        LogActivity(serverPlayer, "performed forestry on", "forestry", isPlacement ? $"plant {blockCode}" : blockCode, pos, forestry.PrivilegeCode, claimRule?.Name);
        return EnumWorldAccessResponse.Granted;
    }

    private EnumWorldAccessResponse HandleBeekeepingAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        BeekeepingActivityConfig? beekeeping = claimRule?.Activities.Beekeeping;
        return HandleGrantedActivity(player, pos, claimRule, blockCode, "beekeeping", beekeeping?.PrivilegeCode, beekeeping?.RequireUseAccess, beekeeping?.Enabled == true, ref claimant, response);
    }

    private EnumWorldAccessResponse HandleBeekeepingUseAccess(IPlayer player, BlockPos pos, ClaimActivityRule? claimRule, string blockCode, ref string claimant, EnumWorldAccessResponse response)
    {
        BeekeepingActivityConfig? beekeeping = claimRule?.Activities.Beekeeping;
        if (beekeeping == null || !beekeeping.AllowUseAllowedBlocks)
        {
            return response;
        }

        return HandleBeekeepingAccess(player, pos, claimRule, blockCode, ref claimant, response);
    }

    private EnumWorldAccessResponse HandleConfigurableActivity(
        IPlayer player,
        BlockPos pos,
        ClaimActivityRule? claimRule,
        string blockCode,
        string activity,
        string verb,
        string? privilegeCode,
        bool? requireUseAccess,
        bool allowed,
        bool logDenied,
        ref string claimant,
        EnumWorldAccessResponse response)
    {
        if (IsClient)
        {
            return EnumWorldAccessResponse.Granted;
        }

        if (!allowed || serverApi() == null || player is not IServerPlayer serverPlayer || string.IsNullOrWhiteSpace(privilegeCode))
        {
            return response;
        }

        if (!Authorize(serverPlayer, pos, activity, blockCode, privilegeCode, requireUseAccess == true, logDenied, ref claimant, null))
        {
            return response;
        }

        LogActivity(serverPlayer, verb, activity, blockCode, pos, privilegeCode, claimRule?.Name);
        return EnumWorldAccessResponse.Granted;
    }

    private EnumWorldAccessResponse HandleGrantedActivity(
        IPlayer player,
        BlockPos pos,
        ClaimActivityRule? claimRule,
        string blockCode,
        string activity,
        string? privilegeCode,
        bool? requireUseAccess,
        bool allowed,
        ref string claimant,
        EnumWorldAccessResponse response)
    {
        if (IsClient)
        {
            return EnumWorldAccessResponse.Granted;
        }

        if (!allowed || serverApi() == null || player is not IServerPlayer serverPlayer || string.IsNullOrWhiteSpace(privilegeCode))
        {
            return response;
        }

        if (!Authorize(serverPlayer, pos, activity, blockCode, privilegeCode, requireUseAccess == true, true, ref claimant, null))
        {
            return response;
        }

        delegatedAccess.LogGranted(serverPlayer, activity, blockCode, pos, privilegeCode, claimRule?.Name);
        return EnumWorldAccessResponse.Granted;
    }

    private bool Authorize(
        IServerPlayer serverPlayer,
        BlockPos pos,
        string activity,
        string blockCode,
        string privilegeCode,
        bool requireUseAccess,
        bool logDenied,
        ref string claimant,
        LandClaim? claim)
    {
        return delegatedAccess.TryAuthorize(serverPlayer, pos, activity, blockCode, privilegeCode, requireUseAccess, logDenied, ref claimant, claim);
    }

    private void LogFarmingUse(IServerPlayer player, string action, string itemCode, BlockPos pos, string privilegeCode, LandClaim? claim)
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null || !shouldLog())
        {
            return;
        }

        sapi.Logger.Notification(
            "[ClaimActivityPermissions] {0} performed farming action {1} with {2} at {3}/{4}/{5} using delegated privilege ''{6}''. Claim owner: {7}.",
            player.PlayerName,
            action,
            itemCode,
            pos.X,
            pos.Y,
            pos.Z,
            privilegeCode,
            DescribeClaimOwner(claim));
    }

    private void LogFarmingBreak(IServerPlayer player, bool isRipe, string blockCode, BlockPos pos, string privilegeCode, LandClaim? claim)
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null || !shouldLog())
        {
            return;
        }

        sapi.Logger.Notification(
            "[ClaimActivityPermissions] {0} handled {1} crop {2} at {3}/{4}/{5} using delegated privilege ''{6}''. Claim owner: {7}.",
            player.PlayerName,
            isRipe ? "ripe" : "unripe",
            blockCode,
            pos.X,
            pos.Y,
            pos.Z,
            privilegeCode,
            DescribeClaimOwner(claim));
    }

    private void LogActivity(IServerPlayer player, string verb, string activity, string blockCode, BlockPos pos, string privilegeCode, string? ruleName)
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null || !shouldLog())
        {
            return;
        }

        sapi.Logger.Notification(
            "[ClaimActivityPermissions] {0} {1} {2} at {3}/{4}/{5} using delegated privilege ''{6}''. Claim rule: {7}.",
            player.PlayerName,
            verb,
            blockCode,
            pos.X,
            pos.Y,
            pos.Z,
            privilegeCode,
            ruleName ?? "unknown");
    }

    private bool IsClient => api()?.Side == EnumAppSide.Client;

    private static string DescribeClaimOwner(LandClaim? claim)
    {
        if (claim == null)
        {
            return "unknown";
        }

        return claim.LastKnownOwnerName ?? claim.OwnedByPlayerUid ?? claim.OwnedByPlayerGroupUid.ToString();
    }
}
