# Step07 原生 Editor / 数据验证

Unity 6000.3.6f1 / 2026-10-23 02:28:56Z UTC

数据测试调用公开 API；场景检查不冒充真实 E/鼠标输入。

- PASS: Two independent empty 24-slot chests, unique IDs and one StorageUI
- PASS: Original Canvas/EventSystem and original bag/hotbar reused
- PASS: Both converted original Crates retain collider, FootSorting, sprite and scale
- PASS: Farm/Beach coordinates match inspected existing Crates
- PASS: Both chests have a clear reachable south stance and original E target detection
- PASS: Original farmhouse sleep target remains nearest interactable
- PASS: 96-cell farmland, clock and all 58 gatherables retained
- PASS: Player AddItem preserves 120 -> 99+21, overflow return and one event
- PASS: Player same-container full merge and whole move retain API
- PASS: Self/invalid/empty and insufficient removal do not notify or mutate
- PASS: SelectedHotbar preserves one notification for change, none for same/invalid
- PASS: Player precise slot removal returns original definition
- PASS: Player odd split remains 3+2; cross-slot remove stays atomic
- PASS: Full capacity and maxStack=1 still report exact remainder
- PASS: Partial AddItem returns exact unaccepted amount
- PASS: Null/nonpositive operations keep old no-op semantics
- PASS: Cross merge accepts only one and commits both sides before one event each
- PASS: Whole different-item transfer swaps stacks
- PASS: Half split cannot swap different items
- PASS: Cross odd split gives source3/target2
- PASS: Half split into one remaining capacity moves only one
- PASS: Quick transfer fills matching stack before new empty slot
- PASS: Quick transfer partial capacity leaves exact surplus
- PASS: Full target / same-container quick / single-item half are no-ops
- PASS: 500 deterministic operations across three independent containers conserve totals and limits
- PASS: Setup twice preserves edited chest ID/position, UI layout and distance
- PASS: Setup creates no duplicate UI/chests and never rearranges original bag in Edit Mode
