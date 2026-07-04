namespace ClaimActivityPermissions;

public class PanningWorkActivityConfig
{
    public bool Enabled { get; set; }

    public string PrivilegeCode { get; set; } = string.Empty;

    public bool RequireUseAccess { get; set; }

    public bool AllowPlaceAllowedBlocks { get; set; }

    public bool AllowBreakAllowedBlocks { get; set; }

    public bool AllowUseAllowedBlocks { get; set; }

    public bool RequirePannableAttribute { get; set; }

    public string[] AllowedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedBlockCodes { get; set; } = Array.Empty<string>();

    public string[] AllowedPanTargetBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedPanTargetBlockCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodes { get; set; } = Array.Empty<string>();
}
