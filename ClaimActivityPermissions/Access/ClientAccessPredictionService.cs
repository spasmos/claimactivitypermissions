using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace ClaimActivityPermissions;

internal sealed class ClientAccessPredictionService
{
    private readonly System.Func<ICoreAPI?> api;
    private readonly FarmingActivityHandler farmingHandler;
    private readonly KnappingActivityHandler knappingHandler;

    public ClientAccessPredictionService(
        System.Func<ICoreAPI?> api,
        FarmingActivityHandler farmingHandler,
        KnappingActivityHandler knappingHandler)
    {
        this.api = api;
        this.farmingHandler = farmingHandler;
        this.knappingHandler = knappingHandler;
    }

    public bool TryGrant(
        IPlayer player,
        BlockPos pos,
        Block block,
        EnumBlockAccessFlags accessType,
        out string claimant)
    {
        claimant = string.Empty;
        ICoreAPI? coreApi = api();
        if (coreApi?.Side != EnumAppSide.Client)
        {
            return false;
        }

        bool isBreakAccess = accessType == EnumBlockAccessFlags.BuildOrBreak;
        bool isUseAccess = accessType == EnumBlockAccessFlags.Use;
        if (!isBreakAccess && !isUseAccess)
        {
            return false;
        }

        if (TryGrantFarming(player, pos, block, accessType))
        {
            claimant = "custommessage-claimactivitypermissions-farming";
            return true;
        }

        if (TryGrantMaintenance(player, block, accessType))
        {
            claimant = "custommessage-claimactivitypermissions-maintenance";
            return true;
        }

        if (TryGrantBillposting(player, accessType))
        {
            claimant = "custommessage-claimactivitypermissions-maintenance";
            return true;
        }

        if (isBreakAccess && ForagingActivityHandler.IsAllowedBlock(block, new ForagingActivityConfig(), out _))
        {
            claimant = "custommessage-claimactivitypermissions-foraging";
            return true;
        }

        if (knappingHandler.IsAllowedAccess(block, player, null, allowBaseMaterialPlacement: true, EnumAppSide.Client, coreApi.World, out _))
        {
            claimant = "custommessage-claimactivitypermissions-knapping";
            return true;
        }

        if (isBreakAccess && ForestryActivityHandler.IsClientCandidateBlock(block))
        {
            claimant = "custommessage-claimactivitypermissions-forestry";
            return true;
        }

        if (TryGrantForestryPlacement(player, pos, block, coreApi.World, accessType))
        {
            claimant = "custommessage-claimactivitypermissions-forestry";
            return true;
        }

        if (TryGrantBeekeeping(player, pos, block, coreApi.World, accessType))
        {
            claimant = "custommessage-claimactivitypermissions-beekeeping";
            return true;
        }

        if ((isUseAccess || isBreakAccess) && ToolsmithingActivityHandler.IsClientCandidateBlock(block))
        {
            claimant = "custommessage-claimactivitypermissions-toolsmithing";
            return true;
        }

        if (TryGrantPitKilnWork(player, block, accessType))
        {
            claimant = "custommessage-claimactivitypermissions-pitkilnwork";
            return true;
        }

        if (TryGrantCharcoalBurning(player, block, accessType))
        {
            claimant = "custommessage-claimactivitypermissions-charcoalburning";
            return true;
        }

        if (TryGrantPanningWork(player, block, accessType))
        {
            claimant = "custommessage-claimactivitypermissions-panningwork";
            return true;
        }

        if (TryGrantHarvestProcessing(player, block, accessType))
        {
            claimant = "custommessage-claimactivitypermissions-harvestprocessing";
            return true;
        }

        return false;
    }

    private bool TryGrantFarming(IPlayer player, BlockPos pos, Block block, EnumBlockAccessFlags accessType)
    {
        ICoreAPI? coreApi = api();
        FarmingActivityConfig farming = new();
        if (accessType == EnumBlockAccessFlags.Use)
        {
            return farmingHandler.IsAllowedUseAccess(block, pos, player, null, EnumAppSide.Client, coreApi?.World, out _, out _);
        }

        if (accessType != EnumBlockAccessFlags.BuildOrBreak)
        {
            return false;
        }

        return farmingHandler.IsAllowedCrop(block, pos, null, EnumAppSide.Client, coreApi?.World, out _, out _)
            || farmingHandler.IsAllowedPlacement(block, pos, player, farming, coreApi?.World, out _);
    }

    private static bool TryGrantMaintenance(IPlayer player, Block block, EnumBlockAccessFlags accessType)
    {
        MaintenanceActivityConfig maintenance = new();
        if (accessType == EnumBlockAccessFlags.Use)
        {
            return MaintenanceActivityHandler.IsAllowedBlock(block, maintenance, out _)
                || IsClientCandidateMaintenanceBlock(block);
        }

        return accessType == EnumBlockAccessFlags.BuildOrBreak
            && (MaintenanceActivityHandler.IsAllowedBlock(block, maintenance, out _)
                || MaintenanceActivityHandler.IsAllowedPlacement(block, player, maintenance, out _)
                || IsClientCandidateMaintenanceBlock(block)
                || IsClientCandidateMaintenanceActivePlacementCode(player));
    }

    private static bool TryGrantBillposting(IPlayer player, EnumBlockAccessFlags accessType)
    {
        if (accessType != EnumBlockAccessFlags.BuildOrBreak || player.Entity?.Controls.CtrlKey != true)
        {
            return false;
        }

        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        CollectibleObject? collectible = activeStack?.Collectible;
        string activeCode = collectible?.Code?.ToString() ?? string.Empty;
        if (activeCode.Equals("game:lore-paper", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (CollectibleBehavior behavior in collectible?.CollectibleBehaviors ?? Array.Empty<CollectibleBehavior>())
        {
            Type behaviorType = behavior.GetType();
            if (behaviorType.FullName?.Equals("billposting.BehaviorBillpostable", StringComparison.OrdinalIgnoreCase) == true
                || behaviorType.Name.Equals("BehaviorBillpostable", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsClientCandidateMaintenanceBlock(Block block)
    {
        string blockCode = block.Code?.ToString() ?? string.Empty;
        return blockCode.StartsWith("game:woodbucket", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:torch-", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsClientCandidateMaintenanceActivePlacementCode(IPlayer player)
    {
        ItemStack? activeStack = player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        string activeCode = activeStack?.Collectible?.Code?.ToString() ?? string.Empty;
        string blockCode = activeStack?.Block?.Code?.ToString() ?? string.Empty;
        if (activeCode.StartsWith("game:torch-", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:torch-", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        bool isWoodBucket = activeCode.StartsWith("game:woodbucket", StringComparison.OrdinalIgnoreCase)
            || blockCode.StartsWith("game:woodbucket", StringComparison.OrdinalIgnoreCase);

        if (isWoodBucket && player.Entity?.Controls.ShiftKey == true)
        {
            return true;
        }

        return IsClientCandidateHeldItemPlacementCode(player, activeStack, activeCode)
            || IsActiveLiquidSpill(player, activeStack);
    }

    private static bool IsClientCandidateHeldItemPlacementCode(IPlayer player, ItemStack? activeStack, string activeCode)
    {
        if (player.Entity?.Controls.RightMouseDown != true || player.Entity.Controls.LeftMouseDown)
        {
            return false;
        }

        CollectibleObject? collectible = activeStack?.Collectible;
        Type? collectibleType = collectible?.GetType();
        if (collectibleType?.Name.Equals("ItemBoat", StringComparison.OrdinalIgnoreCase) == true
            || collectibleType?.Name.Equals("ItemRoller", StringComparison.OrdinalIgnoreCase) == true)
        {
            return true;
        }

        return activeCode.Equals("game:roller", StringComparison.OrdinalIgnoreCase)
            || activeCode.StartsWith("game:boat-", StringComparison.OrdinalIgnoreCase)
            || activeCode.StartsWith("game:raft-", StringComparison.OrdinalIgnoreCase)
            || activeCode.StartsWith("barkcanoe:barkcanoe-", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsActiveLiquidSpill(IPlayer player, ItemStack? activeStack)
    {
        if (player.Entity?.Controls.CtrlKey != true || player.Entity.Controls.ShiftKey)
        {
            return false;
        }

        if (activeStack?.Collectible is not BlockLiquidContainerBase container)
        {
            return false;
        }

        ItemStack? content = container.GetContent(activeStack);
        WaterTightContainableProps? props = container.GetContentProps(activeStack);
        return content != null
            && container.GetCurrentLitres(activeStack) > 0
            && props?.AllowSpill == true
            && props.WhenSpilled != null;
    }

    private static bool TryGrantForestryPlacement(
        IPlayer player,
        BlockPos pos,
        Block block,
        IWorldAccessor? world,
        EnumBlockAccessFlags accessType)
    {
        return accessType == EnumBlockAccessFlags.BuildOrBreak
            && ForestryActivityHandler.IsAllowedPlacement(
                block,
                pos,
                player,
                world,
                new ForestryActivityConfig { Enabled = true },
                out _);
    }

    private static bool TryGrantBeekeeping(
        IPlayer player,
        BlockPos pos,
        Block block,
        IWorldAccessor? world,
        EnumBlockAccessFlags accessType)
    {
        if (accessType != EnumBlockAccessFlags.Use && accessType != EnumBlockAccessFlags.BuildOrBreak)
        {
            return false;
        }

        BeekeepingActivityConfig beekeeping = new() { Enabled = true };
        return BeekeepingActivityHandler.IsAllowedBlock(block, beekeeping, out _)
            || BeekeepingActivityHandler.IsAllowedPlacement(block, pos, player, world, beekeeping, out _);
    }

    private static bool TryGrantPitKilnWork(IPlayer player, Block block, EnumBlockAccessFlags accessType)
    {
        if (accessType != EnumBlockAccessFlags.Use && accessType != EnumBlockAccessFlags.BuildOrBreak)
        {
            return false;
        }

        return PitKilnWorkActivityHandler.IsClientCandidateBlock(block)
            || PitKilnWorkActivityHandler.IsClientCandidateActiveCode(player);
    }

    private static bool TryGrantCharcoalBurning(IPlayer player, Block block, EnumBlockAccessFlags accessType)
    {
        if (accessType != EnumBlockAccessFlags.Use && accessType != EnumBlockAccessFlags.BuildOrBreak)
        {
            return false;
        }

        return CharcoalBurningActivityHandler.IsClientCandidateBlock(block)
            || CharcoalBurningActivityHandler.IsClientCandidateActiveCode(player);
    }

    private static bool TryGrantPanningWork(IPlayer player, Block block, EnumBlockAccessFlags accessType)
    {
        if (accessType != EnumBlockAccessFlags.Use && accessType != EnumBlockAccessFlags.BuildOrBreak)
        {
            return false;
        }

        if (accessType == EnumBlockAccessFlags.Use)
        {
            return PanningWorkActivityHandler.IsClientCandidateUse(block, player);
        }

        if (player.Entity?.Controls.LeftMouseDown != true
            && PanningWorkActivityHandler.IsClientCandidateUse(block, player))
        {
            return true;
        }

        return PanningWorkActivityHandler.IsClientCandidateBlock(block)
            || PanningWorkActivityHandler.IsClientCandidateActivePlacementCode(player);
    }

    private static bool TryGrantHarvestProcessing(IPlayer player, Block block, EnumBlockAccessFlags accessType)
    {
        if (accessType != EnumBlockAccessFlags.Use && accessType != EnumBlockAccessFlags.BuildOrBreak)
        {
            return false;
        }

        if (accessType == EnumBlockAccessFlags.Use)
        {
            return HarvestProcessingActivityHandler.IsClientCandidateBlock(block);
        }

        return HarvestProcessingActivityHandler.IsClientCandidateBlock(block)
            || HarvestProcessingActivityHandler.IsClientCandidateActiveCode(player);
    }
}
