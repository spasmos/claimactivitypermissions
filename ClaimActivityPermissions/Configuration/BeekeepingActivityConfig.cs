namespace ClaimActivityPermissions;

public class BeekeepingActivityConfig
{
    public bool Enabled { get; set; }

    public string PrivilegeCode { get; set; } = string.Empty;

    public bool RequireUseAccess { get; set; }

    public bool AllowUseAllowedBlocks { get; set; }

    public bool AllowBreakAllowedBlocks { get; set; }

    public bool AllowPlaceAllowedBlocks { get; set; }

    public string[] AllowedHiveBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedHiveBlockCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedHiveBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedHiveBlockCodes { get; set; } = Array.Empty<string>();

    public string[] AllowedSupportBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedSupportBlockCodes { get; set; } = Array.Empty<string>();
}
