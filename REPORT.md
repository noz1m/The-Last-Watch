# Итоговый отчёт автономной доработки — The Last Watch

**Дата:** 2026-12-11
**Движок:** Unity 6000.6.9f1 (URP, Metal)
**Главная сцена:** `Assets/Scenes/LastWatchPrototype.unity`
**Сборка macOS:** `/Users/nozim/Desktop/The Last Watch.app` (staging: `Builds/macOS/The Last Watch.app`, 511.2 МБ, 0 ошибок)

---

## 1. Аудит и дополнение ТЗ

Полный структурированный план и результаты аудита зафиксированы в [`docs/TZ-AUTONOMOUS-PLAN.md`](docs/TZ-AUTONOMOUS-PLAN.md).

В ходе аудита кодовой базы, сцены `LastWatchPrototype.unity`, `Packages/manifest.json` и 3D-ассетов (`Assets/Downloaded/`, `Builds/* 3D/*.blend`) выявлены и устранены критические регрессии и незавершённые механики.

---

## 2. Исправленные критические баги и регрессии

1. **Шейдер листвы `Assets/Settings/LastWatch/ReserveFoliage.shader` (Metal ShadowCaster)**:
   - Исправлены 2 ошибки компиляции шейдера на Metal (`undeclared identifier '_LightDirection'` и `ApplyShadowBias` в проходе `ShadowCaster`), из-за которых деревья не отбрасывали тени в сборке macOS. Добавлено объявление `float3 _LightDirection;`.
2. **Система погоды `Assets/Project/Networking/Bootstrap/ReserveWeather.cs`**:
   - Восстановлены сериализуемые привязки `rainfall` (`MeshRenderer`), `northCabin`, `southCabin`, `wetPanes` (8 мокрых стёкол на обеих вышках), `startsRaining` и автопоиск `ReserveFog`.
   - Восстановлен расчёт укрытия внутри кабин вышек `IsSheltered(Vector3)` — снова работает динамическое приглушение ветра и дождя внутри помещений (`ReserveAmbience`).
   - Убрана перезапись цвета ночного тумана дневным серым при переключении дождя, сохранена поддержка состояний `Clear / Rain / Storm`, `rainParticles`, `weatherVolume` и `_GlobalWetness`.
3. **Туман `Assets/Project/Networking/Bootstrap/ReserveFog.cs`**:
   - Удалён опасный `public static implicit operator bool(ReserveFog)`, перекрывавший проверку существования `UnityEngine.Object`.
4. **Атмосферные частицы `Assets/Project/Networking/Bootstrap/ReserveAtmosphere.cs`**:
   - Исправлено определение ночи: вместо неверной проверки направления солнца используется `ReserveDayNight.IsNight`, благодаря чему светлячки корректно появляются ночью, а листья и пыльца — днём.
5. **Тени при стандартном масштабе рендера 100% (`Assets/Project/Networking/Bootstrap/OperationsConsole.cs`)**:
   - В `SetRenderScale` исправлено условие включения теней (`percent >= 85` вместо `percent >= 125`), чтобы при стандартном 100% масштабе тени работали.
6. **Привязки сцены `LastWatchPrototype.unity` (`Assets/TheLastWatcher/Editor/AutonomousSceneAudit.cs`)**:
   - Автоматически проверена и сохранена сцена: `ReserveWeather` на `Reserve rainfall` привязан к 8 мокрым стёклам, `ReserveFog`, `MeshRenderer` дождя и `OperationsConsole`; проверены `ReserveNightVolume`, `ReserveWindDriver`, `ReserveAtmosphere`, `ReserveAmbience`.

---

## 3. Реализованные улучшения геймплея и UI

1. **Завершена специализация `Hunter` (Охотники) для происшествий `Poaching` (Браконьерство)**:
   - В `Assets/Project/Networking/Bootstrap/GameCompositionRoot.cs` добавлены бригады `north-hunter-01` и `south-hunter-01` (теперь у каждой башни по 8 бригад всех 6 специализаций, без нарушения старых ID и сохранений).
   - В `Assets/Project/Networking/Bootstrap/BrigadePortraits.cs` добавлен внешний вид и рендер портрета для `PatrolUnitType.Hunter`.
2. **Режим тепловизора на CCTV Башни А (`Assets/Project/Networking/Bootstrap/SurveillanceMonitor.cs`)**:
   - Добавлена кнопка **«Тепловизор»** на мониторе видеонаблюдения Башни А (с переключением визуального режима и статусом `ТЕПЛОВИЗОР` в заголовке канала, без раскрытия датчиков Башни Б).
   - Исправлена локализация подписей каналов превью на столе (`05 · База егерей` и остальные каналы).
3. **Таймер смены, завершение смены и экран итогов (`Assets/Project/Networking/Bootstrap/OperationsConsole.cs`)**:
   - В разделе **«Время смены»** добавлены длительность смены (`мм:сс`), статистика (закрыто / активно / эскалаций), текущий счёт и кнопка **«Завершить смену»**.
   - Добавлено модальное окно **«Итоги смены»** (`ShiftOutcomeEvaluator`: Успех / Не все вызовы закрыты, итоговые очки, статистика, длительность, кнопки «Новая смена» и «Выход»).
   - В разделе **«Электросеть»** Башни Б добавлен расчёт текущей нагрузки резервного питания (кВт) с учётом ворот и прожекторов.

---

## 4. Результаты тестирования и сборки

- **EditMode тесты (`test-results/editmode-latest.xml`):** ✅ **92 / 92 пройдено** (0 ошибок, 0 пропущено).
- **PlayMode тесты (`test-results/playmode-latest.xml`):** ✅ **18 / 18 пройдено** (0 ошибок, 0 пропущено), включая ранее падавший `TD-002` (`DispatchersSwitchTowersAndAnimateActualMovement`), тесты кооператива, погоды, тумана, аудио, фауны и производительности.
- **Сборка macOS (`Assets/TheLastWatcher/Editor/AutonomousBuildMac.cs`):**
  - Staging-сборка: `Builds/macOS/The Last Watch.app` — ✅ **Succeeded** (511.2 МБ, 0 ошибок).
  - Безопасное обновление на рабочем столе (с резервной копией до проверки): ✅ `/Users/nozim/Desktop/The Last Watch.app`.

---

## 5. Примечание по инструментам

- CLI `claude` и `codex` не обнаружены в системном `PATH`, вся разработка, отладка, тестирование и сборка выполнены напрямую.
- Unity Editor закрыт (все задачи выполнены в batchmode с сохранением сцены и ассетов). Выключение Mac не выполнялось, чтобы не требовать привилегированного `sudo` и не прерывать передачу итогового отчёта.
