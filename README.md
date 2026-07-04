# ClaimActivityPermissions

`ClaimActivityPermissions` opens specific Vintage Story claim actions without granting general build or break access.

It is designed for protected towns, markets, public workshops, farming areas, charcoal pits, pit kilns and other administered spaces where players need to use specific mechanics but should not be able to freely modify the area.

## Summary

- Universal mod: install it on both server and client.
- Compatible with Vintage Story `1.22.x`.
- Server-side authority decides the real access result.
- Rules only apply inside matching claims.
- Each activity has its own configurable privilege.
- Activities can require vanilla `Use` access inside the claim.
- This does not replace vanilla claims; it adds controlled exceptions on top of them.

## Current Scope

This mod is currently intended for server-administered claims, not as a self-service tool for every claim owner.

Rules are defined in `ModConfig/claimactivitypermissions.json`, so direct access to the server configuration files is required. The mod also does not provide an in-game interface for players to manage their own rules, and it does not currently validate the owner of each claim as part of a per-user rule management flow.

To make this suitable for all player-owned claims, an additional layer would be needed: an in-game management UI, edit permissions tied to claim ownership, validation of the real claim owner and safe persistence for user-created rules. Until that exists, treat it as a server administration tool.

## Activities

Configurable activities:

- `Farming`: plant, fertilize, harvest and, if configured, remove crops.
- `Foraging`: collect configured natural resources such as grass, reeds, papyrus, mushrooms or configured dry grass.
- `Forestry`: cut configured tree blocks, break leaves and plant configured tree seeds/saplings.
- `Maintenance`: practical low-risk exceptions, such as torches, buckets, Billposting signs, placeable boats or other configured blocks/items.
- `Knapping`: knap flint or stone without opening general build/break access.
- `Reinforcement`: reinforce or lock configured block types inside matching claims.
- `Toolsmithing`: use Toolsmith stations without allowing players to pick up or break the whole area.
- `SignWriting`: edit allowed signs and protect signs edited by administrators.
- `PitKilnWork`: work with pit kilns, raw clay and bloomeries in prepared areas.
- `CharcoalBurning`: build and use charcoal pits in dedicated claims.
- `PanningWork`: place, pick up and pan pannable sand, wavy sand, gravel or bony soil in small claims dedicated to panning.
- `HarvestProcessing`: dry and process Art of Growing crop bundles in dedicated claims.
- `Beekeeping`: use, pick up and place allowed hives on allowed supports.
- `InteractionRestrictions`: explicitly deny actions, such as picking up molds or hive bases in public workshops.

## Configuration

The server creates the real config file at:

```text
ModConfig/claimactivitypermissions.json
```

Commented templates are provided as references:

```text
claimactivitypermissions.template.jsonc
claimactivitypermissions.template.es.jsonc
```

Use the templates as documentation, but apply real changes to `ModConfig/claimactivitypermissions.json`.

Recommended workflow:

1. Create a claim with a clear description.
2. Add a rule under `Claims`.
3. Limit the rule with `AllowedClaimDescriptions` when possible.
4. Enable only the activities needed in that area.
5. Grant the configured privilege to the role or player, such as `cityfarm`, `cityknap` or `citymaintenance`.
6. Test with a non-admin player.
7. Use `/claimactivitypermissions diagnose` when an action does not apply as expected.

If `AllowedClaimIds`, `AllowedClaimOwnerNames` and `AllowedClaimDescriptions` are all empty, the rule can apply to any claim. That is convenient for testing, but production servers should usually scope rules by description or owner.

## Commands

The diagnostic command is:

```text
/claimactivitypermissions diagnose
```

Short alias:

```text
/cap diagnose
```

It requires the `controlserver` privilege and must be run by an in-game player. It is not intended for normal users.

It inspects the current position or the block you are looking at and reports:

- claims at that position,
- matching configuration rules,
- activity candidates,
- required privileges,
- vanilla `Use` access,
- Harmony patch and compatibility status.

Useful output fields:

- `Matching rules`: if empty, the inspected position does not match any configured rule.
- `Activity candidates`: shows whether any activity could allow `Use` or `BuildOrBreak`.
- `allowedByConfig`: the activity config allows that action.
- `privilege` / `hasPrivilege`: required privilege and whether the player has it.
- `requireUseAccess` / `hasUseAccess`: whether vanilla `Use` access is required and present.
- `placement=true`: the action is being evaluated as placement.

Use it when an action should work but a claim protection message appears, for example while knapping, foraging, using stations, placing torches/buckets/signs or diagnosing nested claims.

The command does not reload configuration, grant privileges, modify claims, protect signs or run usefully from the server console because it needs a player position.

## Persistent Data

Configuration lives in `ModConfig`, but persistent mod data does not.

For example, `SignWriting` administrator sign protections are stored at:

```text
ModData/<world-uid>/claimactivitypermissions/signwriting.state.json
```

That file preserves which signs were protected by administrator edits. Do not delete it unless you intentionally want to lose those protections.

## Usage Notes

- Keeping `RequireUseAccess` set to `true` is usually safest.
- Enable `LogDelegatedActions` only for testing or investigation; it can be noisy in production.
- Avoid overly broad rules when claims are nested or nearby areas need different permissions.
- `Maintenance` is useful for simple exceptions, but complex mechanics usually deserve their own activity.
- `Maintenance.AllowedHeldItemCodePrefixes` and `AllowedHeldItemCodes` allow held items that place entities or construction sites, such as canoes or boat construction rollers, without granting general build/break access.
- `Maintenance.HeldItemPlacementTargetRestrictions` can restrict those held items to specific target blocks, for example boats only on `game:saltwater-`.
- `PanningWork` is preferable to `Maintenance` for panning areas because it separates blocks that can be placed/picked up from target blocks that may be looked at with a loaded pan in water.
- `HarvestProcessing` is preferable to `Farming` for Art of Growing drying areas because it separates field crop work from post-harvest processing: stacking bundles, drying them and interacting with `artofgrowing:haystorage`.
- `InteractionRestrictions` can block actions even when vanilla `Use` or another activity allows interaction.
- After updating external mods, retest activities that depend on Harmony or compatibility patches.

## Compatibility

The mod includes compatibility and targeted patches for mechanics found during development, including systems such as OverlapClaims, Billposting, Toolsmith, From Golden Combs and CoreOfArts when present.

Optional compatibilities are skipped when the corresponding mod is not installed. Still, any external mod that changes internal interaction classes can require reviewing the related patch.

## Changelog 1.1.0

- Refactored the internal activity permission engine.
- Split configuration, claim resolution, diagnostics and compatibility layers.
- Added diagnostics with `/claimactivitypermissions diagnose` and `/cap diagnose`.
- Added advanced activities for Toolsmithing, SignWriting, PitKilnWork, CharcoalBurning, Beekeeping and Forestry.
- Added explicit interaction restrictions.
- Added persistent administrator sign protection state.
- Improved compatibility with buckets, signs, billposting, beekeeping and public station mechanics.
- Added configurable `Maintenance` support for held items that place entities or construction sites, such as vanilla boats and BarkCanoe canoes.
- Added `PanningWork` activity for dedicated panning claims.
- Added `HarvestProcessing` activity for Art of Growing post-harvest drying and processing.

## Changelog 1.0.0

- Initial delegated claim activity permission prototype.
- Farming, Foraging, Maintenance, Knapping and Reinforcement.
- Claim, privilege, `Use` access and block filter based configuration.
