# Step12 Editor / API 验证

Unity 6000.3.6f1 / 2026-10-24 03:10:48Z UTC

此文件为原生资源/场景/物理路径检查，真实输入另见 PLAYMODE_VALIDATION。

- PASS: One original player, camera, clock, wallet, EventSystem, inventory UI
- PASS: Three outdoor E doors, original sleep/shop components retained with retired colliders
- PASS: Four original NPC profiles and schedule movers, no indoor clones
- PASS: Transition explicit references and one existing UI curtain
- PASS: Build scene enabled and target configured: Farmhouse_Interior_outdoor
- PASS: Build scene enabled and target configured: BeachShop_Interior_outdoor
- PASS: Build scene enabled and target configured: BeachFamily_Interior_outdoor
- PASS: Derived sprite import: Bookcase
- PASS: Derived sprite import: Cabinet
- PASS: Derived sprite import: Chair
- PASS: Derived sprite import: Counter
- PASS: Derived sprite import: DiningTable
- PASS: Derived sprite import: Door
- PASS: Derived sprite import: DoubleBed
- PASS: Derived sprite import: FarmBed
- PASS: Derived sprite import: FarmBookcase
- PASS: Derived sprite import: FarmTable
- PASS: Derived sprite import: Floor
- PASS: Derived sprite import: Fridge
- PASS: Derived sprite import: Goods
- PASS: Derived sprite import: Plant
- PASS: Derived sprite import: Shelf
- PASS: Derived sprite import: SingleBed
- PASS: Derived sprite import: Sink
- PASS: Derived sprite import: Sofa
- PASS: Derived sprite import: Stove
- PASS: Derived sprite import: Table
- PASS: Derived sprite import: Trim
- PASS: Derived sprite import: WallBase
- PASS: Derived sprite import: WallUpper
- PASS: No player/UI/time/wallet/NPC/camera duplicates: Farmhouse_Interior
- PASS: Entry and E exit clear, room outside actual96x80 island: Farmhouse_Interior
- PASS: Footprint BFS from entrance: Farmhouse_Interior -> (168.50, 8.50)
- PASS: Footprint BFS from entrance: Farmhouse_Interior -> (162.50, 6.50)
- PASS: Walls block escape and furniture has solid foot colliders: Farmhouse_Interior
- PASS: No player/UI/time/wallet/NPC/camera duplicates: BeachShop_Interior
- PASS: Entry and E exit clear, room outside actual96x80 island: BeachShop_Interior
- PASS: Footprint BFS from entrance: BeachShop_Interior -> (235.50, 9.50)
- PASS: Footprint BFS from entrance: BeachShop_Interior -> (226.50, 9.50)
- PASS: Footprint BFS from entrance: BeachShop_Interior -> (243.50, 9.50)
- PASS: Walls block escape and furniture has solid foot colliders: BeachShop_Interior
- PASS: No player/UI/time/wallet/NPC/camera duplicates: BeachFamily_Interior
- PASS: Entry and E exit clear, room outside actual96x80 island: BeachFamily_Interior
- PASS: Footprint BFS from entrance: BeachFamily_Interior -> (302.50, 4.50)
- PASS: Footprint BFS from entrance: BeachFamily_Interior -> (311.50, 6.50)
- PASS: Footprint BFS from entrance: BeachFamily_Interior -> (310.50, 10.50)
- PASS: Footprint BFS from entrance: BeachFamily_Interior -> (290.50, 7.50)
- PASS: Footprint BFS from entrance: BeachFamily_Interior -> (291.50, 14.50)
- PASS: Footprint BFS from entrance: BeachFamily_Interior -> (308.50, 14.50)
- PASS: Walls block escape and furniture has solid foot colliders: BeachFamily_Interior
- PASS: Front living/side dining+kitchen/rear double+two singles and5 stable-ID anchors
- PASS: Repeated Setup preserves all room bytes and outdoor door poses, no duplicates

Windows Build / 人工多分辨率 / 长期手动：NOT TESTED。
