# Step08 图标与工作台资源映射

先查看真实原图/既有 Sprite 再配置，坐标为原 PNG 左上像素。旧 PNG、Sprite fileID、.meta 不修改。

| 用途 | 实际资源 / Sprite | 裁切 (x,y,w,h) | 状态 |
|---|---|---|---|
| plank 木板图标 | Beach (Spring).png / 既有 Board，读取原 Board Tile.sprite | (128,272,16,16) | 复用码头板纹，作为木板表示；不是独立物品专用原画 |
| stone_brick 石砖图标 | Forage.png / 原 stone.icon（ItemIcon_Stone） | (108,184,20,28) | **占位**：真实图像是灰石块，没有找到砖块专用图 |
| rope 绳索图标 | Assets/Art/Crafting/RopePlaceholder.png | (0,0,16,16) | **程序化占位**：透明底棕色绳圈，未声称来自原图 |
| simple_toolbox 工具箱图标 | Outdoors (Spring).png / 既有 Crate | (192,224,32,32) | **占位**：真实图像为带草边木箱，不是专用工具箱 |
| Step08_Workbench | 原 Assets/Prefabs/Environment/Step00/Crate.prefab 的新 Game 实例 | 同上，16 PPU，脚底 Pivot=(16,4) | **木箱外观工作台占位**，添加 CraftingStation，不含 StorageChest；两只现有储物箱不变 |

RopePlaceholder 为 16×16 离散像素椭圆/折线，颜色 #62432b、#c69b57、#6d4a2b、#dcba75、#9b713e、#e5c684。
Unity 首次导入为 Single Sprite、16 PPU、Point、无压缩/无 Mipmap、中心 Pivot=(8,8)。新资源不影响旧素材导入设置。

所有产物为 ToolKind=None、maxStack=99 的普通物品；图标不赋予放置、使用或工具能力。以后只换 icon，保持四个 ItemDefinition 的 id/GUID。
