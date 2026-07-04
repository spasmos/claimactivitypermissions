namespace ClaimActivityPermissions;

public class InteractionRestrictionsConfig
{
    public bool Enabled { get; set; }

    public BlockPickupRestrictionConfig BlockPickup { get; set; } = new();
}
