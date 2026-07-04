namespace ClaimActivityPermissions;

public class ForestryActivityConfig
{
    public bool Enabled { get; set; }

    public string PrivilegeCode { get; set; } = string.Empty;

    public bool RequireUseAccess { get; set; }

    public bool AllowBreakAllowedBlocks { get; set; }

    public bool AllowPlantTreeSeeds { get; set; }

    public string[] AllowedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedBlockCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodes { get; set; } = Array.Empty<string>();

    public string[] AllowedPlantableCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedPlantableCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedPlantableCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedPlantableCodes { get; set; } = Array.Empty<string>();
}
