# Volumetric Lightning System

A guide to the volumetric lightning generation stack, centered on `GlobalLightningSpawner`
and the `Keebar/volumetric_lightning` shader. The controllers are thin composition layers on
top of those two cores.

---

## 1. What the system is

The system renders lightning as **raymarched volumetric light inside a standard cylinder mesh**,
not as particles or line renderers.

- The **mesh** is only a bounding volume: Unity's built-in Cylinder (radius 0.5, height 2,
  local Y in `[-1, 1]`).
- The **shader** draws the actual bolt by marching a view ray through that cylinder and
  accumulating light around a noisy centerline.
- The **spawner** creates, transforms, fades, lights and recycles the cylinder instances.
- The **controllers** decide where bolts go: trees, surfaces, rings, chains, or custom effects.

A single lightning "segment" therefore means one cylinder instance with one Material copy.

---

## 2. Architecture

```text
LightningSpawnPreset (data)
        |
        v
GlobalLightningSpawner
  - preset lookup / snapshot to LightningSpawnSettings
  - object pool, instance lifetime, fade timer
  - logical lightning + chain fade registration
  - shared point lights, camera depth normals
        |
        v
LightningInstance (container + MeshFilter + MeshRenderer + Material copy)
        |
        v
Keebar/volumetric_lightning
  - cylinder raymarch, noise, procedural micro-branches
  - start/target locks, fade/visibility, depth occlusion, contact glow
```

Time:

```text
GlobalTimeController --(Shader.SetGlobalFloat "_GlobalTime")--> all lightning shaders
                     --(float seconds)-----------------------> spawner/controller fading
```

Application-level composition:

```text
TreeLightningController ----\
SurfaceLightningController --\
CircleLightningController ----> GlobalLightningSpawner APIs ----> instances
ChainLightningController ----/
FadeController -------------/
```

---

## 3. Core: GlobalLightningSpawner

### 3.1 Presets

The component owns an array of `LightningSpawnPreset` objects.

| Item | Meaning |
| --- | --- |
| `presetCount` | Active preset count, `1..16`, default `4`. |
| `PresetCount` | Read-only effective count. |
| `presets` | Serialized array; capacity only grows. |
| `GetPreset(index)` | Returns the preset or `null` if the index is outside `0..PresetCount-1`. |

Lowering `Preset Count` only hides trailing presets. Their data stays in the array and comes
back when the count is raised again. Existing presets at indices `0..3` are never reordered.

A preset stores:

| Group | Contents |
| --- | --- |
| Preset | Name. |
| Assets | Lightning mesh and material. |
| Render dependencies | Whether the material samples camera depth normals. |
| Random color | Enable, saturation, brightness, gradient period. |
| Spawn mode | Hit point, or start Transform to hit point. |
| Start / end following | Start Transform, local offset, follow flags. |
| Orientation / scale | Euler rotation, align Y to hit normal, scale, scale multiplier. |
| Click offset (debug) | World/local offset used only by click spawning. |
| Shadows | Shadow casting. |
| Lifetime / pooling | Lifetime, global-time switch. |
| Fade out | Enable, duration, four curves. |
| Point lights | Participation, start/end range, range, intensity multiplier. |
| Noise offset | World-position and instance-ID driven offsets. |

### 3.2 Spawn modes

`LightningSpawnMode`:

- **HitPoint** - spawn at the supplied world position using the preset's rotation/scale.
- **StartEndPoint** - use `startPointTransform` as the origin and the supplied position as the
  target, then compute position/rotation/scale automatically.

The "between" APIs ignore the preset's spawn mode and use the two supplied endpoints directly.

### 3.3 Spawning APIs

| API | Returns | Purpose |
| --- | --- | --- |
| `SpawnLightningByPreset(index, position, normal)` | `GameObject` | Hit-point / start-to-point spawn. |
| `SpawnLightningByPresetBatch(...)` | `LightningSpawnBatch` | Same, but exposes every created instance. |
| `SpawnLightningBetweenByPreset(index, start, end)` | `GameObject` | Spawn between two fixed points. |
| `SpawnLightningBetweenByPresetBatch(...)` | `LightningSpawnBatch` | Between two points, all instances. |
| `SpawnLightningBetweenTransformsByPreset(index, start, end, ...)` | `GameObject` | Between two Transforms. |
| `SpawnLightningBetweenTransformsByPresetBatch(...)` | `LightningSpawnBatch` | Same, all instances. |

`LightningEndpoint` describes a fixed world point or a Transform + local offset. Following is
still gated by the preset's **Following Moving Start / End Point** flags.

### 3.4 Between-mode segmentation

The spawner does **not** compress a cylinder to the requested distance.

```text
naturalSegmentLength = meshHeight * max(preset.GetSpawnScale().y, 1e-4)
segmentCount         = ceil(distance / naturalSegmentLength)  // clamped to 128
```

- Every segment keeps the preset's natural length and thickness.
- Segments are placed end to end from the start point.
- The last segment normally **overshoots** the end point by less than one segment.
- If the required count would exceed `128`, the spawner falls back to evenly dividing the
  distance between that many segments instead of keeping the natural length.
- If the material enables `_LockOnTarget`, the spawner writes `_TargetLockY` for the last
  segment so the visible tip ends exactly at the requested point:

```text
targetLockY = 2 * (distanceInSegments - (segmentCount - 1)) - 1
```

This is why the shader's target lock and the spawner's segmentation are paired: the extra
cylinder length is hidden by the lock instead of being scaled away.

### 3.5 Instance lifecycle and pooling

Every spawn returns one or more instances. An instance is a container with
`MeshFilter + MeshRenderer` and its own Material copy; it has no Collider.

- The spawner owns the instance lifetime and returns it to the pool when `lifetime` expires.
- Each spawn (including pooled reuse) fully synchronizes material properties from the preset's
  source material, so runtime edits to the source material affect **later** spawns only.
- Fade parameters are written directly to the Material; `MaterialPropertyBlock` is not used.
- `LightningSpawnBatch` reports creation order, `InstanceAdded`, `Released`, and `IsReleased`.

Do not destroy pooled instances unless you explicitly want to remove a bolt immediately.
Batch events are the correct place to detach hierarchy or bookkeeping.

### 3.6 Fade and visibility

Two independent time controls:

| Param | Meaning |
| --- | --- |
| `lifetime` | Pool lifetime. Purely recycle timing. |
| `enableFadeOut` / `fadeOutDuration` | Fade animation timing, independent of lifetime. |

The fade is evaluated every frame in `ApplyFade(t)`:

| Curve | Writes | Effect |
| --- | --- | --- |
| `fadeStartYCurve` | `_FadeStartY` | Spatial dissolve front position. |
| `visibilityCurve` | `_Visibility` | Overall brightness / alpha. |
| `trunkVisibilityCurve` | `_TrunkVisibility` | Trunk brightness only. |
| `branchVisibilityCurve` | `_BranchVisibility` | Branch brightness only. |

Default `fadeStartYCurve` goes from `1` at spawn to `-1` at the end, so the bolt dissolves
from its tip toward its root. `visibilityCurve` goes from `1` to `0`.

`_FadeStartY` and `_FadeLength` are in cylinder local Y units (`-1..1`). `_FadeLength` defines
the softness of the dissolve front. A segment is visible below the front and hidden above it.

### 3.7 Chain fade registration

Multiple independent spawn calls can be joined into one logical chain:

```csharp
LogicalLightning logical = spawner.CreateLogicalLightning(presetIndex, segmentCount);
spawner.ConfigureChainFadeSegment(batch, normalizedStart, normalizedLength, fadeStartTime, logical);
```

The normalized interval is the segment's position on the whole chain (`0 = root`, `1 = tip`).
The spawner converts the curve value to a local Y for each segment:

```text
q        = (curveValue + 1) * 0.5
localY   = 2 * (q - segmentStart) / segmentLength - 1
```

Results outside `[-1, 1]` are intentional: a segment entirely behind the front is hidden, and
one entirely in front stays visible. All segments share `fadeStartTime`, so the front sweeps
continuously across the chain and the total fade duration does not change with segment count.

Two overloads exist:

- `ConfigureChainFadeSegment(batch, segmentCount, segmentIndex, fadeStartTime, logical)`
- `ConfigureChainFadeSegment(batch, segmentStart, segmentLength, fadeStartTime, logical)`

The float-interval overload supports fractional last segments (for example 2.5 segments).

### 3.8 LogicalLightning

`LogicalLightning` stores chain-level color data shared across segments:

- start color,
- peak colors per gradient cycle,
- gradient period and peak position,
- registered segment count,
- shared fade start time.

In random-color mode, one logical object means one color roll for the whole chain, not one per
segment. Controllers that join segments should create one `LogicalLightning` and pass it to
every registration call.

### 3.9 Branch helpers

Two spawner APIs exist specifically for logical (controller-generated) branches:

| API | Purpose |
| --- | --- |
| `ConfigureBranchTipFade(batch, fadeStartYLimit, fadeLength)` | Overrides `_FadeStartY` (upper bound) and `_FadeLength` on a branch batch, producing a soft tip. |
| `ConfigureBranchVisibilityCurve(batch)` | Marks the batch as a logical branch so `_TrunkVisibility` uses the preset's `branchVisibilityCurve` instead of `trunkVisibilityCurve`. |

These only affect the batches passed in; trunk instances are untouched.

### 3.10 Point lights

Point lights are a **component-level** resource, not a per-preset resource:

- `sharedPointLightCount` creates one light pool for the whole scene.
- `enableSharedPointLightJump` switches between random re-assignment every frame and
  creation-order assignment.
- Per preset: `enablePointLights`, `pointLightStartT/EndT`, `pointLightRange`,
  `pointLightIntensityMultiplier`.
- Light color comes from the instance material copy's `_Color`; intensity is
  `visibility * multiplier`;
- Light positions are distributed along the instance's normalized Y range.

### 3.11 Camera depth normals

The shader's depth occlusion and contact glow sample `_CameraDepthNormalsTexture`.

- `enableCameraDepthNormalsTexture` appends `DepthTextureMode.DepthNormals` to the main camera.
- Only the flag added by this script is removed on disable/destroy; other scripts' flags are kept.
- Multiple spawners cooperate through static reference counting.
- If a preset sets `requiresCameraDepthNormals` but the toggle is off or no main camera exists,
  a warning is logged once.

### 3.12 Debug features

Compiled only for editor / development builds:

- `activePresetIndex`, `debugMode`, `mouseButton`, `raycastCamera`, `raycastLayers`,
  `maxRayDistance`, `triggerInteraction`, `ignorePointerOverUI`.
- Number keys `1..9` switch the first nine presets.
- All debug input and raycast code is stripped from release builds.

---

## 4. Core: Keebar/volumetric_lightning shader

### 4.1 Rendering model

The shader receives a standard cylinder. In the fragment stage it:

1. Computes a view ray in object space.
2. Intersects the ray with the cylinder (`KeebarCylinderThickness`).
3. Marches fixed steps (`_StepSize`) along that segment, up to `_MaxStepCount`.
4. At each step, compares the sample position with the trunk centerline and up to four
   procedural branches.
5. Accumulates `1 / distanceSquared` light contributions, color and contact glow.

The result is additive volumetric light within the cylinder, not a surface shader.

### 4.2 Parameter groups

#### Color and intensity

| Property | Effect |
| --- | --- |
| `_Color` | Base HDR color and alpha blend factor. |
| `_Intensity` | Final brightness multiplier. |
| `_Sharpness` | Power applied to the final color; higher values tighten the glow. |
| `_GradientEnabled` | Enables local-Y color gradient. |
| `_GradientColor` | Peak gradient color. |
| `_GradientPeakY` | Local Y where the peak is reached; `1` means no return interpolation. |

The gradient is evaluated per sample: `_Color` at `y = -1` to `_GradientColor` at
`_GradientPeakY`, then back to `_Color` at `y = 1` when the peak is below `1`.

#### Raymarch and noise

| Property | Effect |
| --- | --- |
| `_MaxStepCount` | Step cap (`8..512`). |
| `_StepSize` | Step length in local units. |
| `_MinDistanceSq` | Lower clamp for distance-squared, controls minimum line thickness. |
| `_NoiseScale` / `_NoiseSpeed` / `_NoiseAmplitude` | Low-frequency trunk bend. |
| `_NoiseOffset` | Seed/offset for trunk noise (X/Y/Z used by different channels). |
| `_DetailNoiseEnabled` / `_DetailNoiseTex` / scale/speed/amplitude/offset | High-frequency trunk detail (RG). |
| `_StepJitterNoiseTex` + parameters | Per-ray step start jitter, removes banding. |

#### Procedural micro-branches

Each cylinder can generate four small branches in the vertex stage. They are part of the
shader's volume, not separate GameObjects.

| Property | Effect |
| --- | --- |
| `_BranchesEnabled` | Master switch for shader micro-branches. |
| `_BranchMinLengthY` / `_BranchMaxLengthY` | Branch length range along local Y. |
| `_BranchFadeLength` | Normalized taper at each micro-branch tip. |
| `_BranchMergeDistance` | Fades a branch in as it separates from the trunk, avoiding double brightness at its root. |
| `_BranchChangeSpeed` | How fast branch shapes evolve over global time. |
| `_BranchSeed` | Manual shape offset. |
| `_StaticBranchSeed` / `_BranchSeedOrigin` | Freeze the shape to the spawn-time world position so following bolts do not re-roll branches every frame. |
| `_BranchDetailNoise*` | Separate BA-channel noise for micro-branch shape. |

**Important distinction:** shader micro-branches are always local detail inside one cylinder.
Logical macro-branches (the big forks created by `TreeLightningController`) are **separate
cylinder instances** with their own fade registration. Disabling `_BranchesEnabled` removes
only the micro detail, not the controller-generated forks.

#### Start and target locks

| Property | Effect |
| --- | --- |
| `_StartLockX` / `_StartLockZ` | Always-on anchor of the bolt start at the bottom cap. |
| `_LockOnTarget` | Enables the 3D end lock. |
| `_TargetLockX/Y/Z` | Local-space 3D lock point. Samples above it are skipped, truncating the bolt. |

The spawner uses `_TargetLockY` to trim the last overshooting cylinder in between-point mode.
Dynamic trunks update `_TargetLockY` every frame so the visible tip follows the moving end.

#### Fade and visibility

| Property | Effect |
| --- | --- |
| `_FadeStartY` | Local Y where the soft dissolve starts. |
| `_FadeLength` | Length of the dissolve transition. |
| `_Visibility` | Overall brightness/alpha, evaluated first. |
| `_TrunkVisibility` | Trunk-only multiplier. |
| `_BranchVisibility` | All shader micro-branches multiplier. |

Visibility math:

```hlsl
trunkFadeWeight = 1 - smoothstep(_FadeStartY,
                                 _FadeStartY + max(_FadeLength, 1e-4),
                                 localY);
```

`_Visibility <= 0` returns early. The shader also early-outs if both ray entry and exit are
above the dissolve/lock end.

#### Depth occlusion and contact glow

| Property | Effect |
| --- | --- |
| `_DepthOcclusionEnabled` | Stops marching when a sample is behind opaque scene depth. |
| `_DepthOcclusionBias` | View-space bias to reduce precision flicker. |
| `_ContactGlowColor` / `_ContactGlowIntensity` | Adds extra glow where the bolt approaches scene geometry. |

Contact glow accumulates `stepLight / depthDifferenceSquared` per step and is added after the
main color. It still requires camera depth normals even if depth occlusion is off.

#### Transparency

| Property | Effect |
| --- | --- |
| `_SrcBlend` / `_DstBlend` | Blend factors driven by the material inspector enums. |
| `_BlendAlpha` | Scales output alpha without changing the relative distribution. |

Default is additive `One / One`; other combinations support alpha, premultiplied alpha and
soft additive blending. `ZWrite` is off and the queue is Transparent.

### 4.3 Global time

The shader uses `_GlobalTime` instead of `_Time.y` for every animated noise channel and branch
evolution. `GlobalTimeController` broadcasts it every frame:

```csharp
Shader.SetGlobalFloat("_GlobalTime", globalTimeAxis);
```

With no controller in the scene the uniform is `0`, so the lightning freezes in its time-zero
shape.

---

## 5. Controllers (composition layers)

### 5.1 TreeLightningController

Creates static trunks, static branched trees, and dynamic trunks that follow endpoints.

Key APIs:

```csharp
TreeLightningHandle CastTrunk(int presetIndex, Vector3 start, Vector3 end,
                              float bendRatio, int randomSeed);

TreeLightningHandle CastTree(int presetIndex, Vector3 start, Vector3 end,
                             float bendRatio, int randomSeed,
                             TreeBranchSettings branchSettings);

DynamicTreeLightningHandle CastDynamicTrunk(int presetIndex,
                                            LightningEndpoint start,
                                            LightningEndpoint end,
                                            float bendRatio,
                                            int randomSeed,
                                            TreeBranchSettings branchSettings);
```

`TreeBranchSettings`:

| Field | Meaning |
| --- | --- |
| `maxDepth` | Branch depth. `0` = trunk only. |
| `minBranchesPerOrigin` / `maxBranchesPerOrigin` | Branch count range per candidate vertex. |
| `branchChance` | Probability that a candidate vertex grows branches. |
| `minAngle` / `maxAngle` | Deflection from the parent direction. |
| `lengthRatioMin` / `lengthRatioMax` | First-level branch length relative to the trunk path. |
| `decayMin` / `decayMax` | Child branch length relative to its parent. |
| `minBranchLength` | Branch length below which nothing is generated. |
| `branchStartRatio` / `branchEndRatio` | Normalized trunk range where branches may grow. |
| `maxBranchCount` | Total branch path budget. |
| `tipFadeLength` | Total material tip fade across the last two segments. |
| `returnStrokeOn` | Logical branches use the preset's branch visibility curve for the trunk term. |

Static tree behavior:

- Branches grow only from internal vertices, never from the final tip.
- The trunk and all branch edges share one `LogicalLightning` and one fade start.
- Chain intervals are normalized against the longest root-to-leaf path, matching the shader's
  root-to-tip dissolve order.
- Each branch's last segment gets a material-level tip fade. The fade ends at the branch tip;
  its start is derived from the actual last-two-segment lengths. If the last segment is shorter
  than the requested length, the remainder is moved onto the previous segment.
- A candidate vertex inside the tip fade region does not spawn children, avoiding forks that
  appear to grow out of an already faded tip.
- `maxDepth = 0` falls back to `CastTrunk`.

Dynamic trunk behavior:

- The skeleton is generated once in local space; the root translates/rotates rigidly.
- Endpoint distance changes adjust the last segment and add/remove full segments at the tail.
- Branches are stored per full-step vertex; growth adds branches, shortening removes them.
- Branches share the trunk's logical lightning and fade start, and are normalized on the same
  global root-to-leaf path so color/fade order matches the trunk.
- Branch budget is shared across the whole dynamic tree.
- `maxDepth = 0` disables branches entirely; the dynamic tree is trunk-only.

### 5.2 SurfaceLightningController

Creates multiple independent bolts over the surface of a target object.

```csharp
SurfaceLightningHandle CastSurface(Transform target, int presetIndex,
                                   int count, Vector3 normalOffset);
```

- `count` independent strands are traced across the target's colliders.
- Each strand uses a random segment count between `minSegmentsPerLightning` and
  `maxSegmentsPerLightning` (fractional values allowed).
- Each segment is fitted to the actual surface chord; single-instance segments are scaled
  along Y only.
- `segmentInterval` draws the bolt segment by segment using global time.
- `anchorEndpointsToSurface` keeps the first/last point on the surface instead of applying
  the normal offset.
- `includeTriggerColliders` controls whether triggers count as surfaces.
- Endpoints are anchored by resetting `_TargetLockY` to `1` after fitting.

### 5.3 CircleLightningController

Creates a closed ring of lightning segments.

```csharp
CircleLightningHandle CastCircle(int presetIndex, Vector3 center, int segmentCount,
                                 Vector3 normal,
                                 Vector3? initialScale = null,
                                 Vector3? finalScale = null,
                                 float scaleDuration = 0f,
                                 float segmentInterval = 0f);
```

- The ring is built from a local circle and connected back to the first point.
- `scaleDuration` animates from initial to final scale using global time.
- `segmentInterval` spawns segments progressively around the ring.
- All segments share one logical lightning, so the color gradient and dissolve front are
  continuous around the closed loop.
- The handle exposes `SetOverallScale` for runtime changes.

### 5.4 ChainLightningController

Connects a list of targets hop by hop.

```csharp
ChainLightningHandle CastChain(IReadOnlyList<Transform> targets,
                               float jumpInterval,
                               int presetIndex = -1,
                               ChainLightningMode? mode = null);
```

Modes:

- `Sequential` - connect targets in order.
- `Split` - organize targets as a binary tree; each hit splits into two children.

Each hop is an independent spawner batch with its own lifetime and pooling. The controller
only schedules hops; damage, target search and gameplay remain outside the system.
`PlayDebugChain()` and the Inspector button are debug-only.

### 5.5 FadeController

A standalone material-animation helper for existing lightning materials:

- Collects materials under its hierarchy that expose `_FadeStartY`, `_Visibility`,
  `_TrunkVisibility` and/or `_BranchVisibility`.
- Plays the configured curves over `duration` using global time.
- `playOnClick` triggers playback with the left mouse button.
- Useful when the lightning is a hand-placed object rather than a spawner instance.

### 5.6 GlobalTimeController

Global virtual clock for the whole effect:

- Singleton; duplicates are destroyed and warned about.
- `globalPlaySpeed` supports freeze, slow motion, normal and fast-forward.
- Pause hotkey toggles playback.
- Broadcasts `_GlobalTime` to all shaders every frame.
- `GetCurrentGlobalTime()` is used by spawners and controllers for their fade clocks.

### 5.7 Utility scripts

- `NoiseTextureExporter` - editor window for rendering seamless noise textures.
- `RandomMove`, `FreeFlyCamera`, `DragToRotate` - demo/scene helpers used by the sample scene.

---

## 6. Building a custom controller

The spawner exposes everything needed; a controller only decides geometry and timing.

```csharp
using System.Collections.Generic;
using UnityEngine;

public sealed class CustomBoltController : MonoBehaviour
{
    [SerializeField] private GlobalLightningSpawner spawner;
    [SerializeField] private int presetIndex = 0;
    [SerializeField] private float bendRatio = 0.25f;

    public GameObject Cast(Vector3 start, Vector3 end)
    {
        // 1. Ask the spawner for a batch.
        LightningSpawnBatch batch = spawner.SpawnLightningBetweenByPresetBatch(
            presetIndex, start, end);

        if (batch == null || batch.Count == 0)
        {
            return null;
        }

        // 2. Create one logical lightning for the whole chain.
        LogicalLightning logical = spawner.CreateLogicalLightning(presetIndex, batch.Count);

        // 3. Register the batch on the chain fade timeline.
        float fadeStartTime = GlobalTimeController.Instance != null
            ? GlobalTimeController.GetCurrentGlobalTime()
            : Time.time;

        spawner.ConfigureChainFadeSegment(
            batch,
            0.0f,   // normalized start
            1.0f,   // normalized length
            fadeStartTime,
            logical);

        // 4. Optionally parent the instances to a group root.
        GameObject root = new GameObject("Custom Bolt");
        foreach (GameObject instance in batch.Instances)
        {
            if (instance != null)
            {
                instance.transform.SetParent(root.transform, true);
            }
        }

        // 5. Stop tracking when the batch is fully recycled.
        batch.Released += _ =>
        {
            if (root != null)
            {
                Destroy(root);
            }
        };

        return root;
    }
}
```

Rules:

1. **Never scale the cylinder along Y** unless you intentionally compensate the shader's local
   coordinates. The spawner relies on natural-length segments.
2. **One logical lightning per chain**, passed to every registration call.
3. **Use one fade start time** for the whole chain.
4. **Let the spawner recycle instances.** Use batch events for cleanup.
5. **Do not destroy active instances** unless you want an immediate cut.
6. For mixed trunk/branch effects, call `ConfigureBranchTipFade`,
   `ConfigureBranchVisibilityCurve`, and register branches on the same global path.

---

## 7. Tuning and troubleshooting

### Bolt is invisible

- Check `PresetCount` and that the preset index is valid.
- Check the material is `Keebar/volumetric_lightning` and the mesh is non-null.
- Check `_Visibility`, `_Intensity`, `_Color`.
- Check the camera depth normals toggle if the preset requires depth.
- Reduce `_StepSize` or increase `_MaxStepCount` for very thin bolts.

### Depth occlusion flicker

- Increase `_DepthOcclusionBias`.
- Ensure the camera actually renders `DepthTextureMode.DepthNormals`.

### Visible stepping / banding

- Enable step start jitter and tune `_StepJitterAmplitude`.
- Reduce `_StepSize`.
- Increase detail noise strength.

### Logical branches look cut off

- Increase `tipFadeLength`.
- Ensure the branch tip is not being hidden entirely by `_FadeStartY`.
- Check `ConfigureBranchTipFade` is called after chain registration.

### Too many or too few branches

- `maxDepth = 0` removes all logical branches.
- `branchChance`, `minBranchesPerOrigin`, `maxBranchesPerOrigin` control density.
- `branchStartRatio` / `branchEndRatio` restrict the trunk zone.
- `maxBranchCount` is a total path budget.
- `_BranchesEnabled` controls only shader micro-branches.

### Color gradient restarts on each segment

- Ensure every batch of the chain is registered with the **same** `LogicalLightning`.
- Ensure chain intervals are normalized against one shared maximum path, not per segment.

### Performance

- `_MaxStepCount` and `_StepSize` are the dominant per-pixel cost.
- Each instance owns a Material copy; many short segments multiply copies and draw calls.
- Point light count is component-level; raising it affects all lightning.
- Prefer `presetCount` close to what you use and keep chain segments reasonable.
- Static trees cap edges and branch paths; dynamic trees share a branch budget.

---

## 8. API quick reference

| Type | Key members |
| --- | --- |
| `GlobalLightningSpawner` | `PresetCount`, `GetPreset`, `CreateLogicalLightning`, six spawn APIs, `ConfigureChainFadeSegment`, `ConfigureBranchTipFade`, `ConfigureBranchVisibilityCurve`, `EnsureCameraDepthNormalsTexture` |
| `LightningSpawnPreset` | Assets, spawn mode, orientation/scale, lifetime, fade curves, point lights, noise offset |
| `LightningSpawnBatch` | `Instances`, `Count`, `First`, `IsReleased`, `InstanceAdded`, `Released` |
| `LogicalLightning` | `StartColor`, `PeakColors`, `Period`, `PeakLocal`, `SegmentCount`, `FadeStartTime`, `EvaluateColor` |
| `LightningEndpoint` | `Fixed`, `Following`, `FollowingWorldPoint`, `ResolveWorldPosition` |
| `TreeLightningController` | `CastTrunk`, `CastTree`, `CastDynamicTrunk`, `TreeBranchSettings` |
| `SurfaceLightningController` | `CastSurface`, `CancelAll` |
| `CircleLightningController` | `CastCircle`, `CancelAll` |
| `ChainLightningController` | `CastChain`, `PlayDebugChain`, `CancelAll` |
| `FadeController` | `Play` |
| `GlobalTimeController` | `Instance`, `globalPlaySpeed`, `TogglePause`, `GetCurrentGlobalTime`, `IsPaused` |

---

Have fun unleashing lightning!
