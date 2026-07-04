using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace ClaimActivityPermissions;

internal static class CoreOfArtsCompatibility
{
    private const string LiquidMixingTryCraftNowPatchName = "CoreOfArts.Systems.COALiquidMixingRecipe.TryCraftNow";

    public static void Register(ICoreAPI api, ClaimActivityPatchRegistry patchRegistry)
    {
        RegisterLiquidMixingCrashGuard(api, patchRegistry);
    }

    private static void RegisterLiquidMixingCrashGuard(ICoreAPI api, ClaimActivityPatchRegistry patchRegistry)
    {
        Type? liquidMixingRecipeType = AccessTools.TypeByName("CoreOfArts.Systems.COALiquidMixingRecipe");
        var tryCraftNow = liquidMixingRecipeType == null
            ? null
            : AccessTools.Method(liquidMixingRecipeType, "TryCraftNow");

        if (tryCraftNow == null)
        {
            patchRegistry.RecordPatchStatus(LiquidMixingTryCraftNowPatchName, ClaimActivityPatchState.Skipped, "method not found");
            api.Logger.Warning("[ClaimActivityPermissions] CoreOfArts COALiquidMixingRecipe.TryCraftNow was not found. CoreOfArts bucket crash guard will not be registered.");
            return;
        }

        if (patchRegistry.TryApplyPatch(
            LiquidMixingTryCraftNowPatchName,
            tryCraftNow,
            prefix: new HarmonyMethod(typeof(CoreOfArtsCompatibility), nameof(OnLiquidMixingTryCraftNowPrefix))))
        {
            api.Logger.Notification("[ClaimActivityPermissions] Registered CoreOfArts liquid mixing crash guard.");
        }
    }

    public static bool OnLiquidMixingTryCraftNowPrefix(
        ICoreAPI api,
        ItemSlot itemslot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        ref bool __result)
    {
        if (blockSel != null)
        {
            return true;
        }

        __result = TrySpillHeldContainerToAir(api, itemslot, byEntity);
        return false;
    }

    private static bool TrySpillHeldContainerToAir(ICoreAPI api, ItemSlot itemslot, EntityAgent byEntity)
    {
        if (api.Side != EnumAppSide.Server)
        {
            return false;
        }

        ItemStack? stack = itemslot.Itemstack;
        if (stack?.Collectible is not BlockLiquidContainerBase container)
        {
            return false;
        }

        ItemStack? contentStack = container.GetContent(stack);
        WaterTightContainableProps? contentProps = container.GetContentProps(stack);
        if (contentStack == null
            || contentProps?.AllowSpill != true
            || contentProps.WhenSpilled == null
            || container.GetCurrentLitres(stack) <= 0)
        {
            return false;
        }

        contentProps.WhenSpilled.Stack.Resolve(byEntity.World, "claimactivitypermissions-airspill");
        ItemStack? particleStack = contentProps.WhenSpilled.Stack.ResolvedItemstack?.Clone();
        if (particleStack != null)
        {
            particleStack.StackSize = contentStack.StackSize;
            Vec3d pos = new(byEntity.Pos.X, byEntity.Pos.Y + byEntity.LocalEyePos.Y - 0.25, byEntity.Pos.Z);
            byEntity.World.SpawnCubeParticles(pos, particleStack, 0.75f, Math.Min(100, Math.Max(8, contentStack.StackSize / 5)), 0.45f);
            byEntity.World.PlaySoundAt(new AssetLocation("sounds/environment/smallsplash"), pos.X, pos.Y, pos.Z, null, true, 32f, 1f);
        }

        EntityPlayer? entityPlayer = byEntity as EntityPlayer;
        IPlayer? player = entityPlayer?.Player;
        container.SetContent(stack, null!);
        itemslot.MarkDirty();
        player?.InventoryManager?.BroadcastHotbarSlot();
        container.DoLiquidMovedEffects(player, contentStack, contentStack.StackSize, BlockLiquidContainerBase.EnumLiquidDirection.Pour);
        return true;
    }
}
