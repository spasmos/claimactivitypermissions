namespace ClaimActivityPermissions;

public class ClaimActivityRule
{
    public string Name { get; set; } = string.Empty;

    public bool Enabled { get; set; }

    public int[] AllowedClaimIds { get; set; } = Array.Empty<int>();

    public string[] AllowedClaimOwnerNames { get; set; } = Array.Empty<string>();

    public string[] AllowedClaimDescriptions { get; set; } = Array.Empty<string>();

    public ClaimActivitiesConfig Activities { get; set; } = new();
}
