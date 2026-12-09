# Step18 开工审计

2026-10-28。已读根README及Step12/15/16/17、Step17Polish/RivalWalk接口与历史素材映射；工程无AGENTS/ARCHITECTURE/INTERFACE_CONTRACT文件。先审计再修改运行代码，不调用任何旧Setup。

- 主场景Peninsula_Game，PeninsulaGrid_16px的1×1世界格对应16px，Ground=-400/Paths=-300/GroundDetails=-200；FootSorting=2000-round(footY*16)。农田x38..49,y62..69；农舍门25.5,64.8，固定箱23,64、69,25，固定工作台34,66，海滩公共NPC不开放建造。
- 农舍Farmhouse_Interior：原点160,0，16×12格，Grid/Floor与Walls；门口8,0、Entry8,2，床11,7、床交互9.4,8，厨房2.5..4.5,8。另两室内仅旧Additive加载，不修改静态布局。
- InventorySlots/PlayerInventory支持AddItem返回剩余数、TryRemoveItem/TryRemoveFromSlot、24槽克隆试算。SaveSystem.items显式31条，工具序号0..5稳定。新物品追加12条，无新材料/枚举改名。
- CraftingStation/CraftingUI目前硬编码4条/4行；保留原4条顺序，追加12配方并给现有4行分页。原鱼店可追加放置品及斧/镐购买，以消除普通Release只能Editor F8获得采集工具的前序限制。
- 固定StorageChest.Awake需要chestId/storageUI；独立InventorySlots每实例一份。新Prefab保持inactive，实例在激活前接原StorageUI/CraftingUI和配方，不复制箱子或制作逻辑。两个固定箱子的SaveSystem.chests数组不变。
- SaveData仍version1，新增可缺省placedRecords列表。按sceneId/layer/anchor cell记录，箱槽复用SlotSave；旧档缺字段作为空集合。SaveSystem在原恢复协程里清理并静默重建，不扣材料/返还/奖励。
- B未被占用；现有左键工具、Space钓鱼、E、G、I/Tab/J、F5/F9不变。建造Controller早于工具更新，同一左键入口互斥；UI/动作/转场/日期锁取消预览。右键仅建造世界取消，不抢UI分堆。
- 新区域数据明确暴露Inspector。室外仅农场西侧指定区域，保护既有道路/农田/工作台与门口；农舍保护南门中央通道、床/厨房，额外用真实地板/碰撞检测排除固定物。无需每帧BFS。
- 持久化设计：放置根及两张Overlay留在主场景，农舍Overlay用与原农舍Grid一致的原点，放置输入读取当前场景Grid；室内实例不随Additive静态房间卸载丢失。场景身份与格坐标仍局部稳定；原三个室内文件不改。
- 源Furniture.png980×1488，Walls & Floors.png256×848，真实RGBA精确裁切/复用旧Sprite；旧源PNG/meta一律保护，缺失的原图meta只由Unity首次生成。

映射：任务中的示例PlacementKind/PlaceableDefinition/PlacementController/PlacedObject需本步新增；ItemSlotData不新增，复用SlotSave。先素材裁切与12数据/原生Prefab，再预览/规则、动态功能、存档、真实Play与Release。
