# Her Footsteps - Level and Environment Design

The current playable scene is `Assets/Scenes/Milestone7B_ForestRefinement.unity`.
[Milestone 9](MILESTONE_9.md) describes the lookout, authored sighting locations,
trail treatment, encounter pacing and route checks. Keep the hand-edited scene
and terrain when iterating. Historical construction commands rebuild older layouts.

Milestone6_Gameplay derives from the existing presentation forest without a layout
rebuild. It reuses its saved ground, trees, NavMesh, fog and hiding geometry.
False-trail markers are inactive; directional phantom footsteps have no visible
person or permanent footprints. Hunt orchestration uses source locations rather
than map-specific routes. The campsite is a limited composure recovery space, not
an additional immunity zone. See `MILESTONE_6_PLAYTEST.md` for the route checklist.

## Environment Role

The forest is both the main playable environment and a psychological
antagonist. It should initially be readable enough to explore, then
become increasingly unreliable as composure and progression change.

## Required Prototype Spaces

### Starting Campsite

-   Opening location.
-   Establishes the sister's disappearance.
-   Contains initial narrative evidence such as the torn sweater clue.
-   Should orient the player before deeper exploration.

### Forest Paths

-   Primary navigation structure.
-   Guide the player through the prototype.
-   Should support recognizable landmarks and controlled branching.

### Dense Forest / Off-Path Areas

-   Restrict or complicate navigation.
-   Create natural boundaries.
-   Help prevent the level from feeling like invisible walls.

### Noise Obstacles

Examples: - Branches. - Leaves. - Broken glass. - Trash.

Placement should create route decisions rather than unavoidable random
punishment.

### Hiding Locations

Examples: - Hollow logs. - Bushes. - Small structures/cover where
appropriate.

Hiding locations should be placed deliberately around hunt encounter
spaces.

### Major Landmarks

Recognizable locations help the player orient themselves.

This is especially important because the hallucination system can later
make navigation unreliable.

### False Trails

High-priority psychological/navigation feature. - Appear as composure
deteriorates. - Misdirect the player. - Must be designed so confusion
creates tension without making progress impossible.

### False Landmarks

Optional/medium-priority prototype feature. Hallucinated versions of
familiar landmarks can undermine player trust.

### Clue Locations

Contain the sister's belongings or narrative information. - Drive
exploration. - Can support composure recovery. - Help control
progression.

### Supply Locations

Locations for batteries and other approved resources. Resource placement
should support survival pressure without making the prototype
unwinnable.

### Hunt Encounter Areas

Critical. Must support: - Multiple movement choices. - Cryptid
navigation. - Hiding. - Search behavior. - Potential chase. - Readable
escape/survival decisions.

### Forest Boundaries

Natural barriers such as: - Dense vegetation. - Rocks. -
Cliffs/terrain. - Other believable environmental blockers.

### Deep Forest

Later, more threatening area. - Higher danger. - Stronger cryptid
presence. - Increased psychological distortion. - Reduced resource
availability.

## Level Progression

### Early

Teach navigation, flashlight, clue searching, and noise awareness.

A configurable safe period prevents hunts while the player learns the
objective, controls, and basic systems. When the timer begins and how
composure/hallucinations behave during it remain TBD.

### Mid

Increase branching, noise hazards, resource pressure, and
hallucinations.

### Deep

Deliver the major hunt/cryptid experience and strongest psychological
pressure.

## Iteration Rules

The approved M5 presentation scene is an editable compact forest with a campsite,
a main northbound trail, a western loop, branch litter hazards, battery supplies,
a sister's scarf discovery, a root/rock hiding shelter and hallucination spaces.
It uses existing Conifers [BOTD] URP prefabs. Cold exponential-squared fog,
canopy shadows and a narrow flashlight provide depth and limited visibility.
Tree/trunk geometry occludes the AI; small visual foliage is not an automatic
concealment mechanic. The hiding shelter uses solid cover and a clear entry/exit.
The layout is provisional, saved in the scene, and remains designer-owned.
Editor construction used a fixed placement seed, not runtime procedural generation.
See `MILESTONE_5_PRESENTATION.md` for placements and rebuilding navigation.

The map layout is expected to change frequently.

Environment blockouts created during development are temporary testing
spaces for the compact gameplay test. They do not establish the final
level layout or environment design, which remain designer-controlled.

Therefore: - Gameplay code should not rely on exact world coordinates
unless clearly necessary. - Use reusable markers/components for clues,
hiding spots, noise hazards, encounter areas, spawn points, and
progression gates. - Models and props should be swappable without
rewriting system logic. - Prefer blockout geometry while testing
navigation and encounters. - Validate gameplay flow before committing to
final art placement.
