# Step 02 Editor / 数据验证

Unity 6000.3.6f1 / 2026-10-21 13:18:05Z UTC

- PASS: Existing transform layout and Step01 UI references preserved
- PASS: Explicit player inventory/spawner links
- PASS: Prefab uses a trigger, existing icons and FootSorting
- PASS: Three valid presets on unobstructed ground outside spawn range
- PASS: Exact-slot removal returns definition and never touches first same-kind stack
- PASS: Whole exact-slot removal clears just that slot
- PASS: Invalid/empty/insufficient/nonpositive removals are atomic
- PASS: Missing spawner cannot deduct inventory
- PASS: Same-frame 70 + 50 conserves 120 as 99 + 21
- PASS: Overflow groups have distinct visible positions
- PASS: Different item definitions do not merge
- PASS: maxStack=1 crystals remain separate
- PASS: World visuals normalize source sizes; root trigger scale stays 1
- PASS: Merge range uses stack centers, not the pickup trigger's larger radius
- PASS: Repeated setup preserves manual object, edited preset count and prefab GUID
- PASS: One spawner/input/inventory/EventSystem and exactly three presets
- PASS: Step01 UI state/configuration remains intact
