# Her Footsteps — Milestone 9 playtest

Open `Assets/Scenes/Milestone7B_ForestRefinement.unity`. All tuning is provisional.
The existing player was already at (−23.8, 2.417, 5.8) facing north. The scene
uses its original terrain, painted mask, path guides, landmarks and baked NavMesh.
The pre-pass scene copy is local at `Logs/BeforeNine.unity`.

## What to tune

| Inspector field or rule | Previous | Current |
| --- | --- | --- |
| ForestSoundscape walk / run gain | .78 / .82 | .49 / .95 |
| Movement under cues | full | .60 multiplier during owl or creature playback and Warning |
| HuntController safe period after first control | 60 s | 20 s |
| Player passive ComposureRateSource | −.5/s | −.85/s |
| High / Medium lower bounds | 70 / 35 | 76 / 42 |
| Low / Broken | above 0 to below 35 / 0 | above 0 to below 42 / 0 |
| Route clue / optional toolbox recovery | +20 / +10 | +12 / +10 |
| Director chance per 3 s attempt, High / Medium / Low or Broken | no eligible High event / 18% / 52% | 4.5% / 32% / 64% |
| Shared rest after event | 22 s | 16 s |
| Phantom steps | Medium+, 8 s, 35 s cooldown | High+, same duration and cooldown |
| Moving sanity beast | Low+, 65 s cooldown | Low+, 48 s cooldown |
| Camp calm | passive suppression and finite recovery | also blocks new director events |
| Tower calm | none | +2/s up to 80, 16 points per run, passive suppression even when spent |

The first director check remains at 8 s. Chance applies to an attempt, so a
busy director, cooldown, missing placement, calm volume, hiding or real hunt
can still prevent an encounter. Whisper and stationary wildlife slots remain
disabled. Broken still submits a hunt request. The safe period discards requests
and exposure without replay. Corrupted volumes retain the extra −.5/s, and
cryptid fear sources and the two existing camps retain their original values.

Walking retains random pitch and .9–1 gain variation across the five boosted
FootstepSFX_01 through 05 playback copies. RunningSFX remains a loop. No change
to stride, AI hearing, exposure or sprint stamina. Keep RustlingLeavesSFX.wav
on the obstacles, BrotherScream.wav on the beast and the existing phantom
recording. No new audio asset. Keep attribution in Assets/Audio.

### Evidence and psychological feedback

Gameplay HUD / Evidence subscribes to active scene ClueDiscovery objects on
enable. The existing discovery flag and unique ClueId determine progress.
Give each new objective a stable ID and leave Required Evidence checked.
The five route finds count, the four optional toolbox finds do not. Hold E
for the existing discovery duration. Recovery is immediate and uses no slot.
Reload resets discovery and counter together. No ordered quest or ending was added.
Attach EvidenceGlimmer to a clue, assign the player camera and a small child
point light. Current range is 6 m with a 2 m fade, .85 m light radius, .32 peak,
line-of-sight check and automatic shutoff on discovery.

Gameplay HUD / Peripheral feedback listens to PlayerComposure.StateChanged.
Show Meter controls the dial and percent, with F3 debug override. Assign
Downward Cue for worsening transitions. The cue is intentionally empty.
Adjust Edge Opacity, Fog Tint or Ease Seconds. A brief edge pulse settles
into a tinted periphery, and fog color eases back with recovery. Zero opacity
and tint disable the extra visuals. The original small HUD wash remains.

### Wildlife and sightings

Seven instances of Settings/Woodland deer.prefab share Settings/ForestWildlife.asset.
WildlifePerception uses the highest matching percentage floor. Relative weights
are normalized over available slots. Invalid weights count as zero and an
empty distribution falls back to slot one. Avoid duplicate floors.

| Composure % | Normal | Uneasy | Distorted | Corrupted | Nightmare |
| --- | ---: | ---: | ---: | ---: | ---: |
| 80–100 | 67 | 33 | 0 | 0 | 0 |
| 60–<80 | 45 | 35 | 20 | 0 | 0 |
| 40–<60 | 25 | 30 | 30 | 15 | 0 |
| 20–<40 | 10 | 15 | 30 | 30 | 15 |
| 0–<20 | 3 | 7 | 15 | 35 | 40 |

Replace the five active visual children in order. Resize the variants array
and band weights together for other species. Keep the shared rig, animator,
behavior and any collision on the parent. Only renderer visibility changes.
The initial roll precedes rendering. Subsequent rolls are due every 14 s
with 10% jitter, deferred in one-second increments while any variant bounds
intersect the camera frustum. These static placeholders reuse the existing
quadruped with changes in height, proportions, head angle and crown.
They have no gameplay noise, AI, collision or attacks.

The separate beast retains edge placement, a complete NavMesh approach,
4.5 m/s rush, 2.5 s window and .25 s of uninterrupted aimed flashlight.
A miss plays the brother's scream and costs 12 composure. The current approved
beast emits no direct NoiseChannel scream. Reaching Broken can still trigger a hunt.

Forest encounters / CryptidSightings uses three independent collider-free
Watcher silhouettes near the west fork, north approach and corrupted loop.
Each can appear once, only during Exploration, in view at 10–23 m with an
unblocked torso ray. They borrow the existing branch crown and a dim red
accent, last up to 3.2 s and share a 65 s rest. Approaching too closely or
leaving Exploration immediately hides the image. The real brain never moves
for this effect. Assign only visual children to the array.

### Tower and environment

Approach the foot of the stairs near (8.66, 3.83, 16.85), within 2.6 m.
Tap E while grounded. A .32 s fade each way hides FirstPersonMotor.Teleport.
The fixed east balcony supports free look and E to descend from any angle.
Movement stays locked above the deck to prevent falls. Descent returns to
the exact grounded approach position. The existing movement event excludes
teleport distance. The lookout temporarily eases fog density from .043 to
.028 and lowers forest beds and owl volume to 45%. It faces the boundary
between conifers and broken crowns. A desk marker reserves future lore.
Warning, Active, failure and an active hallucination block ascent. A warning
during the fade aborts entry or returns the player from above. No hunt
cancellation, new flare gun, lore reward or changes to the existing flare.

The starting ember now uses intensity 4.6 and range 5.8 m. The central
fire lost its light. A warm 1.1 intensity, 3.7 m pool marks the abandoned
tent approach. Ambient brightness is unchanged. Ground0/1/2 TerrainLayer
diffuse multipliers emphasize green moss, brown trail and muted corrupted
ground while retaining existing blended weights and textures. The 12 hazard
clusters use shorter, thinner, terrain-aligned twigs with unchanged triggers.
55 small conifers screen existing black trunks outside path cores, route
clearances and interaction approaches. These are visual cover only. A suitable
deciduous pack was unavailable. Profile foliage cost on target hardware.

## Pacing assessment

The measured 2:49 direct walk is enough for a short tension test. It does
not demonstrate 15–30 minutes of distinct play. At 3 m/s the 20-second safe
period can cover 60 m. With no relief, passive loss crosses Medium around
28 s, Low around 68 s and Broken around 118 s. In 169 exposed seconds it
costs 143.65 points. Four fully effective clues leave 4.35, five leave
16.35. The tower adds at most 16, plus time sheltered. Early capped recovery,
beast misses and corrupted terrain can bring Broken forward. At two walking
events per second and .4 exposure each, uninterrupted walking alone can fill
100 around 145 s including safety. A +20 obstacle can advance that by 25 s.

A 10,000-run timing estimate at 169 s with +12 at 35/65/100/135 s averaged
2.87 phantom events and 1.67 beasts. It assumes immediate valid placement,
full event windows, successful reactions and no calm time, hunts or extra drains.
Use this as a comparison point for actual runs.

Five holds add about 7.5 s. Four toolbox sweeps add at most about 7.2 s of
timing windows plus search and approach. The tower budget lasts eight seconds
at full rate. Search, battery conservation, optional branches, observing the
lookout and escaping hunts must supply most of the variation. Time the first
fork, west cabin, central camp, tower and eastern loop separately. Compare a
direct walk against an evidence run. Aim for a decision every 25–40 seconds
of walking. If the tower is skipped, test a sightline or trail cue from the
central fork before moving it. Use the desk to foreshadow a later choice.
If the two northern branches feel interchangeable, give one a resource
reason and the other a lore reason before considering more acreage.

## Validation and remaining acceptance

Unity 6000.4.10f1, Her Footsteps / Presentation / Test Survival Features.
17 Play Mode tests passed. The scene audit found 89 reachable route nodes
and 14 clear shelter markers, zero failures. Local evidence is in
`Logs/PlaytestRevision-tests.xml`, `Logs/PlaytestRevision-navigation.txt`
and the Nine*.png Game view captures. The tower view was adjusted after
the first capture showed glare on the handrail. The watcher received a red
rim after the first visibility check. Existing Unity service entitlement
messages and the built-in-only Light.shadowResolution warning remain.

The suite checks playback gains and cue attenuation, required versus optional
discovery, reload, visibility, passive loss, HUD hiding and debug override,
probability sample bins, deferred renderer switching, preservation of the parent
and an enabled Animator, gate timing, a sighting interrupted by Warning,
tower round trip, recovery budget, exposure, beast success/failure, movement,
inventory, flare, breath, cover, capture and restart. The editor can reload
the historical M6 scene outside the build list. The equipment test reflects
the current explicit rejection of lighter and lantern use. Neither was enabled.
There is no finished wildlife animation controller to evaluate for continuity.

### Manual playtest checklist

1. Start with fresh control. Check the battery, evidence and composure at
   two window sizes. Walk, stop, sprint to exhaustion and listen through owl,
   creature and warning sounds at normal F2 gains. Check the first 20 seconds.
2. With flashlight off and on, approach a clue from behind cover. Hold E,
   retry, find optional lore and restart. Verify the counter and inventory.
3. Walk the direct route, then investigate both branches. Record landmark
   splits, light usage, hunts, clues, misses, quiet periods and time in Low.
   Compare Show Meter on and off. Use F3 and F4/F5 to check recovery.
4. Watch a deer through a state change, turn away and revisit. Check the
   silhouette at each band. At Low use F11 on a clear route, aim, then
   deliberately miss on another attempt. Check the scream and Broken gate.
5. Approach the fork and northern trail. Check watcher recognition without
   a hunt, then start a real hunt. Look for a second silhouette or overlap.
6. Use E at the western foot of the tower stairs. Turn around, return,
   re-enter after spending recovery, and try during Warning and Active.
   Check for glare, sound jumps, spurious steps and safe return.
7. Follow the brown soil into corrupted territory, sidestep and then cross
   twigs, search toolboxes, use a flare, hide, hold breath and restart after
   capture. Check foliage clipping and performance during pursuit.

### Asset and file inventory

Supply the dedicated transition recording, animated wildlife variants and
optional deciduous or shrub assets. A whisper recording is still needed to
enable that separate slot. The warning note, final cryptid, sister artwork
and opening illustrations remain future content.

Under `Assets/HerFootsteps` the new Runtime scripts are EvidenceCounter,
EvidenceGlimmer, ComposureFeedback, WildlifeProfile, WildlifePerception,
CryptidSightings and WatchtowerAccess. Modified Runtime scripts are
ClueDiscovery, PlayerComposure, HallucinationDirector, FirstPersonMotor,
PlayerInteractor, ForestSoundscape and HuntPresentation. Settings adds
ForestWildlife.asset and Woodland deer.prefab. Milestone7B changes only the
three Ground terrain layers. Tests/PlayMode adds ForestEncounterTests and
updates SurvivalFeatureTests, Milestone7CPlayTests and the assembly definition.
Editor/PlaytestRevisionTestRunner includes the new checks. The playable
scene and Docs/GAMEPLAY_SYSTEMS, LEVEL_DESIGN and DEVELOPMENT_PLAN reference
this pass. New Unity assets include their metadata.
