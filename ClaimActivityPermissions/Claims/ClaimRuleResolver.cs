using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ClaimActivityPermissions;

internal sealed class ClaimRuleResolver
{
    private readonly ICoreAPI? api;
    private readonly ICoreServerAPI? sapi;
    private readonly ClaimActivityPermissionsConfig config;

    public ClaimRuleResolver(ICoreAPI? api, ClaimActivityPermissionsConfig config)
    {
        this.api = api;
        this.sapi = api as ICoreServerAPI;
        this.config = config;
    }

    public ClaimActivityRule? FindClaimRuleForPosition(BlockPos pos)
    {
        if (api == null || api.Side != EnumAppSide.Server || sapi == null)
        {
            return config.Claims.FirstOrDefault(rule => rule.Enabled);
        }

        LandClaim[] claims = sapi.World.Claims.Get(pos) ?? Array.Empty<LandClaim>();
        return FindClaimRule(claims);
    }

    public IEnumerable<ClaimRuleMatch> FindClaimRuleMatchesForPosition(BlockPos pos)
    {
        if (api == null || api.Side != EnumAppSide.Server || sapi == null)
        {
            return config.Claims
                .Where(rule => rule.Enabled)
                .Select(rule => new ClaimRuleMatch(null, rule));
        }

        LandClaim[] claims = sapi.World.Claims.Get(pos) ?? Array.Empty<LandClaim>();
        return FindClaimRuleMatches(claims);
    }

    public IEnumerable<ClaimRuleMatch> FindClientClaimRuleMatchesForPosition(BlockPos pos)
    {
        if (api == null || api.Side != EnumAppSide.Client)
        {
            return Enumerable.Empty<ClaimRuleMatch>();
        }

        try
        {
            LandClaim[] claims = api.World.Claims.Get(pos) ?? Array.Empty<LandClaim>();
            return FindClaimRuleMatches(claims);
        }
        catch
        {
            return Enumerable.Empty<ClaimRuleMatch>();
        }
    }

    public IEnumerable<ClaimRuleMatch> FindClaimRuleMatches(IEnumerable<LandClaim> claims)
    {
        List<ClaimRuleMatch> matches = new();
        HashSet<ClaimActivityRule> seenRules = new();

        foreach (LandClaim claim in claims)
        {
            foreach (ClaimActivityRule claimRule in config.Claims)
            {
                if (!claimRule.Enabled || !ClaimMatches(claimRule, claim) || !seenRules.Add(claimRule))
                {
                    continue;
                }

                matches.Add(new ClaimRuleMatch(claim, claimRule));
            }
        }

        return matches;
    }

    public IEnumerable<ClaimRuleMatch> FindClaimRuleMatches(LandClaim claim, BlockPos pos)
    {
        List<ClaimRuleMatch> matches = new();
        HashSet<ClaimActivityRule> seenRules = new();

        foreach (ClaimActivityRule claimRule in config.Claims)
        {
            if (!claimRule.Enabled || !ClaimMatches(claimRule, claim) || !seenRules.Add(claimRule))
            {
                continue;
            }

            matches.Add(new ClaimRuleMatch(claim, claimRule));
        }

        if (sapi == null)
        {
            return matches;
        }

        foreach (ClaimRuleMatch match in FindClaimRuleMatches(sapi.World.Claims.Get(pos) ?? Array.Empty<LandClaim>()))
        {
            if (seenRules.Add(match.Rule))
            {
                matches.Add(match);
            }
        }

        return matches;
    }

    public ClaimActivityRule? FindClaimRule(IEnumerable<LandClaim> claims)
    {
        foreach (LandClaim claim in claims)
        {
            ClaimActivityRule? rule = FindClaimRule(claim);
            if (rule != null)
            {
                return rule;
            }
        }

        return null;
    }

    public ClaimActivityRule? FindClaimRule(LandClaim claim)
    {
        foreach (ClaimActivityRule claimRule in config.Claims)
        {
            if (claimRule.Enabled && ClaimMatches(claimRule, claim))
            {
                return claimRule;
            }
        }

        return null;
    }

    public ClaimActivityRule? FindClaimRule(LandClaim claim, BlockPos pos)
    {
        ClaimActivityRule? exactRule = FindClaimRule(claim);
        if (exactRule != null)
        {
            return exactRule;
        }

        if (sapi == null)
        {
            return null;
        }

        LandClaim[] claimsAtPosition = sapi.World.Claims.Get(pos) ?? Array.Empty<LandClaim>();
        foreach (LandClaim claimAtPosition in claimsAtPosition)
        {
            if (ReferenceEquals(claimAtPosition, claim))
            {
                continue;
            }

            ClaimActivityRule? rule = FindClaimRule(claimAtPosition);
            if (rule != null)
            {
                return rule;
            }
        }

        return null;
    }

    private bool ClaimMatches(ClaimActivityRule rule, LandClaim claim)
    {
        bool idFilterEmpty = rule.AllowedClaimIds.Length == 0;
        bool ownerFilterEmpty = rule.AllowedClaimOwnerNames.Length == 0;
        bool descriptionFilterEmpty = rule.AllowedClaimDescriptions.Length == 0;
        if (idFilterEmpty && ownerFilterEmpty && descriptionFilterEmpty)
        {
            return true;
        }

        if (!idFilterEmpty)
        {
            int claimId = GetOwnerClaimId(claim);
            if (claimId >= 0 && rule.AllowedClaimIds.Contains(claimId))
            {
                return true;
            }
        }

        string ownerName = claim.LastKnownOwnerName ?? string.Empty;
        string ownerUid = claim.OwnedByPlayerUid ?? string.Empty;
        string description = claim.Description ?? string.Empty;

        foreach (string allowedOwner in rule.AllowedClaimOwnerNames)
        {
            if (ownerName.Contains(allowedOwner, StringComparison.OrdinalIgnoreCase)
                || ownerUid.Equals(allowedOwner, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        foreach (string allowedDescription in rule.AllowedClaimDescriptions)
        {
            if (description.Contains(allowedDescription, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private int GetOwnerClaimId(LandClaim targetClaim)
    {
        if (sapi == null)
        {
            return -1;
        }

        int index = 0;
        foreach (LandClaim claim in sapi.World.Claims.All)
        {
            if (BelongsToSameClaimOwner(claim, targetClaim))
            {
                if (ReferenceEquals(claim, targetClaim))
                {
                    return index;
                }

                index++;
            }
        }

        return -1;
    }

    private static bool BelongsToSameClaimOwner(LandClaim claim, LandClaim targetClaim)
    {
        return string.Equals(claim.OwnedByPlayerUid ?? string.Empty, targetClaim.OwnedByPlayerUid ?? string.Empty, StringComparison.Ordinal)
            && claim.OwnedByPlayerGroupUid == targetClaim.OwnedByPlayerGroupUid
            && claim.OwnedByEntityId == targetClaim.OwnedByEntityId;
    }
}
