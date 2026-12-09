# Step 03 Native Unity validation

Unity 6000.3.6f1 / 2026-10-22 09:25:54Z

- PASS: 24 new clips; 80 new source-derived sprites; no Rival animation references
- PASS: Axe_Down hit at .16s, end .32s
- PASS: Pickaxe_Down hit at .16s, end .32s
- PASS: Hoe_Down hit at .16s, end .32s
- PASS: WateringCan_Down hit at .16s, end .32s
- PASS: Axe_Right hit at .16s, end .32s
- PASS: Pickaxe_Right hit at .16s, end .32s
- PASS: Hoe_Right hit at .16s, end .32s
- PASS: WateringCan_Right hit at .16s, end .32s
- PASS: Axe_Up hit at .16s, end .32s
- PASS: Pickaxe_Up hit at .16s, end .32s
- PASS: Hoe_Up hit at .16s, end .32s
- PASS: WateringCan_Up hit at .16s, end .32s
- PASS: Axe_Left hit at .16s, end .32s
- PASS: Pickaxe_Left hit at .16s, end .32s
- PASS: Hoe_Left hit at .16s, end .32s
- PASS: WateringCan_Left hit at .16s, end .32s
- PASS: All sprites have 180 PPU, foot pivot (192,40), Point/uncompressed/no mipmap
- PASS: axe native Tools.png icon and maxStack=1
- PASS: pickaxe native Tools.png icon and maxStack=1
- PASS: hoe native Tools.png icon and maxStack=1
- PASS: watering_can native Tools.png icon and maxStack=1
- PASS: Same player physics, sorting, camera reference and scale=1
- PASS: One Canvas/EventSystem; dialogue reuses existing inventory Canvas
- PASS: Four NPCs + sign, two trees + two rock probes
- PASS: Rerun retains object count, player transform and controller reference

## Protected assets / incremental scene audit

- PASS: All 39 pre-existing PNG files remain byte-identical, including six Step03 sources.
- PASS: All 175 pre-existing .meta files remain byte-identical (GUIDs/fileIDs preserved).
- PASS: Step00 historical scenes/prefabs/clips/controllers, old seven ItemDefinitions and Step01/02 scripts/assets remain byte-identical.
- PASS: All 388 existing serialized scene objects survive; all 109 existing Transform blocks unchanged.
- PASS: Existing prefab references, parent links and every prior property override are preserved.
- PASS: Exactly four pre-existing Assets files changed: Game scene plus ItemDefinition, InventoryDebugInput, PlayerMovement2D.
- PASS: Native Unity log reports STEP03_PLAY_CHECK_COMPLETE failures=0; 125 Play checks and 26 native asset/setup checks.

## Visual inspection and remaining manual check

Actual source-frame contact sheets and captured Game frames were inspected. Cross-row water contamination was corrected; the 2-pixel cell outline is visible in actual Game captures.
The original Pickaxe/Left/frame 2 facing error and two back-facing side actions remain documented. User inspection of continuous animations in Game View remains pending.
