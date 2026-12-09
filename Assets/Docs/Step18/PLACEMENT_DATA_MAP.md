# 数据与持久化映射

旧31 ID/工具序号0..5不变，只追加12 ItemDefinition（maxStack99），合成仍使用wood/stone；原工作台四条配方前缀不动，追加12条并用原四行分页。鱼店26条前缀不动，追加12放置品和已有axe/pickaxe的50G购买入口，普通Release不依赖F8。

|Item ID|类型/场景|footprint|配方ID/材料→1件|购买G|
|---|---|---|---|---|
|stone_path|GroundTile / Farm|[1, 1]|build_stone_path: wood×1, stone×1|5|
|wood_path|GroundTile / Farm|[1, 1]|build_wood_path: wood×1, stone×0|5|
|wood_fence|SolidPrefab / Farm|[1, 1]|build_wood_fence: wood×2, stone×0|10|
|flower_pot|SolidPrefab / Farm|[1, 1]|build_flower_pot: wood×2, stone×1|15|
|placed_chest|SolidPrefab / Farm|[1, 1]|build_placed_chest: wood×6, stone×1|30|
|placed_workbench|SolidPrefab / Farm|[2, 1]|build_placed_workbench: wood×8, stone×2|40|
|wood_table|SolidPrefab / Farmhouse|[2, 1]|build_wood_table: wood×4, stone×0|30|
|wood_chair|SolidPrefab / Farmhouse|[1, 1]|build_wood_chair: wood×2, stone×0|10|
|sofa|SolidPrefab / Farmhouse|[3, 1]|build_sofa: wood×6, stone×0|40|
|bookshelf|SolidPrefab / Farmhouse|[2, 1]|build_bookshelf: wood×5, stone×0|35|
|rug|GroundTile / Farmhouse|[4, 3]|build_rug: wood×2, stone×0|20|
|indoor_plant|SolidPrefab / Farmhouse|[1, 1]|build_indoor_plant: wood×2, stone×1|15|

PlaceableDefinition/Tile位于Assets/Data/Placement/Step18；配方位于Data/Recipes/Step18，Prefab位于Prefabs/Placement/Step18。原ItemDefinition不新增工具枚举，PlacementController.definitions按item引用查询。

SaveData.version仍1，新增可选List<PlacedRecord> placedRecords：sceneId（户外空串/农舍Farmhouse_Interior）、itemId、cellX/cellY（当前Grid局部锚点格）、layer（0地面/1实体）、chestItems（仅箱子24个SlotSave）。旧JSON缺字段归一为空列表；旧固定chests仍恰好2个。无GameObject/Tile/Prefab引用入盘。

位置身份由sceneId/layer/锚点描述，占地按SO扩展所有格；当前版本一格只允许一个本系统条目，地毯与家具也不叠放。列表预检拒绝未知ID、越界/保护格、重复/部分重叠、非法层及箱槽数量；先验证再清理。F9恢复先清理旧实例/Overlay，原Additive恢复到位后静默Spawn，不扣料/返还/制作/领奖。

动态箱子chestId=placed_{sceneId}_{x}_{y}，Slots每个实例独立，内容仅随placedRecords保存，不加入旧固定箱数组。新工作台绑定旧库存/配方/UI并将Crafted转发原工作台通知，从而复用GameAudio。
