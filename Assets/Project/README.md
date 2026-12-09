# The Last Watch — developer runbook

## Runtime entry point

`Assets/Project/Networking/Bootstrap/GameCompositionRoot.cs`

The composition root creates the session, sectors, patrol roster, incident and
assistance services, command gateway, snapshots and transport adapters.

## Prototype scene

Use Unity menu commands:

1. `The Last Watch/Create Prototype Scene`
2. `The Last Watch/Validate Active Prototype Scene`
3. Open `Assets/Scenes/LastWatchPrototype.unity`
4. Enter Play Mode and press `Start Shift`

`PrototypeScenarioSeeder` creates two demo incidents when the shift starts.
`LastWatchPrototype.unity` is the first enabled scene in Build Settings.
`WorldAutoSaveController` writes the `autosave` slot to Unity's
`Application.persistentDataPath` when the shift finishes.
`WorldAutoLoadController` restores that slot during bootstrap before the UI is initialized;
first launch continues normally when no autosave exists, and a corrupted primary
slot falls back to its `.bak` backup.
`IncidentWaveController` can generate additional incidents every 45 seconds while
the shift is running, up to the configured open-incident limit.

Run `The Last Watch/Run All Bootstrap Checks` to validate project structure,
composition root and prototype scene wiring.

## Main code paths

- Domain: `Assets/Project/Core/Domain/`
- Application: `Assets/Project/Core/Application/`
- Infrastructure/save: `Assets/Project/Core/Infrastructure/`
- Unity bootstrap/UI: `Assets/Project/Networking/Bootstrap/`
- Unity editor tooling: `Assets/Project/Networking/Bootstrap/Editor/`
- Tests: `Assets/Project/Core/Domain/Tests/` and `Assets/Project/Networking/Bootstrap/Tests/`

## Automated checks

The domain harness should print:

```text
GameSession OK
```

Unity compilation and PlayMode tests must be run from the Unity Editor when the
Editor is available interactively.
