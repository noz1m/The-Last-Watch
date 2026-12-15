# Active Session State — The Last Watch

<!-- STATUS -->
Epic: UI/UX redesign (roadmap: задачи 0–11, утверждён 2026-12-15)
Feature: Вне дорожной карты — аварийное питание башен (рубильник, Z)
Task: Complete — ждёт отзыва пользователя; затем задача 8 дорожной карты UI
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-15
**Branch:** main (не закоммичено: WIP прошлой попытки + задача 1)
**Done:** TypeScale/Spacing в OperationsUi.cs, Label snap, настоящие начертания вместо faux bold, шрифтовой sweep сцены в LocalizationManager.BindScene, «Назад» = secondary, капс кнопок/заголовков → обычный регистр (ru/en, 32 ключа), тесты DesignSystemTests.
**Task 2 done:** лобби = карточки поста + «Начать смену» (Enter) + тихий список; док с часами удалён; fade-in мира; LobbyPlayTests.
**Task 3 done:** модальное окно 660×460, вкладки Игра/Графика/Звук/Управление, пресеты качества, полный экран/окно, общая громкость (ReserveMasterVolume), сетка клавиш, журнал в том же окне, Esc закрывает попап; SettingsPlayTests.
**Task 4 done:** OperationsConsole.WalkingHud.cs (partial): подсказка «клавиша + действие» (стол: «Сесть за пульт», за столом на общем виде: «Встать», на мониторе скрыта; бинокль: «Опустить бинокль»), панель V/U удалена, подсказки клавиш (WASD/U/V/Esc) 6 с при начале ходьбы (≤3 раз за запуск), уведомления рации (DispatcherRadio.MessageSerial/LatestFrom/LatestBody) 6 с, приёмник T повторяет последнее; WalkingHudPlayTests.
**Task 5 done:** сел → сразу домашний экран монитора 1 (EnterDesk), Q = другой монитор, E = встать всегда, Esc = назад, на домашнем экране = меню; панель «Управление сеансом» → ряд клавиш (OperationsUi.KeyHints/DeskKeys); День/Дождь убраны из UI; «Сменить пост» в паузе; «Пульт Esc» → «Назад Esc»; ShowMonitorChooser только для бенчмарка/захвата; уведомление рации за пультом справа внизу. Fix: ObservationPanelController ищет root в своей сцене (регресс-тест SceneBindingPlayTests, красный до фикса). Тесты: TerminalShellPlayTests; помощник ClickDeskDisplay → FocusDeskMonitor.
**Task 6 done:** OperationsConsole.Brigades.cs (partial): под картой список вызовов-строк (точка цвета приоритета, сектор, тип · приоритет · возраст, статус; клик → «Бригады» с этим вызовом), метки секторов — тёмные чипы с точкой приоритета и обводкой выбранного; «Бригады» = полоса выбранного вызова (+ «Камера сектора»; в режиме сектора «Тип»/«Сообщить Б»), 6 карточек в ряд (портрет, точки экипажей, «свободно X из Y», причина: Готова/Другой профиль/Все на выезде/Выберите вызов, «Отправить» primary только у подходящей), панель «Отправка» с причиной + «Запросить бригаду Б»/«Запрошено у Б»; справа очередь-строки вместо текста; «К карте»/«Следующий вызов»/внутренние ID убраны. Ключи brigades.* (ru/en 1103). Тест BrigadesPlayTests.
**Task 7 done:** SurveillanceMonitor.Wall.cs (partial): при фокусе правого монитора — ровная сетка 4×3 (11 каналов 302×170 16:9 + ячейка «Видеорегистратор»), клик → канал 1120×630 ровно 16:9 без pillarbox, OSD КАМ/сектор/тревога, ● REC + дата/время, состояние сигнала; футер «‹ Пред.», «Все камеры», «След. ›»; Esc: канал/панорама → сетка → меню (TryStepBack). Сетка рендерит только миниатюры, канал только HD. Тест CctvWallPlayTests. Канал 11 (Лесное озеро · II) сверх ТЗ п.9 — спросить.
**Emergency power done:** TowerPowerState/BlackoutSchedule (логика), EmergencyPowerSettings + Resources/Gameplay/EmergencyPower.json (время отключения 180 с смены, кривые, тайминги рывка), PowerPanelModel (процедурный щиток с дверцей, автоматы, провода, рубильник-ножевик, вольтметр, лампы), EmergencyPowerPanel (по щитку в каждой башне, восточная стена у входа, 3 аварийных светильника), EmergencyPower (директор: расписание, TriggerBlackout/RestoreMainPower, F9 в редакторе/debug, радио-сообщение, ambient ×0.3), TowerPlayerController.PowerSwitch.cs (подход, камера, рука FP синхронно с рычагом), DispatcherSwitchPose (IK руки TP), подсказка Z в OperationsConsole, ключи power.* ru/en. Мониторы на ИБП (не гаснут). Тесты EmergencyPowerTests (9 EditMode) + EmergencyPowerPlayTests. Evidence: production/qa/evidence/emergency-power/ (01–19 + *-side). Не сделано: синхронизация щитка в коопе, Z не в сетке клавиш настроек.
**Known test pollution:** после падения старого PlayThroughAndRestore смена в тестах не стартует → LobbyPlayTests падает только в полном наборе (как и старый LocalizationPlayTests); по отдельности 3/3 зелёные.
**Next step:** Задача 8 — мониторы Б1/Б2 (убрать внутренние ID, у Б нет CCTV по ТЗ п.13). Замечено: у вышки Б на правом мониторе CCTV — против ТЗ п.13 (задача 8).
**Tests:** (аварийное питание) EditMode 132/132 · PlayMode 25/36 (11 базовых падений) · ранее EditMode 123/123 · PlayMode 24/35 (задача 7: падения ровно = 11 базовых) · ранее 17/28 — те же 11 падений на чистом HEAD 5f613d4 (до-существующие, коммит «Change map»)
**Build:** Builds/macOS/20261215-143852-165 OK (517 MB) → `/Users/nozim/Desktop/The Last Watch.app` обновлён и запущен; прежняя копия: Builds/macOS/previous-desktop-20261215-power.app
**Evidence:** production/qa/evidence/ui-task-01/ … ui-task-07/
**Open decisions:** тепловизор в CCTV вышки А (ТЗ п.9 против), трек оптимизации CCTV — после UI
<!-- /CHECKPOINT -->
