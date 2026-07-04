namespace ClaimActivityPermissions;

public class HarvestProcessingActivityConfig
{
    public bool Enabled { get; set; }

    public string PrivilegeCode { get; set; } = string.Empty;

    public bool RequireUseAccess { get; set; }

    public bool AllowPlaceGroundStorables { get; set; }

    public bool AllowUseGroundStorage { get; set; }

    public bool AllowBreakGroundStorage { get; set; }

    public string[] AllowedHeldItemCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedHeldItemCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedHeldItemCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedHeldItemCodes { get; set; } = Array.Empty<string>();

    public string[] AllowedStorageBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedStorageBlockCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedStorageBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedStorageBlockCodes { get; set; } = Array.Empty<string>();

    public string[] AllowedSupportBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedSupportBlockCodes { get; set; } = Array.Empty<string>();
}
