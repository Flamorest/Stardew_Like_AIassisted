# Step18 建造与物品放置

## 1. 本步目标与边界

12种数据配置、两种放置载体、格网预览/校验、拆除回收、动态箱台与JSON恢复。只开放指定农场区及主角农舍，海滩公共区域/鱼店/居民家不能放置；固定床/厨房/两箱等不在可拆列表。没有旋转、建筑升级或大型装修系统。

## 2. 与前序步骤的联系

复用Step02背包AddItem/TryRemoveItem、原Spawner满包落地；Step07 StorageChest/StorageUI及24槽；Step08原交易式合成与四行UI（加分页）；Step12同玩家/Additive门与农舍格网；Step15同SaveSystem/v1并加可缺省记录；Step16深绿金色UI/原两音源；Step17旧31物品、鱼竿九鱼和Step17P/Rival动作全保留。

## 3. 模块与流程

PlaceableDefinition配置→B模式选中快捷栏物品→当前Grid.WorldToCell/GetCellCenterWorld吸附→CanPlace逐格判区域/保护区/原地形/占用/碰撞→只在成功时扣1→Overlay或inactive Prefab绑定激活。Shift左键只查询本系统占用表，不会拆固定家具；非空箱拒绝回收，满包走原Spawner恰好掉1。

三核心运行文件在Scripts/Placement：PlaceableDefinition（含小型Zone配置）、PlacementController（预览、占用表、放拆与记录）、PlacedObject（实例身份与原箱台绑定）。所有放置根和两张Overlay常驻主场景，农舍使用与原Grid对齐的160,0原点；逻辑sceneId/局部格独立。这样Additive静态房间卸载不会销毁摆放，不改三个室内文件。输入仍读当前房间实际Grid，鼠标世界坐标固定Z=0，避免把相机-10平面当Tilemap格。

## 4. 文件与可调参数

Data/Placement/Step18配置item/kind/allowedScene/footprint/prefab/groundTiles/visualScale/removable。PlacementController Inspector的zones暴露原点、bounds、protectedCells和overlay；reach默认5世界单位。农场区RectInt(27,62,10,8)，保留y64通道和原工作台周边；耕作区38..49在开放区之外。农舍RectInt(1,1,14,8)，保护中央双格门路、床边及厨房，其他固定物/玩家/NPC用真实Physics2D检测。

地面仅写PlacedGround，不碰原地形；室外排序-250、室内-70（原地板-400、固定地毯-80），实例用原FootSorting。原Prefab/Sprite/碰撞和角色大小不改。12条来源、视觉尺寸和碰撞见PLACEMENT_ASSET_MAP，配方/售价/存档见PLACEMENT_DATA_MAP。

Editor菜单Tools/Farm Lab/Step18/Setup incrementally只首次创建。检测已有PlacementController后直接返回，保护手工数据与UI；Final检查重复Setup内存改动仍保留，不跑任何旧Setup。改变农舍原点时须同步zone.origin与overlay格网配置。

## 5. 后续交付接口

Definition(itemId)、CanPlace(def,sceneId,cell,out reason)、TryPlace、Remove、At、Capture/ValidateRecords/Clear/Restore可直接供后续步骤调用。可在稳定ID不变的前提下增家具；旋转需扩展可选方向字段并同步footprint/占用/预览，当前未实现。改变旧定义footprint需考虑既有记录，不能静默改ID或另建存档服务。

## 6. 跨Step修改影响

旧运行时7文件最小桥接：InventoryUI打开界面取消预览；PlayerToolController/PlayerDropInput在B模式不再使用工具/丢物；CraftingStation去掉固定4配方限制并保留原交易与Crafted；CraftingUI原4行分页；SaveData新增普通可选DTO，SaveSystem在原Capture/Validate/Restore接入。StorageChest、交易、农业、NPC/任务/天气和钓鱼代码不改。

B未占用：左键放、Shift左键拆、右键/Esc退、1–8选物。I/Tab/J/E、睡觉/日期/转场/恢复会结束预览，UI右键分堆保持；F5/F9在建造预览时取消模式再存取，在工具/钓鱼中仍Busy。箱子实例不注册入旧固定数组，没有双重序列化。

## 7. 验证与最短操作

真实Input System从300G空包出生、WASD进鱼店买50G斧/镐、回农场实际采木石→原工作台分页制作5栅栏→B放5/Shift拆2；之后明确API材料/摆位夹具覆盖12类、箱台、边界和存读档。额外重跑既有海/池塘完整钓鱼与九鱼JSON回归。精确PASS/FAIL/NOT TESTED与原始日志见VALIDATION。

普通游戏可以直接在鱼店购买12类物品（不必先获得工具）；或购斧镐采材后在原工作台制作。购一件→放进前8快捷格→走到农场西侧指定区域或农舍→数字选中、B→绿色左键，红色查看原因；Shift左键回收，非空箱先E清空。E操作新箱/工作台沿用原UI。F5后多放/拆一件，再F9确认恢复；进出农舍不丢家具。

Windows非Development包为Builds/Step18-Windows/Step18.exe；测试通过命令行使用Logs隔离槽，普通启动不创建QA对象。原正式存档未覆盖。人工试玩/听感NOT TESTED。

## 8. 限制与后续优化

第一版不能旋转、叠放地毯与家具或在公共区域施工；范围/保护格刻意保守，没有每帧寻路防堵算法。工作台沿用原箱形图案，室外花盆与室内盆栽复用同款Plant；来源已明示。动态物件不增加四季换色/灯光系统。农舍放置物逻辑属于农舍，但Unity对象由主场景持有，这是避免卸载丢失并保护原室内文件的有意实现选择。人工布局手感仍需用户试玩。
