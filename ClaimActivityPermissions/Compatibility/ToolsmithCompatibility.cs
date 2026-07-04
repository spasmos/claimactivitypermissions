using Vintagestory.API.Common;

namespace ClaimActivityPermissions;

internal static class ToolsmithCompatibility
{
    private static readonly string[] DefaultAllowedBlockCodePrefixes =
    {
        "toolsmith:workbench-",
        "toolsmith:grindstone-",
        "game:barrel"
    };

    public static string[] CreateDefaultAllowedBlockCodePrefixes()
    {
        return (string[])DefaultAllowedBlockCodePrefixes.Clone();
    }

    public static bool IsClientCandidateBlock(Block block)
    {
        string blockCode = block.Code?.ToString() ?? string.Empty;
        return MatchesAnyPrefix(blockCode, DefaultAllowedBlockCodePrefixes);
    }

    private static bool MatchesAnyPrefix(string code, IEnumerable<string> prefixes)
    {
        foreach (string prefix in prefixes)
        {
            if (code.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
