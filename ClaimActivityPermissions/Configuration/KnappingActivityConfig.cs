namespace ClaimActivityPermissions;

public class KnappingActivityConfig
{
    public bool Enabled { get; set; }

    public string PrivilegeCode { get; set; } = string.Empty;

    public bool RequireUseAccess { get; set; }

    public bool AllowKnapping { get; set; }

    public string[] AllowedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedBlockCodes { get; set; } = Array.Empty<string>();

    public string[] AllowedBaseMaterialCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedBaseMaterialCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedBaseMaterialCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedBaseMaterialCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodes { get; set; } = Array.Empty<string>();
}
