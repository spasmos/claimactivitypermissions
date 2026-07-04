namespace ClaimActivityPermissions;

public class ToolsmithingActivityConfig
{
    public bool Enabled { get; set; }

    public string PrivilegeCode { get; set; } = string.Empty;

    public bool RequireUseAccess { get; set; }

    public bool AllowUseAllowedBlocks { get; set; }

    public bool AllowBreakAllowedBlocks { get; set; }

    public bool AllowInternalBuildOrBreakAccess { get; set; }

    public string[] AllowedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedBlockCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodes { get; set; } = Array.Empty<string>();
}
