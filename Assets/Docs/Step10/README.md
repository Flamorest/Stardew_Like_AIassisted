# Step10：NPC 对话与独立关系

## 1. 目标与边界

海滩原四位居民升级为人物资料、日夜/熟悉台词、两个一级话题和当前快捷栏赠礼；每人关系0–100，每人每日一次，重进Play从初始关系开始。只有一个共享对话面板，不再被旧4秒计时截断。

NPC仍在原地；不做寻路、日程、进屋、任意对话树、节日、生日、婚姻、礼物品质、任务或存档。Step11负责日程、Step12室内、Step13任务、Step15持久化。

## 2. 与 Step00–09 的联系

| 来源 | 本步实际复用 |
|---|---|
| Step00 | 四个NPC实例、原Sprite/Collider/Transform/FootSorting、地图/相机，原Lewis/Marnie/Jas大头像像素 |
| Step01 | 原ItemDefinition、同一PlayerInventory/24格/共享前8格、SelectedHotbar与OnChanged、Canvas/EventSystem |
| Step02 | 原G/ShiftG和WorldItem拾取，送礼不生成掉落 |
| Step03 | 原PlayerInteraction独占E、IInteractable、NpcInteractable；保留speaker/line与InteractionUI.Show计时提示能力 |
| Step04 | 原wood/stone/ore/fiber作为普通礼物，不改掉落 |
| Step05 | 原GameTime.Hour、DayChanged、TimeChanged与原睡觉/夜色，不改事件顺序或暂停时间 |
| Step06 | 原作物ItemDefinition可赠礼，Hoe/Can/GridPrimaryAction种植/收获行为保持 |
| Step07 | 两箱Slots独立；送礼只精确扣玩家选中槽，箱存量不供礼 |
| Step08 | 原CraftingUI/合成API继续通过InventoryUI.SetOpen互斥 |
| Step09 | 原ShopUI/PlayerWallet/目录/交易保持，赠礼不收取或奖励金币 |

旧类只做必要增量：NpcInteractable增加关系/每日事件/赠礼；InventoryUI增加dialogueUI与IsDialogueOpen、关闭分支；PlayerToolController和PlayerDropInput各检查同一对话状态。PlayerInventory、InventorySlots、时钟、InteractionUI和E最近目标算法不改。

## 3. 模块与核心数据流

```text
原 E → 原 IInteractable/NpcInteractable → 共享 NpcDialogueUI
         ↑ NpcProfile静态名字/头像/三问候/两话题/喜恶
Give Gift → 原SelectedHotbar → CanGiveGift → 原TryRemoveFromSlot(index,1)
         → 实例friendship裁剪 + giftedToday=true → FriendshipChanged → UI
原 DayChanged → 各NPC清当日标记，保留累计关系
```

SO只有静态配置；关系和当天状态是四个场景NPC的独立字段。Awake从initialFriendship复原，赠礼只扣当前格1件，不跨格搜索、不读箱子/金币/地面。喜欢+10、中性+3、讨厌-5，再Clamp到0–100。成功后才标记已送，失败不扣物品或发关系事件。关系满100仍可送并占用当天资格；反馈显示喜恶规则的名义变化值。

开场明确 **Hour>=20或Hour<6夜间 > friendship>=40熟悉 > 普通**；所以游戏日00:00–01:50仍为夜间，不会解锁新日赠礼。两个话题在40关系后也使用熟悉回应。只做一级选项，Back回开场。对话打开时订阅背包/当前NPC/时间事件，Update只查距离，不每帧扫描库存。

每个NPC在OnEnable订阅DayChanged、OnDisable退订；当天重新启用不取消上限。记录赠礼时的(Year,Season,Day)，禁用跨日后再启用能补清标记，不重复订阅。日期事件只重置giftedToday，不清friendship。

## 4. 关键代码、资产与 Inspector

| 文件/对象 | 可调内容 |
|---|---|
| Assets/Scripts/NPC/NpcProfile.cs | id/displayName/portrait、三开场、topics[2]各普通/熟悉回应、likedGifts/dislikedGifts；ConfigurationError检查冲突 |
| Assets/Scripts/NPC/NpcDialogueUI.cs | 同一Canvas共享面板、两话题/Back/Give Gift/Close；closeDistance=3.5，1120×400居中，文字/尺寸可改 |
| Assets/Scripts/Interaction/NpcInteractable.cs | 每实例profile/inventory/clock/dialogueUI、initialFriendship=0；运行friendship/giftedToday在Inspector查看 |
| Assets/Data/NPC/Grandpa.asset | grandpa：喜欢stone/ore，讨厌fiber，旧船/海滩故事 |
| Assets/Data/NPC/Grandma.asset | grandma：喜欢parsnip/strawberry，讨厌stone，家庭/食物 |
| Assets/Data/NPC/GranddaughterA.asset | granddaughter_a：喜欢blueberry/pumpkin，讨厌ore，冒险/森林 |
| Assets/Data/NPC/GranddaughterB.asset | granddaughter_b：喜欢rope/plank，讨厌fiber，收藏/小制作 |
| Assets/Art/NPC/Step10/*.png | 4张原图64×64正常表情派生图，坐标/PPU/Pivot见NPC_ASSET_MAP |
| Assets/Editor/Step10/ | Setup、Editor/API检查、真实输入两次Play验收 |

四个世界坐标依次(57,24)、(69,22)、(63,20)、(79,17)。玩家站在NPC南约1.1单位朝上E；仍用原reach=1/radius=.55查询，实际面对其他方向也按原算法工作。closeDistance只是打开后关闭距离，不扩大E可触达距离。

Setup Step10只补缺失配置；重跑保留资料文本/喜恶、关系初值、UI位置/距离与GUID，不移动NPC，不Apply历史Prefab。原speaker/line不删：没有profile的旧场景仍用原InteractionUI.Show，其他提示仍可计时关闭；当前四人使用独立按钮对话视图，打开时隐藏旧提示。

## 5. 后续交付接口

NpcInteractable公开 Friendship、GiftedToday（只读），FriendshipChanged事件、CanGiveGift(out reason)、TryGiveGift(out feedback)。赠礼API负责库存/关系规则；当前UI负责对话打开/距离上下文校验。未来调用者也应先保证有效交互上下文。NpcProfile.Greeting/Reply/GiftEffect提供确定性条件结果，无随机叙事框架。

Step11移动原NPC时保留同一组件/Profile与状态，面板会因走远关闭，需复查路线与碰撞。Step12室内复用或恢复NPC时沿稳定profile.id识别，不能给同一人复制独立关系。Step13可读Friendship/GiftedToday或使用TryGiveGift返回成功来判断任务，本步没有任务事件框架。

Step15按npcId保存friendship、giftedToday及赠礼所在游戏日期；加载时需恢复对应日期，避免重新启用时误判每日资格。当前没有写存档/恢复API，也没有将运行数据写回Profile；重进Play默认复原初值。

## 6. 跨 Step 修改影响

修改NPC id会影响未来日程/任务/存档映射；改头像只动Profile引用。DayChanged的游戏日语义与顺序同时影响作物、送礼及未来日程；不能把显示小时00:00当新日。TryRemoveFromSlot必须保持精确槽、足量才扣、事件一次，否则礼物会误删其他栈。

InventoryUI.IsOpen继续仅表示原背包面板；新IsDialogueOpen单独表示对话，不靠打开背包来屏蔽世界。NPC.Open先SetOpen(false)正常关商店/箱子/合成，旧业务窗口SetOpen又会正常关NPC。NPC关闭不重排背包。Esc/I/Tab在对话时只关对话，不同帧弹背包；1–8或点击原快捷栏继续切礼物。世界工具/种子/收获和G/ShiftG在对话状态屏蔽，关后恢复。E仍只由PlayerInteraction处理，重复E重新显示当前对象开场，不会再赠礼。

面板在原Canvas排序10，世界夜色排序5；居中留出右上时钟和底部快捷栏。改变Canvas排序、面板尺寸或输入关闭顺序后要复查遮挡/点击穿透。送礼不暂停GameTime。

## 7. 人工步骤与实际验证

Game→Play→F6（Editor物品夹具，含防风草3件），I打开背包，把防风草移到前8格并选择对应数字键，关闭背包。从农场沿路走到Grandma南侧(69,20.9)，朝上E。查看名字/头像/两个话题，各点一次并Back；Give Gift后该格-1、Grandma+10，立即再点/重复E不能扣第二件。Grandpa同日仍能独立收礼。

到农舍原门(26,63.6)朝上E睡觉，次日再送可接受；关系保留。石头给Grandma是-5，给Grandpa是+10。F8工具只能预览，不能赠送。F9是原种子调试入口，不提供专用赠礼数据或关系作弊键。20:00/午夜问候与40熟悉台词按上节确定规则。

Esc/I/Tab、Close或走远退出。退出后确认I背包、G/ShiftG、箱子/工作台/鱼店E继续工作。完整原生验收入口 Tools > Farm Lab > Run Step 10 complete acceptance；运行时不要同时手动输入。Editor/API与实际Input System/Collider/uGUI分别见 [VALIDATION.md](VALIDATION.md)、[PLAYMODE_VALIDATION.md](PLAYMODE_VALIDATION.md)；原图/场景保护审计见 [DELIVERY.md](DELIVERY.md)。

Unity 6000.3.6f1 原生完成 **28项Editor/API、66项Play检查，最终全部通过**。主流程包含两次Play；首轮把旧农场告示牌计入居民的计数断言已修正，另一次短Play只复测复原与旧提示，详见DELIVERY。四人的E/话题/Back/Close、赠礼三种喜恶、独立每日限制、实际睡觉、午夜条件、高好感、禁用/启用跨日、输入屏蔽、旧系统精简回归已执行。截图为实际491×262 Game View并已查看：[Grandpa](Dialogue_Grandpa_Play.png)、[Grandma](Dialogue_Grandma_Play.png)、[A](Dialogue_GranddaughterA_Play.png)、[B](Dialogue_GranddaughterB_Play.png)、[送礼后](Gift_Success_Play.png)、[夜晚](Night_Dialogue_Play.png)。

## 8. 已知问题与后续建议

两位孙女是项目人物设定，使用Jas图两种装扮，不声称原素材是两个人。原Step03角色朝向差异、Step06物种候选/作物与Step08合成图标占位保持历史记录。UI沿用英文LegacyRuntime，无中文字体扩展、配音或送礼动画。

NOT TESTED：Windows独立构建、多分辨率人工观感、用户长时间连续手玩。关系当前只在Play会话中；没有NPC移动、室内、任务或存档实现。自动化与真实截图检查不能代替用户人工体验。Unity后台Search/TLS与实际业务错误分开记入DELIVERY。
