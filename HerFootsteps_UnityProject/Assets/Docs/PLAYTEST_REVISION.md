# Manual playtest revision — November 9, 2026

This is an implementation and tuning report for the designer's pasted playtest
request. It proposes the corresponding design-document update; it does not settle
final balance or authorize another milestone or a larger forest.

## Scene and preservation

Current gameplay scene: `Assets/Scenes/Milestone7B_ForestRefinement.unity`.
The loaded scene's pending manual edits were saved before backing it up.
Backups are in `Logs/PlaytestRevision-backup` (before revision, before feature
integration, and the terrain asset). Setup is explicit and refuses a second
application. Nothing regenerates when the scene loads or enters Play Mode.

The terrain is still 196 × 154 × 24 metres, at (-95.2, 0, -5.6). Its asset hash
remained identical through the dressing pass. No terrain sculpting, painting,
resizing, landmark relocation, route redesign, or NavMesh regeneration was done.
Tree changes are vertical ground alignment. The four buried shelter markers are
adjusted vertically for capsule clearance; their X/Z remain. One existing shelter
roof was raised 20 cm so the original capsule fits above the edited terrain.
Shelter roots and the rest of their geometry remain in place.

## Phase 1: defects and evidence

**Movement.** `FirstPersonMotor` directly computes horizontal displacement from
this frame's action value. There is no movement smoothing, acceleration,
deceleration, or cached horizontal velocity. SprintStamina changes speed only;
it cannot retain a movement direction. Keyboard/mouse binding masks already
exclude gamepad/joystick drift. Stamina and motor tuning were preserved.

The input reader previously kept gameplay actions enabled when releasing mouse
capture or losing focus, merely hiding their values behind `HasControl`. This
left action lifetime separate from control lifetime. It now disables and resets
the Player action map when control is released, paused, or the keyboard/mouse
disconnects. Recapture re-enables the same authored actions; UI click/cancel
remain available. Device changes do not switch control to an unrequested device.

The intermittent indefinite-motion symptom was **not reproduced** in the saved
terrain regression: 89 current route nodes × four sprint/direction/release cycles
produced 0.000000 m maximum horizontal release drift. The lifecycle defect is
corrected, but claiming that the exact original playtest trigger was conclusively
identified would exceed the evidence. The regression also exercises real Input
System keyboard events, focus cancellation, and device removal. Real OS focus
changes should remain part of manual acceptance.

**Noise Exposure.** The initial safe period intentionally suppresses exposure;
events are discarded, not accumulated or replayed. The old HUD did not explain
this, making a fresh run appear unresponsive for 60 seconds. Cooldown also
suppresses exposure. Warning/Active/Failed display a full, locked meter.

There was also a concrete reset defect: re-enabling HuntController assigned
SafePeriod without publishing a transition, and NoiseExposure retained a separate
cached lock. An existing subscriber could remain locked. HuntController now
publishes its reset transition and clears encounter timers/evidence. Exposure's
lock derives directly from hunt state, and its current/status are runtime state
rather than serialized saveable state. Balanced per-instance subscriptions remain;
no static noise event or second channel was introduced. The HUD explicitly labels
safe/recovery suppression and hunt locking. Exploration has no passive decay.

The regression covers three scene restarts, exactly one exposure increment per
event, and resetting the hunt while exposure is locked. Its extended version uses
the actual capture presentation and Restart method, including time/audio restore.

**Stationary deer.** The old deer used `WildlifeHallucination`, whose active tick
only checks illumination and a timeout; it never moves the creature. The current
scene now uses `SanityBeastHallucination` on that visual. The legacy wildlife
component and the older generic beast remain disabled in this scene; older scenes
retain their original setup.

## Phase 2: gameplay and Inspector tuning

| Component | Provisional settings and behavior |
| --- | --- |
| SanityBeastHallucination | Low/Broken eligibility; 2.5 s reaction; 4.5 m/s approach; 0.25 s continuous illumination; 1.5 m reach; 12 composure failure penalty; 65 s event cooldown. Active flashlight beam, range, angle, and clear ray are required. Failure audio emits no NoiseChannel event. |
| HallucinationDirector | 22 s recovery between encounters; ~8–12 m nearby placement, randomized left/right vision edge; NavMesh complete approach, visible target, and free spawn capsule required. Hiding/real hunts take priority. Visual roots are replaceable for future animals. |
| ToolboxInteractable | Four existing supply toolboxes converted in place. One search attempt per toolbox per run, 2.4 s marker sweep, randomized success-window position, window width 25% of sweep. E opens; tap E again inside the highlighted window. Leaving/focus loss/time-out fails. |
| Toolbox rewards | Inspector relative weights 89 battery / 8 flare / 3 optional sister discovery, normalized at use. One item per success. A full inventory leaves the already-rolled item available to collect, without rerolling. Failure emits Environment intensity 1, range 22 m, giving existing exposure +20 during Exploration. |
| ClueDiscovery | Toolbox discoveries use this existing one-time recovery/event pipeline, never an inventory item. Unique `optional-toolbox-drawing-*` IDs; +10 composure. Mandatory authored route clues are excluded. An exhausted/missing optional pool falls back to a battery. There is no ordered narrative progression/save system in the project; none was invented. |
| HandheldLights | Flashlight, lighter, lantern start in the three equipment hotbar slots. Select 1–5/wheel, R equips/uses; F toggles the equipped source. Equipment is reusable and retained; batteries/flares use remaining slots. Only one handheld source is lit. |
| Lighter | 2.2 m point-light range, intensity 5, warm tint, no gameplay noise, no flashlight battery drain. Temporary model. |
| Lantern | 8 m point-light range, intensity 12. Every 1.7 s while lit **or moving with it selected**, publishes Lantern through the existing NoiseChannel: intensity 0.45, range 15 m; exposure +3 per event. Switching away stops lantern events. Temporary model and mechanical rattle. |
| Flare | Toolbox reward; R equips and consumes one, point-light range 10 m, intensity 18, 25 s lifetime. Reusing while an existing flare is burning is rejected without consuming another. No cryptid stun/combat behavior. |
| PlayerBreath | Optional `controlledRelease` enabled only in the current scene. Hold Left Ctrl while hidden; after 2.2 s a generous 0.9 s release cue appears. Release on cue for a brief quiet recovery. Continuing through the cue produces the existing forced-breath event (+18 exposure), 3 s recovery, and release requirement. Earlier release remains allowed. Existing resource drain/recovery, hiding state, and AI hearing/detection are preserved. |
| SurvivalInteractionHud | Resolution-scaled Canvas prompt and timing strip shared by toolbox search and hiding. Breath resource shown while hidden, clear hold/release/recovery text. No rhythm sequence or alternating keys. |
| Battery HUD | Existing imported BatteryIcon.png plus four charge bars, top-left. Green >75%, yellow >50–75%, orange >25–50%, red >0–25%, empty at 0. Numeric battery text disabled. Consumption unchanged. CanvasScaler uses 1920×1080 reference, width/height match 0.5. |

All listed light/noise/reaction/reward/breath values are exposed for balancing.
The Friday the 13th reference in GAME_DESIGN is hide-and-seek/breath tension,
without a prescribed alternative minigame. This prototype retains held Ctrl and
the existing resource; it adds one release cue. No conflicting specified
interaction was found in the design documents.

## Environment and audio

Inspected Conifers BIRP/URP prefabs and Vegetation.fbx. Conifers supplies trees,
not an additional green fern/shrub library. Three green Grass_P meshes already
have reusable project prefabs. Added 1,100 terrain-aligned ground-cover patches,
biased toward tree clusters. Dressing excludes slopes >28°, painted path cores,
2.2 m from authored route guide segments, 4 m around interactions/hiding markers,
and solid obstacles. Plants have no colliders, use existing LOD groups, shared
instanced materials, and no cast shadows. The 260 brown bare-branch shrub patches
are disabled, preserving their source assets and editable objects.
The final texture inspection found that Grass_P.png is dry brown, whereas
Grass_P_01.png is green. All current-scene grass variants now share a separate
GreenGroundCover material using the existing green atlas. Original textures,
materials and prior-scene prefab assets are preserved.

1,138 conifer roots were aligned vertically using the trunk-collider base and
terrain height, with a 4 cm sink; maximum correction was 3.048 m. X/Z, rotation,
and scale were preserved. This addresses floating trunks without editing terrain.
The two terrain-obstructed shelters were identified separately; their clearance
repair does not change the concealment/detection logic. All 14 hidden/exit capsule
positions and all 89 route destinations pass the final clearance/connectivity
audit (`Logs/PlaytestRevision-navigation.txt`).

No distinct suitable imported fern or leafy green shrub mesh was found. Ground
cover is a provisional replacement; a dedicated fern/bush pack would improve
species variety. Broad route redesign or new obstacle gates were not applied.

Audio used:

- Existing `Assets/HerFootsteps/Milestone7C/SanityScream.wav`, excerpted by the
  prior implementation from `618112__nachtmahrtv__woman-scream.wav`, remains the
  perceptual beast failure sound (NachtmahrTV, Creative Commons 0) and is a temporary low-volume panic cue for
  failed breath control. The perceptual scream does not publish gameplay noise;
  actual forced breathing publishes its existing ForcedBreath event once.
- New `PlaytestRevision/ToolboxLatchClang.wav` is an original procedural metallic
  latch placeholder; used for toolbox failure and quieter lantern rattling.
- Existing ambience, footsteps, and twig obstacles retain their previous clips.
- Removed the synthetic `WhisperBreaths-placeholder.wav` from the whisper event;
  the file is preserved. No convincing whisper exists among the inspected imported
  clips, so the event is disabled. The rustle can be assigned to vegetation
  hazards later; it has not been relabelled as a whisper or deleted.

Preserve `Assets/Audio/_readme_and_license.txt` for original recording attribution.

## World scale and pacing recommendations

Terrain rectangle: **30,184 m²** (3.02 hectares); its diagonal is about 249 m.
This is a bounding rectangle, not a claim that every square metre is reachable.
The saved NavMesh spans approximately **194.6 × 152.8 m** horizontally and has
**26,172 m²** of triangle surface, including slopes and decks. This is a saved
navigation measurement, not a count of objective space or unique exploration.
All fourteen authored route-guide polylines total approximately 948 m, including
branches, overlapping travel and crosslinks. They are not a timed unique route.

At preserved 3 m/s walking / 6 m/s sprinting, 196 m would take about 65 s walking
or 33 s uninterrupted sprinting. The diagonal would take 83 / 42 s on an open
flat surface. All guide segments summed would take about 5.3 min walking or
2.6 min unlimited sprinting. With the current 75 stamina, 20/s drain and 15/s
walking recovery, an ideal repeated sprint/walk cycle averages ~4.29 m/s:
roughly 3.7 min for 948 m before stops, obstruction, turns or fear decisions.
These are estimates, not recorded full-map playthrough times.

The 11 m west crosslink and 35–39 m cabin/entrance/tower legs offer quick direct
travel. The eastern loop is ~193 m and already provides the longest guided
detour. Cover and sightline interruptions can make individual legs less exposed,
but dressing alone adds little meaningful objective time. Current activities are
finite clues/supplies, hiding/hunts, limited calm recovery, and hallucinations.
Four short toolbox searches add choices/resource pressure, not several minutes
of substantive exploration. No ending or ordered objective chain currently makes
every branch necessary.

Recommended next decisions, **before enlarging the world**:

1. Measure designer playtests between existing landmarks, recording search,
   travel, hiding, and repeat travel separately. Tune clue readability and finite
   supply distribution first. Estimated design/QA work: 4–8 hours.
2. Hand-compose a few existing broad path shoulders with leafy cover or rocks,
   preserving a clear player/cryptid lane and testing sightlines. Estimated 8–16
   hours including collision/navigation/lighting QA. Any actual obstacle gate or
   route alteration remains a designer decision.
3. A reusable **editor vegetation placement** tool could use designer exclusion
   masks for paths, landmarks and clue/hiding clearances, deterministic seeds,
   preview/undo, and baked instances. Estimate 8–16 hours for a reviewed tool and
   profiling pass. Terrain detail instancing is preferable to thousands more
   independent GameObjects when density grows. Unity documents instanced mesh
   details for arbitrary terrain plants: [Grass and other details](https://docs.unity.com/en-us/engine/6000.3/manual/creating-environments/script-terrain/terrain-grass).
4. Only if activity/route measurements still demand it, plan an additional authored
   region with a concrete purpose. A comparable region plus dressing, navigation,
   encounters and QA could take 24–48 hours; content quality and asset readiness
   dominate that estimate. No size change was made in this revision.

Procedural vegetation placement distributes plants **inside the existing authored
world**. Procedural terrain/level generation changes ground or routes and is a
different scope; it is not recommended or implemented here. The current dressing
is saved editable scene content, not runtime generation.

## Verification and remaining manual acceptance

Phase 1 evidence: `Logs/PlaytestRevision-phase1.xml` and `.txt` (2 passed).
Expanded integration results: `Logs/PlaytestRevision-expanded.xml` and `.txt`.
The final light/breath/HUD follow-up uses `Logs/PlaytestRevision-tests.xml` and `.txt`.
Expanded Play Mode suite: **12 passed, 0 failed**, including current feature
checks and M6/M7B/M7C regression coverage. The earlier 5/6 run identified the
terrain-obstructed shelter entry; the clearance repair is included in the final
passing run. There are no new gameplay test errors or compilation errors.
After Game-view inspection, alternative-light brightness was increased for the
existing night grade and the lantern proxy was reduced in size. The targeted
light/breath/HUD follow-up passed **1/1** with the final saved values.
Existing Unity AI entitlement/service errors and the pre-existing URP
`Light.shadowResolution` warning remain outside this revision.
Placement/navigation/terrain evidence: `PlaytestRevision-setup.txt`,
`PlaytestRevision-navigation.txt`, `PlaytestRevision-shelter-clearance.txt`, and
`PlaytestRevision-audit.txt` under Logs. Editor Game-view review commands write
`Logs/PlaytestRevision-live.txt` and screenshots to `Logs/PlaytestRevision-visuals`.

The tests cover real Input System keyboard state, capture/device cancellation,
current-terrain release drift, three restart paths, exposure state, moving beast
and flashlight angle/range/occlusion, failure scream/noise isolation, exact reward
weight intervals, all reward integration branches, no repeat toolbox attempts,
alternative lights/battery preservation, lantern exposure, breath release/failure,
and HUD scene wiring. Historical current-scene M7C assertions were updated for
the deliberately disabled whisper/stationary-wildlife slots.

Manual playtest checklist:

1. Open the current M7B scene, Play, click Game. Sprint repeatedly with WASD/Shift,
   stop, reverse, and exhaust stamina. Release while switching to another app or
   Unity tab; recapture Game view and verify no movement until fresh input.
2. During safe time read the suppression label; sprint/noise must not bank exposure.
   After the timer ends, walk/sprint/trigger a branch and watch accumulation.
   Get caught and restart with Enter three times. Each run should start empty,
   then accumulate normally after its safe period.
3. At Low/Broken composure use F3 debug and F11 near a route. Observe the deer
   approach from a changing vision edge. Try aiming away, an intervening tree,
   and a correctly aimed active flashlight. Then fail a reaction: one scream,
   composure loss, no hallucination NoiseChannel event, and cooldown.
4. Use each toolbox with E; tap E in its timing window. Test early/late/timeout
   failures, reward feedback, full-inventory delayed collection, and no reroll or
   repeat attempt. Default clue chance is intentionally rare; tests force each
   branch without changing saved Inspector probabilities.
5. Select flashlight/lighter/lantern with the hotbar and R; F toggles the equipped
   source. Check one light at a time, lighter's short reach, no battery drain for
   alternatives, lantern noise while lit and while carried dark, and returning
   to the flashlight for beast defense. Collect and burn a toolbox flare.
6. Enter/leave all seven shelters. Hold Ctrl, release on the cue, then miss one.
   Confirm resource recovery, forced-recovery/release requirements, panic cue,
   noise/exposure response, and actual geometric cover against the cryptid.
7. Walk the route network and shelter exits. Inspect tree bases, plant clipping,
   path shoulders and landmark approaches, including the watchtower. Plants must
   not imply physical concealment they do not provide.
8. Check the top-left battery at 100/75/50/25/0%, windowed and full-screen aspect
   ratios; verify no numeric battery text. Inspect breathing/toolbox prompts at
   both 1280×720 and 1920×1080 or larger.

Performance limitations: the 1,100 extra patches are editable GameObjects, not a
profiled terrain-detail solution. LOD/instancing/no foliage shadows reduce cost,
but alpha overdraw, object count and point-light shadows require target-hardware
profiling. Only one alternative point light is enabled. Beast pathfinding uses
a single active event and a 0.25 s repath interval. No target FPS or full-route
performance result is claimed.

## File inventory

Modified runtime files in `Assets/HerFootsteps/Runtime`: PlayerInputReader,
HuntController, NoiseExposure, NoiseExposureIndicator, SanityBeastHallucination,
HallucinationDirector, ClueDiscovery, PlayerFlashlight, PlayerBreath, NoiseChannel,
FlashlightIndicator, and PlayerInteractor (`.cs`). The interaction ray now skips
disabled legacy components when a converted toolbox shares their collider.
FirstPersonMotor and SprintStamina are unchanged.

New runtime components: ToolboxInteractable, HandheldLights,
HandheldLightItemEffect, SurvivalInteractionHud. New Editor helpers:
PlaytestRevisionSetup, PlaytestRevisionAudit, PlaytestRevisionTestRunner,
PlaytestRevisionLiveCheck, PlaytestRevisionCommands. New Play Mode test classes:
PlaytestRevisionTests and SurvivalFeatureTests; updated Milestone7CPlayTests.

Changed current M7B scene and BatteryIcon.png importer metadata. New
`Assets/HerFootsteps/PlaytestRevision` contains four item definitions and their
effects, three temporary light materials, the green ground-cover material, and
procedural latch audio. New files
have Unity `.meta` companions. This report is the proposed design update.

Input lifecycle reference consulted:
[Unity Input System background behavior](https://github.com/Unity-Technologies/InputSystem/blob/develop/Packages/com.unity.inputsystem/Documentation~/background-behavior.md).
Unity explains that device reset cancels bound actions and that Editor/Game-view
focus differs from player focus; this is why action cancellation and real focus
acceptance both matter here.

Game-view captures were inspected at 1920×1080 and 1366×768. The toolbox timing
strip, battery icon, noise label and hotbar remain inside the viewport and readable.
The lighter requires looking toward nearby ground/objects because of its 2.2 m
range; the lantern illuminates a wider nearby area. Screenshots include the deer
approach and the explicit breath-release cue. The final live check also recorded
successful flashlight dismissal at 25 composure with zero exposure, following
the earlier failed reaction at 25→13 composure. Logic tests separately
verify successful flashlight dismissal, reward branches, and failed breath noise.


## Recorded forest audio and movement rollback

The active forest scene uses the previous CharacterController-based FirstPersonMotor,
PlayerInputReader, PlayerHiding and NoiseObstacle from the pre-revision backup.
Mouse X turns the player root and mouse Y pitches the camera. Each movement
update reports the grounded distance actually traveled. ForestSoundscape listens
to that event for playback. The existing noise system continues to handle AI alerts.

| Event | Recording and playback |
| --- | --- |
| Walk | FootstepSFX_01.wav through FootstepSFX_05.wav, one per 1.5 m of grounded travel, avoiding immediate repeats. Pitch 0.96–1.04 and source gain 0.70–0.78. |
| Sprint | RunningSFX.wav loops at 0.82 while sprinting and moving. Starting a sprint cuts the walking tail. |
| Flashlight | Flashlight_SFX_01.wav, trimmed switch transient at 0.80. |
| Forest | BackgroundAmbienceSFX_01.wav and BackgroundAmbienceSFX_02.wav at 0.12 each, DarkForestAmbienceSFX.wav at 0.08, CricketAmbienceSFX.wav at 0.16. Each bed loops independently. |
| Wildlife | OwlAmbienceSFX_01.wav through OwlAmbienceSFX_03.wav, 45–120 seconds between calls, 12–29 m away. Calls are suppressed during hunts. |
| Cryptid | BeastNoiseSFX_01.wav on the creature, with chase-entry playback and 70–140 seconds between ordinary distant calls. |
| Leaf trap, toolbox, scream | RustlingLeavesSFX.wav, ToolboxSearchSFX.wav and BrotherScream.wav. |

The original recordings are in Assets/Audio/RecordedSFX. Seven playback copies
under Assets/HerFootsteps/RecordedAudio boost quiet movement and switch sounds.
The same directory holds the Forest Audio mixer. F2 opens Master, Ambience,
Sound Effects and Music controls. Master defaults to 80% and category controls
to 100%. Hunt fades operate on the sources so the saved gains survive a hunt.

The active scene is Assets/Scenes/Milestone7B_ForestRefinement.unity. Toolbox
timing is 1.8 seconds per sweep with a 0.45-second success window.

### Manual acceptance pass

1. Enter the forest, capture the cursor and turn left and right while standing and walking.
2. Walk, stop, then push into a wall. Listen for individual steps during travel and silence once stationary.
3. Sprint, release Shift, then sprint to exhaustion. Listen for a clean handoff from the running loop to steps.
4. Toggle the flashlight twice while the forest beds are playing. Judge click loudness at normal listening volume.
5. Search a toolbox and try both an early press and a press inside the highlighted window.
6. Use F2 to mute Sound Effects, restore it, and restart to check persistence. Listen through a hunt and recovery.

Two focused Unity Play Mode tests passed after the rollback. The input test
covers release, capture and device disconnect. The movement test loads the forest
scene and uses a level test surface to check opposite yaw inputs, sprint travel,
stopping, and the walking, running and flashlight AudioSources. An initial run
from the normal spawn did not reach the walking-clip assertion successfully.
The level-surface test isolates controller and playback behavior. Listening
balance and uninterrupted travel on the actual forest route still need a player pass.
