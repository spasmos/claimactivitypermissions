namespace ClaimActivityPermissions;

public class SignWritingActivityConfig
{
    public bool Enabled { get; set; }

    public string PrivilegeCode { get; set; } = string.Empty;

    public bool RequireUseAccess { get; set; }

    public bool AllowEditAllowedSigns { get; set; }

    public bool ProtectAdminEditedSigns { get; set; }

    public string[] AdminProtectionPrivileges { get; set; } = Array.Empty<string>();

    public string[] AllowedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] AllowedBlockCodes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodes { get; set; } = Array.Empty<string>();
}
