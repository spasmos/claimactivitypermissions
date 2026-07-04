using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace ClaimActivityPermissions;

internal static class InteractionRestrictionsCompatibility
{
    public static bool OnRightClickPickupPrefix(
        IWorldAccessor world,
        IPlayer byPlayer,
        BlockSelection blockSel,
        ref EnumHandling handling,
        ref bool __result)
    {
        if (blockSel == null
            || byPlayer?.Entity?.Api?.ModLoader.GetModSystem<ClaimActivityPermissionsModSystem>() is not { } modSystem)
        {
            return true;
        }

        Block block = world.BlockAccessor.GetBlock(blockSel.Position);
        if (world.Side == EnumAppSide.Client && modSystem.ShouldBlockClientPickupPrediction(byPlayer, blockSel.Position, block))
        {
            handling = EnumHandling.PreventDefault;
            __result = false;
            return false;
        }

        if (world.Side != EnumAppSide.Server)
        {
            return true;
        }

        if (!modSystem.TryDenyConfiguredBlockPickup(byPlayer, blockSel.Position, block))
        {
            return true;
        }

        handling = EnumHandling.PreventDefault;
        __result = false;
        return false;
    }

    public static bool OnToolMoldInteractPrefix(
        IWorldAccessor world,
        IPlayer byPlayer,
        BlockSelection blockSel,
        ref bool __result)
    {
        if (blockSel == null
            || byPlayer?.Entity?.Api?.ModLoader.GetModSystem<ClaimActivityPermissionsModSystem>() is not { } modSystem
            || world.BlockAccessor.GetBlockEntity(blockSel.Position) is not BlockEntityToolMold mold)
        {
            return true;
        }

        if (mold.Shattered
            || byPlayer.Entity.Controls.ShiftKey
            || byPlayer.Entity.Controls.HandUse != EnumHandInteract.None
            || mold.FillLevel != 0)
        {
            return true;
        }

        ItemStack? activeStack = byPlayer.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        if (activeStack?.Collectible is not null
            && activeStack.Collectible is not BlockToolMold
            && activeStack.Collectible is not BlockIngotMold)
        {
            return true;
        }

        if (world.Side == EnumAppSide.Client && modSystem.ShouldBlockClientPickupPrediction(byPlayer, blockSel.Position, mold.Block))
        {
            __result = false;
            return false;
        }

        if (world.Side != EnumAppSide.Server)
        {
            return true;
        }

        if (!modSystem.TryDenyConfiguredBlockPickup(byPlayer, blockSel.Position, mold.Block))
        {
            return true;
        }

        __result = false;
        return false;
    }

    public static bool OnIngotMoldInteractPrefix(
        IWorldAccessor world,
        IPlayer byPlayer,
        BlockSelection blockSel,
        ref bool __result)
    {
        if (blockSel == null
            || byPlayer?.Entity?.Api?.ModLoader.GetModSystem<ClaimActivityPermissionsModSystem>() is not { } modSystem
            || world.BlockAccessor.GetBlockEntity(blockSel.Position) is not BlockEntityIngotMold mold)
        {
            return true;
        }

        if (byPlayer.Entity.Controls.ShiftKey || byPlayer.Entity.Controls.HandUse != EnumHandInteract.None)
        {
            return true;
        }

        mold.SetSelectedSide(blockSel.HitPosition);
        if (mold.GetSelectedStateAwareContents() != null && mold.SelectedIsHardened && !mold.SelectedShattered)
        {
            return true;
        }

        if (mold.FillLevelLeft != 0 && mold.FillLevelRight != 0)
        {
            return true;
        }

        if (mold.SelectedMold == null || mold.SelectedFillLevel != 0 || mold.SelectedShattered)
        {
            return true;
        }

        ItemStack? activeStack = byPlayer.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        if (activeStack?.Collectible is not null
            && activeStack.Collectible is not BlockToolMold
            && activeStack.Collectible is not BlockIngotMold)
        {
            return true;
        }

        Block block = mold.SelectedMold.Block ?? mold.Block;
        if (world.Side == EnumAppSide.Client && modSystem.ShouldBlockClientPickupPrediction(byPlayer, blockSel.Position, block))
        {
            __result = false;
            return false;
        }

        if (world.Side != EnumAppSide.Server)
        {
            return true;
        }

        if (!modSystem.TryDenyConfiguredBlockPickup(byPlayer, blockSel.Position, block))
        {
            return true;
        }

        __result = false;
        return false;
    }
}
