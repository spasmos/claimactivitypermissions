using HarmonyLib;
using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace ClaimActivityPermissions;

internal sealed class ClaimActivityPatchRegistry : IDisposable
{
    private readonly string harmonyId;
    private readonly ICoreAPI api;
    private readonly Harmony harmony;
    private readonly List<ClaimActivityPatchStatus> statuses = new();

    public IReadOnlyList<ClaimActivityPatchStatus> Statuses => statuses;

    public ClaimActivityPatchRegistry(string harmonyId, ICoreAPI api)
    {
        this.harmonyId = harmonyId;
        this.api = api;
        harmony = new Harmony(harmonyId);
    }

    public void Register(ICoreServerAPI? serverApi)
    {
        if (serverApi != null)
        {
            PatchReinforcementTool(serverApi);
            BillpostingCompatibility.Register(serverApi, this);
            PatchSignWriting(serverApi);
        }

        PatchWorldMapTryAccess();
        PatchMaintenancePlacement();
        PatchHeldItemPlacement();
        PatchInteractionRestrictions();
        CoreOfArtsCompatibility.Register(api, this);
    }

    public void Dispose()
    {
        harmony.UnpatchAll(harmonyId);
    }

    private void PatchReinforcementTool(ICoreServerAPI serverApi)
    {
        var method = AccessTools.Method(typeof(ItemPlumbAndSquare), nameof(ItemPlumbAndSquare.OnHeldInteractStart));
        if (method == null)
        {
            RecordPatchStatus("ItemPlumbAndSquare.OnHeldInteractStart", ClaimActivityPatchState.Skipped, "method not found");
            serverApi.Logger.Warning("[ClaimActivityPermissions] ItemPlumbAndSquare.OnHeldInteractStart was not found. Reinforcement support was not registered.");
            return;
        }

        if (TryApplyPatch(
            "ItemPlumbAndSquare.OnHeldInteractStart",
            method,
            prefix: new HarmonyMethod(typeof(ReinforcementCompatibility), nameof(ReinforcementCompatibility.OnPlumbAndSquareInteractPrefix))))
        {
            serverApi.Logger.Notification("[ClaimActivityPermissions] Registered claim activity handlers.");
        }
    }

    private void PatchSignWriting(ICoreServerAPI serverApi)
    {
        var onReceivedClientPacket = AccessTools.Method(typeof(BlockEntitySign), nameof(BlockEntitySign.OnReceivedClientPacket));

        if (onReceivedClientPacket == null)
        {
            RecordPatchStatus("BlockEntitySign.OnReceivedClientPacket", ClaimActivityPatchState.Skipped, "method not found");
            serverApi.Logger.Warning("[ClaimActivityPermissions] BlockEntitySign.OnReceivedClientPacket was not found. Sign writing support was not registered.");
            return;
        }

        if (TryApplyPatch(
            "BlockEntitySign.OnReceivedClientPacket",
            onReceivedClientPacket,
            prefix: new HarmonyMethod(typeof(SignWritingCompatibility), nameof(SignWritingCompatibility.OnSignReceivedClientPacketPrefix)),
            postfix: new HarmonyMethod(typeof(SignWritingCompatibility), nameof(SignWritingCompatibility.OnSignReceivedClientPacketPostfix))))
        {
            serverApi.Logger.Notification("[ClaimActivityPermissions] Registered sign writing support.");
        }
    }

    private void PatchWorldMapTryAccess()
    {
        Type? worldMapType = AccessTools.TypeByName("Vintagestory.Common.WorldMap");
        var method = worldMapType == null
            ? null
            : AccessTools.Method(worldMapType, "TryAccess", new[] { typeof(IPlayer), typeof(BlockPos), typeof(EnumBlockAccessFlags) });

        if (method == null)
        {
            RecordPatchStatus("Vintagestory.Common.WorldMap.TryAccess", ClaimActivityPatchState.Skipped, "method not found");
            api.Logger.Warning("[ClaimActivityPermissions] Vintagestory.Common.WorldMap.TryAccess was not found. Direct TryAccess maintenance support was not registered.");
            return;
        }

        if (TryApplyPatch(
            "Vintagestory.Common.WorldMap.TryAccess",
            method,
            prefix: new HarmonyMethod(typeof(WorldMapAccessCompatibility), nameof(WorldMapAccessCompatibility.OnWorldMapTryAccessPrefix))))
        {
            api.Logger.Notification("[ClaimActivityPermissions] Registered direct TryAccess activity support.");
        }
    }

    private void PatchMaintenancePlacement()
    {
        var method = AccessTools.Method(
            typeof(BlockBehaviorHorizontalAttachable),
            nameof(BlockBehaviorHorizontalAttachable.TryPlaceBlock));

        if (method == null)
        {
            RecordPatchStatus("BlockBehaviorHorizontalAttachable.TryPlaceBlock", ClaimActivityPatchState.Skipped, "method not found");
            api.Logger.Warning("[ClaimActivityPermissions] BlockBehaviorHorizontalAttachable.TryPlaceBlock was not found. Horizontal maintenance placement support was not registered.");
            return;
        }

        TryApplyPatch(
            "BlockBehaviorHorizontalAttachable.TryPlaceBlock",
            method,
            prefix: new HarmonyMethod(typeof(MaintenancePlacementCompatibility), nameof(MaintenancePlacementCompatibility.OnHorizontalAttachableTryPlaceBlockPrefix)),
            postfix: new HarmonyMethod(typeof(MaintenancePlacementCompatibility), nameof(MaintenancePlacementCompatibility.OnHorizontalAttachableTryPlaceBlockPostfix)));
    }

    private void PatchHeldItemPlacement()
    {
        var itemRollerInteract = AccessTools.Method(typeof(ItemRoller), nameof(ItemRoller.OnHeldInteractStart));
        if (itemRollerInteract == null)
        {
            RecordPatchStatus("ItemRoller.OnHeldInteractStart", ClaimActivityPatchState.Skipped, "method not found");
            api.Logger.Warning("[ClaimActivityPermissions] ItemRoller.OnHeldInteractStart was not found. Roller boat construction maintenance support was not registered.");
            return;
        }

        TryApplyPatch(
            "ItemRoller.OnHeldInteractStart",
            itemRollerInteract,
            prefix: new HarmonyMethod(typeof(HeldItemPlacementCompatibility), nameof(HeldItemPlacementCompatibility.OnItemRollerInteractPrefix)));
    }

    private void PatchInteractionRestrictions()
    {
        var rightClickPickup = AccessTools.Method(typeof(BlockBehaviorRightClickPickup), nameof(BlockBehaviorRightClickPickup.OnBlockInteractStart));
        if (rightClickPickup != null)
        {
            TryApplyPatch(
                "BlockBehaviorRightClickPickup.OnBlockInteractStart",
                rightClickPickup,
                prefix: new HarmonyMethod(typeof(InteractionRestrictionsCompatibility), nameof(InteractionRestrictionsCompatibility.OnRightClickPickupPrefix)));
        }
        else
        {
            RecordPatchStatus("BlockBehaviorRightClickPickup.OnBlockInteractStart", ClaimActivityPatchState.Skipped, "method not found");
            api.Logger.Warning("[ClaimActivityPermissions] BlockBehaviorRightClickPickup.OnBlockInteractStart was not found. Generic pickup restrictions will not be registered.");
        }

        var toolMoldInteract = AccessTools.Method(typeof(BlockToolMold), nameof(BlockToolMold.OnBlockInteractStart), new[] { typeof(IWorldAccessor), typeof(IPlayer), typeof(BlockSelection) });
        if (toolMoldInteract != null)
        {
            TryApplyPatch(
                "BlockToolMold.OnBlockInteractStart",
                toolMoldInteract,
                prefix: new HarmonyMethod(typeof(InteractionRestrictionsCompatibility), nameof(InteractionRestrictionsCompatibility.OnToolMoldInteractPrefix)));
        }
        else
        {
            RecordPatchStatus("BlockToolMold.OnBlockInteractStart", ClaimActivityPatchState.Skipped, "method not found");
            api.Logger.Warning("[ClaimActivityPermissions] BlockToolMold.OnBlockInteractStart was not found. Tool mold pickup restrictions will not be registered.");
        }

        var ingotMoldInteract = AccessTools.Method(typeof(BlockIngotMold), nameof(BlockIngotMold.OnBlockInteractStart), new[] { typeof(IWorldAccessor), typeof(IPlayer), typeof(BlockSelection) });
        if (ingotMoldInteract != null)
        {
            TryApplyPatch(
                "BlockIngotMold.OnBlockInteractStart",
                ingotMoldInteract,
                prefix: new HarmonyMethod(typeof(InteractionRestrictionsCompatibility), nameof(InteractionRestrictionsCompatibility.OnIngotMoldInteractPrefix)));
        }
        else
        {
            RecordPatchStatus("BlockIngotMold.OnBlockInteractStart", ClaimActivityPatchState.Skipped, "method not found");
            api.Logger.Warning("[ClaimActivityPermissions] BlockIngotMold.OnBlockInteractStart was not found. Ingot mold pickup restrictions will not be registered.");
        }

        FromGoldenCombsCompatibility.Register(api, this);

        api.Logger.Notification("[ClaimActivityPermissions] Registered interaction restriction support.");
    }

    internal void RecordPatchStatus(string name, ClaimActivityPatchState state, string message)
    {
        statuses.Add(new ClaimActivityPatchStatus(name, state, message));
    }

    internal bool TryApplyPatch(string name, MethodBase method, HarmonyMethod? prefix = null, HarmonyMethod? postfix = null)
    {
        try
        {
            harmony.Patch(method, prefix: prefix, postfix: postfix);
            RecordPatchStatus(name, ClaimActivityPatchState.Registered, "registered");
            return true;
        }
        catch (Exception ex)
        {
            string message = $"patch failed: {ex.GetType().Name}: {ex.Message}";
            RecordPatchStatus(name, ClaimActivityPatchState.Failed, message);
            api.Logger.Warning("[ClaimActivityPermissions] Failed to patch {0}: {1}", name, message);
            return false;
        }
    }
}

internal enum ClaimActivityPatchState
{
    Registered,
    Skipped,
    Failed
}

internal readonly record struct ClaimActivityPatchStatus(string Name, ClaimActivityPatchState State, string Message);
