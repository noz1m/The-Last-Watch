## Technical Debt Register

Last updated: 2026-12-02
Total items: 2 | Estimated total effort: M

| ID | Category | Description | Files | Effort | Impact | Priority | Status | Added | Sprint |
|----|----------|-------------|-------|--------|--------|----------|--------|-------|--------|
| TD-001 | Code Quality | Таблица «сектор → ориентир» продублирована в редакторской утилите: сборка редактора не видит Domain и `SecurityDashboard`, при новом секторе править в двух местах — from production/epics/the-last-watch/story-001-nine-sectors.md | `Assets/Project/Networking/Bootstrap/Editor/InstallSectorBeacons.cs`, `Assets/Project/Networking/Bootstrap/SecurityDashboard.cs` | S | Low | — | Open | 2026-12-02 | Backlog |
| TD-002 | Test | PlayMode-тест `DispatchersSwitchTowersAndAnimateActualMovement` падает (ждёт `South`, получает `North` после синтетической клавиши L); падает и на сцене без новых маяков, причина не выяснена, сравнить с кодом до Story 001 нельзя — from production/epics/the-last-watch/story-001-nine-sectors.md | `Assets/Project/Networking/Bootstrap/Tests/DispatcherIntegrationPlayModeTests.cs` | M | Med | — | Open | 2026-12-02 | Backlog |
