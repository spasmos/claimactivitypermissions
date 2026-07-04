using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace ClaimActivityPermissions;

internal static class SignWritingCompatibility
{
    public static bool OnSignReceivedClientPacketPrefix(
        BlockEntitySign __instance,
        IPlayer player,
        int packetid,
        byte[] data)
    {
        if (player?.Entity?.Api?.ModLoader.GetModSystem<ClaimActivityPermissionsModSystem>() is not { } modSystem)
        {
            return true;
        }

        return modSystem.TryHandleSignPacket(__instance, player, packetid, data);
    }

    public static void OnSignReceivedClientPacketPostfix(
        BlockEntitySign __instance,
        IPlayer player,
        int packetid)
    {
        if (player?.Entity?.Api?.ModLoader.GetModSystem<ClaimActivityPermissionsModSystem>() is not { } modSystem)
        {
            return;
        }

        modSystem.MarkAdminEditedSignAfterVanillaSave(__instance, player, packetid);
    }
}
