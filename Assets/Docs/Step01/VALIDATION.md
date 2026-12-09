# Step 01 Unity 数据与配置验证

Unity 6000.3.6f1 / 2026-10-21 10:13:04Z UTC

- PASS: Seven configured unique stable IDs and icons
- PASS: Starts empty
- PASS: 120 wood -> 99 + 21; one event
- PASS: Full target merge retains surplus
- PASS: Whole stack moves to empty cell 23
- PASS: Different items swap
- PASS: Self/out-of-range/empty source are no-ops
- PASS: Odd half split -> 3 + 2
- PASS: Half split merges into matching stack
- PASS: Count one does not split
- PASS: Half split never swaps different items
- PASS: Sufficient remove succeeds
- PASS: Insufficient remove is atomic
- PASS: Nonpositive/null input has no effect
- PASS: Existing stack filled before empty slot
- PASS: Full bag returns overflow
- PASS: Full stack merge/split and full add preserve state
- PASS: Partial capacity returns precise remaining
- PASS: maxStack=1 uses 24 independent cells
- PASS: 400 deterministic mixed operations conserve counts and stack limits
- PASS: Repeated setup preserves manual layout
- PASS: Repeated setup retains ItemDefinition GUIDs
- PASS: One player inventory / Canvas / EventSystem
- PASS: 24 bag + 8 hotbar views share a single inventory
- PASS: Game scene is first; Step00 scene remains
