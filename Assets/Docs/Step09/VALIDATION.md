# Step09 Editor / API 验证

Unity 6000.3.6f1 / 2026-10-23 09:13:06Z UTC

此报告直接调用公开 API；真实输入另见 PLAYMODE_VALIDATION。

- PASS: One wallet/station/catalog/UI, original 21 unique item IDs
- PASS: 16 original item references and exact 4 buy / 12 sell prices
- PASS: 300G initial wallet on original player; original Canvas/EventSystem and all panels closed
- PASS: Original FishShop sprite/solid collider retained, small nonblocking door child at73.5,25
- PASS: South door stance walkable and Shop is the only E target; no NPC/chest ambiguity
- PASS: All prior systems retain counts/positions
- PASS: 300G buys1 seed for20G and commits one event per data source
- PASS: Buy5 is one whole trade costing100G
- PASS: Insufficient funds leaves slots/balance/events unchanged
- PASS: Full bag cannot buy; free chest capacity is irrelevant
- PASS: Only1 space for Buy5 discards partial trial without any real mutation
- PASS: Buy1 fills existing98 stack to99 without free slot
- PASS: Full matching stack rejects further purchase without events
- PASS: Buy5 uses existing stack plus empty slot with no custom stacking
- PASS: Sell5 removes across two3 stacks, credits10G once
- PASS: Sell5 with1 owned is whole failure without events
- PASS: Sell1 removes last unit and credits exact2G
- PASS: Full bag can sell and free original slot
- PASS: Seeds/tools/unlisted/zero price/null/nonpositive quantities rejected
- PASS: Negative configured price exposes error and rejects trade
- PASS: price times quantity overflow rejected using long
- PASS: Sale beyond integer gold limit rejects before removing items
- PASS: Wallet rejects long extremes/negative balance without wrapping or notifications
- PASS: 30 immediate attempts produce15 seeds for300G and15 events
- PASS: Both inventory and wallet listeners see final paired values during notifications
- PASS: Independent chest stock never supplies sale or changes during it
- PASS: Configured sale5: parsnip
- PASS: Configured sale5: strawberry
- PASS: Configured sale5: blueberry
- PASS: Configured sale5: pumpkin
- PASS: Configured sale5: wood
- PASS: Configured sale5: stone
- PASS: Configured sale5: ore
- PASS: Configured sale5: fiber
- PASS: Configured sale5: plank
- PASS: Configured sale5: stone_brick
- PASS: Configured sale5: rope
- PASS: Configured sale5: simple_toolbox
- PASS: Setup twice preserves edited door/UI/distance/initial coins/price/GUID
- PASS: Setup creates no duplicates and preserves original SATCHEL transform
