using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace ClaimActivityPermissions;

internal static class HeldItemPlacementCompatibility
{
    public static bool OnItemRollerInteractPrefix(
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        EntitySelection entitySel,
        bool firstEvent,
        ref EnumHandHandling handling)
    {
        if (byEntity.World.Side != EnumAppSide.Server || blockSel == null || slot.Itemstack == null)
        {
            return true;
        }

        EntityPlayer? entityPlayer = byEntity as EntityPlayer;
        IPlayer? player = entityPlayer?.Player;
        if (player == null)
        {
            return true;
        }

        if (byEntity.Api.ModLoader.GetModSystem<ClaimActivityPermissionsModSystem>() is not { } modSystem)
        {
            return true;
        }

        if (!modSystem.TryAuthorizeMaintenanceHeldItemPlacement(player, blockSel.Position, slot.Itemstack, out bool allow))
        {
            return true;
        }

        if (!allow)
        {
            handling = EnumHandHandling.PreventDefault;
        }

        return allow;
    }
}
