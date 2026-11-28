# Mount travel

Speeders are licensed transportation. `Player.SpeederTier` is zero before registration and 1-5 afterward; `SpeederChassis` stores the cosmetic choice independently. The first chassis is `scout`. Riding never changes a character's phenotype, body parts, or equipment.

## Acquisition and movement

The Veles starport dockhand (`StarportDialog` in `velesinterior`) sells a permanent, nontransferable Tier 1 license for 50,000 credits. Engineering produces tradeable upgrade kits II-V. Use a kit on yourself while dismounted; it requires exactly the previous tier and consumes one kit. No Engineering or Piloting rank is needed to ride or install upgrades.

| Tier | Bonus over ordinary running | Engine factor | Upgrade recipe level | Minimum Engineering |
| --- | --- | --- | --- | --- |
| 1 | 10% | 1.375 | Vendor | None |
| 2 | 15% | 1.4375 | 18 | 15 |
| 3 | 20% | 1.5 | 28 | 25 |
| 4 | 25% | 1.5625 | 38 | 35 |
| 5 | 30% | 1.625 | 48 | 45 |

The ordinary running baseline is 1.25. Unmounted movement retains its 1.5 cap. Positive personal movement bonuses do not stack onto riding; negative modifiers apply after local caps, and immobilization still stops movement. Walking stays capped at 1.0.

Use `/mount` or `/speeder` to mount/dismount, `/dismount` to dismount or cancel mounting, and `/mountstatus` to inspect ownership. Mounting takes three uninterrupted seconds and requires the existing 30-second combat lockout to have cleared. Moving interrupts the mounting action. Combat, stealth, damage, equipment changes, abilities, item use, gathering, and objective conversations interrupt riding. `/hail` targets a nearby rider without forcing them to stop; `/mountstop` lets the recipient voluntarily stop. Hailing never reveals the caller's hidden identity.

## Rollout and area flags

Riding is disabled by default. Set `SWLOR_MOUNTS_ENABLED=true` before startup or use the admin-only `/mountenable on|off` command. Disabling clears active riding state while retaining licenses and tiers.

Ordinary outdoors allow riding; interiors and space default to prohibited. Author these area locals in Module JSON:

- `MOUNT_ALLOWED` (int): `-1` prohibits riding, `0` uses the default, `1` explicitly allows it.
- `MOUNT_SPEED_CAP` (float): a positive engine movement factor caps mounted riders. `1.25` matches ordinary unbuffed running. Missing/zero uses the mounted maximum.

Area caps and overlapping region caps use the lowest factor. Prohibitions dismount the rider. These rules never affect foot movement. Staff can test runtime flags with `/mountarea allow|deny|default` and `/mountarea cap <factor>`; these runtime area-local changes do not rewrite module content or persist through restart.

## Drawing regions

DMs and admins can draw polygons without editing module content:

1. `/mountregion begin <name>` starts a draft in the current area.
2. `/mountpoint` selects each ground vertex, up to 64.
3. `/mountregion cap 1.25` sets the riding cap; `/mountregion block on|off` controls prohibition.
4. `/mountregion text <description>` sets optional encounter text; omit the description to clear it.
5. `/mountregion undo` removes the last vertex. `/mountregion preview` displays a temporary dotted outline.
6. `/mountregion save` persists the polygon, or `/mountregion save <minutes>` creates a temporary DM region. Temporary regions expire and do not survive restart.

Use `/mountregion list`, `edit <id>`, `delete <id>`, or `cancel` to manage regions. Edits remain drafts until saved. Invalid/self-intersecting polygons are rejected. Saved regions belong to an area resource; instances of the same resource share that region definition.

Encounter text is shown to mounted riders within 30 meters of the polygon boundary, or on arrival inside it, at most once per region per minute. Geometry and area caps are checked only for active/pending riders. Staff previews are limited in density and frequency. Neither warnings nor hails require RP participation.

## Asset and runtime ownership

`sw_mountbike` is a newly allocated duration visual effect using the existing scout bike geometry and texture. `tools/BuildSpeederChassis.py` compiles its authored source through the pinned CleanModels compiler. `--check` verifies the installed model. Retired riding phenotype and tail slots remain untouched.

The character keeps its normal rendering chain. `ReplaceObjectAnimation` maps idle, turn, and locomotion slots to `sw_speeder` while mounted. `SWLOR_Haks/tools/BuildSpeederRiderPose.py` compiles the seated bone rotations from HAK PR #450 into the normal body roots and current robe banks, using the current native part IDs and garment aliases. The scout VFX uses its own origin, so `SCOUT_SEAT_HEIGHT` controls the animated rider height independently of the chassis. Carry overlays are suspended while riding. Cleanup restores only mappings still owned by the mount. Login clears the tagged visual, while `SavedAnimationMappings` handles serialized mappings.

HAK edits need a HAK rebuild; the four item blueprints need a module repack; server code needs deployment. Keep the feature disabled until the full acquisition, region, combat, lifecycle, and client checks pass. Follow `InEngineVisualVerification.md` for client verification and `EngineTesting.md` for headless integration tests.
