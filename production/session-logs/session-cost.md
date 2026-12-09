# Session Subagent Cost

**Session:** `002080c1-4bd9-4241-bf53-5c3f282d9c17`  
**Updated:** 20261203_003418

Subagent spawns this session: **34**

| Agent | Spawns |
|-------|--------|
| ui-programmer | 12 |
| gameplay-programmer | 11 |
| network-programmer | 4 |
| engine-programmer | 3 |
| unity-ui-specialist | 2 |
| unity-specialist | 2 |

Each spawn is a fresh context window that re-reads its own inputs.
To reduce this: lower `modes.review_mode` (`/project-settings modes.review_mode=solo`)
or `modes.rigor` (`/project-settings modes.rigor=minimal`).
