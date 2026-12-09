# Story 005: Лес и рабочие места по референсам

> **Epic**: the-last-watch
> **Status**: Complete with notes
> **Layer**: Presentation
> **Type**: Visual/Feel
> **Estimate**: L
> **Build step**: core
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-03

## Context

**GDD**: `design/game-brief.md`
**Requirement**: Brief MVP feature 8 — лес и рабочие места по двум референсам, CC0-ассеты с лицензией в `Assets/Downloaded`

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.6.9f1 | **Risk**: NOT ASSESSED (no VERSION.md risk rating)
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

- [x] Terrain: небольшие холмы и склоны, плавные переходы у дорог и подходов
- [x] Деревья нескольких видов и размеров, густые группы с естественными просветами, толстые стволы, разветвлённые кроны
- [x] Кусты, опавшие листья и ветки
- [x] Материалы, масштаб и свет проверены с уровня земли, из обеих вышек и на CCTV
- [x] Вышка А: деревянный стол, два монитора, радиостанция, бумажная карта, настольная лампа, по `pic-2.jpg`
- [x] Вышка Б: плотная панель датчиков, тёмная картография, красные индикаторы, тёплый свет на столе и холодный ночной лес за окнами, по `pic1.jpg`
- [ ] Правдоподобные материалы и пропорции техники, читаемые экраны, без игрушечной стилизации
- [x] Для финальных правок использованы ассеты проекта. Лицензии ранее добавленных наборов Poly Haven лежат в `Assets/Downloaded`.
- [x] Новых зависимостей в `Packages/manifest.json` нет
- [x] Производительность замерена из обеих вышек и при переключении CCTV, результат записан

---

## Implementation Notes

- Ассеты скачивать через `curl`, распаковывать через `unzip`, лицензию сохранять рядом (правила `AGENTS.md`).
- Бюджета производительности пока нет (пробел 4.1 плана). Задать его до замера или записать замер как базовый.
- Опора на существующее: `ReserveForestRenderer`, `ReserveEnvironment`, `SteelWatchtowers`, `WatchtowerArtPass`, `LWTerrain`.

---

## Out of Scope

- Story 003: содержимое экранов мониторов.

---

## Files

- Файлы `ReserveForestRenderer`, `ReserveEnvironment`, `WatchtowerArtPass`, `LWTerrain` (найти через поиск, пути уточнить)
- `Assets/Downloaded/<набор>/` с лицензией
- Тесты: waived at qa.level minimal

---

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Visual/Feel
**Required evidence**: retained screenshot in `production/qa/evidence/` + sign-off in `production/qa/evidence/story-005-forest-and-workstations-evidence.md` (not waived)

**Status**: [x] [Кадры и результаты проверки](../../qa/evidence/story-005-forest-and-workstations-evidence.md)

Портреты сотрудников выглядят стилизованно. При переключении CCTV p95 уложился в 16,67 мс, отдельные кадры достигали 137,71 мс.

---

## Dependencies

- Depends on: `story-003-four-monitors.md`
- Unlocks: None
