using Vintagestory.API.Common;

namespace ClaimActivityPermissions;

internal readonly record struct ClaimRuleMatch(LandClaim? Claim, ClaimActivityRule Rule);
