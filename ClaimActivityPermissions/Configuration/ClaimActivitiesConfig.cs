namespace ClaimActivityPermissions;

public class ClaimActivitiesConfig
{
    public FarmingActivityConfig Farming { get; set; } = new();

    public ReinforcementActivityConfig Reinforcement { get; set; } = new();

    public ForagingActivityConfig Foraging { get; set; } = new();

    public MaintenanceActivityConfig Maintenance { get; set; } = new();

    public KnappingActivityConfig Knapping { get; set; } = new();

    public ForestryActivityConfig Forestry { get; set; } = new();

    public BeekeepingActivityConfig Beekeeping { get; set; } = new();

    public ToolsmithingActivityConfig Toolsmithing { get; set; } = new();

    public SignWritingActivityConfig SignWriting { get; set; } = new();

    public PitKilnWorkActivityConfig PitKilnWork { get; set; } = new();

    public CharcoalBurningActivityConfig CharcoalBurning { get; set; } = new();

    public PanningWorkActivityConfig PanningWork { get; set; } = new();

    public HarvestProcessingActivityConfig HarvestProcessing { get; set; } = new();

    public InteractionRestrictionsConfig InteractionRestrictions { get; set; } = new();
}
