# Project status and audit notes

**Last updated:** 2026-11-29  
**Default branch:** \`main\`  
**Validated feature branch:** \`feature/data-driven-workshop\`

## Repository baseline

- Godot 4.6 .NET project using C# and a .NET 8 desktop target.
- The default entry scene is \`Scenes/Workshop/workshop.tscn\`.
- The older \`player_mech.tscn\` preview scene remains available separately.
- Scripts are grouped into \`Combat\`, \`Core\`, \`Mech\`, and \`Mech/Workshop\`.
- A large existing sprite/audio collection is present under \`Sprites/\`; its provenance and redistribution permissions are not fully documented.

## Completed foundation work

- Registered \`MechStatManager\` as an autoload.
- Fixed the legacy preview scene's controller reference and assembler socket wiring.
- Separated build-budget cost from energy capacity in the existing mech stat layer.
- Improved component validation and managed socket replacement.
- Removed a hard-coded missing test resource dependency.
- Aligned xUnit with .NET 8 and added pure build-rule tests.
- Added repository instructions, architecture notes, and project status tracking.
- Added remote GitHub Actions validation for Godot 4.6 .NET and .NET 8.

## Implemented local workshop

- Added a default workshop scene with a wide three-panel Control-based interface and a narrow stacked/scrollable layout that switches below a 1024px viewport width.
- Added a project-authored starter catalogue with four slots: Frame, Mobility, Core, and Utility.
- Frame and Mobility are required; Core and Utility are optional.
- Added one item per slot, replacement behavior, optional-slot removal, and a reset-to-starter action.
- Added live derived statistics and validation for required slots, valid part data, weight, and build-cost limits.
- Added an original vector mech preview drawn with Godot canvas primitives; the workshop does not copy additional third-party artwork.
- Added a versioned JSON save payload and per-user \`user://mech_loadout.json\` persistence.
- Separated pure file persistence from the Godot path adapter so save/load behavior can be tested with temporary files.
- Added tests for catalogue integrity, stat aggregation, required-slot validation, JSON round-tripping, malformed/unsupported saves, file save/load, and safe handling of invalid replacement data.

All sample part names and balance values are project-authored prototype data. They are not represented as the original game's item database.

## Latest remote verification

The hardening branch head `43b19760f3a0b5be0eb1252793aa5178eaa160f6` passed [GitHub Actions run 43581827046](https://github.com/Adeeb-muhammad/Super-Mech-/actions/runs/43581827046) on 2026-11-14:

- Godot 4.6 .NET resource import: passed.
- C# build before and after import: passed.
- Automated tests: **52/52 passed**.
- Default workshop scene headless launch: passed.

This verifies resource import, desktop compilation, the pure workshop/combat rules and file-persistence tests, and scene startup. It does not replace interactive visual QA or mobile aspect-ratio testing.

## Workshop and combat hardening (2026-11-14)

- Compact layout margins and offline-badge visibility now update when resizing within the compact breakpoint.
- Optional-part removal is allowed only when the selected part is the exact optional component currently equipped in that slot.
- Workshop part validation rejects malformed preview-colour hex strings before drawing.
- The separate legacy combat prototype now validates ability costs, ranges, and multipliers before consuming energy; uses overflow-safe distance/damage calculations; enforces adjacent-cell movement; validates turn state and scene references; and regenerates both combatants' energy within their maxima.
- Combat HUDs can request the current status after connecting, avoiding a stale initial display when the TurnManager initialized first.

The combat prototype remains separate from the default workshop scene and is not presented as a complete game mode.

## Correctness and structure fixes (2026-11-29)

### Fixed

| Problem | Effect | Fix |
| --- | --- | --- |
| `TurnManager.ExecuteEnemyAttack` had no range check | The enemy hit the player from any distance whenever it fell back to an attack. This happened after a move it could not make: `AIController` only moves when out of range, so a blocked move became an out-of-range attack. | The enemy now uses the same reach as the player (`DefaultAttackRange` from 0) and logs "Enemy is out of range and holds position." before handing the turn back. |
| Range checks were written three times in `TurnManager` (player attack, player ability, and `AIController`) | Three hand-written comparisons could drift apart; the enemy had none at all. | New pure `CombatRules.IsWithinRange(distance, minRange, maxRange)`, used by all four call sites, plus `TryGetDistance` as the single place that resolves both `PositionComponent` nodes. |
| `ICombatant` declared `MaxHP`, `MaxEnergy`, `AttackPower`, and `Defense` as settable, but `MechCombatant` implemented them with `set { }` | Assigning any of them silently did nothing, so a caller could believe it had changed the mech's stats. | Those four members are now read-only on the interface. `MechCombatant` exposes them as computed properties; `EnemyCombatant` keeps its exported setters, which still satisfy the narrower interface. |
| The build budgets existed twice: `WorkshopScreen.MaxWeight`/`MaxBuildCost` and `MechValidator.MaxWeight`/`MaxEnergy` | The workshop and the legacy assembly path could enforce different limits after any edit to one copy. | New `MechBuildLimits` in `MechBuildRules.cs` holds `MaxWeight = 100` and `MaxBuildCost = 50`; both paths read them. |
| `MechWorkshopPreview._Ready` set `CustomMinimumSize` to 320x330 | It overwrote the size the workshop screen had just assigned (360x340 wide, 280 high compact), so the preview never matched the layout it was given. | The screen owns the preview's minimum size; the preview no longer sets one. |
| `WorkshopScreen.LoadLocalBuild` dropped saved parts it could not place without saying so | A save referencing a part the catalogue no longer has loaded as a different build, while the status line reported a clean load. | The slot-to-part mapping moved into pure `WorkshopLoadoutResolver`, which returns the parts it could equip plus one line per dropped entry. The screen reports them: "Skipped from the save: ...". |
| `WorkshopScreen.PersistAndRefresh` always wrote `BuildName = "My Mech"` | Every save renamed the build, including one loaded from a hand-edited file. | The name read from the save is carried through and written back unchanged. |
| `WorkshopScreen.EnsureRequiredParts` stored the result of `FindById` without a null check | Renaming a starter id put a null part into the loadout, which `GetEquippedName` then dereferenced. | The starter is only stored when the catalogue returns it; an empty required slot is reported by the validator instead of crashing. |
| `TurnManager` treated a combatant with no maximum HP as a loss | A mech whose stats had not been calculated yet lost instantly with "Defeat... your mech has been destroyed", though nothing had been assembled. | Combat refuses to start and says why; `PlayerWon` stays null, which the HUD already renders as "COMBAT UNAVAILABLE". |
| `CombatUI` wrote BBCode into a `RichTextLabel` that nothing enabled BBCode on | Every log line showed a literal `[color=gray]` prefix, since `bbcode_enabled` defaults to off. | The HUD enables BBCode on the log it owns before writing to it. |

### Validation (this machine, 2026-11-29)

- `dotnet build "super mech.csproj"`: **succeeded, 0 warnings, 0 errors**. The game assembly compiles with the narrowed `ICombatant`.
- `dotnet test "Tests/Tests.csproj"`: **73/73 passed** (up from 52). New tests cover both ends of `IsWithinRange`, impossible range input, the melee reach both combatants share, the shared budget values, the starter and heaviest catalogue builds, rejection one weight or one build-cost unit over the limit, and every path of the load resolver: a part the catalogue no longer has, a part saved under the wrong slot, an unknown slot name, an empty part id, invalid part data, missing input, and the default save.
- The test project targets .NET 8 and this machine has no .NET 8 runtime, so the suite was run with `DOTNET_ROLL_FORWARD=LatestMajor`. CI installs .NET 8 and runs it directly.

### Not verified

No Godot 4.6 editor session was run here, so the workshop and combat scenes were not launched and the visual change to the preview size was not seen on screen. `AGENTS.md` asks for a headless scene launch and an Output/Debugger check in the editor; the CI workflow still performs the import, compile, test, and headless launch steps.

## Known limitations and next priorities

1. Complete interactive visual QA at common desktop and mobile aspect ratios; compact layout behavior now has pure breakpoint tests, but the actual rendered arrangement still needs visual inspection.
2. Add a multi-build save manager with build naming and duplicate/copy actions.
3. Add an inventory ownership model instead of treating every catalogue entry as immediately available.
4. Unify the new workshop loadout model with the older \`MechAssembler\` / \`MechPart\` preview path after compatibility tests.
5. Add the navigation shell and non-combat progression, campaign map, and reward screens.
6. Resolve third-party asset provenance or replace unclear assets with original/licensed alternatives.
7. Add automated UI interaction tests for filter selection, equip/replace/remove actions, save, load, and reset.

The repository is an improved, tested prototype, not a finished full game.


## Responsive workshop increment

- The workshop now re-parents the catalogue, preview, and details panels into a vertically stacked scroll container below the compact-layout breakpoint.
- The wide layout keeps the familiar three-panel arrangement; compact mode reduces margins, removes fixed side-panel widths, hides the offline badge on very narrow viewports, and gives the preview a lower minimum height.
- `WorkshopLayoutRules` contains the breakpoint and margin decisions and is tested independently. Actual visual testing at device aspect ratios remains outstanding.
