using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace ClaimActivityPermissions;

internal static class WorldMapAccessCompatibility
{
    public static bool OnWorldMapTryAccessPrefix(
        IPlayer player,
        BlockPos pos,
        EnumBlockAccessFlags accessFlag,
        ref bool __result)
    {
        if (player?.Entity?.Api?.ModLoader.GetModSystem<ClaimActivityPermissionsModSystem>() is not { } modSystem)
        {
            return true;
        }

        return modSystem.TryGrantDirectTryAccess(player, pos, accessFlag, ref __result);
    }
}
