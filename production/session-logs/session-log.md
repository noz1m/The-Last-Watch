## Archived Session State: 20261202_210657
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
## Checkpoint — 2026-12-02
- Skill: /dev-story
- Story: production/epics/the-last-watch/story-001-nine-sectors.md (In Progress)
- Outcome: code done, batch compile EXIT=0, 0 error CS; Run result NOT VERIFIED (no screenshot capture)
- Open: old-save load not checked in Unity; scene beacons only for 3 sectors; SituationPanel re-subscribe after RestoreWorld (pre-existing)
- Branch: none (not a git repository)
- Next: /story-done production/epics/the-last-watch/story-001-nine-sectors.md
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_211543
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /story-done — production/epics/the-last-watch/story-001-nine-sectors.md: BLOCKED, left open
**Next step:** capture a retained screenshot of the nine-sector map under production/qa/evidence/story-001-nine-sectors/, then /story-done again
**Blocked on:** Run result NOT VERIFIED (criterion 3 is on-screen); PlayMode DispatchersSwitchTowersAndAnimateActualMovement fails (also on the old scene)
**Files in progress:** none
**Open questions:** criteria 3, 5, 6-8 deferred to a playtest; tech debt logged: none
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_211958
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /story-done — production/epics/the-last-watch/story-001-nine-sectors.md: BLOCKED, left open
**Next step:** fix overlapping/missing sector labels on the map (criterion 3), recapture, /story-done again
**Blocked on:** criterion 3 fails as observed in production/qa/evidence/story-001-nine-sectors/story-001-map.png — B1, C2 not visible; C1 overlaps B3; A1 under incident markers; C3 under the lake label
**Files in progress:** none
**Open questions:** PlayMode DispatchersSwitchTowersAndAnimateActualMovement fails (also on old scene); criteria 5-8 deferred to a playtest
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_212447
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /dev-story — production/epics/the-last-watch/story-001-nine-sectors.md (Девять секторов со стабильными ID)
**Next step:** /story-done production/epics/the-last-watch/story-001-nine-sectors.md
**Blocked on:** nothing
**Files in progress:** Assets/Project/Networking/Bootstrap/SecurityDashboard.cs
**Run result:** OBSERVED — all nine sector labels A1-C3 readable on the full map, production/qa/evidence/story-001-nine-sectors/story-001-map.png
**Own calls:** sector label spots tried in order above/below/left/right of the landmark (SecurityDashboard.cs LabelSpots); label hit box 0.045 x 0.06 map units
**Open questions:** PlayMode DispatchersSwitchTowersAndAnimateActualMovement fails (also on old scene); criteria 5-8 deferred to a playtest
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_212724
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /story-done — production/epics/the-last-watch/story-001-nine-sectors.md: COMPLETE WITH NOTES, closed
**Next step:** /dev-story production/epics/the-last-watch/story-002-role-split.md
**Blocked on:** nothing
**Files in progress:** none
**Open questions:** tech debt logged: 2 items (TD-001, TD-002); criteria 5-8 of Story 001 still to check in a playtest
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_213621
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /dev-story — production/epics/the-last-watch/story-002-role-split.md (Разделение экранов и команд по ролям)
**Next step:** /story-done production/epics/the-last-watch/story-002-role-split.md
**Blocked on:** nothing
**Files in progress:** Assets/Project/Networking/Bootstrap/ReserveCoopSession.cs
**Run result:** NOT VERIFIED — rejection reason shows only on the guest in a two-instance co-op session, not captured
**Own calls:** Russian rejection texts mapped from domain English messages on the guest (ReserveCoopSession.RejectionTexts); generic "Хост не принял действие."; reason sent in Packet.code; prefix "Хост отклонил: "
**Open questions:** confirm/publish and "A sees only published" moved to Story 004; PlayMode DispatchersSwitchTowersAndAnimateActualMovement still fails (TD-002)
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_213841
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /story-done — production/epics/the-last-watch/story-002-role-split.md: BLOCKED, left open
**Next step:** capture a two-instance co-op screenshot of a rejected command on the guest screen into production/qa/evidence/story-002-role-split/, then /story-done again
**Blocked on:** Run result NOT VERIFIED (criterion 3 is on-screen); criteria 1-9 deferred to a playtest
**Files in progress:** none
**Open questions:** tech debt logged: none new (TD-001, TD-002 from Story 001 remain)
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_214502
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /story-done — production/epics/the-last-watch/story-002-role-split.md: BLOCKED, left open
**Next step:** decide where the guest sees the host's rejection on its main screens, then /dev-story production/epics/the-last-watch/story-002-role-split.md
**Blocked on:** criterion 3 fails as observed — production/qa/evidence/story-002-role-split/guest-rejected.png shows no rejection text (it lives only in the hidden co-op menu)
**Files in progress:** Assets/Project/Networking/Bootstrap/CoopCaptureOnArg.cs, Assets/Project/Networking/Bootstrap/CoopPanel.cs, tools/coop-capture.sh
**Open questions:** host rejection itself works: guest.log shows "Хост отклонил: башня может отправлять только свои бригады."
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_214919
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /dev-story — production/epics/the-last-watch/story-002-role-split.md (Разделение экранов и команд по ролям)
**Next step:** /story-done production/epics/the-last-watch/story-002-role-split.md
**Blocked on:** nothing
**Files in progress:** Assets/Project/Networking/Bootstrap/ReserveCoopSession.cs, Assets/Project/Networking/Bootstrap/OperationsConsole.cs, Assets/Project/Networking/Bootstrap/CoopCaptureOnArg.cs, tools/coop-capture.sh
**Run result:** OBSERVED — guest (tower B) desk radio panel shows "Хост отклонил: башня может отправлять только свои бригады.", production/qa/evidence/story-002-role-split/guest-rejected.png
**Own calls:** rejection shown in the radio panel for 10 s (OperationsConsole.RejectionShownSeconds); Russian texts and prefix (ReserveCoopSession.RejectionTexts); capture host reports one fire "capture-fire" (CoopCaptureOnArg.cs)
**Open questions:** PlayMode DispatchersSwitchTowersAndAnimateActualMovement fails (TD-002); radio panel header on tower B's desk reads "БАШНЯ А" (OperationsConsole.cs:474, existing label)
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_215415
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /dev-story — production/epics/the-last-watch/story-002-role-split.md (Разделение экранов и команд по ролям)
**Next step:** /story-done production/epics/the-last-watch/story-002-role-split.md
**Blocked on:** nothing
**Files in progress:** Assets/Project/Networking/Bootstrap/ReserveCoopSession.cs, Assets/Project/Networking/Bootstrap/OperationsConsole.cs, Assets/Project/Networking/Bootstrap/CoopCaptureOnArg.cs, tools/coop-capture.sh
**Run result:** OBSERVED — guest (tower B) desk radio panel shows "Хост отклонил: башня может отправлять только свои бригады.", production/qa/evidence/story-002-role-split/guest-rejected.png
**Own calls:** rejection shown in the radio panel for 10 s (OperationsConsole.RejectionShownSeconds); Russian texts and prefix (ReserveCoopSession.RejectionTexts); capture host reports one fire "capture-fire" (CoopCaptureOnArg.cs)
**Open questions:** PlayMode DispatchersSwitchTowersAndAnimateActualMovement fails (TD-002). Radio header now follows the active tower; tower B spelled «Б» everywhere (user decision 2026-12-02)
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_215735
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /story-done — production/epics/the-last-watch/story-002-role-split.md: COMPLETE WITH NOTES, closed
**Next step:** /dev-story production/epics/the-last-watch/story-003-four-monitors.md
**Blocked on:** nothing
**Files in progress:** none
**Open questions:** tech debt logged: 0 new items (TD-002 already open)
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_223401
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /dev-story — production/epics/the-last-watch/story-003-four-monitors.md: Implemented
**Next step:** /story-done production/epics/the-last-watch/story-003-four-monitors.md
**Blocked on:** nothing
**Files in progress:** SurveillanceMonitor.cs, OperationsConsole.cs, OperationsUi.cs, SecurityMapGraphic.cs (Assets/Project/Networking/Bootstrap/)
**Open questions:** none
Run result: OBSERVED — меню А из шести пунктов, CCTV «КАМ NN · сектор · СИГНАЛ», у Б нет кнопки камер, подсказка «Бригад», масштаб 2× сохраняется после «К карте», подписи карты А без перекрытий — production/qa/evidence/story-003-four-monitors/s3-*.png
**Own calls:** таблица канал→сектор (SM:20-37); формат заголовка CCTV (SM:735); выбранный сектор цветом Warning; «Журнал» открывает, а не переключает; текст подсказки «Башня А ведёт камеры башни и камеры заповедника.»; масштаб 1×–3× шаг 0.2, колесо + перетаскивание, шаг колеса ограничен ±1; позиции подписей (0,±30/±60, ±120) и зазор 4 px (OC:525-575); короткие названия секторов на карте А; отчёт стоимости CCTV по-русски
**Not in scope (user choice):** AC1 четыре монитора в сцене, AC4 портреты бригад
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_223527
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /story-done — production/epics/the-last-watch/story-003-four-monitors.md: BLOCKED, left open (In Progress)
**Next step:** /dev-story production/epics/the-last-watch/story-003-four-monitors.md — AC-4 портреты бригад, AC-1 проверка четырёх мониторов в сцене, AC-8 открыть «Датчики» у Б на снимке; заодно строка статуса Б (sector-north) и английские «Channel ready.» / «Fire · Critical»
**Blocked on:** AC-1 и AC-4 не выполнены (выбор объёма), AC-8 не проверен
**Files in progress:** none
**Open questions:** tech debt logged: 0 items; решения программиста по CCTV, карте А, масштабу и меню оставлены (kept), на следующем /story-done их снова покажут
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_230602
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /dev-story — production/epics/the-last-watch/story-003-four-monitors.md (Четыре монитора вышек А и Б), второй заход
**Next step:** /story-done production/epics/the-last-watch/story-003-four-monitors.md
**Blocked on:** nothing
**Files in progress:** SurveillanceMonitor.cs, OperationsConsole.cs, OperationsUi.cs, SecurityMapGraphic.cs, SecurityDashboard.cs, BrigadePortraits.cs, DispatcherRadio.cs, Tests/CompositionRootPlayModeTests.cs, Tests/ReservePerformancePlayModeTests.cs (Assets/Project/Networking/Bootstrap/)
**Run result:** OBSERVED — портреты пяти бригад в цветах профессий, карта «Датчики» Б с красными точками движения, «тепло ×2», «! ×2», воротами, SOS и сводкой, вид Б на два монитора, русские тип/приоритет/рация/статус — production/qa/evidence/story-003-four-monitors/s3-*.png
**Own calls:** портреты — модели диспетчеров, цвета: Пожарные красный (муж.), Егеря хаки (жен.), Техники серо-синий (муж.), Спасатели оранжевый (жен.), Спец. по животным зелёный (муж.), карточка: портрет 72×96 слева (BrigadePortraits.cs Looks, OC BuildBrigades); датчики — движение красная «●» 21pt без плашки, MotionRed (235,64,52), тепло жёлтое HeatYellow (255,210,64) «тепло ×N», «! ×N», нарушение «◇» красное, ворота закрыты Accent/открыты Warning в режиме датчиков, красные точки движения и в «Мониторинге» Б (SecurityDashboard.cs); тексты: «Канал готов к связи.», названия типов вызовов и приоритетов (OperationsUi.cs), «SOS · <сектор>» по-русски; захват создаёт тестовый контакт/пожар/SOS только в -operations-preview; ранее kept: CCTV, карта А, масштаб, меню
**Open questions:** AC-1 — четыре монитора физически, но рабочие интерфейсы только у башни игрока; события/журнал событий Б показывают тип вызова по-английски; лицензия моделей диспетчеров не прослеживается по коду; PlayMode 15/16, падает только TD-002
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_231239
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /story-done — production/epics/the-last-watch/story-003-four-monitors.md: COMPLETE WITH NOTES, closed
**Next step:** /dev-story production/epics/the-last-watch/story-004-signal-to-crew.md
**Blocked on:** nothing
**Files in progress:** none
**Open questions:** tech debt logged: 0 new items (TD-002 already open); AC-1 и AC-8 проверить в игре самому; подтвердить лицензию моделей диспетчеров в Assets/Dispatchers/Models/; тип вызова по-английски на страницах «События» и «Журнал событий» у Б
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_233221
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /dev-story — production/epics/the-last-watch/story-004-signal-to-crew.md: Implemented
**Next step:** /story-done production/epics/the-last-watch/story-004-signal-to-crew.md
**Blocked on:** nothing
**Files in progress:** see story 004 ## Files (21 files)
**Run result:** Run result: OBSERVED — два экземпляра: у Б «СИГНАЛ · не опубликован», после «Опубликовать» сигнал появился в сводке А, А отправил north-fire-01, у Б «GPS бригад» показывает north-fire-01 · s4-signal, сохранение/загрузка сохранили ID, статус и бригаду; production/qa/evidence/story-004-signal-to-crew/coop/*.png, s4-s4-*.png, s4-observer.png
**Verification:** BUILD_EXIT=0 (20261202-182712-031); EditMode 92/92; PlayMode 15/16 (только TD-002)
**Own calls:** «Сообщить Б» клик по сектору + кнопка «Тип: …», ID signal-{сектор}-{тип}-{n}; раскладка шапки «Бригад»; «Опубликовать» в панели «Приоритеты»; сводка происшествий (до 4 строк) внизу карты у обеих башен; русские статусы; захват оставлен опубликованным; Б может назначать по неопубликованному; повтор ReportFromTower без IncidentChanged; AssignNextAvailableUnit по VisibleTo
**Open questions:** AC-4 «Сообщить Б» и AC-7 радио на снимках не показаны; сводка у Б перекрыта окнами панелей; сводка показывает только 4 строки; движок: GameObject.Find по якорям (SecurityDashboard.cs:170, OperationsConsole.cs:703), static freshScenePath в WorldAutoLoadController.cs:15; story 003: AC-1/AC-8 проверить в игре, лицензия моделей диспетчеров
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261202_234641
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-02
**Branch:** none (not a git repository)
**Current task:** /story-done — production/epics/the-last-watch/story-004-signal-to-crew.md: COMPLETE WITH NOTES, closed
**Next step:** /dev-story production/epics/the-last-watch/story-005-forest-and-workstations.md
**Blocked on:** nothing
**Files in progress:** none
**Open questions:** tech debt logged: 0 new items (TD-002 already open); story 004 AC-4, AC-5 (запрос бригады Б, камера сектора), AC-7 проверить в игре самому; GameObject.Find по якорям секторов; static freshScenePath в WorldAutoLoadController.cs; story 003 AC-1/AC-8, лицензия моделей диспетчеров, английский тип вызова на «События»/«Журнал событий» у Б; референс диспетчеров для истории 005 в памяти
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261203_225931
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-03
**Branch:** none (not a git repository)
**Current task:** render optimization (рывки на поворотах/CCTV) — DONE, app built to ~/Desktop/The Last Watch.app
**Next step:** пользователь тестирует сборку; затем /dev-story story-005-forest-and-workstations.md
**Blocked on:** nothing
**Files in progress:** none. Changed: ReserveViewOptimizer.cs (только свет), new ReservePipelineWarmup.cs, StreamingAssets/ReservePSO/*.graphicsstate, ReserveForestRenderer.cs (бенчмарк 360/snap + GC), CompositionRootSmokeCheck.BuildMacPsoRecorder
**Open questions:** PSO-трассы перезаписывать после смены шейдеров/материалов (dev-сборка BuildMacPsoRecorder + -record-pso); evidence: production/qa/evidence/render-optimization-2026-12-03/; прежние вопросы story 003/004 остаются
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261203_231212
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-03
**Branch:** none (not a git repository)
**Current task:** render optimization (рывки на поворотах/CCTV) — DONE, app built to ~/Desktop/The Last Watch.app
**Next step:** пользователь тестирует сборку; затем /dev-story story-005-forest-and-workstations.md
**Blocked on:** nothing
**Files in progress:** none. Changed: ReserveViewOptimizer.cs (только свет), new ReservePipelineWarmup.cs, StreamingAssets/ReservePSO/*.graphicsstate, new ReserveDisplayResolution.cs (рендер = поверхность macOS, без Retina), ReserveForestRenderer.cs (бенчмарк 360/snap + GC), CompositionRootSmokeCheck.BuildMacPsoRecorder
**Open questions:** PSO-трассы перезаписывать после смены шейдеров/материалов (dev-сборка BuildMacPsoRecorder + -record-pso); evidence: production/qa/evidence/render-optimization-2026-12-03/; прежние вопросы story 003/004 остаются
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Archived Session State: 20261211_003004
# Active Session State — [project or branch]

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-11
**Branch:** main
**Current task:** P0 quality pass — три editor-скрипта написаны, ожидают запуска в Unity Editor
**Next step:** Открыть Unity → Tools → The Last Watch → P0 — Apply ALL (AO + Occlusion + Pipeline)
**Blocked on:** ничего
**Files in progress:** NEW: Editor/P0_AOQualityUpgrade.cs, Editor/P0_OcclusionSetup.cs, Editor/P0_PipelineUpgrade.cs, Editor/P0_ApplyAll.cs
**Open questions:** После P0 — собрать macOS билд, сравнить fps/визуал; PSO-трассы перезаписать после pipeline-изменений (BuildMacPsoRecorder + -record-pso)
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Session End: 20261211_003004
### Uncommitted Changes
production/session-state/active.md
---

## Session End: 20261211_004448
### Uncommitted Changes
Assets/TheLastWatcher/Generated/Materials/Roadside_AgedZinc.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_Foundation.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_OxideRed.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_SmokedGlazing.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredBrick.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredCedar.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredGraphite.mat
Assets/TheLastWatcher/Generated/Materials/WS_ConsoleFace.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedAmber.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedGreen.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedOff.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedRed.mat
Assets/TheLastWatcher/Generated/Materials/WS_RedSegment.mat
production/session-logs/.active-state.hash
production/session-logs/session-log.md
---

## Archived Session State: 20261211_005222
# Active Session State — The Last Watch / P1 quality pass

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-11
**Branch:** main
**Current task:** P0 quality pass — три editor-скрипта написаны, ожидают запуска в Unity Editor
**Next step:** Открыть Unity → Tools → The Last Watch → P0 — Apply ALL (AO + Occlusion + Pipeline)
**Blocked on:** ничего
**Files in progress:** NEW: Editor/P0_AOQualityUpgrade.cs, Editor/P0_OcclusionSetup.cs, Editor/P0_PipelineUpgrade.cs, Editor/P0_ApplyAll.cs
**Open questions:** После P0 — собрать macOS билд, сравнить fps/визуал; PSO-трассы перезаписать после pipeline-изменений (BuildMacPsoRecorder + -record-pso)
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Session End: 20261211_005222
### Uncommitted Changes
Assets/Settings/LastWatch/ReserveFreshwater.shader
Assets/TheLastWatcher/Generated/Materials/Roadside_AgedZinc.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_Foundation.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_OxideRed.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_SmokedGlazing.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredBrick.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredCedar.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredGraphite.mat
Assets/TheLastWatcher/Generated/Materials/WS_ConsoleFace.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedAmber.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedGreen.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedOff.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedRed.mat
Assets/TheLastWatcher/Generated/Materials/WS_RedSegment.mat
production/session-logs/.active-state.hash
production/session-logs/compaction-log.txt
production/session-logs/session-log.md
production/session-state/active.md
---

## Archived Session State: 20261211_005910
# Active Session State — The Last Watch / P2 quality pass

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-11
**Branch:** main
**Current task:** P0 quality pass — три editor-скрипта написаны, ожидают запуска в Unity Editor
**Next step:** Открыть Unity → Tools → The Last Watch → P0 — Apply ALL (AO + Occlusion + Pipeline)
**Blocked on:** ничего
**Files in progress:** NEW: Editor/P0_AOQualityUpgrade.cs, Editor/P0_OcclusionSetup.cs, Editor/P0_PipelineUpgrade.cs, Editor/P0_ApplyAll.cs
**Open questions:** После P0 — собрать macOS билд, сравнить fps/визуал; PSO-трассы перезаписать после pipeline-изменений (BuildMacPsoRecorder + -record-pso)
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Session End: 20261211_005910
### Uncommitted Changes
Assets/Settings/LastWatch/ReserveFoliage.shader
Assets/Settings/LastWatch/ReserveFreshwater.shader
Assets/TheLastWatcher/Generated/Materials/Roadside_AgedZinc.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_Foundation.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_OxideRed.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_SmokedGlazing.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredBrick.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredCedar.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredGraphite.mat
Assets/TheLastWatcher/Generated/Materials/WS_ConsoleFace.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedAmber.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedGreen.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedOff.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedRed.mat
Assets/TheLastWatcher/Generated/Materials/WS_RedSegment.mat
production/session-logs/.active-state.hash
production/session-logs/compaction-log.txt
production/session-logs/session-log.md
production/session-state/active.md
---

## Archived Session State: 20261211_010634
# Active Session State — The Last Watch / P3 quality pass

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-11
**Branch:** main
**Current task:** P0 quality pass — три editor-скрипта написаны, ожидают запуска в Unity Editor
**Next step:** Открыть Unity → Tools → The Last Watch → P0 — Apply ALL (AO + Occlusion + Pipeline)
**Blocked on:** ничего
**Files in progress:** NEW: Editor/P0_AOQualityUpgrade.cs, Editor/P0_OcclusionSetup.cs, Editor/P0_PipelineUpgrade.cs, Editor/P0_ApplyAll.cs
**Open questions:** После P0 — собрать macOS билд, сравнить fps/визуал; PSO-трассы перезаписать после pipeline-изменений (BuildMacPsoRecorder + -record-pso)
<!-- /CHECKPOINT -->

---

## Notes

[Free-form. Decisions and their rationale, what was tried and rejected, context
that would be expensive to reconstruct. Not machine-read — write for the person
or agent picking this up cold.]

<!--
  FIELD NOTES

  STATUS block
    Drives the status-line breadcrumb (`Combat System > Melee > Hitboxes`), and
    only at Production / Polish / Release stage. All three fields are optional —
    leave a field blank when it does not apply, and blank all three when there is
    no active focus. Do not delete the markers themselves — `statusline.sh`
    expects them to exist.

  CHECKPOINT block
    The recovery payload. `session-start.sh` shows it when a previous session
    left state, and again after a compaction (SessionStart runs then too).
    It reads THIS region and nothing else, which is what keeps the cost fixed
    no matter how long the narrative gets.

    Keep `Branch` current. This file is not committed, so it stays put when you
    switch branches; session-start.sh compares `Branch` with the branch you are
    on and adds one line when they differ.

    Write it so a cold reader can resume without reading anything else. "Current
    task: fixing the thing" is useless; "Current task: adding wall-jump to
    player_movement.gd" is not.
-->
---

## Session End: 20261211_010634
### Uncommitted Changes
Assets/Project/Networking/Bootstrap/ReserveWeather.cs
Assets/Settings/LastWatch/ReserveFoliage.shader
Assets/Settings/LastWatch/ReserveFreshwater.shader
Assets/TheLastWatcher/Generated/Materials/Roadside_AgedZinc.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_Foundation.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_OxideRed.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_SmokedGlazing.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredBrick.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredCedar.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredGraphite.mat
Assets/TheLastWatcher/Generated/Materials/WS_ConsoleFace.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedAmber.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedGreen.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedOff.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedRed.mat
Assets/TheLastWatcher/Generated/Materials/WS_RedSegment.mat
production/session-logs/.active-state.hash
production/session-logs/compaction-log.txt
production/session-logs/session-log.md
production/session-state/active.md
---

## Archived Session State: 20261211_011543
# Active Session State — The Last Watch / Аудит P4

<!--
  HOW THIS FILE WORKS. Read this before editing it.

  This file has TWO regions and they are not interchangeable:

    1. The CHECKPOINT region below (STATUS + CHECKPOINT blocks) is the part
       machines read. session-start.sh shows it verbatim in the context, so it is
       BOUNDED BY CONSTRUCTION: keep it under ~25 lines. It is OVERWRITTEN on
       every update, never appended to.

    2. Everything after `<!-- /CHECKPOINT -->` is free-form narrative for humans
       and for a returning agent that wants detail. No hook ever injects it, so
       it may grow — but see Rotation below.

  Why the split exists: one append-only file doing both jobs grows without
  bound, and every consumer then reads a different slice of it: the top, the
  bottom, or a block nothing writes. They disagree because there is no contract
  to agree on. With the named regions, every consumer reads the same part.

  ROTATION. When the narrative below grows past ~200 lines, move it to
  `production/session-logs/` and start it fresh:
      bash .claude/scripts/rotate-session-state.sh
  Nothing is lost — and the commit history already records most of what the
  narrative repeats.
-->

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-11
**Branch:** main
**Current task:** Аудит P4 завершён — вся геймплейная логика (мониторы, CCTV, кооп, сектора) ПОЛНОСТЬЮ реализована
**Next step:** Запустить в открытом Unity Editor: Tools → The Last Watch → P1 Apply ALL, P2 Apply ALL, P3 Apply ALL + Build macOS
**Blocked on:** Unity Editor должен быть открыт (batch mode не работает при открытом Editor)
**Files in progress:** P0–P3 editor scripts написаны и готовы к запуску через меню
**Open questions:** После P3 Build — проверить ~/Desktop/The Last Watch.app (текущий билд от 09.12)
<!-- /CHECKPOINT -->

---

## P4 Аудит — результаты (2026-12-11)

### Всё реализовано:
- **SurveillanceMonitor.cs** — 10 CCTV каналов (9 секторов + обзор), HD-фид 1280×720, превью 320×180, переключение, панорама башни
- **SecurityDashboard.cs** — 9 страниц (датчики движения, бригады, периметр, события, журнал, тепло, акустика, ограждение, SOS), все 9 секторов нанесены на карту
- **OperationsConsole.cs** — вертикальное меню ["Карта", "Журнал", "Прожектора", "Бригады", "Время", "Громкая связь"], два монитора (консоль -.53 + камеры +.53)
- **ReserveCoopSession.cs** — TCP-кооп Version=6, Север=хост, Юг=клиент, все CoopAction (dispatch, patrol, gates, spotlights, priority, SOS)
- **ReserveSectors.cs** — 9 стабильных ID секторов
- **DispatchDrawer, PatrolTeamPicker, BrigadePortraits** — карточки бригад с портретами и кнопкой отправки
- **DispatcherRadio.cs** — радиосвязь между башнями

### P0–P3 скрипты — ожидают запуска в Editor:
- P0: AO (HBAO r=1.1) + Occlusion Culling + GPU Instancing + 4 shadow cascades
- P1: Night VolumeProfile (Reserve-NightColor.asset) + LOD для пропов
- P2: PostProcessing (ACES, DoF 55-220m, Gerstner waves) + WindDriver
- P3: SSR + MotionBlur + WeatherSystem (Clear/Rain/Storm) + FollowMainCamera
---

## Archived Session State: 20261211_012215
# Active Session State — The Last Watch / P4 финальный проход

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-11
**Branch:** main
**Current task:** P4_ApplyAll.cs написан — финальный проход (лес + рабочие места + качество)
**Next step:** Unity Editor → Tools → The Last Watch → P4 — Apply ALL (Forest + Desks + Quality) + Build macOS
**Blocked on:** Unity Editor должен быть открыт (batch mode не работает при открытом Editor)
**Files in progress:** P4_ApplyAll.cs (новый) + все P1–P3 скрипты ожидают запуска
**Open questions:** Запустить P4 после P1–P3; финальный билд ~/Desktop/The Last Watch.app
<!-- /CHECKPOINT -->

---

## Порядок запуска в Unity Editor (всё одним разом):

1. **Tools → The Last Watch → P0 — Apply ALL** (AO + Occlusion + Pipeline) — если ещё не запущен
2. **Tools → The Last Watch → P1 — Night Color Grading**
3. **Tools → The Last Watch → P1 — LOD for props**
4. **Tools → The Last Watch → P2 — Apply ALL**
5. **Tools → The Last Watch → P3 — Apply ALL**
6. **Tools → The Last Watch → P4 — Apply ALL (Forest + Desks + Quality)**
7. **Tools → The Last Watch → P4 — Build macOS** (или «Apply ALL + Build macOS»)

## Что делает P4_ApplyAll.cs (7 шагов):

| Шаг | Скрипт | Что делает |
|---|---|---|
| 1 | `ForestUnderstoryPass` | Рельеф (~2.2m холмы), кусты, папоротники, ветки, пни, стволы |
| 2 | `ReserveValleyUpgrade` | Густая долина и река |
| 3 | `WorkstationDressing` | Столы башен: рация, карта, лампа, термос, бинокль (по референсам) |
| 4 | `ReserveHardwareDetail` | Оборудование башен и придорожные здания |
| 5 | `ReserveQualityUpgrade` | PBR-материалы поверхностей (PolyHaven) |
| 6 | `ReserveCinematicArt` | Кинематографическое освещение и арт |
| 7 | `ReserveWildlifePopulation` | Животные (лось, кабан, лиса) → треки на карте у Башни Б |

## Аудит P4 — итог (всё реализовано):

- **SurveillanceMonitor.cs** — 10 CCTV-каналов, HD 1280×720, панорама башни
- **SecurityDashboard.cs** — 9 страниц мониторинга, все 9 секторов на карте
- **OperationsConsole.cs** — меню [Карта/Журнал/Прожектора/Бригады/Время], 2 монитора
- **BrigadePortraits.cs** — портреты бригад рендерятся из сцены через RenderTexture
- **ReserveCoopSession.cs** — TCP-кооп Version=6, Север=хост, Юг=клиент
- **ReserveSectors.cs** — 9 стабильных ID секторов
- **DispatcherRadio.cs** — радиосвязь между башнями
---

## Archived Session State: 20261211_013548
# Active Session State — The Last Watch / P4 финальный проход

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-11
**Branch:** main
**Current task:** P5 — добавить 2 недостающих типа бригад + редактор-скрипт
**Next step:** Добавить Hunter + Biologist в PatrolUnitType, обновить SecurityDashboard
**Blocked on:** Ожидает одобрения пользователя
**Build status:** ✅ macOS build SUCCESS (exit 0) — ~/Desktop/The Last Watch.app обновлён с P0
**Files in progress:** PatrolUnit.cs (нужно одобрение), OperationsConsole.cs (нужно одобрение)
**Open questions:** P1–P4 ещё ожидают запуска в Unity Editor
<!-- /CHECKPOINT -->

---

## Порядок запуска в Unity Editor (всё одним разом):

1. **Tools → The Last Watch → P0 — Apply ALL** (AO + Occlusion + Pipeline) — если ещё не запущен
2. **Tools → The Last Watch → P1 — Night Color Grading**
3. **Tools → The Last Watch → P1 — LOD for props**
4. **Tools → The Last Watch → P2 — Apply ALL**
5. **Tools → The Last Watch → P3 — Apply ALL**
6. **Tools → The Last Watch → P4 — Apply ALL (Forest + Desks + Quality)**
7. **Tools → The Last Watch → P4 — Build macOS** (или «Apply ALL + Build macOS»)

## Что делает P4_ApplyAll.cs (7 шагов):

| Шаг | Скрипт | Что делает |
|---|---|---|
| 1 | `ForestUnderstoryPass` | Рельеф (~2.2m холмы), кусты, папоротники, ветки, пни, стволы |
| 2 | `ReserveValleyUpgrade` | Густая долина и река |
| 3 | `WorkstationDressing` | Столы башен: рация, карта, лампа, термос, бинокль (по референсам) |
| 4 | `ReserveHardwareDetail` | Оборудование башен и придорожные здания |
| 5 | `ReserveQualityUpgrade` | PBR-материалы поверхностей (PolyHaven) |
| 6 | `ReserveCinematicArt` | Кинематографическое освещение и арт |
| 7 | `ReserveWildlifePopulation` | Животные (лось, кабан, лиса) → треки на карте у Башни Б |

## Аудит P4 — итог (всё реализовано):

- **SurveillanceMonitor.cs** — 10 CCTV-каналов, HD 1280×720, панорама башни
- **SecurityDashboard.cs** — 9 страниц мониторинга, все 9 секторов на карте
- **OperationsConsole.cs** — меню [Карта/Журнал/Прожектора/Бригады/Время], 2 монитора
- **BrigadePortraits.cs** — портреты бригад рендерятся из сцены через RenderTexture
- **ReserveCoopSession.cs** — TCP-кооп Version=6, Север=хост, Юг=клиент
- **ReserveSectors.cs** — 9 стабильных ID секторов
- **DispatcherRadio.cs** — радиосвязь между башнями
---

## Archived Session State: 20261211_014049
# Active Session State — The Last Watch / P4 финальный проход

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-11
**Branch:** main
**Current task:** P5 выполнен — 6 типов бригад + тип инцидента Poaching
**Next step:** Запустить в Unity Editor: Tools → The Last Watch → P1–P4
**Blocked on:** Unity Editor должен быть открыт
**Build status:** ✅ macOS build SUCCESS (exit 0) — ~/Desktop/The Last Watch.app обновлён с P0
**Files changed in P5:** PatrolUnit.cs, Incident.cs, PatrolSpecialization.cs, OperationsConsole.cs, PatrolTeamPicker.cs, OperationsUi.cs, SituationPanelController.cs, IncidentWaveController.cs
<!-- /CHECKPOINT -->

---

## Порядок запуска в Unity Editor (всё одним разом):

1. **Tools → The Last Watch → P0 — Apply ALL** (AO + Occlusion + Pipeline) — если ещё не запущен
2. **Tools → The Last Watch → P1 — Night Color Grading**
3. **Tools → The Last Watch → P1 — LOD for props**
4. **Tools → The Last Watch → P2 — Apply ALL**
5. **Tools → The Last Watch → P3 — Apply ALL**
6. **Tools → The Last Watch → P4 — Apply ALL (Forest + Desks + Quality)**
7. **Tools → The Last Watch → P4 — Build macOS** (или «Apply ALL + Build macOS»)

## Что делает P4_ApplyAll.cs (7 шагов):

| Шаг | Скрипт | Что делает |
|---|---|---|
| 1 | `ForestUnderstoryPass` | Рельеф (~2.2m холмы), кусты, папоротники, ветки, пни, стволы |
| 2 | `ReserveValleyUpgrade` | Густая долина и река |
| 3 | `WorkstationDressing` | Столы башен: рация, карта, лампа, термос, бинокль (по референсам) |
| 4 | `ReserveHardwareDetail` | Оборудование башен и придорожные здания |
| 5 | `ReserveQualityUpgrade` | PBR-материалы поверхностей (PolyHaven) |
| 6 | `ReserveCinematicArt` | Кинематографическое освещение и арт |
| 7 | `ReserveWildlifePopulation` | Животные (лось, кабан, лиса) → треки на карте у Башни Б |

## Аудит P4 — итог (всё реализовано):

- **SurveillanceMonitor.cs** — 10 CCTV-каналов, HD 1280×720, панорама башни
- **SecurityDashboard.cs** — 9 страниц мониторинга, все 9 секторов на карте
- **OperationsConsole.cs** — меню [Карта/Журнал/Прожектора/Бригады/Время], 2 монитора
- **BrigadePortraits.cs** — портреты бригад рендерятся из сцены через RenderTexture
- **ReserveCoopSession.cs** — TCP-кооп Version=6, Север=хост, Юг=клиент
- **ReserveSectors.cs** — 9 стабильных ID секторов
- **DispatcherRadio.cs** — радиосвязь между башнями
---

## Session End: 20261211_014049
### Uncommitted Changes
Assets/Project/Core/Domain/Incident.cs
Assets/Project/Core/Domain/PatrolSpecialization.cs
Assets/Project/Core/Domain/PatrolUnit.cs
Assets/Project/Networking/Bootstrap/IncidentWaveController.cs
Assets/Project/Networking/Bootstrap/OperationsConsole.cs
Assets/Project/Networking/Bootstrap/OperationsUi.cs
Assets/Project/Networking/Bootstrap/PatrolTeamPicker.cs
Assets/Project/Networking/Bootstrap/ReserveWeather.cs
Assets/Project/Networking/Bootstrap/SituationPanelController.cs
Assets/Settings/LastWatch/ReserveFoliage.shader
Assets/Settings/LastWatch/ReserveFreshwater.shader
Assets/TheLastWatcher/Generated/Materials/Roadside_AgedZinc.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_Foundation.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_OxideRed.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_SmokedGlazing.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredBrick.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredCedar.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredGraphite.mat
Assets/TheLastWatcher/Generated/Materials/WS_ConsoleFace.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedAmber.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedGreen.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedOff.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedRed.mat
Assets/TheLastWatcher/Generated/Materials/WS_RedSegment.mat
production/session-logs/.active-state.hash
production/session-logs/compaction-log.txt
production/session-logs/session-log.md
production/session-state/active.md
---

## Archived Session State: 20261211_014348
# Active Session State — The Last Watch / P4 финальный проход

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-11
**Branch:** main
**Current task:** P6 выполнен — ambient audio + scene wiring
**Next step:** Запустить в Unity Editor: P1 → P2 → P3 → P4 → P6 → Build
**Blocked on:** Unity Editor должен быть открыт
**Build status:** ✅ macOS build SUCCESS (exit 0) — ~/Desktop/The Last Watch.app обновлён с P0
**P5 files:** PatrolUnit.cs, Incident.cs, PatrolSpecialization.cs, OperationsConsole.cs, PatrolTeamPicker.cs, OperationsUi.cs, SituationPanelController.cs, IncidentWaveController.cs
**P6 files:** P6_SceneWiring.cs (NightVolume+WindDriver+Weather), P6_AmbienceSetup.cs (9 CC0 clips), P6_ApplyAll.cs
<!-- /CHECKPOINT -->

---

## Порядок запуска в Unity Editor (всё одним разом):

1. **Tools → The Last Watch → P0 — Apply ALL** (AO + Occlusion + Pipeline) — если ещё не запущен
2. **Tools → The Last Watch → P1 — Night Color Grading**
3. **Tools → The Last Watch → P1 — LOD for props**
4. **Tools → The Last Watch → P2 — Apply ALL**
5. **Tools → The Last Watch → P3 — Apply ALL**
6. **Tools → The Last Watch → P4 — Apply ALL (Forest + Desks + Quality)**
7. **Tools → The Last Watch → P4 — Build macOS** (или «Apply ALL + Build macOS»)

## Что делает P4_ApplyAll.cs (7 шагов):

| Шаг | Скрипт | Что делает |
|---|---|---|
| 1 | `ForestUnderstoryPass` | Рельеф (~2.2m холмы), кусты, папоротники, ветки, пни, стволы |
| 2 | `ReserveValleyUpgrade` | Густая долина и река |
| 3 | `WorkstationDressing` | Столы башен: рация, карта, лампа, термос, бинокль (по референсам) |
| 4 | `ReserveHardwareDetail` | Оборудование башен и придорожные здания |
| 5 | `ReserveQualityUpgrade` | PBR-материалы поверхностей (PolyHaven) |
| 6 | `ReserveCinematicArt` | Кинематографическое освещение и арт |
| 7 | `ReserveWildlifePopulation` | Животные (лось, кабан, лиса) → треки на карте у Башни Б |

## Аудит P4 — итог (всё реализовано):

- **SurveillanceMonitor.cs** — 10 CCTV-каналов, HD 1280×720, панорама башни
- **SecurityDashboard.cs** — 9 страниц мониторинга, все 9 секторов на карте
- **OperationsConsole.cs** — меню [Карта/Журнал/Прожектора/Бригады/Время], 2 монитора
- **BrigadePortraits.cs** — портреты бригад рендерятся из сцены через RenderTexture
- **ReserveCoopSession.cs** — TCP-кооп Version=6, Север=хост, Юг=клиент
- **ReserveSectors.cs** — 9 стабильных ID секторов
- **DispatcherRadio.cs** — радиосвязь между башнями
---

## Archived Session State: 20261211_015420
# Active Session State — The Last Watch / P4 финальный проход

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-11
**Branch:** main
**Current task:** P7 выполнен — foveated dynamic quality system
**Next step:** Запустить в Unity Editor: P1 → P2 → P3 → P4 → P6 → P7 → Build
**Blocked on:** Unity Editor должен быть открыт
**Build status:** ✅ macOS build SUCCESS (exit 0) — ~/Desktop/The Last Watch.app обновлён с P0
**P5 files:** PatrolUnit.cs, Incident.cs, PatrolSpecialization.cs, OperationsConsole.cs, PatrolTeamPicker.cs, OperationsUi.cs, SituationPanelController.cs, IncidentWaveController.cs
**P6 files:** P6_SceneWiring.cs (NightVolume+WindDriver+Weather), P6_AmbienceSetup.cs (9 CC0 clips), P6_ApplyAll.cs
<!-- /CHECKPOINT -->

---

## Порядок запуска в Unity Editor (всё одним разом):

1. **Tools → The Last Watch → P0 — Apply ALL** (AO + Occlusion + Pipeline) — если ещё не запущен
2. **Tools → The Last Watch → P1 — Night Color Grading**
3. **Tools → The Last Watch → P1 — LOD for props**
4. **Tools → The Last Watch → P2 — Apply ALL**
5. **Tools → The Last Watch → P3 — Apply ALL**
6. **Tools → The Last Watch → P4 — Apply ALL (Forest + Desks + Quality)**
7. **Tools → The Last Watch → P4 — Build macOS** (или «Apply ALL + Build macOS»)

## Что делает P4_ApplyAll.cs (7 шагов):

| Шаг | Скрипт | Что делает |
|---|---|---|
| 1 | `ForestUnderstoryPass` | Рельеф (~2.2m холмы), кусты, папоротники, ветки, пни, стволы |
| 2 | `ReserveValleyUpgrade` | Густая долина и река |
| 3 | `WorkstationDressing` | Столы башен: рация, карта, лампа, термос, бинокль (по референсам) |
| 4 | `ReserveHardwareDetail` | Оборудование башен и придорожные здания |
| 5 | `ReserveQualityUpgrade` | PBR-материалы поверхностей (PolyHaven) |
| 6 | `ReserveCinematicArt` | Кинематографическое освещение и арт |
| 7 | `ReserveWildlifePopulation` | Животные (лось, кабан, лиса) → треки на карте у Башни Б |

## Аудит P4 — итог (всё реализовано):

- **SurveillanceMonitor.cs** — 10 CCTV-каналов, HD 1280×720, панорама башни
- **SecurityDashboard.cs** — 9 страниц мониторинга, все 9 секторов на карте
- **OperationsConsole.cs** — меню [Карта/Журнал/Прожектора/Бригады/Время], 2 монитора
- **BrigadePortraits.cs** — портреты бригад рендерятся из сцены через RenderTexture
- **ReserveCoopSession.cs** — TCP-кооп Version=6, Север=хост, Юг=клиент
- **ReserveSectors.cs** — 9 стабильных ID секторов
- **DispatcherRadio.cs** — радиосвязь между башнями
---

## Archived Session State: 20261211_020959
# Active Session State — The Last Watch / P4 финальный проход

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-11
**Branch:** main
**Current task:** P8 написан — густой непроходимый лес (80k деревьев + 5× подлесок + покрытие земли)
**Next step:** Запустить в Unity Editor: P1→P2→P3→P4→P6→P7→P8→Build
**Blocked on:** Unity Editor должен быть открыт
**Build status:** ✅ macOS build SUCCESS (exit 0) — ~/Desktop/The Last Watch.app обновлён с P0
**P5 files:** PatrolUnit.cs, Incident.cs, PatrolSpecialization.cs, OperationsConsole.cs, PatrolTeamPicker.cs, OperationsUi.cs, SituationPanelController.cs, IncidentWaveController.cs
**P6 files:** P6_SceneWiring.cs (NightVolume+WindDriver+Weather), P6_AmbienceSetup.cs (9 CC0 clips), P6_ApplyAll.cs
<!-- /CHECKPOINT -->

---

## Порядок запуска в Unity Editor (всё одним разом):

1. **Tools → The Last Watch → P0 — Apply ALL** (AO + Occlusion + Pipeline) — если ещё не запущен
2. **Tools → The Last Watch → P1 — Night Color Grading**
3. **Tools → The Last Watch → P1 — LOD for props**
4. **Tools → The Last Watch → P2 — Apply ALL**
5. **Tools → The Last Watch → P3 — Apply ALL**
6. **Tools → The Last Watch → P4 — Apply ALL (Forest + Desks + Quality)**
7. **Tools → The Last Watch → P4 — Build macOS** (или «Apply ALL + Build macOS»)

## Что делает P4_ApplyAll.cs (7 шагов):

| Шаг | Скрипт | Что делает |
|---|---|---|
| 1 | `ForestUnderstoryPass` | Рельеф (~2.2m холмы), кусты, папоротники, ветки, пни, стволы |
| 2 | `ReserveValleyUpgrade` | Густая долина и река |
| 3 | `WorkstationDressing` | Столы башен: рация, карта, лампа, термос, бинокль (по референсам) |
| 4 | `ReserveHardwareDetail` | Оборудование башен и придорожные здания |
| 5 | `ReserveQualityUpgrade` | PBR-материалы поверхностей (PolyHaven) |
| 6 | `ReserveCinematicArt` | Кинематографическое освещение и арт |
| 7 | `ReserveWildlifePopulation` | Животные (лось, кабан, лиса) → треки на карте у Башни Б |

## Аудит P4 — итог (всё реализовано):

- **SurveillanceMonitor.cs** — 10 CCTV-каналов, HD 1280×720, панорама башни
- **SecurityDashboard.cs** — 9 страниц мониторинга, все 9 секторов на карте
- **OperationsConsole.cs** — меню [Карта/Журнал/Прожектора/Бригады/Время], 2 монитора
- **BrigadePortraits.cs** — портреты бригад рендерятся из сцены через RenderTexture
- **ReserveCoopSession.cs** — TCP-кооп Version=6, Север=хост, Юг=клиент
- **ReserveSectors.cs** — 9 стабильных ID секторов
- **DispatcherRadio.cs** — радиосвязь между башнями
---

## Archived Session State: 20261211_022214
# Active Session State — The Last Watch / P4 финальный проход

<!-- STATUS -->
Epic:
Feature:
Task:
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-11
**Branch:** main
**Current task:** P9 написан — Atmospheric Life (частицы листьев/пыльцы/светлячков + detail distance 100m)
**Next step:** Запустить в Unity Editor: P1→P2→P3→P4→P6→P7→P8→P9→Build
**Blocked on:** Unity Editor должен быть открыт
**Build status:** ✅ macOS build SUCCESS (exit 0) — ~/Desktop/The Last Watch.app обновлён с P0
**P5 files:** PatrolUnit.cs, Incident.cs, PatrolSpecialization.cs, OperationsConsole.cs, PatrolTeamPicker.cs, OperationsUi.cs, SituationPanelController.cs, IncidentWaveController.cs
**P6 files:** P6_SceneWiring.cs (NightVolume+WindDriver+Weather), P6_AmbienceSetup.cs (9 CC0 clips), P6_ApplyAll.cs
<!-- /CHECKPOINT -->

---

## Порядок запуска в Unity Editor (всё одним разом):

1. **Tools → The Last Watch → P0 — Apply ALL** (AO + Occlusion + Pipeline) — если ещё не запущен
2. **Tools → The Last Watch → P1 — Night Color Grading**
3. **Tools → The Last Watch → P1 — LOD for props**
4. **Tools → The Last Watch → P2 — Apply ALL**
5. **Tools → The Last Watch → P3 — Apply ALL**
6. **Tools → The Last Watch → P4 — Apply ALL (Forest + Desks + Quality)**
7. **Tools → The Last Watch → P4 — Build macOS** (или «Apply ALL + Build macOS»)

## Что делает P4_ApplyAll.cs (7 шагов):

| Шаг | Скрипт | Что делает |
|---|---|---|
| 1 | `ForestUnderstoryPass` | Рельеф (~2.2m холмы), кусты, папоротники, ветки, пни, стволы |
| 2 | `ReserveValleyUpgrade` | Густая долина и река |
| 3 | `WorkstationDressing` | Столы башен: рация, карта, лампа, термос, бинокль (по референсам) |
| 4 | `ReserveHardwareDetail` | Оборудование башен и придорожные здания |
| 5 | `ReserveQualityUpgrade` | PBR-материалы поверхностей (PolyHaven) |
| 6 | `ReserveCinematicArt` | Кинематографическое освещение и арт |
| 7 | `ReserveWildlifePopulation` | Животные (лось, кабан, лиса) → треки на карте у Башни Б |

## Аудит P4 — итог (всё реализовано):

- **SurveillanceMonitor.cs** — 10 CCTV-каналов, HD 1280×720, панорама башни
- **SecurityDashboard.cs** — 9 страниц мониторинга, все 9 секторов на карте
- **OperationsConsole.cs** — меню [Карта/Журнал/Прожектора/Бригады/Время], 2 монитора
- **BrigadePortraits.cs** — портреты бригад рендерятся из сцены через RenderTexture
- **ReserveCoopSession.cs** — TCP-кооп Version=6, Север=хост, Юг=клиент
- **ReserveSectors.cs** — 9 стабильных ID секторов
- **DispatcherRadio.cs** — радиосвязь между башнями
---

## Session End: 20261211_022602
### Uncommitted Changes
Assets/Project/Core/Domain/Incident.cs
Assets/Project/Core/Domain/PatrolSpecialization.cs
Assets/Project/Core/Domain/PatrolUnit.cs
Assets/Project/Networking/Bootstrap/IncidentWaveController.cs
Assets/Project/Networking/Bootstrap/OperationsConsole.cs
Assets/Project/Networking/Bootstrap/OperationsUi.cs
Assets/Project/Networking/Bootstrap/PatrolTeamPicker.cs
Assets/Project/Networking/Bootstrap/ReserveFog.cs
Assets/Project/Networking/Bootstrap/ReserveWeather.cs
Assets/Project/Networking/Bootstrap/SituationPanelController.cs
Assets/Settings/LastWatch/ReserveFoliage.shader
Assets/Settings/LastWatch/ReserveFreshwater.shader
Assets/TheLastWatcher/Generated/Materials/Roadside_AgedZinc.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_Foundation.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_OxideRed.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_SmokedGlazing.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredBrick.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredCedar.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredGraphite.mat
Assets/TheLastWatcher/Generated/Materials/WS_ConsoleFace.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedAmber.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedGreen.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedOff.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedRed.mat
Assets/TheLastWatcher/Generated/Materials/WS_RedSegment.mat
production/session-logs/.active-state.hash
production/session-logs/compaction-log.txt
production/session-logs/session-log.md
production/session-state/active.md
---

## Session End: 20261211_023052
### Uncommitted Changes
Assets/Project/Core/Domain/Incident.cs
Assets/Project/Core/Domain/PatrolSpecialization.cs
Assets/Project/Core/Domain/PatrolUnit.cs
Assets/Project/Networking/Bootstrap/IncidentWaveController.cs
Assets/Project/Networking/Bootstrap/OperationsConsole.cs
Assets/Project/Networking/Bootstrap/OperationsUi.cs
Assets/Project/Networking/Bootstrap/PatrolTeamPicker.cs
Assets/Project/Networking/Bootstrap/ReserveFog.cs
Assets/Project/Networking/Bootstrap/ReserveWeather.cs
Assets/Project/Networking/Bootstrap/SituationPanelController.cs
Assets/Scenes/LastWatchPrototype.unity
Assets/Settings/LastWatch/ReserveFoliage.shader
Assets/Settings/LastWatch/ReserveFreshwater.shader
Assets/TheLastWatcher/Generated/Materials/Roadside_AgedZinc.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_Foundation.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_OxideRed.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_SmokedGlazing.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredBrick.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredCedar.mat
Assets/TheLastWatcher/Generated/Materials/Roadside_WeatheredGraphite.mat
Assets/TheLastWatcher/Generated/Materials/WS_ConsoleFace.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedAmber.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedGreen.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedOff.mat
Assets/TheLastWatcher/Generated/Materials/WS_LedRed.mat
Assets/TheLastWatcher/Generated/Materials/WS_RedSegment.mat
Assets/TheLastWatcher/Generated/Terrain/NorthernValleys_ValleyTerrain.asset
production/session-logs/.active-state.hash
production/session-logs/compaction-log.txt
production/session-logs/session-log.md
production/session-state/active.md
---

## Archived Session State: 20261215_142103
# Active Session State — The Last Watch

<!-- STATUS -->
Epic: Autonomous Stabilization & Feature Pass
Feature: Bugfixes + Hunter Roster + Thermal CCTV + Shift Outcome + macOS Build
Task: Complete
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-11
**Branch:** main
**Current task:** Автономная доработка, тестирование и сборка macOS завершены
**Next step:** Готово к тестированию игроком в `/Users/nozim/Desktop/The Last Watch.app`
**Blocked on:** None
**Build status:** ✅ macOS build SUCCESS (511.2 MB, 0 errors) — `/Users/nozim/Desktop/The Last Watch.app` обновлён из staging `Builds/macOS/The Last Watch.app`
**Tests:** ✅ EditMode 92/92 PASS · ✅ PlayMode 18/18 PASS
**Report:** `REPORT.md`, `docs/TZ-AUTONOMOUS-PLAN.md`
<!-- /CHECKPOINT -->
---

## Session End: 20261215_142103
### Uncommitted Changes
Assets/Project/Networking/Bootstrap/FollowMainCamera.cs
Assets/Project/Networking/Bootstrap/LocalizedLabel.cs
Assets/Project/Networking/Bootstrap/OperationsConsole.cs
Assets/Project/Networking/Bootstrap/OperationsUi.cs
Assets/Project/Networking/Bootstrap/ReserveAtmosphere.cs
Assets/Project/Networking/Bootstrap/ReserveFoveatedRenderer.cs
Assets/Project/Networking/Bootstrap/SurveillanceMonitor.cs
Assets/Settings/UniversalRP.asset
ProjectSettings/ProjectSettings.asset
---

## Session End: 20261215_143328
### Uncommitted Changes
Assets/Project/Networking/Bootstrap/Editor/Tests/TheLastWatch.Bootstrap.Editor.Tests.asmdef
Assets/Project/Networking/Bootstrap/FollowMainCamera.cs
Assets/Project/Networking/Bootstrap/LocalizationManager.cs
Assets/Project/Networking/Bootstrap/LocalizedLabel.cs
Assets/Project/Networking/Bootstrap/OperationsConsole.cs
Assets/Project/Networking/Bootstrap/OperationsUi.cs
Assets/Project/Networking/Bootstrap/OperationsWorkspace.cs
Assets/Project/Networking/Bootstrap/ReserveAtmosphere.cs
Assets/Project/Networking/Bootstrap/ReserveFoveatedRenderer.cs
Assets/Project/Networking/Bootstrap/Resources/Localization/en.json
Assets/Project/Networking/Bootstrap/Resources/Localization/ru.json
Assets/Project/Networking/Bootstrap/SecurityDashboard.cs
Assets/Project/Networking/Bootstrap/SurveillanceMonitor.cs
Assets/Project/Networking/Bootstrap/Tests/CompositionRootPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/DispatcherIntegrationPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/FloodPlayTests.cs
Assets/Project/Networking/Bootstrap/Tests/LocalizationPlayTests.cs
Assets/Settings/UniversalRP.asset
production/session-logs/.active-state.hash
production/session-logs/.session-end.hash
production/session-logs/session-log.md
---

## Archived Session State: 20261215_144039
# Active Session State — The Last Watch

<!-- STATUS -->
Epic: UI/UX redesign (roadmap: задачи 0–11, утверждён 2026-12-15)
Feature: Задача 1 — шрифты и базовые стили
Task: Complete — ждёт подтверждения пользователя перед задачей 2
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-15
**Branch:** main (не закоммичено: WIP прошлой попытки + задача 1)
**Done:** TypeScale/Spacing в OperationsUi.cs, Label snap, настоящие начертания вместо faux bold, шрифтовой sweep сцены в LocalizationManager.BindScene, «Назад» = secondary, капс кнопок/заголовков → обычный регистр (ru/en, 32 ключа), тесты DesignSystemTests.
**Next step:** Задача 2 — главное меню и вход в смену
**Tests:** EditMode 123/123 · PlayMode 17/28 — те же 11 падений на чистом HEAD 5f613d4 (до-существующие, коммит «Change map»)
**Build:** macOS staging 515.4 MB OK → `/Users/nozim/Desktop/The Last Watch.app` обновлён и запущен
**Evidence:** production/qa/evidence/ui-task-01/
**Open decisions:** тепловизор в CCTV вышки А (ТЗ п.9 против), трек оптимизации CCTV — после UI
<!-- /CHECKPOINT -->
---

## Session End: 20261215_144039
### Uncommitted Changes
Assets/Project/Networking/Bootstrap/Editor/Tests/TheLastWatch.Bootstrap.Editor.Tests.asmdef
Assets/Project/Networking/Bootstrap/FollowMainCamera.cs
Assets/Project/Networking/Bootstrap/LocalizationManager.cs
Assets/Project/Networking/Bootstrap/LocalizedLabel.cs
Assets/Project/Networking/Bootstrap/OperationsConsole.cs
Assets/Project/Networking/Bootstrap/OperationsUi.cs
Assets/Project/Networking/Bootstrap/OperationsWorkspace.cs
Assets/Project/Networking/Bootstrap/ReserveAtmosphere.cs
Assets/Project/Networking/Bootstrap/ReserveFoveatedRenderer.cs
Assets/Project/Networking/Bootstrap/Resources/Localization/en.json
Assets/Project/Networking/Bootstrap/Resources/Localization/ru.json
Assets/Project/Networking/Bootstrap/SecurityDashboard.cs
Assets/Project/Networking/Bootstrap/SurveillanceMonitor.cs
Assets/Project/Networking/Bootstrap/Tests/CompositionRootPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/DispatcherIntegrationPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/FloodPlayTests.cs
Assets/Project/Networking/Bootstrap/Tests/LocalizationPlayTests.cs
Assets/Settings/UniversalRP.asset
ProjectSettings/ProjectSettings.asset
production/session-logs/.active-state.hash
production/session-logs/.session-end.hash
production/session-logs/session-log.md
production/session-state/active.md
---

## Archived Session State: 20261215_145645
# Active Session State — The Last Watch

<!-- STATUS -->
Epic: UI/UX redesign (roadmap: задачи 0–11, утверждён 2026-12-15)
Feature: Задача 2 — главное меню и вход в смену
Task: Complete — ждёт подтверждения пользователя перед задачей 3
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-15
**Branch:** main (не закоммичено: WIP прошлой попытки + задача 1)
**Done:** TypeScale/Spacing в OperationsUi.cs, Label snap, настоящие начертания вместо faux bold, шрифтовой sweep сцены в LocalizationManager.BindScene, «Назад» = secondary, капс кнопок/заголовков → обычный регистр (ru/en, 32 ключа), тесты DesignSystemTests.
**Task 2 done:** лобби = карточки поста + «Начать смену» (Enter) + тихий список; док с часами удалён; fade-in мира; LobbyPlayTests.
**Next step:** Задача 3 — настройки (вкладки, пресеты)
**Tests:** EditMode 123/123 · PlayMode 17/28 — те же 11 падений на чистом HEAD 5f613d4 (до-существующие, коммит «Change map»)
**Build:** macOS staging 515.4 MB OK → `/Users/nozim/Desktop/The Last Watch.app` обновлён и запущен
**Evidence:** production/qa/evidence/ui-task-01/, ui-task-02/
**Open decisions:** тепловизор в CCTV вышки А (ТЗ п.9 против), трек оптимизации CCTV — после UI
<!-- /CHECKPOINT -->
---

## Archived Session State: 20261215_152510
# Active Session State — The Last Watch

<!-- STATUS -->
Epic: UI/UX redesign (roadmap: задачи 0–11, утверждён 2026-12-15)
Feature: Задача 3 — настройки
Task: Complete — ждёт подтверждения пользователя перед задачей 4
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-15
**Branch:** main (не закоммичено: WIP прошлой попытки + задача 1)
**Done:** TypeScale/Spacing в OperationsUi.cs, Label snap, настоящие начертания вместо faux bold, шрифтовой sweep сцены в LocalizationManager.BindScene, «Назад» = secondary, капс кнопок/заголовков → обычный регистр (ru/en, 32 ключа), тесты DesignSystemTests.
**Task 2 done:** лобби = карточки поста + «Начать смену» (Enter) + тихий список; док с часами удалён; fade-in мира; LobbyPlayTests.
**Task 3 done:** модальное окно 660×460, вкладки Игра/Графика/Звук/Управление, пресеты качества, полный экран/окно, общая громкость (ReserveMasterVolume), сетка клавиш, журнал в том же окне, Esc закрывает попап; SettingsPlayTests.
**Known test pollution:** после падения старого PlayThroughAndRestore смена в тестах не стартует → LobbyPlayTests падает только в полном наборе (как и старый LocalizationPlayTests); по отдельности 3/3 зелёные.
**Next step:** Задача 4 — HUD при ходьбе
**Tests:** EditMode 123/123 · PlayMode 17/28 — те же 11 падений на чистом HEAD 5f613d4 (до-существующие, коммит «Change map»)
**Build:** macOS staging 515.4 MB OK → `/Users/nozim/Desktop/The Last Watch.app` обновлён и запущен
**Evidence:** production/qa/evidence/ui-task-01/, ui-task-02/, ui-task-03/
**Open decisions:** тепловизор в CCTV вышки А (ТЗ п.9 против), трек оптимизации CCTV — после UI
<!-- /CHECKPOINT -->
---

## Session End: 20261215_152510
### Uncommitted Changes
Assets/Project/Networking/Bootstrap/Editor/Tests/TheLastWatch.Bootstrap.Editor.Tests.asmdef
Assets/Project/Networking/Bootstrap/FollowMainCamera.cs
Assets/Project/Networking/Bootstrap/LocalizationManager.cs
Assets/Project/Networking/Bootstrap/LocalizedLabel.cs
Assets/Project/Networking/Bootstrap/OperationsConsole.cs
Assets/Project/Networking/Bootstrap/OperationsUi.cs
Assets/Project/Networking/Bootstrap/OperationsWorkspace.cs
Assets/Project/Networking/Bootstrap/ReserveAtmosphere.cs
Assets/Project/Networking/Bootstrap/ReserveFoveatedRenderer.cs
Assets/Project/Networking/Bootstrap/Resources/Localization/en.json
Assets/Project/Networking/Bootstrap/Resources/Localization/ru.json
Assets/Project/Networking/Bootstrap/SecurityDashboard.cs
Assets/Project/Networking/Bootstrap/SurveillanceMonitor.cs
Assets/Project/Networking/Bootstrap/Tests/CompositionRootPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/DispatcherIntegrationPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/FloodPlayTests.cs
Assets/Project/Networking/Bootstrap/Tests/LocalizationPlayTests.cs
Assets/Project/Networking/Bootstrap/Tests/TheLastWatch.Bootstrap.PlayMode.Tests.asmdef
Assets/Settings/UniversalRP.asset
production/session-logs/.active-state.hash
production/session-logs/.session-end.hash
production/session-logs/session-log.md
production/session-state/active.md
---

## Archived Session State: 20261215_160023
# Active Session State — The Last Watch

<!-- STATUS -->
Epic: UI/UX redesign (roadmap: задачи 0–11, утверждён 2026-12-15)
Feature: Задача 4 — HUD при ходьбе
Task: Complete — ждёт подтверждения пользователя перед задачей 5
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-15
**Branch:** main (не закоммичено: WIP прошлой попытки + задача 1)
**Done:** TypeScale/Spacing в OperationsUi.cs, Label snap, настоящие начертания вместо faux bold, шрифтовой sweep сцены в LocalizationManager.BindScene, «Назад» = secondary, капс кнопок/заголовков → обычный регистр (ru/en, 32 ключа), тесты DesignSystemTests.
**Task 2 done:** лобби = карточки поста + «Начать смену» (Enter) + тихий список; док с часами удалён; fade-in мира; LobbyPlayTests.
**Task 3 done:** модальное окно 660×460, вкладки Игра/Графика/Звук/Управление, пресеты качества, полный экран/окно, общая громкость (ReserveMasterVolume), сетка клавиш, журнал в том же окне, Esc закрывает попап; SettingsPlayTests.
**Task 4 done:** OperationsConsole.WalkingHud.cs (partial): подсказка «клавиша + действие» (стол: «Сесть за пульт», за столом на общем виде: «Встать», на мониторе скрыта; бинокль: «Опустить бинокль»), панель V/U удалена, подсказки клавиш (WASD/U/V/Esc) 6 с при начале ходьбы (≤3 раз за запуск), уведомления рации (DispatcherRadio.MessageSerial/LatestFrom/LatestBody) 6 с, приёмник T повторяет последнее; WalkingHudPlayTests.
**Known test pollution:** после падения старого PlayThroughAndRestore смена в тестах не стартует → LobbyPlayTests падает только в полном наборе (как и старый LocalizationPlayTests); по отдельности 3/3 зелёные.
**Next step:** Задача 5 — оболочка терминала (убрать «Управление сеансом» и шаг выбора монитора, один Esc назад)
**Tests:** EditMode 123/123 · PlayMode 20/31 (задача 4: падения ровно = 11 базовых) · ранее 17/28 — те же 11 падений на чистом HEAD 5f613d4 (до-существующие, коммит «Change map»)
**Build:** macOS staging 515.4 MB OK → `/Users/nozim/Desktop/The Last Watch.app` обновлён и запущен
**Evidence:** production/qa/evidence/ui-task-01/ … ui-task-04/
**Open decisions:** тепловизор в CCTV вышки А (ТЗ п.9 против), трек оптимизации CCTV — после UI
<!-- /CHECKPOINT -->
---

## Session End: 20261215_160023
### Uncommitted Changes
Assets/Project/Networking/Bootstrap/DispatcherRadio.cs
Assets/Project/Networking/Bootstrap/Editor/Tests/TheLastWatch.Bootstrap.Editor.Tests.asmdef
Assets/Project/Networking/Bootstrap/FollowMainCamera.cs
Assets/Project/Networking/Bootstrap/LocalizationManager.cs
Assets/Project/Networking/Bootstrap/LocalizedLabel.cs
Assets/Project/Networking/Bootstrap/OperationsConsole.cs
Assets/Project/Networking/Bootstrap/OperationsUi.cs
Assets/Project/Networking/Bootstrap/OperationsWorkspace.cs
Assets/Project/Networking/Bootstrap/ReserveAtmosphere.cs
Assets/Project/Networking/Bootstrap/ReserveFoveatedRenderer.cs
Assets/Project/Networking/Bootstrap/Resources/Localization/en.json
Assets/Project/Networking/Bootstrap/Resources/Localization/ru.json
Assets/Project/Networking/Bootstrap/SecurityDashboard.cs
Assets/Project/Networking/Bootstrap/SurveillanceMonitor.cs
Assets/Project/Networking/Bootstrap/Tests/CompositionRootPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/DispatcherIntegrationPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/FloodPlayTests.cs
Assets/Project/Networking/Bootstrap/Tests/LocalizationPlayTests.cs
Assets/Project/Networking/Bootstrap/Tests/ReservePerformancePlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/TheLastWatch.Bootstrap.PlayMode.Tests.asmdef
Assets/Project/Networking/Bootstrap/TowerPlayerController.cs
Assets/Settings/UniversalRP.asset
ProjectSettings/ProjectSettings.asset
production/session-logs/.active-state.hash
production/session-logs/.session-end.hash
production/session-logs/compaction-log.txt
production/session-logs/session-log.md
production/session-state/active.md
---

## Archived Session State: 20261215_163436
# Active Session State — The Last Watch

<!-- STATUS -->
Epic: UI/UX redesign (roadmap: задачи 0–11, утверждён 2026-12-15)
Feature: Задача 5 — оболочка терминала
Task: Complete — ждёт подтверждения пользователя перед задачей 6
<!-- /STATUS -->

<!-- CHECKPOINT -->
**Updated:** 2026-12-15
**Branch:** main (не закоммичено: WIP прошлой попытки + задача 1)
**Done:** TypeScale/Spacing в OperationsUi.cs, Label snap, настоящие начертания вместо faux bold, шрифтовой sweep сцены в LocalizationManager.BindScene, «Назад» = secondary, капс кнопок/заголовков → обычный регистр (ru/en, 32 ключа), тесты DesignSystemTests.
**Task 2 done:** лобби = карточки поста + «Начать смену» (Enter) + тихий список; док с часами удалён; fade-in мира; LobbyPlayTests.
**Task 3 done:** модальное окно 660×460, вкладки Игра/Графика/Звук/Управление, пресеты качества, полный экран/окно, общая громкость (ReserveMasterVolume), сетка клавиш, журнал в том же окне, Esc закрывает попап; SettingsPlayTests.
**Task 4 done:** OperationsConsole.WalkingHud.cs (partial): подсказка «клавиша + действие» (стол: «Сесть за пульт», за столом на общем виде: «Встать», на мониторе скрыта; бинокль: «Опустить бинокль»), панель V/U удалена, подсказки клавиш (WASD/U/V/Esc) 6 с при начале ходьбы (≤3 раз за запуск), уведомления рации (DispatcherRadio.MessageSerial/LatestFrom/LatestBody) 6 с, приёмник T повторяет последнее; WalkingHudPlayTests.
**Task 5 done:** сел → сразу домашний экран монитора 1 (EnterDesk), Q = другой монитор, E = встать всегда, Esc = назад, на домашнем экране = меню; панель «Управление сеансом» → ряд клавиш (OperationsUi.KeyHints/DeskKeys); День/Дождь убраны из UI; «Сменить пост» в паузе; «Пульт Esc» → «Назад Esc»; ShowMonitorChooser только для бенчмарка/захвата; уведомление рации за пультом справа внизу. Fix: ObservationPanelController ищет root в своей сцене (регресс-тест SceneBindingPlayTests, красный до фикса). Тесты: TerminalShellPlayTests; помощник ClickDeskDisplay → FocusDeskMonitor.
**Known test pollution:** после падения старого PlayThroughAndRestore смена в тестах не стартует → LobbyPlayTests падает только в полном наборе (как и старый LocalizationPlayTests); по отдельности 3/3 зелёные.
**Next step:** Задача 6 — монитор A1 (карта 9 секторов, список инцидентов с цветами приоритета, карточки бригад, причина на неактивных кнопках). Замечено: у вышки Б на правом мониторе CCTV — против ТЗ п.13 (задача 8).
**Tests:** EditMode 123/123 · PlayMode 22/33 (задача 5: падения ровно = 11 базовых) · ранее 17/28 — те же 11 падений на чистом HEAD 5f613d4 (до-существующие, коммит «Change map»)
**Build:** macOS staging 515.4 MB OK → `/Users/nozim/Desktop/The Last Watch.app` обновлён и запущен
**Evidence:** production/qa/evidence/ui-task-01/ … ui-task-05/
**Open decisions:** тепловизор в CCTV вышки А (ТЗ п.9 против), трек оптимизации CCTV — после UI
<!-- /CHECKPOINT -->
---

## Session End: 20261215_163436
### Uncommitted Changes
Assets/Project/Networking/Bootstrap/DispatcherRadio.cs
Assets/Project/Networking/Bootstrap/Editor/Tests/TheLastWatch.Bootstrap.Editor.Tests.asmdef
Assets/Project/Networking/Bootstrap/FollowMainCamera.cs
Assets/Project/Networking/Bootstrap/LocalizationManager.cs
Assets/Project/Networking/Bootstrap/LocalizedLabel.cs
Assets/Project/Networking/Bootstrap/ObservationPanelController.cs
Assets/Project/Networking/Bootstrap/OperationsConsole.cs
Assets/Project/Networking/Bootstrap/OperationsUi.cs
Assets/Project/Networking/Bootstrap/OperationsWorkspace.cs
Assets/Project/Networking/Bootstrap/ReserveAtmosphere.cs
Assets/Project/Networking/Bootstrap/ReserveFoveatedRenderer.cs
Assets/Project/Networking/Bootstrap/Resources/Localization/en.json
Assets/Project/Networking/Bootstrap/Resources/Localization/ru.json
Assets/Project/Networking/Bootstrap/SecurityDashboard.cs
Assets/Project/Networking/Bootstrap/SurveillanceMonitor.cs
Assets/Project/Networking/Bootstrap/Tests/CompositionRootPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/DispatcherIntegrationPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/FloodPlayTests.cs
Assets/Project/Networking/Bootstrap/Tests/LocalizationPlayTests.cs
Assets/Project/Networking/Bootstrap/Tests/ReservePerformancePlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/TheLastWatch.Bootstrap.PlayMode.Tests.asmdef
Assets/Project/Networking/Bootstrap/TowerPlayerController.cs
Assets/Settings/UniversalRP.asset
production/session-logs/.active-state.hash
production/session-logs/.session-end.hash
production/session-logs/compaction-log.txt
production/session-logs/session-log.md
production/session-state/active.md
---

## Archived Session State: 20261215_175635
# Active Session State — The Last Watch

<!-- STATUS -->
Epic: UI/UX redesign (roadmap: задачи 0–11, утверждён 2026-12-15)
Feature: Задача 6 — монитор A1
Task: Complete — ждёт подтверждения пользователя перед задачей 7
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
**Known test pollution:** после падения старого PlayThroughAndRestore смена в тестах не стартует → LobbyPlayTests падает только в полном наборе (как и старый LocalizationPlayTests); по отдельности 3/3 зелёные.
**Next step:** Задача 7 — монитор A2 CCTV (ровная сетка, без pillarbox, OSD КАМ/сектор/● REC/таймкод). Замечено: у вышки Б на правом мониторе CCTV — против ТЗ п.13 (задача 8).
**Tests:** EditMode 123/123 · PlayMode 23/34 (задача 6: падения ровно = 11 базовых) · ранее 17/28 — те же 11 падений на чистом HEAD 5f613d4 (до-существующие, коммит «Change map»)
**Build:** macOS staging 515.4 MB OK → `/Users/nozim/Desktop/The Last Watch.app` обновлён и запущен
**Evidence:** production/qa/evidence/ui-task-01/ … ui-task-06/
**Open decisions:** тепловизор в CCTV вышки А (ТЗ п.9 против), трек оптимизации CCTV — после UI
<!-- /CHECKPOINT -->
---

## Archived Session State: 20261215_184237
# Active Session State — The Last Watch

<!-- STATUS -->
Epic: UI/UX redesign (roadmap: задачи 0–11, утверждён 2026-12-15)
Feature: Задача 7 — монитор A2 CCTV
Task: Complete — ждёт подтверждения пользователя перед задачей 8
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
**Known test pollution:** после падения старого PlayThroughAndRestore смена в тестах не стартует → LobbyPlayTests падает только в полном наборе (как и старый LocalizationPlayTests); по отдельности 3/3 зелёные.
**Next step:** Задача 8 — мониторы Б1/Б2 (убрать внутренние ID, у Б нет CCTV по ТЗ п.13). Замечено: у вышки Б на правом мониторе CCTV — против ТЗ п.13 (задача 8).
**Tests:** EditMode 123/123 · PlayMode 24/35 (задача 7: падения ровно = 11 базовых) · ранее 17/28 — те же 11 падений на чистом HEAD 5f613d4 (до-существующие, коммит «Change map»)
**Build:** macOS staging 515.4 MB OK → `/Users/nozim/Desktop/The Last Watch.app` обновлён и запущен
**Evidence:** production/qa/evidence/ui-task-01/ … ui-task-07/
**Open decisions:** тепловизор в CCTV вышки А (ТЗ п.9 против), трек оптимизации CCTV — после UI
<!-- /CHECKPOINT -->
---

## Session End: 20261215_185257
### Uncommitted Changes
Assets/Project/Networking/Bootstrap/DispatcherRadio.cs
Assets/Project/Networking/Bootstrap/Editor/Tests/TheLastWatch.Bootstrap.Editor.Tests.asmdef
Assets/Project/Networking/Bootstrap/FollowMainCamera.cs
Assets/Project/Networking/Bootstrap/LocalizationManager.cs
Assets/Project/Networking/Bootstrap/LocalizedLabel.cs
Assets/Project/Networking/Bootstrap/ObservationPanelController.cs
Assets/Project/Networking/Bootstrap/OperationsConsole.cs
Assets/Project/Networking/Bootstrap/OperationsUi.cs
Assets/Project/Networking/Bootstrap/OperationsWorkspace.cs
Assets/Project/Networking/Bootstrap/ReserveAtmosphere.cs
Assets/Project/Networking/Bootstrap/ReserveFoveatedRenderer.cs
Assets/Project/Networking/Bootstrap/Resources/Localization/en.json
Assets/Project/Networking/Bootstrap/Resources/Localization/ru.json
Assets/Project/Networking/Bootstrap/SecurityDashboard.cs
Assets/Project/Networking/Bootstrap/SurveillanceMonitor.cs
Assets/Project/Networking/Bootstrap/Tests/CompositionRootPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/DispatcherIntegrationPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/FloodPlayTests.cs
Assets/Project/Networking/Bootstrap/Tests/LocalizationPlayTests.cs
Assets/Project/Networking/Bootstrap/Tests/ReservePerformancePlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/TheLastWatch.Bootstrap.PlayMode.Tests.asmdef
Assets/Project/Networking/Bootstrap/TowerPlayerController.cs
Assets/Settings/UniversalRP.asset
ProjectSettings/ProjectSettings.asset
production/session-logs/.active-state.hash
production/session-logs/.session-end.hash
production/session-logs/compaction-log.txt
production/session-logs/session-log.md
production/session-state/active.md
---

## Archived Session State: 20261215_194653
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
---

## Session End: 20261215_194653
### Uncommitted Changes
Assets/Project/Networking/Bootstrap/DispatcherFlashlightPose.cs
Assets/Project/Networking/Bootstrap/DispatcherRadio.cs
Assets/Project/Networking/Bootstrap/DispatcherStations.cs
Assets/Project/Networking/Bootstrap/Editor/Tests/TheLastWatch.Bootstrap.Editor.Tests.asmdef
Assets/Project/Networking/Bootstrap/FollowMainCamera.cs
Assets/Project/Networking/Bootstrap/GameCompositionRoot.cs
Assets/Project/Networking/Bootstrap/LocalizationManager.cs
Assets/Project/Networking/Bootstrap/LocalizedLabel.cs
Assets/Project/Networking/Bootstrap/ObservationPanelController.cs
Assets/Project/Networking/Bootstrap/OperationsConsole.cs
Assets/Project/Networking/Bootstrap/OperationsUi.cs
Assets/Project/Networking/Bootstrap/OperationsWorkspace.cs
Assets/Project/Networking/Bootstrap/ReserveAtmosphere.cs
Assets/Project/Networking/Bootstrap/ReserveFoveatedRenderer.cs
Assets/Project/Networking/Bootstrap/Resources/Localization/en.json
Assets/Project/Networking/Bootstrap/Resources/Localization/ru.json
Assets/Project/Networking/Bootstrap/SecurityDashboard.cs
Assets/Project/Networking/Bootstrap/SurveillanceMonitor.cs
Assets/Project/Networking/Bootstrap/Tests/CompositionRootPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/DispatcherIntegrationPlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/FloodPlayTests.cs
Assets/Project/Networking/Bootstrap/Tests/LocalizationPlayTests.cs
Assets/Project/Networking/Bootstrap/Tests/ReservePerformancePlayModeTests.cs
Assets/Project/Networking/Bootstrap/Tests/TheLastWatch.Bootstrap.PlayMode.Tests.asmdef
Assets/Project/Networking/Bootstrap/TowerInteractionZone.cs
Assets/Project/Networking/Bootstrap/TowerPlayerController.cs
Assets/Settings/UniversalRP.asset
ProjectSettings/ProjectSettings.asset
production/session-logs/.active-state.hash
production/session-logs/.session-end.hash
production/session-logs/compaction-log.txt
production/session-logs/session-log.md
production/session-state/active.md
---

## Archived Session State: 20261215_210006
# Active Session State — The Last Watch

<!-- STATUS -->
Epic: UI/UX redesign (roadmap: задачи 0–11, утверждён 2026-12-15)
Feature: Вне дорожной карты — оптимизация производительности (фризы/FPS)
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
**Perf pass done (2026-12-15):** фризы 160–277 мс = компиляция Metal PSO (устаревшие трассы от 03.12). Новые трассы StreamingAssets/ReservePSO/*-2026-12-15.graphicsstate (workstation с туманом, workstation-clear, forest, cinematic; старые оставлены) → 1259 состояний, прогрев ~240 мс. Код: SetKeyPrompt не перемеряет текст без изменений, AttachDeskSurfaces кэширует терминал, UpdateOsd без массивов, щиток пропускает Apply в покое, ReserveWorldSigns пишет property block только при изменении. Инструмент: FrameHotspotProbe (dev-сборка, -probe-all-markers), бенчмарк -workstation-benchmark + фазы ходьбы, смены 75 с, ночь/дождь/блэкаут; TowerPlayerController.BenchmarkLook. Evidence: production/qa/evidence/performance-2026-12-15/. Осталось: ходьба GPU-bound ~14 мс (лес), p95 ночью 15.7 мс — решение по графике за пользователем; LINQ в SecurityDashboard.Refresh (5 Гц) не трогали. Тесты: EditMode 132/132; PlayMode 24/36 полный набор (11 базовых + SeatedKeys из-за загрязнения; изолированно 4/4 зелёные). Desktop app обновлён из Builds/macOS/20261215-155301-584, прежняя копия Builds/macOS/previous-desktop-20261215-perf.app.
**Known test pollution:** после падения старого PlayThroughAndRestore смена в тестах не стартует → LobbyPlayTests падает только в полном наборе (как и старый LocalizationPlayTests); по отдельности 3/3 зелёные.
**Next step:** Задача 8 — мониторы Б1/Б2 (убрать внутренние ID, у Б нет CCTV по ТЗ п.13). Замечено: у вышки Б на правом мониторе CCTV — против ТЗ п.13 (задача 8).
**Tests:** (аварийное питание) EditMode 132/132 · PlayMode 25/36 (11 базовых падений) · ранее EditMode 123/123 · PlayMode 24/35 (задача 7: падения ровно = 11 базовых) · ранее 17/28 — те же 11 падений на чистом HEAD 5f613d4 (до-существующие, коммит «Change map»)
**Build:** Builds/macOS/20261215-143852-165 OK (517 MB) → `/Users/nozim/Desktop/The Last Watch.app` обновлён и запущен; прежняя копия: Builds/macOS/previous-desktop-20261215-power.app
**Evidence:** production/qa/evidence/ui-task-01/ … ui-task-07/
**Open decisions:** тепловизор в CCTV вышки А (ТЗ п.9 против), трек оптимизации CCTV — после UI
<!-- /CHECKPOINT -->
---

## Session End: 20261215_210006
### Commits
b21eda9 change electricity
### Uncommitted Changes
Assets/Project/Networking/Bootstrap/EmergencyPowerPanel.cs
Assets/Project/Networking/Bootstrap/OperationsConsole.WalkingHud.cs
Assets/Project/Networking/Bootstrap/OperationsConsole.cs
Assets/Project/Networking/Bootstrap/ReserveForestRenderer.cs
Assets/Project/Networking/Bootstrap/ReserveWorldSigns.cs
Assets/Project/Networking/Bootstrap/SurveillanceMonitor.Wall.cs
Assets/Project/Networking/Bootstrap/TowerPlayerController.cs
production/session-state/active.md
---

