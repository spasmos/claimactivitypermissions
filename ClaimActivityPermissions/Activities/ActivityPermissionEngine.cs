using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace ClaimActivityPermissions;

internal enum DelegatedActivityKind
{
    Knapping,
    Maintenance,
    Foraging,
    Forestry,
    Beekeeping,
    Toolsmithing,
    PitKilnWork,
    CharcoalBurning,
    PanningWork,
    HarvestProcessing
}

internal readonly record struct ActivityRuleEvaluation(
    DelegatedActivityKind Kind,
    ClaimRuleMatch Match,
    ActivityDecision Decision);

internal sealed class ActivityPermissionEngine
{
    private readonly MaintenanceActivityHandler maintenanceHandler;
    private readonly KnappingActivityHandler knappingHandler;
    private readonly ForagingActivityHandler foragingHandler;
    private readonly ForestryActivityHandler forestryHandler;
    private readonly BeekeepingActivityHandler beekeepingHandler;
    private readonly ToolsmithingActivityHandler toolsmithingHandler;
    private readonly PitKilnWorkActivityHandler pitKilnWorkHandler;
    private readonly CharcoalBurningActivityHandler charcoalBurningHandler;
    private readonly PanningWorkActivityHandler panningWorkHandler;
    private readonly HarvestProcessingActivityHandler harvestProcessingHandler;

    public ActivityPermissionEngine(
        MaintenanceActivityHandler maintenanceHandler,
        KnappingActivityHandler knappingHandler,
        ForagingActivityHandler foragingHandler,
        ForestryActivityHandler forestryHandler,
        BeekeepingActivityHandler beekeepingHandler,
        ToolsmithingActivityHandler toolsmithingHandler,
        PitKilnWorkActivityHandler pitKilnWorkHandler,
        CharcoalBurningActivityHandler charcoalBurningHandler,
        PanningWorkActivityHandler panningWorkHandler,
        HarvestProcessingActivityHandler harvestProcessingHandler)
    {
        this.maintenanceHandler = maintenanceHandler;
        this.knappingHandler = knappingHandler;
        this.foragingHandler = foragingHandler;
        this.forestryHandler = forestryHandler;
        this.beekeepingHandler = beekeepingHandler;
        this.toolsmithingHandler = toolsmithingHandler;
        this.pitKilnWorkHandler = pitKilnWorkHandler;
        this.charcoalBurningHandler = charcoalBurningHandler;
        this.panningWorkHandler = panningWorkHandler;
        this.harvestProcessingHandler = harvestProcessingHandler;
    }

    public bool TryEvaluateActivity(
        DelegatedActivityKind kind,
        IPlayer player,
        BlockPos pos,
        Block block,
        ClaimRuleMatch match,
        EnumBlockAccessFlags accessType,
        EnumAppSide side,
        IWorldAccessor? world,
        out ActivityRuleEvaluation evaluation)
    {
        ActivityBlockContext context = new(player, pos, block, accessType, match.Rule, side, world);
        return kind switch
        {
            DelegatedActivityKind.Knapping => TryEvaluate(context, match, kind, knappingHandler.Evaluate, out evaluation),
            DelegatedActivityKind.Maintenance => TryEvaluate(context, match, kind, maintenanceHandler.Evaluate, out evaluation),
            DelegatedActivityKind.Foraging => TryEvaluate(context, match, kind, foragingHandler.Evaluate, out evaluation),
            DelegatedActivityKind.Forestry => TryEvaluate(context, match, kind, forestryHandler.Evaluate, out evaluation),
            DelegatedActivityKind.Beekeeping => TryEvaluate(context, match, kind, beekeepingHandler.Evaluate, out evaluation),
            DelegatedActivityKind.Toolsmithing => TryEvaluate(context, match, kind, toolsmithingHandler.Evaluate, out evaluation),
            DelegatedActivityKind.PitKilnWork => TryEvaluate(context, match, kind, pitKilnWorkHandler.Evaluate, out evaluation),
            DelegatedActivityKind.CharcoalBurning => TryEvaluate(context, match, kind, charcoalBurningHandler.Evaluate, out evaluation),
            DelegatedActivityKind.PanningWork => TryEvaluate(context, match, kind, panningWorkHandler.Evaluate, out evaluation),
            DelegatedActivityKind.HarvestProcessing => TryEvaluate(context, match, kind, harvestProcessingHandler.Evaluate, out evaluation),
            _ => Pass(out evaluation)
        };
    }

    public bool TryEvaluateUse(
        IPlayer player,
        BlockPos pos,
        Block block,
        IEnumerable<ClaimRuleMatch> claimRules,
        EnumAppSide side,
        IWorldAccessor? world,
        out ActivityRuleEvaluation evaluation)
    {
        foreach (ClaimRuleMatch match in claimRules)
        {
            ActivityBlockContext context = new(player, pos, block, EnumBlockAccessFlags.Use, match.Rule, side, world);

            if (TryEvaluate(context, match, DelegatedActivityKind.Knapping, knappingHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.Maintenance, maintenanceHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.Toolsmithing, toolsmithingHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.PitKilnWork, pitKilnWorkHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.CharcoalBurning, charcoalBurningHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.PanningWork, panningWorkHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.HarvestProcessing, harvestProcessingHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.Beekeeping, beekeepingHandler.Evaluate, out evaluation))
            {
                return true;
            }
        }

        evaluation = default;
        return false;
    }

    public bool TryEvaluateBuildOrBreak(
        IPlayer player,
        BlockPos pos,
        Block block,
        IEnumerable<ClaimRuleMatch> claimRules,
        EnumAppSide side,
        IWorldAccessor? world,
        out ActivityRuleEvaluation evaluation)
    {
        foreach (ClaimRuleMatch match in claimRules)
        {
            ActivityBlockContext context = new(player, pos, block, EnumBlockAccessFlags.BuildOrBreak, match.Rule, side, world);

            if (TryEvaluate(context, match, DelegatedActivityKind.Foraging, foragingHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.Knapping, knappingHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.Maintenance, maintenanceHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.Forestry, forestryHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.Beekeeping, beekeepingHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.Toolsmithing, toolsmithingHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.PitKilnWork, pitKilnWorkHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.CharcoalBurning, charcoalBurningHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.PanningWork, panningWorkHandler.Evaluate, out evaluation)
                || TryEvaluate(context, match, DelegatedActivityKind.HarvestProcessing, harvestProcessingHandler.Evaluate, out evaluation))
            {
                return true;
            }
        }

        evaluation = default;
        return false;
    }

    private static bool TryEvaluate(
        ActivityBlockContext context,
        ClaimRuleMatch match,
        DelegatedActivityKind kind,
        System.Func<ActivityBlockContext, ActivityDecision> evaluate,
        out ActivityRuleEvaluation evaluation)
    {
        ActivityDecision decision = evaluate(context);
        if (!decision.IsAllowed)
        {
            evaluation = default;
            return false;
        }

        evaluation = new ActivityRuleEvaluation(kind, match, decision);
        return true;
    }

    private static bool Pass(out ActivityRuleEvaluation evaluation)
    {
        evaluation = default;
        return false;
    }
}
