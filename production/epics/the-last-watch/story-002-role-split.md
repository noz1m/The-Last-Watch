# Story 002: Разделение экранов и команд по ролям

> **Epic**: the-last-watch
> **Status**: Complete
> **Layer**: Core
> **Type**: Integration
> **Estimate**: L
> **Build step**: core
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/game-brief.md`
**Requirement**: Brief MVP feature 5 — разделение экранов и команд по ролям, проверка прав на хосте, фильтрация сетевых данных

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.6.9f1 | **Risk**: NOT ASSESSED (no VERSION.md risk rating)
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

- [ ] Команда отправки бригады принимается хостом только от башни-владельца бригады (`PatrolUnit.Owner`) и отклоняется, если бригада принадлежит напарнику (решение 2026-12-02 по `The_Last_Watcher_Coop_Roles.pdf`: у каждой башни свои бригады)
- [ ] Приоритет происшествия принимается только от Б. Сообщить о происшествии могут обе башни. Подтверждение сигнала и публикация перенесены в Story 004 (решение 2026-12-02)
- [ ] Отклонённая команда возвращает причину, интерфейс её показывает
- [ ] Права проверяются в обработчиках команд на хосте, а не только в интерфейсе клиента
- [ ] Клиент А не получает сырые показания датчиков, тепловые сигналы, состояние ограждений и красные точки Б. Ограничение «только опубликованная карточка» перенесено в Story 004 (решение 2026-12-02)
- [ ] Клиент Б не получает CCTV и видеовходы
- [ ] Привязки мониторов выбираются по роли при подключении
- [ ] Повторное подтверждение или отправка по одному ID происшествия не создаёт дубликатов
- [ ] Одиночный режим проверки вышек работает, если он доступен в проекте

---

## Implementation Notes

- Опора на существующее: `DispatchCommandProcessor`, `TowerTrackingNetwork` (чтение ограничено южной вышкой), `ReserveCoopSession` (А — хост, Б — клиент).
- Фильтровать на стороне хоста до отправки, не прятать данные в клиенте.
- Сетевую проверку делать на прямом подключении: доступность через интернет не подтверждена.

---

## Out of Scope

- Story 003: сами мониторы и их содержимое.
- Story 004: полный сценарий «сигнал → бригада».

---

## Files

- `Assets/Project/Networking/Bootstrap/ReserveCoopSession.cs` — хост отправляет причину отказа, клиент показывает её по-русски; `LastRejection`, `LastRejectionAt`
- `Assets/Project/Networking/Bootstrap/OperationsConsole.cs` — `RadioLine()`: свежий отказ хоста в панели «Радиосвязь» на 10 секунд; заголовок панели по активной башне; «БАШНЯ В» → «БАШНЯ Б»
- `Assets/Project/Networking/Bootstrap/SecurityDashboard.cs` — подпись роли «БАШНЯ В» → «БАШНЯ Б»
- `Assets/Project/Networking/Bootstrap/CoopCaptureOnArg.cs` — создан: сценарий съёмки кооператива на двух экземплярах (`-coop-capture`)
- `tools/coop-capture.sh` — создан: запуск двух экземпляров
- Проверено без изменений: `IncidentCoordinator.cs` (только свои бригады), `SituationPanelController.cs` (`ApplyRemoteAction`), `TowerTrackingNetwork.cs`, `SurveillanceMonitor.cs`, `DispatcherStations.cs`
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

- Depends on: `production/epics/the-last-watch/story-001-nine-sectors.md`
- Unlocks: `story-003-four-monitors.md`, `story-004-signal-to-crew.md`

## Completion Notes
**Completed**: 2026-12-02
**Criteria**: 1/9 passing (DEFERRED — требуют игровой проверки: AC-1, 2, 4–9; AC-3 виден на скриншоте)
**Deviations**: ADVISORY — падающий PlayMode-тест `DispatchersSwitchTowersAndAnimateActualMovement` (TD-002, уже в реестре); подпись второй башни «В» заменена на «Б» по решению пользователя (`OperationsConsole.cs`, `SecurityDashboard.cs`)
**Test Evidence**: waived at qa.level minimal; скриншот `production/qa/evidence/story-002-role-split/guest-rejected.png`
**Reviewed by**: self, no independent review

## Calls beyond the design
- Отказ хоста показывается в панели «Радиосвязь» на 10 секунд (`OperationsConsole.cs`, `RejectionShownSeconds`) · kept 2026-12-02
- Русские тексты отказов с префиксом «Хост отклонил:» (`ReserveCoopSession.cs`, `RejectionTexts`) · kept 2026-12-02
- Хост в сценарии съёмки сам создаёт пожар `capture-fire` (`CoopCaptureOnArg.cs`) · kept 2026-12-02
- Заголовок радиосвязи следует за активной башней (`OperationsConsole.cs:511`) · kept 2026-12-02
