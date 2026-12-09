# Step08 原生 Editor / 数据验证

Unity 6000.3.6f1 / 2026-10-23 06:30:06Z UTC

数据测试调用公开 API；真实 E/鼠标另见 Play 报告。

- PASS: One wired station, four valid unique recipe IDs and non-tool products
- PASS: 21 item IDs unique; existing wood/stone/fiber assets reused
- PASS: Four recipe costs and multilevel toolbox dependencies match specification
- PASS: Original Canvas/EventSystem/bag/hotbar/storage reused; default panels closed
- PASS: Workbench at inspected clear grass gap, outside 96-cell farm and existing roads
- PASS: Workbench has clear south approach and original E target collider
- PASS: Sleep remains nearest at original door; both storage IDs/positions retained
- PASS: All 58 resources, four NPCs and original 12x8 field retained
- PASS: Clone has independent slots and no copied UI/event subscriptions
- PASS: CopyFrom preserves original object/subscriptions and notifies once
- PASS: Identical/self snapshot commit is a no-op
- PASS: 5 wood crafts to2 wood +1 plank with exactly one commit event
- PASS: Second craft fails atomically with insufficient materials and no event
- PASS: Ingredients spread 2+2 across slots combine correctly
- PASS: Multilevel chain makes two planks, one brick, then one toolbox
- PASS: Fiber4 makes exactly one rope
- PASS: Multi-ingredient failure after trial debit leaves every real slot unchanged
- PASS: Full bag succeeds by reusing fully consumed ingredient slot
- PASS: Full bag succeeds into existing product stack without empty slots
- PASS: Full result stack rejects craft without losing ingredients or notifying
- PASS: Partial result addition in trial is discarded when whole yield cannot fit
- PASS: Repeated ingredient rows aggregate via sequential trial removals, failure atomic
- PASS: Invalid/nonpositive recipe rejected before real mutation
- PASS: 25 rapid synchronous attempts yield exactly10 crafts, no negative/duplicate counts
- PASS: Separate chest stock never supplies player craft
- PASS: Setup twice preserves workbench pose, UI placement/distance, recipe cost and GUID
- PASS: Setup adds no duplicates and leaves original bag/storage configuration intact
