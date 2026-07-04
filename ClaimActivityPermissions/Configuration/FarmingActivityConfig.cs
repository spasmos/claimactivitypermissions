namespace ClaimActivityPermissions;

public class FarmingActivityConfig
{
    public bool Enabled { get; set; }

    public string PrivilegeCode { get; set; } = string.Empty;

    public bool RequireUseAccess { get; set; }

    public bool AllowPlantSeeds { get; set; }

    public bool AllowFertilize { get; set; }

    public bool AllowHarvestRipeCrops { get; set; }

    public bool AllowBreakUnripeCrops { get; set; }

    public bool RequireCropOnFarmland { get; set; }

    public string[] AllowedCropCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedCropCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedCropCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedCropCodes { get; set; } = Array.Empty<string>();

    public string[] AllowedFarmlandCodePrefixes { get; set; } = Array.Empty<string>();
}
