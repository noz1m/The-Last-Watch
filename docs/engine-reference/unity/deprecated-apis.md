# Unity 6.3 LTS — Deprecated APIs

**Last verified:** 2026-02-13

Quick lookup table for deprecated APIs and their replacements.
Format: **Don't use X** → **Use Y instead**

---

## Input

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `Input.GetKey()` | `Keyboard.current[Key.X].isPressed` | New Input System |
| `Input.GetKeyDown()` | `Keyboard.current[Key.X].wasPressedThisFrame` | New Input System |
| `Input.GetMouseButton()` | `Mouse.current.leftButton.isPressed` | New Input System |
| `Input.GetAxis()` | `InputAction` callbacks | New Input System |
| `Input.mousePosition` | `Mouse.current.position.ReadValue()` | New Input System |

**Migration:** Install `com.unity.inputsystem` package.

---

## UI

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `Canvas` (UGUI) | `UIDocument` (UI Toolkit) | UI Toolkit is now production-ready |
| `Text` component | `TextMeshPro` or UI Toolkit `Label` | Better rendering, fewer draw calls |
| `Image` component | UI Toolkit `VisualElement` with background | More flexible styling |

**Migration:** UGUI still works, but UI Toolkit is recommended for new projects.

---

## DOTS/Entities

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `ComponentSystem` | `ISystem` (unmanaged) | Entities 1.0+ complete rewrite |
| `JobComponentSystem` | `ISystem` with `IJobEntity` | Burst-compatible |
| `GameObjectEntity` | Pure ECS workflow | No GameObject conversion |
| `EntityManager.CreateEntity()` (old signature) | `EntityManager.CreateEntity(EntityArchetype)` | Explicit archetype |
| `ComponentDataFromEntity<T>` | `ComponentLookup<T>` | Entities 1.0+ rename |

**Migration:** See Entities package migration guide. Major refactor required.

---

## Rendering

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `CommandBuffer.DrawMesh()` | RenderGraph API | URP/HDRP render passes |
| `OnPreRender()` / `OnPostRender()` | `RenderPipelineManager` callbacks | SRP compatibility |
| `Camera.SetReplacementShader()` | Custom render pass | Not supported in SRP |

---

## Physics

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `Physics.RaycastAll()` | `Physics.RaycastNonAlloc()` | Avoid GC allocations |
| `Rigidbody.velocity` (direct write) | `Rigidbody.AddForce()` | Better physics stability |

---

## Asset Loading

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `Resources.Load()` | Addressables | Better memory control, async loading |
| Synchronous asset loading | `Addressables.LoadAssetAsync()` | Non-blocking |

---

## Animation

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| Legacy Animation component | Animator Controller | Mecanim system |
| `Animation.Play()` | `Animator.Play()` | State machine control |

---

## Particles

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| Legacy Particle System | Visual Effect Graph | GPU-accelerated, more performant |

---

## Scripting

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `WWW` class | `UnityWebRequest` | Modern async networking |
| `Application.LoadLevel()` | `SceneManager.LoadScene()` | Scene management |

---

## Platform-Specific

### WebGL
| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| WebGL 1.0 | WebGL 2.0 or WebGPU | Unity 6+ defaults to WebGPU |

---

## Quick Migration Patterns

### Input Example
```csharp
// ❌ Deprecated
if (Input.GetKeyDown(KeyCode.Space)) {
    Jump();
}

// ✅ New Input System
using UnityEngine.InputSystem;
if (Keyboard.current.spaceKey.wasPressedThisFrame) {
    Jump();
}
```

### Asset Loading Example
```csharp
// ❌ Deprecated
var prefab = Resources.Load<GameObject>("Enemies/Goblin");

// ✅ Addressables
var handle = Addressables.LoadAssetAsync<GameObject>("Enemies/Goblin");
await handle.Task;
var prefab = handle.Result;
```

### UI Example
```csharp
// ❌ Deprecated (UGUI)
GetComponent<Text>().text = "Score: 100";

// ✅ TextMeshPro
GetComponent<TextMeshProUGUI>().text = "Score: 100";

// ✅ UI Toolkit
rootVisualElement.Q<Label>("score-label").text = "Score: 100";
```

---

**Sources:**
- https://docs.unity3d.com/6000.0/Documentation/Manual/deprecated-features.html
- https://docs.unity3d.com/Packages/com.unity.inputsystem@1.11/manual/Migration.html

---

# 6.3 → 6.6 additions

**Last verified:** 2026-12-02, from https://docs.unity.com/en-us/engine/6000.5/manual/upgrade-guides/upgrade-guide-unity65 and https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66. **6.4: NOT SOURCEABLE** (its pages were unreachable on 2026-12-02). The full context is in `breaking-changes.md`.

| Deprecated | Replacement | Since | Notes |
|------------|-------------|-------|-------|
| `go.GetInstanceID()` and the `InstanceID` type | `go.GetEntityId()` / `EntityId` | 6.5 | `EntityId` is 8 bytes |
| `go.rigidbody`, `.camera`, `.renderer`, `.collider` and similar | `go.GetComponent<T>()` | 6.5 | removed, not just obsolete |
| `go.AddComponent("Name")` | `go.AddComponent<T>()` | 6.5 | |
| `GameObject.SampleAnimation(clip, t)` | `AnimationClip.SampleAnimation(go, t)` | 6.5 | |
| `ModelImporter.optimizeMesh` | `optimizeMeshPolygons` / `optimizeMeshVertices` | 6.5 | compile error |
| `ModelImporter.normalImportMode` | `importNormals` | 6.5 | compile error |
| `Entities.ForEach`, `Job.WithCode`, `IAspect` | `IJobEntity` + `SystemAPI.Query`, `IJob`, `Component`/`EntityQuery` | 6.5 | Entities only |
| `LowLevelPhysics2D` namespace | `Unity.U2D.Physics` (`PhysicsCore2D`) | 6.5 | 2D physics only |
| Dynamic batching | method choice per the Unity page "Choose a method for optimizing calls" | 6.5 deprecated, 6.6 obsolete | |
| `DebugState`, `DebugStateAttribute`, legacy `DebugUIDrawer` | `ISerializedDebugDisplaySettings`, `DebugUI.Widget.Create` | 6.6 | compile error |
| `DefaultEventSystem.LegacyInputProcessor`, `UIToolkitInputConfiguration.SetRuntimeInputBackend` | remove the calls | 6.6 | compile error |
| UXML Factory / Traits | `UxmlElement` + `UxmlAttribute` | 6.6 | |
| `UNITY_64` | `IntPtr.Size` | 6.6 warning (`UAC0008`), removed 6.8 | |
| `DEVELOPMENT_BUILD` | `UNITY_ENABLE_CHECKS`, `UNITY_INCLUDE_INSTRUMENTATION`, `Debug.isDebugBuild` | 6.6 warning (`UAC0009`), removed 6.8 | |
| `BuildOptions.ForceEnableAssertions` | `PlayerSettings.SetManagedCodeVariant(target, ManagedCodeVariant.Checked)` | 6.6 | |
| Progressive CPU Lightmapper | Unity Compute Light Baker or Progressive GPU Lightmapper | 6.6 | still bakes |
| Built-In Render Pipeline | URP or HDRP | 6.5 deprecated | supported through 6.7 LTS |
