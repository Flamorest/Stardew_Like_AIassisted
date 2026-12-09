# Step15：单槽 JSON 存档与读档

## 1. 目标与边界

F5 保存、F9 读取原游戏运行状态；床边 E 睡觉的日期淡幕结束后自动保存；停止再Play仍初始化原世界，只有 F9 才读旧档。覆盖玩家位置/朝向、选中快捷格、24格背包、金币、两箱、96格农田、58个可采集资源、地面掉落、四名原NPC、四任务、时间天气和三间室内/户外回程。

单槽、version1、JsonUtility、同步文件写入。不做选档菜单、云档、迁移、压缩、PlayerPrefs、录像或通用持久化框架。保存玩法状态，不保存面板开关、动画帧、BFS路径、相机插值或粒子位置。

## 2. 与 Step00–14 的联系

Step00/03 复用唯一原玩家/刚体/朝向、镜头、E与工具；Step01/02/07 复用 ItemDefinition.id、原Slots、两箱和WorldItem；Step04 增加原资源固定ID和可恢复Removed状态；Step05 保留原扩展日界、夜色/日期淡幕；Step06 保留原水分/成长/复收计数；Step09 直接恢复钱包，不买卖补差额；Step10/11 使用同一NPC/Profile、关系/送礼日期和物理移动；Step12 按原Scene/门绑定最多一间屋；Step13 直接赋任务state/visited，不领取或结算；Step14 恢复当日天气缓存与农田settledDate，不重抽或重新施雨。

承接：各原状态所有者 → SaveData数值/稳定ID快照 → SaveSystem文件预检/恢复排序 → 原系统继续经营。逐项接口见 [SAVE_STATE_MAP](SAVE_STATE_MAP.md)。

## 3. 模块与核心流程

新增两个核心运行文件：SaveData.cs集中Serializable DTO和三房间的短注册结构；SaveSystem.cs集中显式引用、Capture、ValidateData、Save/TryRead/Load、恢复协程、F5/F9和睡觉后保存。不建新单例/Provider/反射接口，不每次按键扫描世界。动态掉落仅查询已知itemParent下WorldItem。

保存：稳定状态检查 → 完整Capture/校验 → 写.tmp → 初次File.Move、覆盖File.Replace。写失败保留已有正式文件。读取：先读/解析/完整ID与数量/日期校验，失败不关当前UI、不清包、不卸载屋。

通过预检后：锁输入/暂停时间和NPC、关业务/动作 → 静默时间与天气缓存 → 钱包/库存/箱/任务/关系 → 农田/资源 → 清除旧WorldItem → 原转场组件卸旧屋/载目标屋、恢复玩家和真实返回点 → 原样生成掉落 → 季节/天气外观刷新 → 四NPC按当前日期天气各规划一次 → 单次HUD/视图通知 → 解除锁。区域Trigger在恢复阶段忽略传送带来的进入事件。

不发送DayChanged、SeasonChanged、HourChanged或WeatherChanged；最终GameTime.RefreshDisplay只通知TimeChanged。读档不长作物、不清送礼标记、不奖励任务、不浇雨、不重掷天气。NPC恢复完成后继续正常行走，所以位置精确性在最终通知、解除暂停前验证。

## 4. 文件、配置、ID与操作

Assets/Scripts/Save/{SaveData,SaveSystem}.cs；Assets/Editor/Step15/{Step15Setup,Step15Validation,Step15PlayCheck,Step15BuildCheck}.cs；原Game场景追加Step15_Save及原Canvas中的小型深绿金字反馈条，没有新Canvas/EventSystem。Inspector明确接线原状态对象、21个Item、4Crop、2Chest、58Resource、4NPC和3Room；feedbackSeconds可调，重复Setup保留现有参数与布局。

物品ID用原ItemDefinition.id；作物用原seedItem.id；箱为chest_farm/chest_beach；NPC和任务沿用原稳定ID；资源persistentId由Editor首次分配res_加12位GUID，后续保留；房间ID为原Scene名，doorId为原户外门。室内掉落虽挂主世界父物体，以显式、互不重叠的三房间世界坐标区域确认逻辑roomId，恢复时校验位置一致。

正式路径为Application.persistentDataPath/StardewVal_Like/save_01.json，SaveSystem.SavePath只读查询，Play启动Console打印Save slot实际路径。完整字段与查看方式见 [SAVE_FORMAT](SAVE_FORMAT.md)。自动验收显式改用独立测试目录，不覆盖正式槽。

F5保存、F9读取；Editor种子注入改为Shift+F9（F6/F7/F8保持），旧提示同步更新。工具未结束、日期淡幕、进出屋及读档中拒绝F5/F9并显示Busy；完成后重按。业务模态打开时暂隐藏存读提示条，避免覆盖原标题/交易；关闭后显示当前提示。F9可关闭I/J/箱/制作/商店/对话后恢复，不恢复旧模态。床边E自动保存，02:00仅跨日、不自动保存。

## 5. 向 Step16 提供的接口

使用SaveSystem.Save/Load、IsBusy/IsRestoring、LastMessage、SavePath；Capture返回完整DTO，TryRead先解析预检。UI优化可复用这些入口，不直接改各业务私有字段。发布前可制作发行版Windows Build、音效/存读反馈与体验优化。版本只支持1；新增玩法字段时统一更新DTO/校验/对应状态所有者及往返测试，不承诺当前文件未来兼容。

## 6. 跨 Step 修改影响

原代码新增短静默状态入口，业务算法保持。InventorySlots保留对象与订阅者，恢复24格不经Add/交易；钱包/关系/任务通知集中到完整状态后。FarmField保存settledDate、真实growthDays/regrowProgress，阶段从计数派生，不重复存显示值；加载不调用种植/浇水/跨日。

有persistentId的原资源清空后Renderer/Collider隐藏、Stage=Removed而保留原对象；因此旧档能恢复整树/原HP，后期档能恢复清空。无ID的旧场景资源仍按原规则Destroy；历史Step04/14旧验收中“树对象==null”的断言不适用于已接入持久化的Game，正式新验收按Stage/可见性/碰撞检查。季节刷新按恢复阶段显示Whole/Stump，不生成对象。

掉落恢复不调用带合并/偏移的普通Spawn，逐堆RestoreStack保留数量和位置；先传送玩家再恢复owner锁，避免用旧玩家位置判锁。加载期间关闭这些拾取Collider，完成后沿原leave-and-return规则拾取。静态家具/海岸/门不保存、不重建；原三个室内Scene和BuildScene列表保护。

InteriorTransition恢复入口不模拟门E，不覆盖已存户外返回点；原相机边界来自原屋与户外缓存。NPC恢复关系与送礼日期后按当前目标重建BFS，不回home；Talking不恢复，关窗后正常继续。Quest Ready继续由当前库存/钱包/visited动态计算。

## 7. 手动验收与验证记录

1. 打开Assets/Scenes/Peninsula_Game.unity→Play，采集/种田、改背包和箱、做任务后F5，查看Saved与JSON。
2. 继续消费、砍树、移动、跨日或换季，再F9；背包槽位、资源阶段/HP、田地、金币、关系/任务应回到保存时。
3. 三间屋分别F5，出屋移动后F9回到原室内位置；南门E返回实际入口。屋内无雨雪，户外恢复天气。
4. 农舍床边E，等待淡幕和Saved；F9只恢复已结算新日。停止Play再Play是原初态，F9从磁盘加载。I/Tab/J/G、交易、工具继续可用。

Editor菜单：Setup Step15补缺失引用，Validate Step15配置检查，Run Step15 complete acceptance执行声明的API/输入fixture与三次Play。结果见 [VALIDATION](VALIDATION.md)、[PLAYMODE_VALIDATION](PLAYMODE_VALIDATION.md)、[DELIVERY](DELIVERY.md)，原生日志和受保护文件审计在Logs/Step15-*。测试用材料/时间/远程站位不宣称自然游玩。

## 8. 限制与后续

只接受本工程当前稳定ID/数量和version1。读文件预检保证常见损坏不改世界；不实现任意Unity加载异常的大型事务回滚。读档清除瞬时动作与面板，重算路线，未保存亚秒tick积累。静态三房间区域若将来移动，应同步注册表；不支持任意用户新增移动家具/生成资源。单次文件最多4MiB，掉落最多4096堆，超过会明确拒绝。人工多分辨率、长期连续游玩、发行版性能/兼容性仍需Step16验证；实际Windows构建与进程验证结果以DELIVERY为准。
