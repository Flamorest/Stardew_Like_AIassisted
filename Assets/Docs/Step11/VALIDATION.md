# Step11 Editor / API 验证

Unity 6000.3.6f1 / 2026-10-24 01:39:12Z UTC

真实Grid/Tilemap/Collider原生查询和BFS数据，移动/输入另见Play报告。

- PASS: Exactly4 movers on original NPC roots, original interaction/Profile identities
- PASS: Original four spawn poses/foot collider/renderers retained in Edit Mode
- PASS: Kinematic bodies keep original E collider and existing Default-layer player collisions
- PASS: Period boundaries include midnight in evening, morning starts06:00
- PASS: All4 directions have correct-person16x32 frames,16PPU and foot pivot: grandpa
- PASS: Home and3 distinct goals are clear and meaningfully separated: grandpa
- PASS: Reachable footprint-safe4-neighbour route within36s period: grandpa / 0
- PASS: Reachable footprint-safe4-neighbour route within36s period: grandpa / 1
- PASS: Reachable footprint-safe4-neighbour route within36s period: grandpa / 2
- PASS: All4 directions have correct-person16x32 frames,16PPU and foot pivot: grandma
- PASS: Home and3 distinct goals are clear and meaningfully separated: grandma
- PASS: Reachable footprint-safe4-neighbour route within36s period: grandma / 0
- PASS: Reachable footprint-safe4-neighbour route within36s period: grandma / 1
- PASS: Reachable footprint-safe4-neighbour route within36s period: grandma / 2
- PASS: All4 directions have correct-person16x32 frames,16PPU and foot pivot: granddaughter_a
- PASS: Home and3 distinct goals are clear and meaningfully separated: granddaughter_a
- PASS: Reachable footprint-safe4-neighbour route within36s period: granddaughter_a / 0
- PASS: Reachable footprint-safe4-neighbour route within36s period: granddaughter_a / 1
- PASS: Reachable footprint-safe4-neighbour route within36s period: granddaughter_a / 2
- PASS: All4 directions have correct-person16x32 frames,16PPU and foot pivot: granddaughter_b
- PASS: Home and3 distinct goals are clear and meaningfully separated: granddaughter_b
- PASS: Reachable footprint-safe4-neighbour route within36s period: granddaughter_b / 0
- PASS: Reachable footprint-safe4-neighbour route within36s period: granddaughter_b / 1
- PASS: Reachable footprint-safe4-neighbour route within36s period: granddaughter_b / 2
- PASS: Water/pond and out-of-bounds are never paths
- PASS: Actual house/fishshop/farmhouse/fence/trunk/stone/ore solids reject NPC footprint
- PASS: Explicit board surface is walkable even where ground tile is absent
- PASS: No-collider sea still rejected by real tile surface rule
- PASS: Shore footprint rejects body overhang, not just centre point
- PASS: BFS routes around actual BeachHome instead of straight through it
- PASS: Blocked goal and isolated water return an empty path
- PASS: Next path query sees a cleared resource collider without map rebake
- PASS: Business entrances stay clear of all configured standing goals
- PASS: Original shared UI/time/economy/field/resources retained
- PASS: Setup twice preserves edited speed/FPS/home/goal/body settings
- PASS: Setup adds no duplicates and preserves original pose/collider/renderer/Profile
