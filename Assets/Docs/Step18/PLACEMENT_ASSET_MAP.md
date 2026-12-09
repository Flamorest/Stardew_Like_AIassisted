# 放置素材映射

原PNG本次未改，Furniture.png980×1488、Walls & Floors.png256×848。编号图来自真实源RGBA精确裁切，生产图标优先复用已有Sprite；仅新增两张16×16路面及12张地毯16×16分块。无AI/重绘/下载。

![实际素材编号](PLACEMENT_ASSET_PREVIEW.png)

|ID|源PNG|左上x,y,w,h|生产Sprite/来源|PPU/Pivot|占地/允许区域|碰撞世界尺寸|目标|
|---|---|---|---|---|---|---|---|
|stone_path|Assets/素材/Walls & Floors.png|[192, 640, 16, 16]|Assets/Art/Placement/Step18/stone_path.png|16 / (.5,.5)|[1, 1] / Farm|None|Data/Placement/Step18/stone_path_0.asset (+rug1..11)|
|wood_path|Assets/素材/Walls & Floors.png|[16, 432, 16, 16]|Assets/Art/Placement/Step18/wood_path.png|16 / (.5,.5)|[1, 1] / Farm|None|Data/Placement/Step18/wood_path_0.asset (+rug1..11)|
|wood_fence|Assets/素材/Outdoors (Spring).png|[128, 224, 16, 32]|source atlas Sprite via Step00/Fence.prefab|16 / (.5,.125)|[1, 1] / Farm|0.85×.70, foot collider|Data/Placement/Step18/wood_fence.asset / Prefabs/Placement/Step18/wood_fence.prefab|
|flower_pot|Assets/素材/Furniture.png|[0, 688, 16, 32]|Assets/Art/Interiors/Step12/Plant.png|16 / (.5,0)|[1, 1] / Farm|0.85×.70, foot collider|Data/Placement/Step18/flower_pot.asset / Prefabs/Placement/Step18/flower_pot.prefab|
|placed_chest|Assets/素材/Outdoors (Spring).png|[192, 224, 32, 32]|source atlas Sprite via Step00/Crate.prefab|16 / (.5,.125)|[1, 1] / Farm|0.85×.70, foot collider|Data/Placement/Step18/placed_chest.asset / Prefabs/Placement/Step18/placed_chest.prefab|
|placed_workbench|Assets/素材/Outdoors (Spring).png|[192, 224, 32, 32]|source atlas Sprite via Step00/Crate.prefab|16 / (.5,.125)|[2, 1] / Farm|1.70×.70, foot collider|Data/Placement/Step18/placed_workbench.asset / Prefabs/Placement/Step18/placed_workbench.prefab|
|wood_table|Assets/素材/Furniture.png|[0, 576, 32, 32]|Assets/Art/Interiors/Step12/Table.png|16 / (.5,0)|[2, 1] / Farmhouse|1.70×.70, foot collider|Data/Placement/Step18/wood_table.asset / Prefabs/Placement/Step18/wood_table.prefab|
|wood_chair|Assets/素材/Furniture.png|[0, 0, 16, 32]|Assets/Art/Interiors/Step12/Chair.png|16 / (.5,0)|[1, 1] / Farmhouse|0.85×.70, foot collider|Data/Placement/Step18/wood_chair.asset / Prefabs/Placement/Step18/wood_chair.prefab|
|sofa|Assets/素材/Furniture.png|[0, 208, 48, 32]|Assets/Art/Interiors/Step12/Sofa.png|16 / (.5,0)|[3, 1] / Farmhouse|2.55×.70, foot collider|Data/Placement/Step18/sofa.asset / Prefabs/Placement/Step18/sofa.prefab|
|bookshelf|Assets/素材/Furniture.png|[80, 640, 32, 48]|Assets/Art/Interiors/Step12/Bookcase.png|16 / (.5,0)|[2, 1] / Farmhouse|1.70×.70, foot collider|Data/Placement/Step18/bookshelf.asset / Prefabs/Placement/Step18/bookshelf.prefab|
|rug|Assets/素材/Furniture.png|[0, 1392, 64, 48]|Assets/Art/Interiors/Step16/GreenRug.png|16 / (.5,.5)|[4, 3] / Farmhouse|None|Data/Placement/Step18/rug_0.asset (+rug1..11)|
|indoor_plant|Assets/素材/Furniture.png|[0, 688, 16, 32]|Assets/Art/Interiors/Step12/Plant.png|16 / (.5,0)|[1, 1] / Farmhouse|0.85×.70, foot collider|Data/Placement/Step18/indoor_plant.asset / Prefabs/Placement/Step18/indoor_plant.prefab|

箱子图标复用旧Crate，原Sprite32×32，实例Renderer/Collider根缩放.5后绘制1×1；工作台继续复用旧Step08同款Crate图案（不是专门新绘工作台）。沙发48px宽所以占3×1；地毯64×48所以占4×3，不能把建议格数当裁切尺寸。家具视觉可高于占地，底部Collider只覆盖脚区。

地毯块n=cy*4+cx，cx0..3/cy0..2自下向上；源Furniture左上矩形(16cx,1392+16(2-cy),16,16)，统一中心Pivot。沿用GreenRug全图作背包图标/预览，12 Tile分别写Overlay，无碰撞。

所有Prefab inactive保存，运行时绑定原StorageUI/CraftingUI后才激活，避免把场景引用塞进Prefab。完整12条JSON坐标见根Tools/Step18/assets.json。
