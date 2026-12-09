# Unity 6.3 LTS — Breaking Changes

**Last verified:** 2026-02-13

This document tracks breaking API changes and behavioral differences between Unity 2022 LTS
(likely in model training) and Unity 6.3 LTS (current version). Organized by risk level.

## HIGH RISK — Will Break Existing Code

### Entities/DOTS API Complete Overhaul
**Versions:** Entities 1.0+ (Unity 6.0+)

```csharp
// ❌ OLD (pre-Unity 6, GameObjectEntity pattern)
public class HealthComponent : ComponentData {
    public float Value;
}

// ✅ NEW (Unity 6+, IComponentData)
public struct HealthComponent : IComponentData {
    public float Value;
}

// ❌ OLD: ComponentSystem
public class DamageSystem : ComponentSystem { }

// ✅ NEW: ISystem (unmanaged, Burst-compatible)
public partial struct DamageSystem : ISystem {
    public void OnCreate(ref SystemState state) { }
    public void OnUpdate(ref SystemState state) { }
}
```

**Migration:** Follow Unity's ECS migration guide. Major architectural changes required.

---

### Input System — Legacy Input Deprecated
**Versions:** Unity 6.0+

```csharp
// ❌ OLD: Input class (deprecated)
if (Input.GetKeyDown(KeyCode.Space)) { }

// ✅ NEW: Input System package
using UnityEngine.InputSystem;
if (Keyboard.current.spaceKey.wasPressedThisFrame) { }
```

**Migration:** Install Input System package, replace all `Input.*` calls with new API.

---

### URP/HDRP Renderer Feature API Changes
**Versions:** Unity 6.0+

```csharp
// ❌ OLD: ScriptableRenderPass.Execute signature
public override void Execute(ScriptableRenderContext context, ref RenderingData data)

// ✅ NEW: Uses RenderGraph API
public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
```

**Migration:** Update custom render passes to use RenderGraph API.

---

## MEDIUM RISK — Behavioral Changes

### Addressables — Asset Loading Returns
**Versions:** Unity 6.2+

Asset loading failures now throw exceptions by default instead of returning null.
Add proper exception handling or use `TryLoad` variants.

```csharp
// ❌ OLD: Silent null on failure
var handle = Addressables.LoadAssetAsync<Sprite>("key");
var sprite = handle.Result; // null if failed

// ✅ NEW: Throws on failure, use try/catch or TryLoad
try {
    var handle = Addressables.LoadAssetAsync<Sprite>("key");
    var sprite = await handle.Task;
} catch (Exception e) {
    Debug.LogError($"Failed to load: {e}");
}
```

---

### Physics — Default Solver Iterations Changed
**Versions:** Unity 6.0+

Default solver iterations increased for better stability.
Check `Physics.defaultSolverIterations` if you rely on old behavior.

---

## LOW RISK — Deprecations (Still Functional)

### UGUI (Legacy UI)
**Status:** Deprecated but supported
**Replacement:** UI Toolkit

UGUI still works but UI Toolkit is recommended for new projects.

---

### Legacy Particle System
**Status:** Deprecated
**Replacement:** Visual Effect Graph (VFX Graph)

---

### Old Animation System
**Status:** Deprecated
**Replacement:** Animator Controller (Mecanim)

---

## Platform-Specific Breaking Changes

### WebGL
- **Unity 6.0+**: WebGPU is now the default (WebGL 2.0 fallback available)
- Update shaders for WebGPU compatibility

### Android
- **Unity 6.0+**: Minimum API level raised to 24 (Android 7.0)

### iOS
- **Unity 6.0+**: Minimum deployment target raised to iOS 13

---

## Migration Checklist

When upgrading from 2022 LTS to Unity 6.3 LTS:

- [ ] Audit all DOTS/ECS code (complete rewrite likely needed)
- [ ] Replace `Input` class with Input System package
- [ ] Update custom render passes to RenderGraph API
- [ ] Add exception handling to Addressables calls
- [ ] Test physics behavior (solver iterations changed)
- [ ] Consider migrating UGUI to UI Toolkit for new UI
- [ ] Update WebGL shaders for WebGPU
- [ ] Verify minimum platform versions (Android/iOS)

---

**Sources:**
- https://docs.unity3d.com/6000.0/Documentation/Manual/upgrade-guides.html
- https://docs.unity3d.com/Packages/com.unity.entities@1.3/manual/upgrade-guide.html

---

# 6.3 → 6.6 (project pinned to 6000.6.9f1)

**Last verified:** 2026-12-02. Every item below was read from the pages named under it. Nothing here comes from model memory.
Items marked `[SUMMARY-ONLY]` were read only through a model-made summary of a long page, not verbatim: confirm them on the page before relying on them.

## 6.4 — NOT SOURCEABLE

`https://docs.unity.com/en-us/engine/6000.4/manual/whats-new/unity64` returned a 308 redirect to the Manual index, and `https://docs.unity3d.com/6000.4/Documentation/Manual/UpgradeGuide64.html` returned 404 (2026-12-02). No 6.4 breaking change is recorded here. `VERSION.md` lists the headline themes of 6.4 from Unity's announcement, which this file does not extend. Check the 6.4 release notes before assuming anything about it.

## 6.4 → 6.5

Sources: https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65 (first ~40,000 of ~103,000 characters read verbatim) and https://docs.unity.com/en-us/engine/6000.5/manual/upgrade-guides/upgrade-guide-unity65 (read in full).

### HIGH RISK — will not compile or will fail the build
- **`InstanceID` replaced by `EntityId`.** Many `InstanceID` APIs are obsolete and error. `int instanceID = go.GetInstanceID();` becomes `EntityId entityId = go.GetEntityId();`. `EntityId` is 8 bytes, so code storing it as `int` must change. (upgrade guide)
- **Obsolete `GameObject`/`Component` shortcut properties removed.** `go.rigidbody`, `go.camera`, `go.renderer`, `go.collider` and the like become `go.GetComponent<T>()`; `AddComponent(string)` becomes `AddComponent<T>()`; `GameObject.SampleAnimation(clip, t)` becomes `AnimationClip.SampleAnimation(go, t)`. (upgrade guide)
- **Render Pipeline Core no longer depends on uGUI.** A project that relied on uGUI through Core, URP or HDRP must add `com.unity.ugui` in Package Manager. (upgrade guide, Graphics)
- **Entities:** `Entities.ForEach`, `Job.WithCode` and `IAspect` removed; use `IJobEntity` and `SystemAPI.Query`, `IJob`, `Component`/`EntityQuery`. (upgrade guide) Only matters if Entities is used.
- **`ModelImporter` APIs** now cause compile errors (for example `optimizeMesh` → `optimizeMeshPolygons`/`optimizeMeshVertices`, `normalImportMode` → `importNormals`). The mapping for the last two rows of the source table is ambiguous; read the page. (upgrade guide)
- **Terrain:** a Terrain Paint Detail texture needs **Read/Write** enabled, or the Inspector warns and the build fails. (what's new)

### MEDIUM RISK
- **Built-In Render Pipeline** deprecated; supported through Unity 6.7 LTS. **Dynamic batching** deprecated. (both pages)
- **Rendering Debugger** now uses UI Toolkit; uGUI-based custom control classes removed. `DebugState` serialization is to be removed in 6.6. (upgrade guide)
- **Legacy Render Graph compiler removed**; affects only custom SRPs using the legacy Render Graph API. (upgrade guide)
- **Reflection Probe Node** deprecated (not supported correctly on HDRP or URP Forward+/Deferred+). (upgrade guide)
- **Editor log is project-local** by default: `ProjectName/Logs/Editor.log`. Use `Application.consoleLogPath` in scripts or `-logFile` outside; `-useGlobalLog` restores the old behaviour. (upgrade guide)
- **Base Class Library:** Unity now supplies `System.Text.Json`, `System.Collections.Immutable`, `System.Reflection.Metadata` and `System.Runtime.CompilerServices.Unsafe`, and uses its own version even if the project references another. (upgrade guide)
- **2D physics renamed:** `LowLevelPhysics2D` → `PhysicsCore2D`, namespace `UnityEngine.LowLevelPhysics2D` → `Unity.U2D.Physics`. Use `UNITY_6000_5_OR_NEWER` for source compatibility. (upgrade guide)
- **Removed:** VR Module. **Android:** minimum API 26, x86-64 removed, Gradle 9.1.0 and AGP 9.0.0. `[SUMMARY-ONLY]` for the Web, macOS and `UnityWebRequest`/Mbed TLS notes. (upgrade guide)

## 6.5 → 6.6

Sources: https://docs.unity.com/en-us/engine/6000.6/manual/whats-new/unity66 (read in full) and https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66 (read in full).

### HIGH RISK — will not compile or changes behaviour on upgrade
- **Cinemachine 3 is a core package.** Projects on Cinemachine 2 are upgraded automatically to Cinemachine 3, "a major version change with a different API and data format". To stay on 2, reference a local copy in the manifest. Migration guide: https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1/manual/CinemachineUpgradeFrom2.html. (upgrade guide, Cameras)
- **Render Pipeline Core no longer depends on Terrain.** A project that used Terrain through Core, URP or HDRP must add `com.unity.modules.terrain` under Package Manager > Built-in. (upgrade guide, Graphics)
- **Rendering Debugger legacy state removed:** `DebugState`, `DebugState<T>`, `DebugStateAttribute`, legacy `DebugUIDrawer` and `LegacyStyles` are `[Obsolete(..., true)]`. Use `ISerializedDebugDisplaySettings` and the `Create` method on `DebugUI.Widget`. (upgrade guide)
- **UI Toolkit:** `DefaultEventSystem.LegacyInputProcessor` removed; `UIToolkitInputConfiguration.SetRuntimeInputBackend` is a compile error. The UXML Factory/Traits workflow is removed; use `UxmlElement` and `UxmlAttribute`. (upgrade guide)
- **Android:** minimum OpenGL ES is 3.1; `PlayerSettings.openGLRequireES31` is deprecated; legacy and round icons removed. (upgrade guide)

### MEDIUM RISK
- **Dynamic batching is obsolete.** (upgrade guide)
- **Domain reload on Play Mode is off by default for new projects** (Enter Play Mode Settings: Reload Scene only). An existing project keeps its own setting. Static state that relied on a reload needs resetting; the page names `AutoStaticsCleanup` and `NoAutoStaticsCleanup`. (what's new, Programming and Optimization)
- **`UNITY_64` and `DEVELOPMENT_BUILD` scripting symbols deprecated**, still working in 6.6 with analyzer warnings `UAC0008` and `UAC0009`, removed in 6.8. Use `UNITY_ENABLE_CHECKS`, `UNITY_INCLUDE_INSTRUMENTATION`, `Debug.isDebugBuild`, `IntPtr.Size`. `BuildOptions.ForceEnableAssertions` is obsolete; use `PlayerSettings.SetManagedCodeVariant`. (upgrade guide, Programming)
- **YAML:** the Reduce Version Control Noise option is removed, word wrapping is disabled, so scene and prefab diffs may show unrelated changes. (upgrade guide)
- **Progressive CPU Lightmapper deprecated** (use Unity Compute Light Baker or Progressive GPU Lightmapper). **Intel (x86_64) macOS deprecated** for Editor and Players. (both pages)
- **Entities:** Entities Hierarchy window and managed components deprecated; not removed in 6.6. (what's new)
- **Performance Testing and Burst are core packages**; `Unity.PerformanceTesting` needs no install. (upgrade guide, Optimization)

### New in 6.6 that touches this project (all from what's new)
- uGUI: `SafeArea` component; `LayoutElement` Max Width / Max Height; `ContentSizeFitter` Clamped mode.
- URP: read the depth buffer through an input attachment (DirectX 12 and Vulkan only); Project Auditor URP Settings Analyzer.
- Networking, RenderTexture and PhysX: **NOT STATED** on either page.

## Migration checklist additions for this project
- [ ] `grep` for `GetInstanceID`, `.rigidbody`, `.camera`, `.renderer`, `.collider` and `AddComponent("` (6.5)
- [ ] Check `Packages/manifest.json` for `com.unity.ugui` and `com.unity.modules.terrain` (6.5, 6.6)
- [ ] Check Cinemachine version in the manifest (6.6 forces Cinemachine 3)
- [ ] Check static fields that assume a domain reload on entering Play Mode (6.6, new projects)
