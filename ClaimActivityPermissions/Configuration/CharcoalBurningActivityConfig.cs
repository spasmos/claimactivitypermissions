namespace ClaimActivityPermissions;

public class CharcoalBurningActivityConfig
{
    public bool Enabled { get; set; }

    public string PrivilegeCode { get; set; } = string.Empty;

    public bool RequireUseAccess { get; set; }

    public bool AllowUseAllowedBlocks { get; set; }

    public bool AllowBreakAllowedBlocks { get; set; }

    public bool AllowPlaceAllowedItems { get; set; }

    public string[] AllowedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedBlockCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodes { get; set; } = Array.Empty<string>();

    public string[] AllowedItemCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedItemCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedItemCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedItemCodes { get; set; } = Array.Empty<string>();
}
