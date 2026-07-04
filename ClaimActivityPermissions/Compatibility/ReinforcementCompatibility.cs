using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace ClaimActivityPermissions;

internal static class ReinforcementCompatibility
{
    public static bool OnPlumbAndSquareInteractPrefix(
        ItemPlumbAndSquare __instance,
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        EntitySelection entitySel,
        bool firstEvent,
        ref EnumHandHandling handling)
    {
        if (byEntity.World.Side != EnumAppSide.Server || blockSel == null)
        {
            return true;
        }

        if (byEntity.Api.ModLoader.GetModSystem<ClaimActivityPermissionsModSystem>() is not { } modSystem)
        {
            return true;
        }

        return modSystem.TryHandleClaimReinforcement(slot, byEntity, blockSel, ref handling);
    }
}
