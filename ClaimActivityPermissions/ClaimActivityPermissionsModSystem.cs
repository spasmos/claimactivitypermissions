using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace ClaimActivityPermissions;

public class ClaimActivityPermissionsModSystem : ModSystem
{
    private const string ConfigName = "claimactivitypermissions.json";
    private ClaimActivityPatchRegistry? patchRegistry;
    private ICoreAPI? api;
    private ICoreServerAPI? sapi;
    private ClaimActivityPermissionsConfig config = new();
    private ClaimRuleResolver? claimRuleResolver;
    private readonly FarmingActivityHandler farmingHandler = new();
    private readonly KnappingActivityHandler knappingHandler = new();
    private readonly MaintenanceActivityHandler maintenanceHandler = new();
    private readonly ForagingActivityHandler foragingHandler = new();
    private readonly ForestryActivityHandler forestryHandler = new();
    private readonly PitKilnWorkActivityHandler pitKilnWorkHandler = new();
    private readonly CharcoalBurningActivityHandler charcoalBurningHandler = new();
    private readonly PanningWorkActivityHandler panningWorkHandler = new();
    private readonly HarvestProcessingActivityHandler harvestProcessingHandler = new();
    private readonly ToolsmithingActivityHandler toolsmithingHandler = new();
    private readonly BeekeepingActivityHandler beekeepingHandler = new();
    private readonly ActivityPermissionEngine activityEngine;
    private readonly DelegatedActivityAccessService delegatedAccess;
    private readonly DiagnosticsService diagnosticsService;
    private readonly InteractionRestrictionService interactionRestrictions;
    private readonly SignWritingProtectionStore signWritingProtectionStore;
    private readonly SignWritingService signWritingService;
    private readonly BillpostingService billpostingService;
    private readonly ReinforcementService reinforcementService;
    private readonly MaintenancePlacementService maintenancePlacementService;
    private readonly ClientAccessPredictionService clientAccessPredictionService;
    private readonly DirectTryAccessService directTryAccessService;
    private readonly BlockAccessEvaluationService blockAccessEvaluationService;

    public ClaimActivityPermissionsModSystem()
    {
        activityEngine = new ActivityPermissionEngine(
            maintenanceHandler,
            knappingHandler,
            foragingHandler,
            forestryHandler,
            beekeepingHandler,
            toolsmithingHandler,
            pitKilnWorkHandler,
            charcoalBurningHandler,
            panningWorkHandler,
            harvestProcessingHandler);

        delegatedAccess = new DelegatedActivityAccessService(
            () => sapi,
            () => config.LogDelegatedActions,
            HasUseAccess);

        interactionRestrictions = new InteractionRestrictionService(
            () => api,
            () => sapi,
            () => config.LogDelegatedActions,
            FindClaimRuleMatchesForPosition,
            FindClientClaimRuleMatchesForPosition);

        signWritingProtectionStore = new SignWritingProtectionStore(() => sapi);

        signWritingService = new SignWritingService(
            () => sapi,
            () => config.LogDelegatedActions,
            FindClaimRuleMatchesForPosition,
            HasUseAccess,
            delegatedAccess.LogDenied,
            signWritingProtectionStore);

        billpostingService = new BillpostingService(
            () => sapi,
            () => config.LogDelegatedActions,
            FindClaimRuleMatches);

        reinforcementService = new ReinforcementService(
            () => sapi,
            () => config.LogDelegatedActions,
            FindClaimRuleMatches);

        maintenancePlacementService = new MaintenancePlacementService(
            () => api,
            () => sapi,
            () => config.LogDelegatedActions,
            FindClaimRuleMatchesForPosition,
            HasUseAccess,
            delegatedAccess.LogDenied);

        clientAccessPredictionService = new ClientAccessPredictionService(
            () => api,
            farmingHandler,
            knappingHandler);

        directTryAccessService = new DirectTryAccessService(
            () => api,
            () => sapi,
            () => config.LogDelegatedActions,
            FindClaimRuleMatchesForPosition,
            HasTemporaryMaintenancePlacementAccess,
            clientAccessPredictionService,
            activityEngine,
            delegatedAccess,
            farmingHandler);

        blockAccessEvaluationService = new BlockAccessEvaluationService(
            () => api,
            () => sapi,
            () => config.LogDelegatedActions,
            FindClaimRuleMatchesForPosition,
            FindClaimRuleMatches,
            HasUseAccess,
            clientAccessPredictionService,
            activityEngine,
            delegatedAccess,
            farmingHandler);

        diagnosticsService = new DiagnosticsService(
            () => sapi,
            () => config,
            () => patchRegistry,
            activityEngine,
            FindClaimRuleMatchesForPosition,
            HasUseAccess,
            TryDescribeSpecialActivityCandidate);
    }

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return true;
    }

    public override void Start(ICoreAPI api)
    {
        this.api = api;
        if (api.Side == EnumAppSide.Server && api is ICoreServerAPI serverApi)
        {
            sapi = serverApi;
            config = LoadConfig(serverApi);
            signWritingProtectionStore.Load();
            claimRuleResolver = new ClaimRuleResolver(api, config);
            RegisterPrivileges(serverApi);
            RegisterCommands(serverApi);
        }
        else
        {
            claimRuleResolver = new ClaimRuleResolver(api, config);
        }

        patchRegistry = new ClaimActivityPatchRegistry(Mod.Info.ModID, api);
        patchRegistry.Register(api.Side == EnumAppSide.Server ? api as ICoreServerAPI : null);

        api.Event.OnTestBlockAccess += OnTestBlockAccess;
        api.Event.OnTestBlockAccessClaim += OnTestBlockAccessClaim;
    }

    public override void Dispose()
    {
        if (api != null)
        {
            api.Event.OnTestBlockAccess -= OnTestBlockAccess;
            api.Event.OnTestBlockAccessClaim -= OnTestBlockAccessClaim;
        }

        patchRegistry?.Dispose();
        patchRegistry = null;
        api = null;
        sapi = null;
        claimRuleResolver = null;
    }

    private EnumWorldAccessResponse OnTestBlockAccess(
        IPlayer player,
        BlockSelection blockSel,
        EnumBlockAccessFlags accessType,
        ref string claimant,
        EnumWorldAccessResponse response)
    {
        return blockAccessEvaluationService.Evaluate(player, blockSel, accessType, ref claimant, response, null);
    }

    private EnumWorldAccessResponse OnTestBlockAccessClaim(
        IPlayer player,
        BlockSelection blockSel,
        EnumBlockAccessFlags accessType,
        ref string claimant,
        LandClaim claim,
        EnumWorldAccessResponse response)
    {
        return blockAccessEvaluationService.Evaluate(player, blockSel, accessType, ref claimant, response, claim);
    }

    internal bool TryGrantDirectTryAccess(
        IPlayer player,
        BlockPos pos,
        EnumBlockAccessFlags accessFlag,
        ref bool result)
    {
        return directTryAccessService.TryGrant(player, pos, accessFlag, ref result);
    }

    internal bool TryHandleClaimReinforcement(
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        ref EnumHandHandling handling)
    {
        return reinforcementService.TryHandleClaimReinforcement(slot, byEntity, blockSel, ref handling);
    }



    internal bool TryHandleBillposting(
        object billpostableBehavior,
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        ref EnumHandHandling handHandling,
        ref EnumHandling handling)
    {
        return billpostingService.TryHandleBillposting(
            billpostableBehavior,
            slot,
            byEntity,
            blockSel,
            ref handHandling,
            ref handling);
    }

    internal bool TryHandleSignPacket(BlockEntitySign sign, IPlayer player, int packetid, byte[] data)
    {
        return signWritingService.TryHandleSignPacket(sign, player, packetid, data);
    }

    internal void MarkAdminEditedSignAfterVanillaSave(BlockEntitySign sign, IPlayer player, int packetid)
    {
        signWritingService.MarkAdminEditedSignAfterVanillaSave(sign, player, packetid);
    }

    internal bool TryDenyConfiguredBlockPickup(IPlayer player, BlockPos pos, Block block)
    {
        return interactionRestrictions.TryDenyConfiguredBlockPickup(player, pos, block);
    }

    internal bool ShouldBlockClientPickupPrediction(IPlayer player, BlockPos pos, Block block)
    {
        return interactionRestrictions.ShouldBlockClientPickupPrediction(player, pos, block);
    }

    internal bool IsWholeCeramicBroodPotPickupAttempt(object blockEntity, IPlayer player)
    {
        return InteractionRestrictionService.IsWholeCeramicBroodPotPickupAttempt(blockEntity, player);
    }

    private IEnumerable<ClaimRuleMatch> FindClaimRuleMatchesForPosition(BlockPos pos)
    {
        return claimRuleResolver?.FindClaimRuleMatchesForPosition(pos) ?? Enumerable.Empty<ClaimRuleMatch>();
    }

    private IEnumerable<ClaimRuleMatch> FindClientClaimRuleMatchesForPosition(BlockPos pos)
    {
        return claimRuleResolver?.FindClientClaimRuleMatchesForPosition(pos) ?? Enumerable.Empty<ClaimRuleMatch>();
    }

    private IEnumerable<ClaimRuleMatch> FindClaimRuleMatches(IEnumerable<LandClaim> claims)
    {
        return claimRuleResolver?.FindClaimRuleMatches(claims) ?? Enumerable.Empty<ClaimRuleMatch>();
    }

    private IEnumerable<ClaimRuleMatch> FindClaimRuleMatches(LandClaim claim, BlockPos pos)
    {
        return claimRuleResolver?.FindClaimRuleMatches(claim, pos) ?? Enumerable.Empty<ClaimRuleMatch>();
    }

    private static bool HasUseAccess(LandClaim claim, IServerPlayer player)
    {
        return claim.AllowUseEveryone
            || claim.TestPlayerAccess(player, EnumBlockAccessFlags.Use) != EnumPlayerAccessResult.Denied;
    }

    private bool HasUseAccess(LandClaim? claim, BlockPos pos, IServerPlayer player)
    {
        if (claim != null)
        {
            return HasUseAccess(claim, player);
        }

        if (sapi == null)
        {
            return false;
        }

        LandClaim[] claims = sapi.World.Claims.Get(pos) ?? Array.Empty<LandClaim>();
        return claims.Any(claimAtPosition => HasUseAccess(claimAtPosition, player));
    }

    internal string BeginTemporaryMaintenancePlacementAccess(
        IWorldAccessor world,
        IPlayer player,
        ItemStack itemstack,
        BlockSelection blockSel)
    {
        return maintenancePlacementService.BeginTemporaryMaintenancePlacementAccess(world, player, itemstack, blockSel);
    }

    internal bool TryAuthorizeMaintenanceHeldItemPlacement(
        IPlayer player,
        BlockPos pos,
        ItemStack itemstack,
        out bool allow)
    {
        return maintenancePlacementService.TryAuthorizeHeldItemPlacement(player, pos, itemstack, out allow);
    }

    internal void EndTemporaryMaintenancePlacementAccess(string key)
    {
        maintenancePlacementService.EndTemporaryMaintenancePlacementAccess(key);
    }

    private bool HasTemporaryMaintenancePlacementAccess(IPlayer player, BlockPos pos)
    {
        return maintenancePlacementService.HasTemporaryMaintenancePlacementAccess(player, pos);
    }

    private void RegisterPrivileges(ICoreServerAPI serverApi)
    {
        foreach (ClaimActivityRule claimRule in config.Claims)
        {
            FarmingActivityConfig farming = claimRule.Activities.Farming;
            if (farming.Enabled && !string.IsNullOrWhiteSpace(farming.PrivilegeCode))
            {
                serverApi.Permissions.RegisterPrivilege(farming.PrivilegeCode, "Allows delegated crop harvesting inside configured claims", false);
            }

            ReinforcementActivityConfig reinforcement = claimRule.Activities.Reinforcement;
            if (reinforcement.Enabled && !string.IsNullOrWhiteSpace(reinforcement.PrivilegeCode))
            {
                serverApi.Permissions.RegisterPrivilege(reinforcement.PrivilegeCode, "Allows delegated block reinforcement inside configured claims", false);
            }

            ForagingActivityConfig foraging = claimRule.Activities.Foraging;
            if (foraging.Enabled && !string.IsNullOrWhiteSpace(foraging.PrivilegeCode))
            {
                serverApi.Permissions.RegisterPrivilege(foraging.PrivilegeCode, "Allows delegated foraging inside configured claims", false);
            }

            MaintenanceActivityConfig maintenance = claimRule.Activities.Maintenance;
            if (maintenance.Enabled && !string.IsNullOrWhiteSpace(maintenance.PrivilegeCode))
            {
                serverApi.Permissions.RegisterPrivilege(maintenance.PrivilegeCode, "Allows delegated maintenance actions inside configured claims", false);
            }

            KnappingActivityConfig knapping = claimRule.Activities.Knapping;
            if (knapping.Enabled && !string.IsNullOrWhiteSpace(knapping.PrivilegeCode))
            {
                serverApi.Permissions.RegisterPrivilege(knapping.PrivilegeCode, "Allows delegated stone knapping inside configured claims", false);
            }

            ForestryActivityConfig forestry = claimRule.Activities.Forestry;
            if (forestry.Enabled && !string.IsNullOrWhiteSpace(forestry.PrivilegeCode))
            {
                serverApi.Permissions.RegisterPrivilege(forestry.PrivilegeCode, "Allows delegated forestry actions inside configured claims", false);
            }

            BeekeepingActivityConfig beekeeping = claimRule.Activities.Beekeeping;
            if (beekeeping.Enabled && !string.IsNullOrWhiteSpace(beekeeping.PrivilegeCode))
            {
                serverApi.Permissions.RegisterPrivilege(beekeeping.PrivilegeCode, "Allows delegated beekeeping actions inside configured claims", false);
            }

            ToolsmithingActivityConfig toolsmithing = claimRule.Activities.Toolsmithing;
            if (toolsmithing.Enabled && !string.IsNullOrWhiteSpace(toolsmithing.PrivilegeCode))
            {
                serverApi.Permissions.RegisterPrivilege(toolsmithing.PrivilegeCode, "Allows delegated toolsmithing station use inside configured claims", false);
            }

            SignWritingActivityConfig signWriting = claimRule.Activities.SignWriting;
            if (signWriting.Enabled && !string.IsNullOrWhiteSpace(signWriting.PrivilegeCode))
            {
                serverApi.Permissions.RegisterPrivilege(signWriting.PrivilegeCode, "Allows delegated sign editing inside configured claims", false);
            }

            PitKilnWorkActivityConfig pitKilnWork = claimRule.Activities.PitKilnWork;
            if (pitKilnWork.Enabled && !string.IsNullOrWhiteSpace(pitKilnWork.PrivilegeCode))
            {
                serverApi.Permissions.RegisterPrivilege(pitKilnWork.PrivilegeCode, "Allows delegated pit kiln and bloomery work inside configured claims", false);
            }

            CharcoalBurningActivityConfig charcoalBurning = claimRule.Activities.CharcoalBurning;
            if (charcoalBurning.Enabled && !string.IsNullOrWhiteSpace(charcoalBurning.PrivilegeCode))
            {
                serverApi.Permissions.RegisterPrivilege(charcoalBurning.PrivilegeCode, "Allows delegated charcoal burning inside configured claims", false);
            }

            PanningWorkActivityConfig panningWork = claimRule.Activities.PanningWork;
            if (panningWork.Enabled && !string.IsNullOrWhiteSpace(panningWork.PrivilegeCode))
            {
                serverApi.Permissions.RegisterPrivilege(panningWork.PrivilegeCode, "Allows delegated panning work inside configured claims", false);
            }

            HarvestProcessingActivityConfig harvestProcessing = claimRule.Activities.HarvestProcessing;
            if (harvestProcessing.Enabled && !string.IsNullOrWhiteSpace(harvestProcessing.PrivilegeCode))
            {
                serverApi.Permissions.RegisterPrivilege(harvestProcessing.PrivilegeCode, "Allows delegated harvest processing inside configured claims", false);
            }
        }
    }

    private void RegisterCommands(ICoreServerAPI serverApi)
    {
        serverApi.ChatCommands.Create("claimactivitypermissions")
            .WithAlias("cap")
            .WithDescription("Inspect ClaimActivityPermissions diagnostics")
            .RequiresPrivilege(Privilege.controlserver)
            .BeginSubCommand("diagnose")
                .WithDescription("Show claim activity diagnostics at the selected block or current position")
                .HandleWith(OnDiagnoseCommand)
                .EndSubCommand();
    }

    private TextCommandResult OnDiagnoseCommand(TextCommandCallingArgs args)
    {
        return diagnosticsService.HandleDiagnoseCommand(args);
    }

    private bool TryDescribeSpecialActivityCandidate(
        IServerPlayer player,
        BlockPos pos,
        Block block,
        ClaimRuleMatch match,
        EnumBlockAccessFlags accessType,
        out string description)
    {
        description = string.Empty;

        if (accessType == EnumBlockAccessFlags.Use)
        {
            if (farmingHandler.IsAllowedUseAccess(block, pos, player, match.Rule, api?.Side ?? EnumAppSide.Server, api?.World, out string farmingAction, out string farmingUseCode))
            {
                FarmingActivityConfig farming = match.Rule.Activities.Farming;
                description = DiagnosticsService.DescribeAuthorization(
                    "Farming",
                    match.Rule.Name,
                    farmingUseCode,
                    farming.PrivilegeCode,
                    farming.RequireUseAccess,
                    true,
                    string.IsNullOrWhiteSpace(farming.PrivilegeCode) || player.HasPrivilege(farming.PrivilegeCode),
                    HasUseAccess(match.Claim, pos, player),
                    $"action={farmingAction}");
                return true;
            }

        }

        if (accessType == EnumBlockAccessFlags.BuildOrBreak)
        {
            if (farmingHandler.IsAllowedCrop(block, pos, match.Rule, api?.Side ?? EnumAppSide.Server, api?.World, out string cropCode, out bool isRipe))
            {
                FarmingActivityConfig farming = match.Rule.Activities.Farming;
                bool allowedByConfig = isRipe ? farming.AllowHarvestRipeCrops : farming.AllowBreakUnripeCrops;
                description = DiagnosticsService.DescribeAuthorization(
                    "Farming",
                    match.Rule.Name,
                    cropCode,
                    farming.PrivilegeCode,
                    farming.RequireUseAccess,
                    allowedByConfig,
                    string.IsNullOrWhiteSpace(farming.PrivilegeCode) || player.HasPrivilege(farming.PrivilegeCode),
                    HasUseAccess(match.Claim, pos, player),
                    isRipe ? "crop=ripe" : "crop=unripe");
                return true;
            }

            if (farmingHandler.IsAllowedPlacement(block, pos, player, match.Rule, api?.Side ?? EnumAppSide.Server, api?.World, out string farmingPlacementCode))
            {
                FarmingActivityConfig farming = match.Rule.Activities.Farming;
                description = DiagnosticsService.DescribeAuthorization(
                    "Farming",
                    match.Rule.Name,
                    farmingPlacementCode,
                    farming.PrivilegeCode,
                    farming.RequireUseAccess,
                    farming.AllowPlantSeeds,
                    string.IsNullOrWhiteSpace(farming.PrivilegeCode) || player.HasPrivilege(farming.PrivilegeCode),
                    HasUseAccess(match.Claim, pos, player),
                    "action=plant");
                return true;
            }

        }

        return false;
    }

    private static ClaimActivityPermissionsConfig LoadConfig(ICoreServerAPI api)
    {
        ClaimActivityPermissionsConfig? loaded = api.LoadModConfig<ClaimActivityPermissionsConfig>(ConfigName);
        ClaimActivityPermissionsConfig config = loaded ?? ClaimActivityPermissionsConfig.CreateDefault();
        if (loaded == null)
        {
            api.Logger.Warning("[ClaimActivityPermissions] Could not load ModConfig/{0}; using default configuration.", ConfigName);
        }

        if (config.Claims.Length == 0)
        {
            api.Logger.Warning("[ClaimActivityPermissions] ModConfig/{0} contains no claim rules; using default configuration.", ConfigName);
            config = ClaimActivityPermissionsConfig.CreateDefault();
        }

        api.StoreModConfig(config, ConfigName);
        api.Logger.Notification(
            "[ClaimActivityPermissions] Loaded configuration: {0} claim rule(s), {1} enabled, LogDelegatedActions={2}.",
            config.Claims.Length,
            config.Claims.Count(claim => claim.Enabled),
            config.LogDelegatedActions);

        return config;
    }
}
