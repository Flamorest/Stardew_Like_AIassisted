# Step16 原生配置/API验证

Unity 6000.3.6f1。只调用本步Setup，不重跑旧Builder/Setup。API夹具/跨季和边界另列，人工NOT TESTED。

- PASS: Unique original player/4NPC/2Canvas/1EventSystem
- PASS: 58 resource IDs,21 item IDs,4 quests remain unique
- PASS: Compact640x360 canvas; original PPU/pixel camera untouched
- PASS: Hint reuses original UI/forward interaction and does not raycast
- PASS: 2 explicit audio sources,8 assigned real AudioClips, no auto play
- PASS: Original rain/snow particle caps256/192
- PASS: Repeated Step16 Setup preserves UNSAVED hand UI/volume/inactive audio, all58IDs and3 room bytes
- PASS: Decor only: no collision;PPU16;under feet Farmhouse_Interior
- PASS: Native footprint BFS Farmhouse_Interior -> (168.50, 8.50)
- PASS: Native footprint BFS Farmhouse_Interior -> (162.50, 6.50)
- PASS: No indoor player/NPC/Canvas duplication Farmhouse_Interior
- PASS: Decor only: no collision;PPU16;under feet BeachShop_Interior
- PASS: Native footprint BFS BeachShop_Interior -> (235.50, 9.50)
- PASS: Native footprint BFS BeachShop_Interior -> (226.50, 9.50)
- PASS: Native footprint BFS BeachShop_Interior -> (243.50, 9.50)
- PASS: No indoor player/NPC/Canvas duplication BeachShop_Interior
- PASS: Decor only: no collision;PPU16;under feet BeachFamily_Interior
- PASS: Native footprint BFS BeachFamily_Interior -> (302.50, 4.50)
- PASS: Native footprint BFS BeachFamily_Interior -> (311.50, 6.50)
- PASS: Native footprint BFS BeachFamily_Interior -> (310.50, 10.50)
- PASS: Native footprint BFS BeachFamily_Interior -> (290.50, 7.50)
- PASS: Native footprint BFS BeachFamily_Interior -> (291.50, 14.50)
- PASS: Native footprint BFS BeachFamily_Interior -> (308.50, 14.50)
- PASS: No indoor player/NPC/Canvas duplication BeachFamily_Interior

## Play内 API/文件夹具（隔离测试槽，非玩家输入）

- PASS: No save rejects before modifying world
- PASS: Capture JSON parse roundtrip preserves all fields including24 empty slots
- PASS: Malformed/unsupported/unknown room rejected before state mutation
- PASS: Malformed/unsupported/unknown room rejected before state mutation
- PASS: Malformed/unsupported/unknown room rejected before state mutation
- PASS: Malformed/unsupported/unknown room rejected before state mutation
- PASS: Unknown item ID rejected before mutation
- PASS: Unknown resource ID rejected before mutation
- PASS: Unknown quest ID rejected before mutation
- PASS: Invalid stack rejected before mutation
- PASS: Full finite fixture with farm stages/regrowth/HP/removed/drops/gifts/quests validates
- PASS: API valid load starts
- PASS: All gameplay snapshot fields restore exactly, including midnight and empty slots
- PASS: Load causes zero day/season/weather decisions or rewards; one final view refresh
- PASS: Rain restore preserves dry saved soil and exact growth/regrow (no new rain)
- PASS: Two saved same-item drops stay separate without merge; indoor drop remains logical room
- PASS: Original chest instances/Slots independent and exact slot23 retained
- PASS: Mineral partial HP and cleared stone remain distinct
- PASS: Gift cap and active/complete/visited/Ready dynamically restored
- PASS: Persistent original resource reaches hidden Removed without Destroy
- PASS: Loading earlier Whole snapshot restores same original resource and partial HP
- PASS: Loading Removed snapshot after earlier Whole does not revive it
- PASS: Save is read-only to gameplay observers
- PASS: Write failure retains previous formal slot and reports failure
- PASS: After load next day grows once/regrows once and releases gift cap
- PASS: Snow/date/season restore exactly without watering saved dry cell
- PASS: Blueberry mature/regrowth counters survive load without harvesting

## Step16 新边界/API夹具与实测性能

- PASS: Rain outdoors starts fixed ambience source
- PASS: Silent F9 weather restore samples Rain without WeatherChanged
- PASS: Silent restore does not fabricate successful-action sounds
- PASS: Four season silent restore, Removed stays Removed Spring
- PASS: Four season silent restore, Removed stays Removed Summer
- PASS: Four season silent restore, Removed stays Removed Fall
- PASS: Four season silent restore, Removed stays Removed Winter
- PASS: Silent room restore hides precipitation/stops rain Farmhouse_Interior
- PASS: Repeated indoor load preserves2 sources,1 player,1 room Farmhouse_Interior
- PASS: Silent room restore hides precipitation/stops rain BeachShop_Interior
- PASS: Repeated indoor load preserves2 sources,1 player,1 room BeachShop_Interior
- PASS: Silent room restore hides precipitation/stops rain BeachFamily_Interior
- PASS: Repeated indoor load preserves2 sources,1 player,1 room BeachFamily_Interior
- PASS: Actual G/ShiftG/E/tool press rejects open modal bag
- PASS: Actual G/ShiftG/E/tool press rejects open modal chest
- PASS: Actual G/ShiftG/E/tool press rejects open modal craft
- PASS: Actual G/ShiftG/E/tool press rejects open modal shop
- PASS: Actual G/ShiftG/E/tool press rejects open modal talk
- PASS: Actual G/ShiftG/E/tool press rejects open modal journal
- PASS: J overlay does not disable date fade coroutine
- PASS: Actual F5 busy during date fade
- PASS: After fade/load original input lock is released
- PASS: Actual F5 rejects active tool animation
- PASS: Tool action unlocks after rejection
- PASS: Actual F5 busy during additive doorway coroutine
- PASS: Busy rejection followed by indoor/outdoor F9 has no lock/room duplicate

## 性能/Release和完整性证据

原生配置24 + API27 + 本步边界26 = 77 PASS。上面API日期/天气/材料/房间摆位均为夹具，不计入自然经营。Editor原始短样本：

```text
context=Editor Play idle, batch renderer, automated sample polling0.1s
fps=2837.249
CPU_Main_mean_ms=0.333526666666667
GC_mean_bytes=8978.4
particles=64
audioSources=2
Editor synchronous Save_ms=10.0651
Editor coroutine Load_observed_ms=204.7519 (0.1s automation polling)
```

Release BuildOptions.None，0错误；两个独立进程17断言通过，实际画面与音频DSP非零输出。CPU/FPS/延迟条件及不可用的Release GC计数器详见DELIVERY，禁止以不可用表示0。隐藏窗口空循环统计已废弃并保留原日志。

测试全在工程内Logs/Step16-*Fixture；原SaveSystem.Start启动日志可能先显示默认路径，真正F5前TestDirectory已明确设置，Release报告slot字段给出实际隔离路径。未写用户默认正式槽。所有旧PNG/meta/SO/Prefab/SaveData v1与稳定ID由全量SHA-256/逐块场景审计保护，清单见Logs/Step16-Preflight.json及FinalAudit.json。

原型默认新游戏空包；工具需Editor F8准备后F5并在Release F9继续。自动化只在测试槽注入，不替玩家准备正式存档。人工试玩/人工听音/其他设备为NOT TESTED。失败历史包括路线/碰撞夹具与锚点断言，保留First/Second/Third/Hidden日志，详见DELIVERY。
