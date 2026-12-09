# Step17 Placement native Play verification

Synthetic Input System/uGUI and physics; staging/tools/temporary targets are explicit fixtures, not human play.

- PASS: New game300G empty /43IDs/12defs/16recipes
- PASS: 12 complete prefab/tile configurations
- PASS: Fixed chest registry remains exactly2

NATURAL INPUT: default300G/empty bag, paused clock only. Physical WASD/doors/shop purchases, resource gathering and five fence crafts. No material injection until marked fixture boundary.

- PASS: Real E fish shop opens
- PASS: Ordinary shop buys two gather tools100G
- PASS: Real gather original resource wood
- PASS: Real gather original resource stone
- PASS: Real E original workbench with pagination
- PASS: Five real crafts cost10wood and yield5fences
- PASS: Green preview legal 0
- PASS: Green preview legal 1
- PASS: Green preview legal 2
- PASS: Green preview legal 3
- PASS: Green preview legal 4
- PASS: Five physical clicks consume5 / create5
- PASS: Shift click recovers2 / leaves3
- PASS: Protected corridor preview red
- PASS: Invalid click consumes nothing
- PASS: Real F5 saves three placements

API FIXTURES FROM HERE: inventory supplies/positioning for12-item coverage, independent boxes, full bag, malformed records and old snapshots. Building/UI/F5/F9 inputs still actual Input System.

- PASS: Outdoor item placed once stone_path
- PASS: Outdoor item placed once wood_path
- PASS: Outdoor item placed once flower_pot
- PASS: Outdoor item placed once placed_chest
- PASS: Outdoor item placed once placed_workbench
- PASS: Paths use collision-free overlay
- PASS: Path supports walking stone_path
- PASS: Path supports walking wood_path
- PASS: Dynamic chest slot objects independent
- PASS: Real E opens dynamic chest
- PASS: Nonempty chest cannot remove
- PASS: Real E opens dynamic chest
- PASS: Nonempty chest cannot remove
- PASS: Dynamic workbench opens original16 recipes
- PASS: Empty chest full-bag remove creates one original world drop
- PASS: Actual water tiles reject placement
- PASS: Actually tilled farm cell rejects placement
- PASS: Player occupied cell rejects solid
- PASS: Original farm door enters room
- PASS: House item placed once rug
- PASS: House item placed once wood_table
- PASS: House item placed once wood_chair
- PASS: House item placed once sofa
- PASS: House item placed once bookshelf
- PASS: House item placed once indoor_plant
- PASS: Cannot remove old bed or kitchen
- PASS: Inside F5 saves all outdoor/house and chest slots
- PASS: Outdoor placements persist after exit
- PASS: House placements survive Additive unload/reload
- PASS: F9 clears/rebuilds exact placement/chest snapshot
- PASS: Repeated F9 no duplicate objects/items
- PASS: Original sleep autosaves placed objects and independent chest contents
- PASS: Duplicate saved footprint rejected
- PASS: Actual legacyv1 restores with empty placements ..\Logs\Step15-SaveFixture
- PASS: Actual legacyv1 restores with empty placements ..\Logs\Step17Polish\WindowsFixture
- PASS: New placement snapshot returns after legacy loads
