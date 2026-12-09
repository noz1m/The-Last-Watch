# Story 001: Девять секторов со стабильными ID

> **Epic**: the-last-watch
> **Status**: Complete
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Build step**: core
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/game-brief.md`
**Requirement**: Brief MVP feature 4 — девять секторов со стабильными ID, совместимость со старыми сохранениями на три сектора

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.6.9f1 | **Risk**: NOT ASSESSED (no VERSION.md risk rating)
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

- [ ] Реестр содержит ровно девять секторов с уникальными стабильными ID и подписями
- [ ] `GameCompositionRoot` создаёт девять секторов вместо трёх (северный, южный, общий)
- [ ] Карта показывает девять подписанных секторов, дороги и отметки происшествий
- [ ] Сценарии происшествий и GPS ссылаются на секторы по новым ID
- [ ] Каждому сектору соответствует CCTV-канал, плюс один обзорный (всего десять)
- [ ] Старое сохранение с тремя ID загружается через явное сопоставление старых ID с новыми
- [ ] При загрузке старого сохранения недостающие сектора заполняются значениями по умолчанию
- [ ] Новое сохранение записывает девять ID и загружается обратно без потерь

---

## Implementation Notes

- Расширить `SectorRegistry` и его создание в `GameCompositionRoot`.
- Сопоставление старых ID с новыми — явная таблица в `WorldSnapshotMigrator`, не вывод по имени.
- Сначала шаг 1 Build order: пройти штатный запуск смены и зафиксировать текущие привязки, чтобы не сломать их.

---

## Out of Scope

- Story 002: роли и права команд.
- Story 003: экраны мониторов и переключение CCTV.

---

## Files

- `Assets/Project/Core/Domain/ReserveSectors.cs` — создан
- `Assets/Project/Core/Domain/SectorRegistry.cs`
- `Assets/Project/Core/Domain/WorldSnapshot.cs`
- `Assets/Project/Core/Infrastructure/WorldSnapshotMigrator.cs`
- `Assets/Project/Networking/Bootstrap/GameCompositionRoot.cs`
- `Assets/Project/Networking/Bootstrap/IncidentWaveController.cs`
- `Assets/Project/Networking/Bootstrap/PrototypeScenarioSeeder.cs`
- `Assets/Project/Networking/Bootstrap/SituationPanelController.cs`
- `Assets/Project/Networking/Bootstrap/SecurityDashboard.cs`
- `Assets/Project/Networking/Bootstrap/Editor/InstallSectorBeacons.cs` — создан (маяки для 6 новых секторов)
- `Assets/Project/Networking/Bootstrap/Editor/PrototypePresentation.cs` — `WriteSignal` стал internal
- `Assets/Scenes/LastWatchPrototype.unity` — добавлены 6 наборов маяков
- Тесты: waived at qa.level minimal

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Test: waived at qa.level minimal

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: `production/epics/the-last-watch/story-002-role-split.md`, `story-003-four-monitors.md`

---

## Completion Notes
**Completed**: 2026-12-02
**Criteria**: 4/8 passing (DEFERRED — требуют игровой проверки: AC-5 соответствие десяти CCTV-каналов секторам, AC-6 загрузка старого сохранения, AC-7 заполнение недостающих секторов, AC-8 запись и загрузка нового сохранения)
**Deviations**: ADVISORY — таблица «сектор → ориентир» продублирована в `InstallSectorBeacons.cs` (TD-001); падающий PlayMode-тест `DispatchersSwitchTowersAndAnimateActualMovement`, падает и на старой сцене (TD-002). OUT OF SCOPE — `PrototypePresentation.cs`, сцена `LastWatchPrototype.unity`, `InstallSectorBeacons.cs`.
**Test Evidence**: waived at qa.level minimal; скриншот карты `production/qa/evidence/story-001-nine-sectors/story-001-map.png`
**Reviewed by**: self, no independent review

## Calls beyond the design
- Волны происшествий идут по кругу по секторам, которые видит сообщающая вышка, сектор меняется каждые две волны (`IncidentWaveController.cs`) · kept 2026-12-02
- В подписях панели полные названия секторов вместо ID (`SituationPanelController.cs:710`) · kept 2026-12-02
- Маяки новых секторов на 6,6 м над ориентиром, те же янтарный, красный и синий цвета (`InstallSectorBeacons.cs`) · kept 2026-12-02
- Подписи секторов на карте ставятся в первое свободное место рядом с ориентиром, зона столкновения 0,045 × 0,06 (`SecurityDashboard.cs`, `LabelSpots`, `LabelSize`) · kept 2026-12-02
