# 接口契约（Step18增量）

- AddItem返回剩余数量；TryPlace成功后才扣1，非法格/无库存不改变世界。GroundTile只写Overlay，Remove不能改原地表。多格先全格校验再一次提交。
- At仅返回本系统实例，固定家具永远不可拆；非空新箱必须清空。Remove回包失败时原Spawner只掉剩余1件。
- B模式占用世界左键；UI/工具/钓鱼/日期/转场禁入并清预览。E先退出建造再交互，UI右键分堆不被抢占。
- placedRecords可缺省且version仍1；sceneId/layer/局部锚点与定义footprint解释位置。Clear/Restore无消耗、返还、制作、奖励或跨日事件。动态箱用原SlotSave24槽，不加入固定chests。
- CraftingStation允许非空配方数组；CraftingUI仍四行，通过Page映射当前配方索引。新工作台转发原Crafted通知，不复制结算。
- Zone.origin必须与实际房间Grid原点一致；扩大bounds/修改footprint应考虑已有记录和保护格，当前无自动迁移/旋转。

- Step19 GridPathfinder.FindPath返回原Grid格坐标相邻路径（含起点/终点）或空；四邻接成本1、曼哈顿启发。只有目标格本身被占时，才在maxGoalSearchRadius内找替代站位；可站但断连的目标返回失败。
- 一个共享静态缓存按原居民相同Capsule尺寸建立；动态实体只读sceneId为空的SolidPrefab，GroundTile/农舍家具不阻断户外。Placement成功放拆与Resource阶段变化才通知；CanPlace/库存/回收语义不变。
- Talking只暂停对应居民，目标仍接受时间/天气更新；关闭/距离退出时从当前脚底规划最新目标。NewDay不再瞬移回home。Blocked等事件重试，不每帧全图查询。
- v1不增加寻路/FSM字段。Restore完成资源与placedRecords后刷新导航，再RestoreMotion；暂停期间保留保存的实际位置/面向，最终通知不重发DayChanged/WeatherChanged。Step20复用缓存前必须核对动物占地，行为决策不共用居民关系/日程。

- Step20新增可缺省animals/husbandry仍为v1：稳定整数animalId、nextAnimalId、业务状态、两库存与结算日期；旧档归一化为空动物/0饲料/nextId1，不在F9或进屋时重复发赠送动物。路径/动画/临时FSM不入JSON。
- 动物日界顺序为旧fedToday成长/生产/再生→清当日标记→按ID分配新饲料→换活动区。年月日幂等且恢复不触发结算；WeatherChanged发生在新日期业务结算前时，延迟换区到结算完成。
- 两建筑归属固定、区域有界。场景切换只控制同一实体的可见性/碰撞；不可见动物不寻路，仍结算业务。Step18正常建造区不扩大，实体版本改变使动物小缓存失效，GroundTile不阻挡；无可走户外格时保持原室内站位。
- 收取先用原Slots克隆验证完整容量，再CopyFrom同时清ready/设置剪毛，最后原NotifyPickup；满包不清待产物，不改成掉落。加工系统只读稳定产品ID，经原背包/配方接口消费，不直接篡改动物ready。
- InteriorTransition.RoomChanged在实际转场完成后通知；恢复期间由动物模块忽略，随后按保存的roomId/实际脚底重建。AnimalStation由原InteriorRoom.Bind绑定主场景owner，不创建新加载器或E监听。

- Step21 TryStart只在Idle且背包完整扣料后提交配方/开始分钟；TryCollect只有Ready且整笔入包后清批次。CopyFrom回调保证库存通知看到一致业务；满包/重复输入不丢失或复制产品。
- PlacedRecord v1追加processingRecipe/processingStart，空/0为旧档Idle；机器非Idle禁止回收。时间戳按原完整年季日与扩展分钟计算，F9不重扣料、不发产品，所有运行状态只属于实例。Step22可调用同一事务接口，不复制时间或库存算法。

- Step23 MineSave是可缺省v1组，旧档inactive/HP100；稳定实体ID=格点x+y*保存宽度，Record先提交死亡再原Spawner掉落，F9不发奖励。活怪按出生点和保存HP恢复，不保存FSM/路径。
- 矿洞只用一个玩家与Additive房间；切层/主动离开/完成/失败清除洞内未拾取地面物，已入包及农场资产保留。原SaveRoom/drops/location通路沿用，不在农场改B/工具/钓鱼语义。剑通过原动画接触跳过Hoe农业事件，每挥每敌一次。
