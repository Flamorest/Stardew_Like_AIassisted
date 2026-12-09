# Step15 Editor / API 验证

Unity 6000.3.6f1 / 2026-10-24 07:36:42Z UTC

配置检查；下面的运行数据检查在单独Play会话中以API/文件fixture执行，不声称玩家按键。

- PASS: One SaveSystem with original unique player/camera/clock/wallet/4NPC/journal/weather/EventSystem/2Canvases
- PASS: Explicit original state owners and6 input references
- PASS: 21 unique item IDs/icons,4 crops resolve by original seed IDs
- PASS: Both original chest IDs and independent instances
- PASS: All58 original resources have unique persistent scene IDs
- PASS: 4 original NPC and4 original quest IDs
- PASS: Three registered existing room scenes/doors/bounds, main remains sole loaded scene
- PASS: Drops use persistent world parent; feedback on original Canvas without raycast
- PASS: Repeated Setup preserves allIDs, manually moved resource/HUD, duration and room bytes

## Play内 API/文件夹具（隔离测试槽，非玩家输入）

- PASS: No save rejects before modifying world (frame 1)
- PASS: Capture JSON parse roundtrip preserves all fields including24 empty slots (frame 1)
- PASS: Malformed/unsupported/unknown room rejected before state mutation (frame 1)
- PASS: Malformed/unsupported/unknown room rejected before state mutation (frame 1)
- PASS: Malformed/unsupported/unknown room rejected before state mutation (frame 1)
- PASS: Malformed/unsupported/unknown room rejected before state mutation (frame 1)
- PASS: Unknown item ID rejected before mutation (frame 1)
- PASS: Unknown resource ID rejected before mutation (frame 1)
- PASS: Unknown quest ID rejected before mutation (frame 1)
- PASS: Invalid stack rejected before mutation (frame 1)
- PASS: Full finite fixture with farm stages/regrowth/HP/removed/drops/gifts/quests validates (frame 1)
- PASS: API valid load starts (frame 1)
- PASS: All gameplay snapshot fields restore exactly, including midnight and empty slots (frame 155)
- PASS: Load causes zero day/season/weather decisions or rewards; one final view refresh (frame 155)
- PASS: Rain restore preserves dry saved soil and exact growth/regrow (no new rain) (frame 155)
- PASS: Two saved same-item drops stay separate without merge; indoor drop remains logical room (frame 155)
- PASS: Original chest instances/Slots independent and exact slot23 retained (frame 155)
- PASS: Mineral partial HP and cleared stone remain distinct (frame 155)
- PASS: Gift cap and active/complete/visited/Ready dynamically restored (frame 155)
- PASS: Persistent original resource reaches hidden Removed without Destroy (frame 155)
- PASS: Loading earlier Whole snapshot restores same original resource and partial HP (frame 314)
- PASS: Loading Removed snapshot after earlier Whole does not revive it (frame 478)
- PASS: Save is read-only to gameplay observers (frame 641)
- PASS: Write failure retains previous formal slot and reports failure (frame 641)
- PASS: After load next day grows once/regrows once and releases gift cap (frame 641)
- PASS: Snow/date/season restore exactly without watering saved dry cell (frame 802)
- PASS: Blueberry mature/regrowth counters survive load without harvesting (frame 961)
