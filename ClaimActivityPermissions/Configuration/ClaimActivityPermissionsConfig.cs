namespace ClaimActivityPermissions;

public class ClaimActivityPermissionsConfig
{
    public bool RequireUseAccess { get; set; }

    public bool LogDelegatedActions { get; set; }

    public ClaimActivityRule[] Claims { get; set; } = Array.Empty<ClaimActivityRule>();

    public static ClaimActivityPermissionsConfig CreateDefault()
    {
        return new ClaimActivityPermissionsConfig
        {
            Claims = new[]
            {
                new ClaimActivityRule
                {
                    Name = "Default rule",
                    Enabled = false,
                    Activities = new ClaimActivitiesConfig
                    {
                        Farming = new FarmingActivityConfig(),
                        Reinforcement = new ReinforcementActivityConfig(),
                        Foraging = new ForagingActivityConfig(),
                        Maintenance = new MaintenanceActivityConfig(),
                        Knapping = new KnappingActivityConfig(),
                        Forestry = new ForestryActivityConfig(),
                        Beekeeping = new BeekeepingActivityConfig(),
                        Toolsmithing = new ToolsmithingActivityConfig(),
                        SignWriting = new SignWritingActivityConfig(),
                        PitKilnWork = new PitKilnWorkActivityConfig(),
                        CharcoalBurning = new CharcoalBurningActivityConfig(),
                        PanningWork = new PanningWorkActivityConfig(),
                        HarvestProcessing = new HarvestProcessingActivityConfig(),
                        InteractionRestrictions = new InteractionRestrictionsConfig()
                    }
                }
            }
        };
    }
}
