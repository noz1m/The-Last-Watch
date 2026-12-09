# Epic: The Last Watch — Заповедник

> **Status**: In progress
> **Source**: `design/game-brief.md` (workflow: minimal — нет GDD и ADR)

## Goal
Два оператора заповедника в двух вышках вместе ведут ночную смену: Б ловит сигналы датчиков и публикует происшествия, А смотрит карту и камеры и отправляет бригады.

## Scope
Пункты `[ ]` из Features брифа, в порядке Build order. Пункты `[x]` (смена, автосохранение, TCP-кооператив) уже в коде и историй не получают. Их надо проверить запуском в Unity (шаг 1 Build order, вне историй).

## Stories

| # | Story | Type | Status | ADR |
|---|-------|------|--------|-----|
| 001 | Девять секторов со стабильными ID | Integration | Complete | N/A |
| 002 | Разделение экранов и команд по ролям | Integration | Complete | N/A |
| 003 | Четыре монитора вышек А и Б | UI | Complete | N/A |
| 004 | Сквозной сценарий «сигнал → бригада» | Integration | Complete | N/A |
| 005 | Лес и рабочие места по референсам | Visual/Feel | Complete with notes | N/A |
