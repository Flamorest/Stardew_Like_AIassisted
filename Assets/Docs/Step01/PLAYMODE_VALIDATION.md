# Step 01 Play Mode 验证

Unity 6000.3.6f1 / 2026-10-21 10:13:05Z UTC

合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。

- PASS: Play starts empty, backpack closed and 8-slot hotbar visible (frame 2)
- PASS: F6 injects 120 wood as 99+21 and six other item kinds (frame 171)
- PASS: I opens 8x3 bag (frame 345)
- PASS: Left click selects the source and highlights it (frame 596)
- PASS: Mouse moves a whole stack to empty slot; hotbar clears icon (frame 860)
- PASS: Mouse merge respects 99 cap and retains 21 surplus (frame 1906)
- PASS: Mouse swaps different items (frame 2423)
- PASS: Right click selects split mode with explicit label (frame 2683)
- PASS: Right-then-left splits odd 5 into 3 + 2 at slot 23 (frame 2951)
- PASS: Esc cancels selection without changing counts (frame 3394)
- PASS: Closing bag cancels pending split without losing items (frame 3839)
- PASS: Digit 8 changes hotbar selection and highlight (frame 4017)
- PASS: Tab opens backpack (frame 4191)
- PASS: First 8 bag views and hotbar share icons/counts (frame 4191)
- PASS: F7 clears data, pending selection, stale icons and counts (frame 4686)
- PASS: Existing movement and animation D (frame 5031)
- PASS: Existing movement and animation UpArrow (frame 5177)
- PASS: Existing movement and animation A (frame 5347)
- PASS: Existing movement and animation DownArrow (frame 5521)
- PASS: Collision route found for (57, 23) (frame 5521)
- PASS: Actually walked farm to beach target (57, 23) (frame 15921)
- PASS: Collision route found for (75, 23) (frame 15921)
- PASS: Actually walked farm to beach target (75, 23) (frame 18804)
- PASS: Existing camera follows to beach; player scale and NPCs preserved (frame 18804)
- PASS: Second Play session starts empty; runtime counts were not serialized (frame 556)
