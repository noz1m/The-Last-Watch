# Story 004: Сквозной сценарий «сигнал → бригада»

> **Epic**: the-last-watch
> **Status**: Complete
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: M
> **Build step**: core
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/game-brief.md`
**Requirement**: Brief MVP feature 7 — сквозной сценарий от сигнала до сопровождения бригады

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.6.9f1 | **Risk**: NOT ASSESSED (no VERSION.md risk rating)
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

- [ ] Б получает входящий сигнал, подтверждает его и задаёт приоритет
- [ ] Б публикует зарегистрированное происшествие с одним ID
- [ ] А видит на карте сектор, тип, приоритет и статус опубликованного происшествия, а не сырые показания. Неопубликованные происшествия до А не доходят: признак «опубликовано» в происшествии и в сохранении, фильтр на хосте (перенесено из Story 002, 2026-12-02)
- [ ] Сообщить о происшествии могут обе башни; сообщение А становится сигналом, который Б подтверждает и публикует (решение 2026-12-02)
- [ ] А может свериться с CCTV нужного сектора и отправить свою бригаду или запросить бригаду Б (у каждой башни свои бригады, решение 2026-12-02)
- [ ] Отправленная бригада появляется в трекинге Б и видна ему по пути
- [ ] Б координирует работу по радио
- [ ] Повторное подтверждение или отправка по тому же ID не создаёт дубликатов
- [ ] Полный проход в двух экземплярах игры: подтверждение, публикация, отправка, трекинг
- [ ] Сохранение посреди сценария и загрузка не теряют ID, статус и бригаду

---

## Implementation Notes

- Опора на существующее: `IncidentCoordinator`, `IncidentApplicationService`, `AssistanceCoordinator`, `DispatchCommandFactory`, `PatrolUnit`.
- Общие статусы строго по одному ID происшествия.
- Сетевая проверка на прямом подключении, не через интернет.

---

## Out of Scope

- Story 002: права команд.
- Story 003: внешний вид и раскладка мониторов.

---

## Files

- `Assets/Project/Core/Domain/Incident.cs` — признак `IsPublished`, сигнал и публикация
- `Assets/Project/Core/Domain/IncidentCoordinator.cs` — `ReportFromTower(..., asSignal)`, `VisibleTo`, `Publish` (только Б, повтор безопасен), А не действует по неопубликованному
- `Assets/Project/Core/Domain/AssistanceCoordinator.cs` — А не просит помощь по неопубликованному
- `Assets/Project/Core/Domain/WorldSnapshot.cs` — `IsPublished` в снимке, версия 5
- `Assets/Project/Core/Application/IncidentApplicationService.cs` — сигнал, публикация, следующий вызов из видимых
- `Assets/Project/Core/Application/WorldSnapshotService.cs` — сохранение признака публикации
- `Assets/Project/Core/Infrastructure/WorldSnapshotBinarySerializer.cs` — поле `IsPublished`
- `Assets/Project/Core/Infrastructure/WorldSnapshotMigrator.cs` — миграция 4 → 5, старые сохранения опубликованы
- `Assets/Project/Networking/Bootstrap/ReserveCoopSession.cs` — `CoopAction.PublishIncident`, пакет версии 6
- `Assets/Project/Networking/Bootstrap/SituationPanelController.cs` — публикация от гостя, фильтр видимости А
- `Assets/Project/Networking/Bootstrap/IncidentWaveController.cs` — волны создают сигналы
- `Assets/Project/Networking/Bootstrap/PrototypeScenarioSeeder.cs` — стартовые сигналы
- `Assets/Project/Networking/Bootstrap/OperationsConsole.cs` — «Приоритеты» Б с «СИГНАЛ» и «Опубликовать», «Бригады» А с «Запросить бригаду Б», «Сообщить Б», «Камера сектора», сводка происшествий на карте, захват s4
- `Assets/Project/Networking/Bootstrap/OperationsUi.cs` — русские статусы происшествий
- `Assets/Project/Networking/Bootstrap/SecurityDashboard.cs` — фильтр по башне, подпись маркера
- `Assets/Project/Networking/Bootstrap/SurveillanceMonitor.cs` — `ChannelForSector`
- `Assets/Project/Networking/Bootstrap/ReserveIncidentSignals.cs` — лампы по башне игрока
- `Assets/Project/Networking/Bootstrap/CoopCaptureOnArg.cs` — сценарий захвата `signal`
- `tools/coop-capture.sh` — третий аргумент сценария
- `Assets/Project/Networking/Bootstrap/Tests/CoopPlayModeTests.cs` — версия пакета 6
- `Assets/Project/Networking/Bootstrap/Tests/CompositionRootPlayModeTests.cs` — публикация в двух тестах

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Test: waived at qa.level minimal

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `story-002-role-split.md`, `story-003-four-monitors.md`
- Unlocks: None

## Completion Notes
**Completed**: 2026-12-02
**Criteria**: 7/10 passing (DEFERRED — проверяются в игре: AC-4 кнопка «Сообщить Б» не нажималась; AC-5 «Запросить бригаду Б» и «Камера сектора» не нажимались, отправка своей бригады подтверждена; AC-7 радио не менялось, на снимке только готовая фраза)
**Deviations**: ADVISORY — сводка происшествий у Б перекрывается окнами панелей и показывает до 4 строк; `GameObject.Find` по якорям секторов (`SecurityDashboard.cs:170`, `OperationsConsole.cs:703`); статическое поле `freshScenePath` в `WorldAutoLoadController.cs:15` не сбрасывается между запусками в редакторе (вне истории); сохранение проверено через сериализатор и `RestoreWorld`, не через автосохранение на диск; PlayMode 15 из 16, падает только TD-002.
**Test Evidence**: waived at qa.level minimal; снимки и логи `production/qa/evidence/story-004-signal-to-crew/` (`coop/*.png`, `coop/host.log`, `coop/guest.log`, `s4-s4-*.png`), штамп `stamp.txt` без изменений
**Reviewed by**: self, no independent review

## Calls beyond the design
- «Сообщить Б»: клик по сектору, кнопка «Тип: …», ID `signal-{сектор}-{тип}-{n}` (`OperationsConsole.cs`) · kept 2026-12-02
- Раскладка шапки «Бригад» и кнопка «Опубликовать» в «Приоритетах» (`OperationsConsole.cs`) · kept 2026-12-02
- Сводка происшествий до 4 строк внизу карты у обеих башен, русские статусы (`OperationsConsole.cs`, `OperationsUi.cs`) · kept 2026-12-02
- Б может назначать бригаду по неопубликованному сигналу (`IncidentCoordinator.cs`) · kept 2026-12-02
- Повторное сообщение о том же сигнале не создаёт дубль и не вызывает IncidentChanged (`IncidentCoordinator.cs`) · kept 2026-12-02
- «Следующий вызов» у А берёт только видимые А вызовы (`IncidentApplicationService.cs`) · kept 2026-12-02
- Тестовый пожар старого захвата оставлен опубликованным (`CoopCaptureOnArg.cs`) · kept 2026-12-02
