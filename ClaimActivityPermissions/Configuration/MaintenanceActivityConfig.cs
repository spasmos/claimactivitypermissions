namespace ClaimActivityPermissions;

public class MaintenanceActivityConfig
{
    public bool Enabled { get; set; }

    public string PrivilegeCode { get; set; } = string.Empty;

    public bool RequireUseAccess { get; set; }

    public bool AllowBreakAllowedBlocks { get; set; }

    public bool AllowUseAllowedBlocks { get; set; }

    public bool AllowBillposting { get; set; }

    public string[] AllowedBillpostingEntityCodes { get; set; } = Array.Empty<string>();

    public string[] AllowedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedBlockCodes { get; set; } = Array.Empty<string>();

    public string[] AllowedHeldItemCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedHeldItemCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedHeldItemCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedHeldItemCodes { get; set; } = Array.Empty<string>();

    public HeldItemPlacementTargetRestrictionConfig[] HeldItemPlacementTargetRestrictions { get; set; } = Array.Empty<HeldItemPlacementTargetRestrictionConfig>();
}

public class HeldItemPlacementTargetRestrictionConfig
{
    public string[] HeldItemCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] HeldItemCodes { get; set; } = Array.Empty<string>();

    public string[] AllowedTargetBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedTargetBlockCodes { get; set; } = Array.Empty<string>();
}
