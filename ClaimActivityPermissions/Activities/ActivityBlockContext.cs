using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace ClaimActivityPermissions;

internal readonly record struct ActivityBlockContext(
    IPlayer Player,
    BlockPos Position,
    Block Block,
    EnumBlockAccessFlags AccessType,
    ClaimActivityRule? Rule,
    EnumAppSide Side,
    IWorldAccessor? World = null);
