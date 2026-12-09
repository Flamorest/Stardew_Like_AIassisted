# Step13：任务与事件

## 1. 本 Step 目标与边界

原四名海滩NPC各提供一个独立任务。原E打开对话，任务条点击ACCEPT QUEST，条件满足后回同一人点击TURN IN；J查看四行日志。只有NotStarted / Active / Completed三种运行状态，Ready按当前背包或区域记录与钱包容量计算。

|questId|发布/提交身份|条件|奖励|
|---|---|---|---|
|repair_pier|grandpa|wood10、stone5|100G|
|family_dinner|grandma|parsnip3|80G、好感+10|
|forest_trip|granddaughter_a|接取后进入森林区域，再回来|50G|
|little_crafter|granddaughter_b|rope2|60G、好感+10|

可同时接取、跨日完成；修复码头是交付任务标题，目前不会改码头美术或碰撞。没有每日/随机任务、任务链、期限、剧情过场、物品奖励、室内NPC日程或存档。

## 2. 与前面 Step 的联系

Step10原NpcProfile.id、NpcInteractable、NpcDialogueUI、两话题/Back/每日送礼保持；任务奖励不调用TryGiveGift。Step11原NPC身体、寻路、帧数组、三时段日程完全不改，发布身份不绑定NPC所在坐标。Step12主世界和唯一玩家持续加载，三屋、床、柜台仍用原转换组件；室内不生成居民或Journal副本。

复用Step01/07原PlayerInventory / InventorySlots的24格和共享8快捷格、跨槽TryRemoveItem、Clone/CopyFrom；只读玩家材料，箱子不供料。复用Step09钱包TryChangeCoins与事件，Step04采集/掉落拾取、Step06作物、Step08fiber4→rope1。没有第二套容器、金币或事件总线。

```text
原 E → 原NPC对话任务条 → QuestJournal 接取
原背包变化 → 日志/对话刷新当前交付资格
森林 OnTriggerEnter2D → 仅Active任务记录visited
回原NPC提交 → Clone扣齐材料/钱包预检 → 一次提交 → 状态/奖励/事件
                         ↓
               常驻主世界保存本次Play进度
```

## 3. 模块与核心技术逻辑

QuestDefinition只保存静态配置，四个SO不写运行进度。QuestJournal挂原玩家，两个短数组分别存状态、visited；按稳定questId查找四项，不用全局单例/数据库/条件树。CanTurnIn与TryTurnIn共用Prepare：验证Active和原NPC引用，Clone跨槽足量扣料，long检查完整奖励不超过int.MaxValue。任何预检失败都不动实际数据、不发结算事件。

材料提交通过原Slots.CopyFrom(trial,beforeNotify)保持同一个Slots对象；回调先标Completed、更新原NPC好感，再通过原钱包入口加金币，随后发好感、背包及Journal.Changed。NpcInteractable.ChangeFriendship(delta,beforeNotify=null)只有Clamp和配对通知：这个可选回调让钱包事件发生时也已看到最终好感，沿用旧CopyFrom的简单方式。满100仍执行配对加金币，但不发无变化的好感事件。提交中布尔标志拒绝重入，重复提交Completed任务不能再发奖。探索完成不CopyFrom背包，直接结算。

库存进度是实时查询，不累计采集历史。放箱、出售、丢弃或赠礼会改变可提交资格。Journal.Changed只通知接取/首次到访/完成；QuestUI订阅它及原背包OnChanged，原NpcDialogueUI在打开时订阅，关闭时退订。没有每帧扫描全部任务和库存；探索只在玩家Collider进入时调用VisitArea，未接取不记、重复进入不重复通知，也不自动领奖。

J由原InventoryUI统一监听；Esc/I/Tab关闭日志，业务窗口、对话、门切换均经原SetOpen互斥。日志屏蔽工具/播种/收获和G/ShiftG；打开时取消尚未命中的工具动作，避免随后命中穿透。移动和时间照常进行，E可以转入原NPC/门/箱/工作台交互并关闭日志。

## 4. 关键代码、资产和 Inspector 参数

4个新运行文件位于Assets/Scripts/Quests：QuestDefinition（材料结构/目标枚举同文件）、QuestJournal（状态枚举同文件）、QuestUI、QuestAreaTrigger。四份SO在Assets/Data/Quests：RepairPier、FamilyDinner、ForestTrip、LittleCrafter；材料、数量、描述、接取/完成台词、金币/好感均可调整，id和giverNpcId应稳定唯一。

QuestJournal显式引用原inventory/wallet、四份definitions和四个givers。原Canvas新增QuestUI/日志，原对话面板只追加一条任务区，没有挪动旧头像、话题、礼物和关闭按钮；740×74任务条位于面板左上方，1040×400日志居中，保持HUD/快捷栏可见。无新增Canvas/EventSystem/原图；详见QUEST_ASSET_MAP。

主世界Step13_FarmForest：中心(32,54)、BoxCollider2D大小(2,2)、isTrigger，areaId=farm_forest，journal显式接原玩家。原生地面/脚底BFS及2.8×2.8完整实体余量检查通过；出生点(31,63)到区域有路，未占农田、海水、房屋或主要交互。位置在池塘西北侧林间空地；J的森林描述持续显示坐标。触发器无新阻挡，不改NPC路径数据。

Tools > Farm Lab > Setup Step 13只补缺失SO、组件、UI及触发器，保留已有奖励/材料、区域位置大小和手调布局；不调用任何旧Setup/Builder。Validate Step 13检查配置；Run Step 13 complete acceptance执行Editor检查、API边界、真实输入和重进Play；parallel quest API followup可定向检查同时Active。

## 5. 向后续 Step 交付的接口

QuestJournal：GetState(id)、HasVisited(id)、ForNpc(npc)、Giver(definition)、CanAccept/TryAccept(id,原Npc,out reason)、CanTurnIn/TryTurnIn(id,原Npc,out feedback)、VisitArea(areaId)、Progress/Status、Changed。UI负责世界距离/当前对话上下文，业务层验证原NPC身份和材料/奖励条件。不要把NPC当前位置当身份或通过改SO记录完成。

Step14如有实际天气任务，可扩展明确目标类型，本步未订阅天气。Step15按questId保存NotStarted/Active/Completed和visited；读档重算当前背包和钱包下的Ready，不保存易过期的Ready状态，并与原物品/金币/NPC关系同批恢复。Step16可做统一输入/界面验收。本步没有写PlayerPrefs或存档接口假装完成持久化。

## 6. 跨 Step 依赖及修改影响

旧运行类仅5个必要修改：NpcInteractable增加安全好感入口；NpcDialogueUI追加任务引用/按钮/事件刷新；InventoryUI增加J及互斥/关闭分支；PlayerToolController检查统一世界输入屏蔽；PlayerDropInput增加日志时拒绝丢弃。旧赠礼方法、E查询算法、金币/库存算法、时钟、NPC移动、室内转换均未重写。

改questId/giverNpcId会影响任务映射和未来存档；改areaId需同时改定义和触发器；移动区域后要重新检查真实地面/树干碰撞和通路。改InventorySlots.CopyFrom通知语义或钱包入口会影响结算观察者一致性。改Canvas尺寸要复核任务条与HUD/快捷栏，不要重跑旧UI Builder覆盖布局。

## 7. 人工测试方式与实际验证状态

打开Peninsula_Game→Play，沿原路到海滩找移动中的四人。Grandpa面前E，话题和Give Gift照旧，点ACCEPT QUEST；采集木10石5（Editor也可F6辅助，但属于夹具），回他面前交付，材料准确减少、+100G，再点不能重复领。

Grandma接任务后带3防风草交付：+80G/+10好感且仍可当天送礼。孙女B带2绳索：可在农舍东侧工作台用fiber4制作一根，做两次后回她处交付，+60G/+10好感。孙女A接任务后走到(32,54)森林空地，J会显示Ready，再回她处领50G；未接取先去不计。

J核对四条状态，Esc/I/Tab关闭；开日志时尝试左键砍树、播种/收获和G/ShiftG，应无消耗/命中。进三间屋、床边E睡觉及02:00跨日不清任务；未交付但visited的探索记录也保留。停止再Play恢复初始未接取、300G、空背包/田地和初始关系。

最终原生编译、41项Editor/API和59项Play检查通过（含并行Active、再次Play初态恢复）。配置/API与真实Input System/uGUI/物理结果见VALIDATION和PLAYMODE_VALIDATION；夹具、首轮修正和证据见DELIVERY。真实截图：Quest_Accept_Play、Quest_Progress_Play、Quest_Completed_Dialogue_Play、Quest_Forest_Play、Quest_Journal_Active_Play、Quest_Journal_Ready_Play、Quest_Journal_Completed_Play（均PNG，原491×262 Game View）。户外远程站位、测试物品/作物成熟/时间边界明确为Fixture，未冒充全程徒步或自然等待。

Windows独立Build、人工多分辨率与长期手动测试：NOT TESTED。

## 8. 遗留问题与后续建议

四个固定任务不重置为每日任务；领取/交付仍需到户外原NPC处。没有NPC头顶标记、导航地图、区域装饰标识、码头修复视觉、剧情过场或声音；森林位置通过对话与J说明。只给金币/好感，不做物品奖励容量回滚。进度限当前Play会话，存档、天气条件、复杂任务链留给以后实际需求。
