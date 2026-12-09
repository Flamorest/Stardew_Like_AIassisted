# Step14 Editor / API 验证

Unity 6000.3.6f1 / 2026-10-24 06:24:43Z UTC

Editor 原生配置/素材/碰撞检查；Play中的API夹具结果追加在下方，真实输入另见PLAYMODE_VALIDATION。

- PASS: One WeatherSystem / SeasonalVisuals / WeatherVFX on main world
- PASS: Original player/camera/clock/wallet/EventSystem/4 NPCs/2 Canvases remain unique
- PASS: Explicit existing clock/farm/camera/interior references; no new input/time owner
- PASS: Default probabilities and seed; original clock rates/calendar untouched
- PASS: All4 exact derived sprites/importers/pivots: Grass
- PASS: All4 exact derived sprites/importers/pivots: GrassVariant
- PASS: All4 exact derived sprites/importers/pivots: PathNW
- PASS: All4 exact derived sprites/importers/pivots: PathN
- PASS: All4 exact derived sprites/importers/pivots: PathNE
- PASS: All4 exact derived sprites/importers/pivots: PathW
- PASS: All4 exact derived sprites/importers/pivots: Path
- PASS: All4 exact derived sprites/importers/pivots: PathE
- PASS: All4 exact derived sprites/importers/pivots: PathSW
- PASS: All4 exact derived sprites/importers/pivots: PathS
- PASS: All4 exact derived sprites/importers/pivots: PathSE
- PASS: All4 exact derived sprites/importers/pivots: Oak
- PASS: All4 exact derived sprites/importers/pivots: OakStump
- PASS: All4 exact derived sprites/importers/pivots: Pine
- PASS: All4 exact derived sprites/importers/pivots: PineStump
- PASS: All4 exact derived sprites/importers/pivots: Bush
- PASS: All4 exact derived sprites/importers/pivots: Farmhouse
- PASS: All4 exact derived sprites/importers/pivots: BeachHome
- PASS: All4 exact derived sprites/importers/pivots: FishShop
- PASS: 11 explicit tile sets and cached original prop references, whole/stump pairs
- PASS: All44 new tiles preserve collider type; soil/crops/deep water not mapped
- PASS: Shelter distinct safe land/clear original collider + routes from home and all3 sunny goals: grandpa
- PASS: Shelter outside three entrances with original NPC identity/profile/schedule: grandpa
- PASS: Shelter distinct safe land/clear original collider + routes from home and all3 sunny goals: grandma
- PASS: Shelter outside three entrances with original NPC identity/profile/schedule: grandma
- PASS: Shelter distinct safe land/clear original collider + routes from home and all3 sunny goals: granddaughter_a
- PASS: Shelter outside three entrances with original NPC identity/profile/schedule: granddaughter_a
- PASS: Shelter distinct safe land/clear original collider + routes from home and all3 sunny goals: granddaughter_b
- PASS: Shelter outside three entrances with original NPC identity/profile/schedule: granddaughter_b
- PASS: Bounded native particles, original camera untouched, HUD on original Canvas
- PASS: Repeated Setup preserves hand edited seed/probability/density/shelter/HUD and room bytes

## Play 内运行的 API / Editor 日期夹具（不是玩家输入）

- PASS: API initial date resolved once;50 same-date requests are idempotent with no event (frame 1)
- PASS: API3360 numeric dates repeat exactly; seasonal allowed weather, nontrivial rain/snow (frame 1)
- PASS: API Inspector probability0 produces all sunny (frame 1)
- PASS: API Inspector probability1 produces rain in3 seasons and snow in winter (frame 1)
- PASS: API seed changes daily sequence while remaining repeatable (frame 1)
- PASS: API boundary Spring28: one date resolution, zero Sunny->Sunny events, one seasonal apply and one plan/NPC (frame 1)
- PASS: API boundary Fall28: one date resolution, zero Sunny->Sunny events, one seasonal apply and one plan/NPC (frame 1)
- PASS: API boundary Winter28: one date resolution, zero Sunny->Sunny events, one seasonal apply and one plan/NPC (frame 1)
- PASS: API order0: dry yesterday gets NO growth from today's rain; settles wet once (frame 1)
- PASS: API order0: new till in rain wets immediately without growth (frame 1)
- PASS: API order0: yesterday rain grows once, Rain->Rain emits no event and remains wet (frame 1)
- PASS: API order0: rain yesterday grows once then Sunny dries (frame 1)
- PASS: API order0: sunny dry day has no growth (frame 1)
- PASS: API order1: dry yesterday gets NO growth from today's rain; settles wet once (frame 1)
- PASS: API order1: new till in rain wets immediately without growth (frame 1)
- PASS: API order1: yesterday rain grows once, Rain->Rain emits no event and remains wet (frame 1)
- PASS: API order1: rain yesterday grows once then Sunny dries (frame 1)
- PASS: API order1: sunny dry day has no growth (frame 1)
- PASS: API snow new day never waters; original off-season crops cleared; one resolution/plan (frame 1)
- PASS: API new winter till stays dry under snow (frame 1)
- PASS: API four real swaps preserve all tile coordinates/colors/transforms and prop positions (frame 2)
- PASS: API stump stays stump and removed resource never respawns across4 seasons (frame 2)
- PASS: API repeated same season does no work (frame 2)
- PASS: API current-day weather change replans once to4 shelters (frame 2)
- PASS: API Rain->Snow same destinations do not redundantly BFS (frame 2)
- PASS: API bad-weather evening uses original evening schedule (frame 2)
