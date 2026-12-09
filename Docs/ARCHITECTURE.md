# 架构边界（Step18增量）

原Step00–17架构详见各Step文档。Step18仅增加Placement的配置→控制器→实例三层，复用原库存/箱/合成/交易/音频。

PlacementController持有占格字典与玩家对象列表；Grid负责坐标，Zone负责范围/保护区，CanPlace负责一次规则检查。Prefab inactive实例先绑定原场景服务再激活。主场景持有对象/Overlay，农舍局部坐标用明确原点映射，Additive静态房间原文件不变。

SaveSystem依次校验→Capture/原写盘→恢复原位置场景→Placement静默重建。动态箱数据只属于placedRecords，固定箱仍旧数组，避免重复保存。旧31物品/数字工具枚举及原交易/天气/任务算法没有重写。

Step19：一个 GridPathfinder 共享原 NpcGridPath 几何规则的静态净空缓存与户外放置占用；四名原 NpcScheduleMover 保留日程/天气目标决策，各持一路径/最小 FSM，A* 只读缓存。原 NpcGridPath 是同一 A* 的旧工具兼容入口，没有第二套 BFS 调度。Placement 成功实体事务/Resource 碰撞阶段通知更新版本，居民只在无路或未来路线失效时重算。原对话 UI 发开关通知；SaveSystem 恢复资源/房间/放置物后刷新导航，再恢复NPC实际脚底并规划。

Step20：AnimalDefinition静态物种数据、FarmAnimal单体FSM/原帧/有限路线、AnimalHusbandry两建筑注册与喂养/日结/收取事务；AnimalStation仅代理原E到购买或食槽。复用GridPathfinder.Search算法，动物按大体型净空建立小区域缓存，不复制A*或使用NPC体型缓存。动物用层2避免进入居民静态障碍，实际移动BoxCast仍等待原玩家。

动物实体唯一列表留在主场景，逻辑roomId随天气/时间切换活动区，房间可见性控制Renderer/Collider，不在两个Scene各复制一只。日界只由GameTime驱动，统一结算后分配新饲料；SaveSystem恢复资源/放置物/房间后静默恢复动物与两食槽，再继续AI。产品进入原InventorySlots，再供原商店或未来Step21加工。

Step21：ProcessingRecipe静态配置、ProcessingMachine单批实例与时间戳、ProcessingUI小面板。Step18 PlacedObject显式绑定原SaveSystem，保存追加字段在同一PlacedRecord；原时间恢复后重建并按绝对游戏分钟惰性推导Ready，不建第二存档/时钟。

Step23：MineGenerator只产数据；MineLevel复用InteriorRoom/Transition按种子构建单矿洞场景的五层，MineRock走IToolTarget，MineEnemy共用三种FSM并调用原A*；PlayerCombat合并简单HP/剑判定，原ToolController唯一左键与动画接触继续负责动作。SaveSystem恢复MineSave后原加载器重建，再恢复原drops，不创建第二存档。
