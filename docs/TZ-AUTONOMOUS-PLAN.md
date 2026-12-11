# Техническое задание и автономный план доработки — The Last Watch

Дата аудита: 2026-12-11
Основная сцена: `Assets/Scenes/LastWatchPrototype.unity`
Движок: Unity 6000.6.9f1 (URP)

---

## 1. Результаты аудита текущего состояния

### Что уже работает в проекте
- **Доменная и прикладная архитектура (`Assets/Project/Core/`)**: `GameSession`, `SectorRegistry` (9 стабильных секторов `ReserveSectors`), `IncidentCoordinator`, `PatrolRoster`, `AssistanceCoordinator`, `ShiftOutcomeEvaluator`, бинарная сериализация и миграция старых сохранений (3 → 9 секторов).
- **Кооператив (`ReserveCoopSession`)**: прямое TCP-подключение (версия протокола 6), Башня А — хост, Башня Б — клиент, синхронизация состояния смены, инцидентов, ворот, прожекторов, радио и поз.
- **Четыре монитора и роли**:
  - Башня А (Наблюдатель): монитор операций (карта с 9 секторами, журнал, прожекторы, карточки бригад с RenderTexture-портретами, время, громкоговоритель) + монитор 10 каналов CCTV и панорамы башни.
  - Башня Б (Координатор): монитор датчиков (`SecurityDashboard`, 9 страниц мониторинга, без CCTV), ворота, приоритеты и публикация сигналов + монитор трекинга бригад и радио.
- **Окружение и графика (P0–P9)**: URP Deferred/Forward улучшения, Occlusion Culling, ночной Color Grading, LOD для пропов, густой лес (P8), атмосферные частицы (P9), фауна (`ReserveWildlife`), 3D-модели в `Builds/* 3D/*.blend` и CC0-ассеты в `Assets/Downloaded/`.

### Критические баги и регрессии, выявленные при аудите
1. **Регрессия `ReserveWeather.cs` (высокий приоритет)**:
   - При перезаписи скрипта на этапе P3 были удалены сериализуемые ссылки `rainfall`, `northCabin`, `southCabin`, `wetPanes`, `startsRaining` и автопоиск `Fog = GetComponent<ReserveFog>()`.
   - Метод `IsSheltered(Vector3)` был заменён заглушкой `=> false`, что сломало приглушение звука дождя и ветра внутри кабин вышек (`ReserveAmbience`).
   - Переключение дождя не включает/выключает `rainfall` (`MeshRenderer`) и мокрые стёкла (`wetPanes`), а также сбивает цвет ночного тумана на дневной серый.
   - Ломает PlayMode-тесты `ReserveBlendsAmbientLayersAndTogglesFogWithM` и `OpposingTowerWindowsAndIndependentWeatherAndDayNight`.
2. **Опасный `implicit operator bool` в `ReserveFog.cs` (высокий приоритет)**:
   - Перекрывает стандартную проверку существования `UnityEngine.Object`, возвращая `IsFogRequested`. Ломает индикацию затухающего тумана и любые null-проверки.
3. **Незавершённая интеграция специализации `Hunter` / `Poaching` (критический геймплейный баг)**:
   - `IncidentWaveController` генерирует происшествия `IncidentType.Poaching`, для которых `PatrolSpecialization.RequiredFor` требует `PatrolUnitType.Hunter`.
   - В `GameCompositionRoot.AddTowerUnits()` не создаётся ни одной бригады `Hunter`, а в `BrigadePortraits.Looks` отсутствует внешний вид для `Hunter`.
   - Итог: происшествия «Браконьерство» невозможно закрыть, а карточка «Охотники» в UI всегда показывает «Доступно 0 из 0» и пустой прямоугольник вместо портрета.
4. **Неработающее определение ночи в `ReserveAtmosphere.cs`**:
   - Проверка `RenderSettings.sun.transform.forward.y > 0.08f` всегда ложна, так как `ReserveDayNight` направляет ночной свет вниз (`Euler(25, -142, 0)`). Светлячки ночью не появляются, а листья и пыльца продолжают лететь ночью.
5. **Отключённые тени при стандартном масштабе рендера 100% (`OperationsConsole.cs`)**:
   - `SetRenderScale` выставляет `cameraData.renderShadows = percent >= 125`, из-за чего при стандартном 100% рендере тени полностью отключены.
6. **Технический долг `TD-002`**:
   - Проверить и исправить PlayMode-тест `DispatchersSwitchTowersAndAnimateActualMovement` (и прогнать весь набор EditMode + PlayMode тестов).

---

## 2. Дополнение ТЗ и план реализации

### Блок A: Исправление критических багов и стабилизация
1. **Восстановить и улучшить `ReserveWeather.cs`**:
   - Вернуть полную совместимость с `rainfall`, `northCabin`, `southCabin`, `wetPanes`, `startsRaining`, `Fog = GetComponent<ReserveFog>()` и `IsSheltered()`.
   - Сохранить новые возможности P3 (состояния `Clear`/`Rain`/`Storm`, `rainParticles`, `weatherVolume`, `_GlobalWetness`, молнии) с корректным учётом `ReserveDayNight.IsNight` для цвета и плотности тумана.
2. **Очистить `ReserveFog.cs`**:
   - Удалить ошибочный `implicit operator bool(ReserveFog)`.
3. **Завершить специализацию `Hunter` и состав бригад**:
   - Добавить `north-hunter-01` и `south-hunter-01` в `GameCompositionRoot.AddTowerUnits()` (Башня А — 8 бригад всех 6 профилей, Башня Б — 8 бригад всех 6 профилей, с полным сохранением существующих ID).
   - Добавить внешний вид и рендер портрета для `PatrolUnitType.Hunter` в `BrigadePortraits.cs`.
4. **Исправить `ReserveAtmosphere.cs`**:
   - Определять ночной режим через `ReserveDayNight.IsNight` с безопасным кэшированием ссылки.
5. **Исправить тени при 100% масштабе рендера в `OperationsConsole.cs`**:
   - Включать `renderShadows` при `percent >= 85` (отключать только на 70% для слабых GPU).

### Блок B: Доработка игровых механик из ТЗ и `game-brief.md`
6. **Тепловизор на CCTV Башни А (`SurveillanceMonitor.cs`)**:
   - Добавить переключение режима «Тепловизор» на мониторе CCTV (только для Башни А), визуально усиливающее ночной контраст камер без утечки датчиков Башни Б.
7. **Завершение смены, таймер и экран итогов (`OperationsConsole.cs`)**:
   - Добавить отображение времени смены, счётчиков (решено / активно / просрочено / очки), кнопку «Завершить смену» в разделе «Время смены» и экране паузы, а также модальное окно итогов смены (`ShiftOutcomeEvaluator`: Успех/Провал, очки, статистика, кнопка «Новая смена»).
8. **Информативная панель электросети у Башни Б (`OperationsConsole.cs`)**:
   - Расширить раздел «Электросеть» отображением нагрузки генератора (ворота, датчики, прожекторы башни Б, статус резервного питания) без нарушения сетевых прав и тестов.

### Блок C: Проверка сцены, тесты и сборка macOS
9. **Прогон EditMode и PlayMode тестов в Unity**:
   - Добиться 100% зелёных тестов (EditMode + PlayMode), при необходимости починить `TD-002` и проверить привязки в `LastWatchPrototype.unity`.
10. **Безопасная сборка macOS и обновление `~/Desktop/The Last Watch.app`**:
    - Собрать приложение в `Builds/macOS/The Last Watch.app`, проверить отсутствие ошибок сборки и целостность `.app`, затем атомарно заменить копию на рабочем столе (сохранив резервную копию на время проверки).
11. **Финализация**:
    - Обновить `production/session-state/active.md` и записать итоговый отчёт `REPORT.md` в корне проекта.
