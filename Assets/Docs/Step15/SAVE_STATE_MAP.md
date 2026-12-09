# Step15 状态所有权与恢复路径

开工检查：GameTime先完成日期再发SeasonChanged/DayChanged；FarmField昨日生长→干燥→今日雨；NPC按事件规划；资源原本Destroy；掉落始终在主世界SpawnedItems父物体下，即便屋内卸载也保留。存档只捕获稳定状态，不重演业务事件。

|所有者|稳定ID / 捕获|静默恢复入口与顺序|必要增量|
|---|---|---|---|
|PlayerMovement2D / Rigidbody2D|唯一显式player，body.position、Facing；PlayerInventory.SelectedHotbar|关闭业务/动作后InteriorTransition.RestoreLocation传送；RestoreSelectedHotbar|复用SetFacing/SetActionLocked；选中格静默赋值|
|GameTime|Year/Season/Day/MinuteOfDay|RestoreState(TimeSave)，末尾RefreshDisplay仅TimeChanged|不发DayChanged/SeasonChanged/HourChanged|
|WeatherSystem|CaptureState含seed/四概率/天气/已决策年月日|RestoreState直接赋值；VFX.RefreshVisuals；SeasonalVisuals.RefreshVisuals|不重抽、不发WeatherChanged，不施雨|
|PlayerWallet|Coins|RestoreCoins，末尾NotifyRestored|不执行交易/差额奖励|
|InventorySlots|24格顺序；ItemDefinition.id / count，空格也保存|RestoreSlots静默复制；全部恢复后NotifyChanged|保留原Slots实例/监听者，快捷栏仍共享0–7|
|StorageChest|已有chestId；分别24格|按ID恢复各自Slots|不复制箱或调用转移|
|FarmField|格(x,y)，96个FarmCell；作物ID用已有seedItem.id|CaptureState/RestoreState含tilled/watered/crop/growthDays/regrowing/regrowProgress及settledDate|不调用工具/播种/成长；阶段由计数派生，Refresh每格一次|
|GatherableResource|新增persistentId，Editor首次分配短GUID；58个显式引用|CaptureState/RestoreState赋Stage/HP/可见性/碰撞；随后季节刷新|有ID的原场景资源Removed时隐藏，支持回到旧档整树；无ID旧场景仍Destroy|
|WorldItem / WorldItemSpawner|动态子物体Item.id/count/position/BlockedOwner；由显式三房间坐标区域分类roomId|只清理WorldItem，RestoreStack不合并/偏移；完成加载后恢复拾取|不保存装饰/粒子；保留室内语义与leave-and-return锁|
|NpcInteractable|NpcProfile.id，Friendship/GiftedToday及giftDate|RestoreRelationship；末尾NotifyRestored|不调用赠礼/奖励/新日|
|NpcScheduleMover|同一NPC的body.position/Facing|RestoreMotion，按恢复时间/天气规划当前目标；加载中暂停物理移动|不保存BFS路径/动画帧/Talking；不回home|
|QuestJournal|四个QuestDefinition.id、state、visited|CaptureState/RestoreState，末尾NotifyRestored|不TryAccept/TryTurnIn；Ready继续动态计算；加载中忽略区域进入|
|InteriorTransition|户外空roomId或三roomId，门doorId、实际returnPosition/Facing|CaptureLocation/RestoreLocation，复用Bind/CameraBounds，最多一屋Additive|不模拟E进门，不覆盖已存返回点；静态家具/门无需存|
|SleepInteractable|原床代理仍调用唯一originalSleep|Slept事件后等待原日期淡幕完成再Save|不监听DayChanged抢存；02:00不自动存|

SaveSystem只组织捕获/预检/恢复顺序和文件IO；SaveData集中DTO与短房间注册结构，只有两个新增运行文件。引用和ID由本步Editor Setup一次明确接线，不在F5扫描全世界。未支持UI开关、工具中间帧、粒子、可移动家具（原玩法不存在）、云档/迁移。
