using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ClaimActivityPermissions;

internal delegate bool TryDescribeSpecialActivityCandidateDelegate(
    IServerPlayer player,
    BlockPos pos,
    Block block,
    ClaimRuleMatch match,
    EnumBlockAccessFlags accessType,
    out string description);

internal sealed class DiagnosticsService
{
    private readonly System.Func<ICoreServerAPI?> serverApi;
    private readonly System.Func<ClaimActivityPermissionsConfig> config;
    private readonly System.Func<ClaimActivityPatchRegistry?> patchRegistry;
    private readonly ActivityPermissionEngine activityEngine;
    private readonly System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findRuleMatches;
    private readonly System.Func<LandClaim?, BlockPos, IServerPlayer, bool> hasUseAccess;
    private readonly TryDescribeSpecialActivityCandidateDelegate tryDescribeSpecialActivityCandidate;

    public DiagnosticsService(
        System.Func<ICoreServerAPI?> serverApi,
        System.Func<ClaimActivityPermissionsConfig> config,
        System.Func<ClaimActivityPatchRegistry?> patchRegistry,
        ActivityPermissionEngine activityEngine,
        System.Func<BlockPos, IEnumerable<ClaimRuleMatch>> findRuleMatches,
        System.Func<LandClaim?, BlockPos, IServerPlayer, bool> hasUseAccess,
        TryDescribeSpecialActivityCandidateDelegate tryDescribeSpecialActivityCandidate)
    {
        this.serverApi = serverApi;
        this.config = config;
        this.patchRegistry = patchRegistry;
        this.activityEngine = activityEngine;
        this.findRuleMatches = findRuleMatches;
        this.hasUseAccess = hasUseAccess;
        this.tryDescribeSpecialActivityCandidate = tryDescribeSpecialActivityCandidate;
    }

    public TextCommandResult HandleDiagnoseCommand(TextCommandCallingArgs args)
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null)
        {
            return TextCommandResult.Error("ClaimActivityPermissions is not running on the server.");
        }

        if (args.Caller.Player is not IServerPlayer player)
        {
            return TextCommandResult.Error("Run this command as an in-game player so a position can be inspected.");
        }

        BlockSelection? blockSelection = player.CurrentBlockSelection;
        BlockPos pos = blockSelection?.Position ?? args.Caller.Pos.AsBlockPos;
        Block block = sapi.World.BlockAccessor.GetBlock(pos);
        ItemStack? heldStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        LandClaim[] claims = sapi.World.Claims.Get(pos) ?? Array.Empty<LandClaim>();
        List<ClaimRuleMatch> matches = findRuleMatches(pos).ToList();
        ClaimActivityPermissionsConfig currentConfig = config();

        List<string> lines = new()
        {
            "ClaimActivityPermissions diagnostics",
            $"Position: {pos.X}/{pos.Y}/{pos.Z}",
            $"Source: {(blockSelection == null ? "player position" : "selected block")}",
            $"Block: {DescribeCollectible(block)}",
            $"Held item: {DescribeCollectible(heldStack?.Collectible)}",
            $"Config: {currentConfig.Claims.Length} rule(s), {currentConfig.Claims.Count(rule => rule.Enabled)} enabled, LogDelegatedActions={currentConfig.LogDelegatedActions}",
            $"Patch registry loaded: {patchRegistry() != null}",
            $"Claims at position: {claims.Length}",
        };

        AddPatchDiagnostics(lines);
        AddClaimDiagnostics(lines, player, pos, claims);
        AddRuleDiagnostics(lines, matches);
        AddActivityCandidateDiagnostics(lines, player, pos, block, matches, sapi);

        return TextCommandResult.Success(string.Join("\n", lines));
    }

    private void AddPatchDiagnostics(List<string> lines)
    {
        lines.Add("Harmony patches:");
        ClaimActivityPatchRegistry? registry = patchRegistry();
        if (registry == null || registry.Statuses.Count == 0)
        {
            lines.Add("- no patch status available");
            return;
        }

        foreach (ClaimActivityPatchStatus status in registry.Statuses)
        {
            lines.Add($"- {DescribePatchState(status.State)}: {status.Name} ({status.Message})");
        }
    }

    private void AddClaimDiagnostics(List<string> lines, IServerPlayer player, BlockPos pos, IReadOnlyList<LandClaim> claims)
    {
        if (claims.Count == 0)
        {
            lines.Add("- none");
            return;
        }

        foreach (LandClaim claim in claims)
        {
            lines.Add($"- {DescribeClaimForDiagnostics(claim)}; useAccess={hasUseAccess(claim, pos, player)}");
        }
    }

    private static void AddRuleDiagnostics(List<string> lines, IReadOnlyList<ClaimRuleMatch> matches)
    {
        lines.Add($"Matching rules: {matches.Count}");
        if (matches.Count == 0)
        {
            lines.Add("- none");
            return;
        }

        foreach (ClaimRuleMatch match in matches)
        {
            lines.Add($"- {match.Rule.Name}: {DescribeEnabledActivities(match.Rule.Activities)}");
        }
    }

    private void AddActivityCandidateDiagnostics(
        List<string> lines,
        IServerPlayer player,
        BlockPos pos,
        Block block,
        IReadOnlyList<ClaimRuleMatch> matches,
        ICoreServerAPI sapi)
    {
        lines.Add("Activity candidates:");

        if (matches.Count == 0)
        {
            lines.Add("- none; no matching configured claim rule was found");
            return;
        }

        AddActivityCandidateDiagnostics(lines, player, pos, block, matches, EnumBlockAccessFlags.Use, sapi);
        AddActivityCandidateDiagnostics(lines, player, pos, block, matches, EnumBlockAccessFlags.BuildOrBreak, sapi);
    }

    private void AddActivityCandidateDiagnostics(
        List<string> lines,
        IServerPlayer player,
        BlockPos pos,
        Block block,
        IReadOnlyList<ClaimRuleMatch> matches,
        EnumBlockAccessFlags accessType,
        ICoreServerAPI sapi)
    {
        foreach (ClaimRuleMatch match in matches)
        {
            if (tryDescribeSpecialActivityCandidate(player, pos, block, match, accessType, out string specialDescription))
            {
                lines.Add($"- {accessType}: {specialDescription}");
                return;
            }

            bool evaluated = accessType == EnumBlockAccessFlags.Use
                ? activityEngine.TryEvaluateUse(player, pos, block, new[] { match }, sapi.Side, sapi.World, out ActivityRuleEvaluation evaluation)
                : activityEngine.TryEvaluateBuildOrBreak(player, pos, block, new[] { match }, sapi.Side, sapi.World, out evaluation);

            if (!evaluated)
            {
                continue;
            }

            lines.Add($"- {accessType}: {DescribeActivityEvaluation(player, pos, evaluation, accessType)}");
            return;
        }

        lines.Add($"- {accessType}: no activity candidate");
    }

    private string DescribeActivityEvaluation(
        IServerPlayer player,
        BlockPos pos,
        ActivityRuleEvaluation evaluation,
        EnumBlockAccessFlags accessType)
    {
        ClaimActivityRule rule = evaluation.Match.Rule;
        ClaimActivitiesConfig activities = rule.Activities;

        return evaluation.Kind switch
        {
            DelegatedActivityKind.Knapping => DescribeAuthorization(
                "Knapping",
                rule.Name,
                evaluation.Decision.TargetCode,
                activities.Knapping.PrivilegeCode,
                activities.Knapping.RequireUseAccess,
                activities.Knapping.AllowKnapping,
                HasPrivilege(player, activities.Knapping.PrivilegeCode),
                hasUseAccess(evaluation.Match.Claim, pos, player)),

            DelegatedActivityKind.Maintenance => DescribeAuthorization(
                "Maintenance",
                rule.Name,
                evaluation.Decision.TargetCode,
                activities.Maintenance.PrivilegeCode,
                activities.Maintenance.RequireUseAccess,
                accessType == EnumBlockAccessFlags.Use ? activities.Maintenance.AllowUseAllowedBlocks : activities.Maintenance.AllowBreakAllowedBlocks,
                HasPrivilege(player, activities.Maintenance.PrivilegeCode),
                hasUseAccess(evaluation.Match.Claim, pos, player)),

            DelegatedActivityKind.Forestry => DescribeAuthorization(
                "Forestry",
                rule.Name,
                evaluation.Decision.TargetCode,
                activities.Forestry.PrivilegeCode,
                activities.Forestry.RequireUseAccess,
                accessType == EnumBlockAccessFlags.BuildOrBreak && (activities.Forestry.AllowBreakAllowedBlocks || (evaluation.Decision.IsPlacement && activities.Forestry.AllowPlantTreeSeeds)),
                HasPrivilege(player, activities.Forestry.PrivilegeCode),
                hasUseAccess(evaluation.Match.Claim, pos, player),
                evaluation.Decision.IsPlacement ? "placement=true" : "placement=false"),

            DelegatedActivityKind.Beekeeping => DescribeAuthorization(
                "Beekeeping",
                rule.Name,
                evaluation.Decision.TargetCode,
                activities.Beekeeping.PrivilegeCode,
                activities.Beekeeping.RequireUseAccess,
                accessType == EnumBlockAccessFlags.Use
                    ? activities.Beekeeping.AllowUseAllowedBlocks
                    : activities.Beekeeping.AllowBreakAllowedBlocks || (evaluation.Decision.IsPlacement && activities.Beekeeping.AllowPlaceAllowedBlocks),
                HasPrivilege(player, activities.Beekeeping.PrivilegeCode),
                hasUseAccess(evaluation.Match.Claim, pos, player),
                evaluation.Decision.IsPlacement ? "placement=true" : "placement=false"),

            DelegatedActivityKind.Toolsmithing => DescribeAuthorization(
                "Toolsmithing",
                rule.Name,
                evaluation.Decision.TargetCode,
                activities.Toolsmithing.PrivilegeCode,
                activities.Toolsmithing.RequireUseAccess,
                accessType == EnumBlockAccessFlags.Use
                    ? activities.Toolsmithing.AllowUseAllowedBlocks
                    : activities.Toolsmithing.AllowBreakAllowedBlocks || activities.Toolsmithing.AllowInternalBuildOrBreakAccess,
                HasPrivilege(player, activities.Toolsmithing.PrivilegeCode),
                hasUseAccess(evaluation.Match.Claim, pos, player)),

            DelegatedActivityKind.PitKilnWork => DescribeAuthorization(
                "PitKilnWork",
                rule.Name,
                evaluation.Decision.TargetCode,
                activities.PitKilnWork.PrivilegeCode,
                activities.PitKilnWork.RequireUseAccess,
                accessType == EnumBlockAccessFlags.Use ? activities.PitKilnWork.AllowUseAllowedBlocks : activities.PitKilnWork.AllowBreakAllowedBlocks,
                HasPrivilege(player, activities.PitKilnWork.PrivilegeCode),
                hasUseAccess(evaluation.Match.Claim, pos, player)),

            DelegatedActivityKind.CharcoalBurning => DescribeAuthorization(
                "CharcoalBurning",
                rule.Name,
                evaluation.Decision.TargetCode,
                activities.CharcoalBurning.PrivilegeCode,
                activities.CharcoalBurning.RequireUseAccess,
                accessType == EnumBlockAccessFlags.Use ? activities.CharcoalBurning.AllowUseAllowedBlocks : activities.CharcoalBurning.AllowBreakAllowedBlocks,
                HasPrivilege(player, activities.CharcoalBurning.PrivilegeCode),
                hasUseAccess(evaluation.Match.Claim, pos, player)),

            DelegatedActivityKind.PanningWork => DescribeAuthorization(
                "PanningWork",
                rule.Name,
                evaluation.Decision.TargetCode,
                activities.PanningWork.PrivilegeCode,
                activities.PanningWork.RequireUseAccess,
                accessType == EnumBlockAccessFlags.Use
                    ? PanningWorkActivityHandler.IsAllowedPanTargetCode(evaluation.Decision.TargetCode, activities.PanningWork)
                        || activities.PanningWork.AllowUseAllowedBlocks
                    : PanningWorkActivityHandler.IsAllowedPanTargetCode(evaluation.Decision.TargetCode, activities.PanningWork)
                        || (evaluation.Decision.IsPlacement ? activities.PanningWork.AllowPlaceAllowedBlocks : activities.PanningWork.AllowBreakAllowedBlocks),
                HasPrivilege(player, activities.PanningWork.PrivilegeCode),
                hasUseAccess(evaluation.Match.Claim, pos, player),
                PanningWorkActivityHandler.IsAllowedPanTargetCode(evaluation.Decision.TargetCode, activities.PanningWork)
                    ? "panTarget=true"
                    : evaluation.Decision.IsPlacement ? "placement=true" : "placement=false"),

            DelegatedActivityKind.HarvestProcessing => DescribeAuthorization(
                "HarvestProcessing",
                rule.Name,
                evaluation.Decision.TargetCode,
                activities.HarvestProcessing.PrivilegeCode,
                activities.HarvestProcessing.RequireUseAccess,
                accessType == EnumBlockAccessFlags.Use
                    ? activities.HarvestProcessing.AllowUseGroundStorage
                    : evaluation.Decision.IsPlacement ? activities.HarvestProcessing.AllowPlaceGroundStorables : activities.HarvestProcessing.AllowBreakGroundStorage,
                HasPrivilege(player, activities.HarvestProcessing.PrivilegeCode),
                hasUseAccess(evaluation.Match.Claim, pos, player),
                evaluation.Decision.IsPlacement ? "placement=true" : "placement=false"),

            DelegatedActivityKind.Foraging => DescribeAuthorization(
                "Foraging",
                rule.Name,
                evaluation.Decision.TargetCode,
                activities.Foraging.PrivilegeCode,
                activities.Foraging.RequireUseAccess,
                accessType == EnumBlockAccessFlags.BuildOrBreak && activities.Foraging.AllowBreakAllowedBlocks,
                HasPrivilege(player, activities.Foraging.PrivilegeCode),
                hasUseAccess(evaluation.Match.Claim, pos, player)),

            _ => $"{evaluation.Kind}: rule={rule.Name}, target={evaluation.Decision.TargetCode}"
        };
    }

    public static string DescribeAuthorization(
        string activity,
        string ruleName,
        string targetCode,
        string privilegeCode,
        bool requireUseAccess,
        bool allowedByConfig,
        bool hasPrivilege,
        bool hasUseAccess,
        string? detail = null)
    {
        string suffix = string.IsNullOrWhiteSpace(detail) ? string.Empty : $", {detail}";
        return $"{activity}: rule={ruleName}, target={targetCode}, allowedByConfig={allowedByConfig}, privilege={privilegeCode}, hasPrivilege={hasPrivilege}, requireUseAccess={requireUseAccess}, hasUseAccess={hasUseAccess}{suffix}";
    }

    private static string DescribePatchState(ClaimActivityPatchState state)
    {
        return state switch
        {
            ClaimActivityPatchState.Registered => "OK",
            ClaimActivityPatchState.Skipped => "SKIP",
            ClaimActivityPatchState.Failed => "FAIL",
            _ => "UNKNOWN"
        };
    }

    private static string DescribeCollectible(CollectibleObject? collectible)
    {
        return collectible?.Code?.ToString() ?? "none";
    }

    private static string DescribeClaimForDiagnostics(LandClaim claim)
    {
        string description = string.IsNullOrWhiteSpace(claim.Description) ? "(no description)" : claim.Description;
        return $"owner={DescribeClaimOwner(claim)}, description={description}";
    }

    private static string DescribeClaimOwner(LandClaim? claim)
    {
        if (claim == null)
        {
            return "unknown";
        }

        return claim.LastKnownOwnerName ?? claim.OwnedByPlayerUid ?? claim.OwnedByPlayerGroupUid.ToString();
    }

    private static string DescribeEnabledActivities(ClaimActivitiesConfig activities)
    {
        List<string> enabled = new();

        if (activities.Farming.Enabled)
        {
            enabled.Add("Farming");
        }

        if (activities.Reinforcement.Enabled)
        {
            enabled.Add("Reinforcement");
        }

        if (activities.Foraging.Enabled)
        {
            enabled.Add("Foraging");
        }

        if (activities.Maintenance.Enabled)
        {
            enabled.Add("Maintenance");
        }

        if (activities.Knapping.Enabled)
        {
            enabled.Add("Knapping");
        }

        if (activities.Forestry.Enabled)
        {
            enabled.Add("Forestry");
        }

        if (activities.Beekeeping.Enabled)
        {
            enabled.Add("Beekeeping");
        }

        if (activities.Toolsmithing.Enabled)
        {
            enabled.Add("Toolsmithing");
        }

        if (activities.SignWriting.Enabled)
        {
            enabled.Add("SignWriting");
        }

        if (activities.PitKilnWork.Enabled)
        {
            enabled.Add("PitKilnWork");
        }

        if (activities.CharcoalBurning.Enabled)
        {
            enabled.Add("CharcoalBurning");
        }

        if (activities.PanningWork.Enabled)
        {
            enabled.Add("PanningWork");
        }

        if (activities.HarvestProcessing.Enabled)
        {
            enabled.Add("HarvestProcessing");
        }

        if (activities.InteractionRestrictions.Enabled)
        {
            enabled.Add("InteractionRestrictions");
        }

        return enabled.Count == 0 ? "none" : string.Join(", ", enabled);
    }

    private static bool HasPrivilege(IServerPlayer player, string privilegeCode)
    {
        return string.IsNullOrWhiteSpace(privilegeCode) || player.HasPrivilege(privilegeCode);
    }
}
