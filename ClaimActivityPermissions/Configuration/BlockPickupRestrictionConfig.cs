namespace ClaimActivityPermissions;

public class BlockPickupRestrictionConfig
{
    public bool Enabled { get; set; }

    public string[] BypassPrivileges { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodePrefixes { get; set; } = Array.Empty<string>();

    public string[] DeniedBlockCodes { get; set; } = Array.Empty<string>();
}
