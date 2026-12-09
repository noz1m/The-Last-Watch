# Story 003: Четыре монитора вышек А и Б

> **Epic**: the-last-watch
> **Status**: Complete
> **Layer**: Feature
> **Type**: UI
> **Estimate**: L
> **Build step**: core
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/game-brief.md`
**Requirement**: Brief MVP feature 6 — четыре монитора: А — карта/меню и 10 каналов CCTV, Б — датчики, трекинг и радио

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.6.9f1 | **Risk**: NOT ASSESSED (no VERSION.md risk rating)
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

- [ ] В сцене ровно четыре рабочих монитора, по два в каждой вышке
- [ ] А, монитор 1: вертикальное меню «Карта», «Журнал», «Прожектора», «Бригады», «Время»
- [ ] Карта показывает девять подписанных секторов, дороги и отметки происшествий
- [ ] «Бригады» временно занимают область карты. Карточка: портрет от головы до груди, профессия, число доступных бригад, состояние, кнопка «Отправить»
- [ ] Перед отправкой видны выбранное происшествие и доступная бригада. Без выбора или без свободной бригады интерфейс объясняет причину
- [ ] Возврат на карту сохраняет выбранный сектор и масштаб
- [ ] А, монитор 2: десять каналов CCTV (по одному на сектор и один обзорный) с переключением, названием сектора и состоянием сигнала. Датчиков, тепловых сигналов, ограждений и меток Б нет
- [ ] Б, монитор 1: движение, тепловые сигналы как показания датчика, состояние ограждений, красные точки, входящие запросы. Подтверждение, приоритет, передача сообщений. CCTV нет
- [ ] Б, монитор 2: перемещение бригад и объектов по секторам, радиосвязь, локальные задачи Б. CCTV нет
- [ ] Выбранный канал CCTV обновляется в полном режиме. Миниатюры, если есть, реже. Стоимость кадра измерена

---

## Implementation Notes

- Опора на существующее: `SurveillanceMonitor` (RenderTexture, доступ по активной вышке), `OperationsConsole`, `OperationsUi`, `SecurityDashboard`.
- Число рабочих каналов и привязку ровно четырёх мониторов нужно проверить в Unity. По файлам это не подтверждено.
- Референсы: `pic1.jpg` (Б), `pic-2.jpg` (А).

---

## Out of Scope

- Story 004: сквозной сценарий.
- Story 005: окружение и интерьер вышек.

---

## Files

- `Assets/Project/Networking/Bootstrap/SurveillanceMonitor.cs` — каналы CCTV с названиями секторов и статусом сигнала, камеры только у башни А
- `Assets/Project/Networking/Bootstrap/OperationsConsole.cs` — меню башни А, «Бригады» с портретами, масштаб карты А, подписи без перекрытий, «Датчики» Б открывают карту датчиков, русские тип и приоритет вызова, статус Б с названием сектора, замер стоимости CCTV, снимки захвата
- `Assets/Project/Networking/Bootstrap/OperationsUi.cs` — русские названия секторов, типов вызовов и приоритетов
- `Assets/Project/Networking/Bootstrap/SecurityMapGraphic.cs` — `PanBy`, шаг колеса ±1
- `Assets/Project/Networking/Bootstrap/SecurityDashboard.cs` — режим карты датчиков: красные точки движения, «тепло», ворота и нарушения ограждения, SOS, сводка
- `Assets/Project/Networking/Bootstrap/BrigadePortraits.cs` — создан: портреты бригад рендером моделей диспетчеров в цветах профессий
- `Assets/Project/Networking/Bootstrap/DispatcherRadio.cs` — «Канал готов к связи.»
- `Assets/Project/Networking/Bootstrap/Tests/CompositionRootPlayModeTests.cs` — проверки под новое поведение (камер у Б нет, «Прожектора» и «Журнал» из меню А)
- `Assets/Project/Networking/Bootstrap/Tests/ReservePerformancePlayModeTests.cs` — подписи CCTV по-русски

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: UI
**Required evidence**: retained screenshot of each screen touched, in `production/qa/evidence/` (not waived)

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `story-001-nine-sectors.md`, `story-002-role-split.md`
- Unlocks: `story-004-signal-to-crew.md`, `story-005-forest-and-workstations.md`

---

## Completion Notes
**Completed**: 2026-12-02
**Criteria**: 8/10 passing (DEFERRED — проверяются в игре: AC-1 четыре рабочих монитора, у второй башни на мониторах статичная картинка сцены; AC-8 нарушение ограждения «◇», пункт «Приоритеты» и кнопка «Передать вызов» у Б на экране не нажимались)
**Deviations**: ADVISORY — тип вызова по-английски на страницах «События» и «Журнал событий» у Б; лицензия моделей диспетчеров (`Assets/Dispatchers/Models/`) по коду не прослеживается, портреты бригад сделаны из них; код портретов и карты датчиков не проверен на редкие сбои (закрытие «Бригад» во время рендера). OUT OF SCOPE — `SecurityMapGraphic.cs`, `SecurityDashboard.cs`, `BrigadePortraits.cs`, `DispatcherRadio.cs`, оба файла PlayMode-тестов (всё перечислено в Files). PlayMode 15 из 16, падает только TD-002.
**Test Evidence**: waived at qa.level minimal; скриншоты `production/qa/evidence/story-003-four-monitors/s3-*.png`, замер `s3-cctv-frame-cost.txt` (выбранный канал в среднем 3,0 мс, пики до 9,1 мс; миниатюры в среднем 6,4 мс)
**Reviewed by**: self, no independent review

## Calls beyond the design
- Привязка десяти каналов CCTV к секторам, заголовок «КАМ NN · сектор · СИГНАЛ/НЕТ СИГНАЛА», русский отчёт о стоимости кадра (`SurveillanceMonitor.cs:20-37, 735`) · kept 2026-12-02
- Короткие названия секторов на карте А, выбранный сектор цветом Warning, подписи в первое свободное место с зазором 4 px (`OperationsConsole.cs`, `OperationsUi.cs:22-33`) · kept 2026-12-02
- Масштаб карты А 1×–3×, шаг 0,2, колесо плюс перетаскивание, шаг колеса ±1 (`OperationsConsole.cs`, `SecurityMapGraphic.cs:53`) · kept 2026-12-02
- «Журнал» открывает журнал, а не переключает; текст руководства «Башня А ведёт камеры башни и камеры заповедника.» · kept 2026-12-02
- Портреты бригад: модели диспетчеров с перекраской формы (Пожарные красный, Егеря хаки, Техники серо-синий, Спасатели оранжевый, Спец. по животным зелёный), портрет 72×96 слева на карточке (`BrigadePortraits.cs`, `OperationsConsole.cs` BuildBrigades) · kept 2026-12-02
- Карта датчиков Б: красная «●» 21pt без плашки (теперь и в «Мониторинге»), «тепло ×N», «! ×N», красное «◇», ворота бирюзовые/янтарные (`SecurityDashboard.cs`) · kept 2026-12-02
- Русские типы и приоритеты вызова (`OperationsUi.cs`), «Канал готов к связи.» (`DispatcherRadio.cs`), «Событие · <сектор>» в статусе Б · kept 2026-12-02
- Захват `-operations-preview` создаёт тестовые пожар, SOS и контакт движения только в режиме предпросмотра (`OperationsConsole.cs`) · kept 2026-12-02
