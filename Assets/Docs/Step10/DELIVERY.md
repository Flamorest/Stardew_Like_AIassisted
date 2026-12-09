# Step10 实际交付

2026-10-23 / Windows / Unity6000.3.6f1。使用同工程工作区隔离副本原生编译、增量接线与真实Input System/Collider/uGUI验证；核对源场景无并发修改、脚本GUID和逐块增量后回写。未运行旧Builder，未调整Hub/License/.NET/证书。

## 新增与最小修改

- 两个新核心运行时文件：NpcProfile.cs（同文件Topic值结构）、NpcDialogueUI.cs（同一Canvas共享面板）。四份Profile在Assets/Data/NPC，四张原图像素派生头像在Assets/Art/NPC/Step10，来源见NPC_ASSET_MAP。
- 原NpcInteractable.cs保留IInteractable、speaker/line，新增每人独立Friendship/GiftedToday、初值、事件订阅、条件资料和TryGiveGift。原PlayerInventory、InventorySlots、GameTime、InteractionUI及PlayerInteraction不修改。
- InventoryUI最小增加dialogueUI/IsDialogueOpen、统一关闭键与SetOpen互斥；PlayerToolController增加对话屏蔽；PlayerDropInput增加原InventoryUI引用与对话时DropSelected屏蔽。没有第二个E监听或输入管理器。
- 3个Editor脚本提供Setup、API/配置检查、真实输入验收；Tools/Step10包含可复现裁切及验证回写脚本。文档沿用八节README，根README只追加导航。
- Game场景942→1028个序列化块，所有942旧块保留，86新块仅共享UI。9个旧块必要变化：Canvas组件/子项2、InventoryUI1、PlayerDropInput1、四位NPC各追加配置/初始运行字段4、旧告示牌组件自动序列化新增字段默认值1。告示牌profile/inventory/clock/dialogueUI均保持空，旧speaker/line与计时行为保留。
- NPC原Transform/Collider/Sprite/排序和全部历史Prefab覆盖逐块一致。181张旧PNG、481份旧meta、旧物品/目录/配方/动画/文档/工程设置全部按SHA256核对；无原图/meta改写。

## 核心接口与玩法

NpcInteractable：Friendship/GiftedToday只读、FriendshipChanged、CanGiveGift(out reason)、TryGiveGift(out feedback)。赠礼规则只读当前SelectedHotbar，原TryRemoveFromSlot精确扣1；喜欢+10/普通+3/讨厌-5，Clamp0–100，每人每日一次。日期事件只清当天资格；禁用/重启订阅不会解锁同日赠礼，禁用跨日再启用会补清资格。

NpcProfile：Greeting/Reply/GiftEffect。夜晚(20:00起和00:00–01:50)>关系>=40>普通；话题也在40后切熟悉回应。静态SO不保存运行关系。NpcDialogueUI只有一个Current，提供Open/Close，两个一级话题与Back，不再自动4秒关闭；关闭键仍由InventoryUI处理，业务窗口互斥，时间继续。

旧农场告示牌复用同一NpcInteractable但无Profile，仍走InteractionUI.Show，原4秒关闭已实测。它不是第五位关系人物。

## 真实验证结果

**28项Editor/API + 66项Play最终通过**。逐项见VALIDATION.md与PLAYMODE_VALIDATION.md。最初主流程全部玩法通过；其第二次Play的居民总数断言误把旧告示牌计为第五人，因此首轮日志failures=1。修正为统计有Profile的四位居民后，只定向重跑复原和告示牌检查，最终Step10-Reset.log为failures=0。没有为这个测试计数错误修改业务逻辑，原报告/失败证据保留。

实际输入覆盖：农场沿原Collider路线WASD走到Grandpa、四NPC原E与正确头像/名字、每人两话题/Back/Close；真实背包移动礼物、选快捷栏、Give Gift精确扣1、Grandma喜欢+10、Grandpa中性+3、A/B各自喜欢、次日Grandma讨厌-5；快速重复点击和E重开不再送第二件。

实际原农舍E睡觉重置四人的每日资格并保留关系。额外跨日使用正常GameTime.AdvanceToNextDay事件，熟悉关系通过4次真实赠礼积累到45，没有设置关系作弊值。20:00/午夜的时钟边界用Editor夹具准备后正常tick：夜间优先、午夜仍为同游戏日，赠礼不解锁。对象同日反复禁用/启用、跨日禁用再启用均实测。

送礼/工具/空格/种子/丢弃屏蔽，Esc/I/Tab、距离关闭、关闭后旧输入恢复；界面互斥API项明确标注，不冒充E。精简回归覆盖原鱼店E/真实Buy、钱包300→280且送礼不改钱、普通背包拆半、G/ShiftG与走开拾回、实际砍木/采石矿、原工作台制作木板、两箱E/Shift存物、原Hoe/种子/水壶、跨日长一次、四方向工具结束解锁和相机跟随。没有复制重跑前九步全部验收。

重进Play实际恢复四人0关系/未送、空背包/两空箱、300G、原日期/农田/3地面预设/58资源。旧告示牌原E提示与4秒关闭也实际通过。6张491×262 Game截图全部查看，头像对应、正文/话题/关系/反馈可见，右上时间和底部快捷栏未被面板遮挡。

## 日志与审计

- Logs/Step10-Import.log：首次原生C#编译；无C#错误。
- Logs/Step10-Play.log：主流程及首次两次Play，唯一FAIL为上述告示牌计数断言。原逐项报告保存Logs/Step10-FirstPlayReport.md。
- Logs/Step10-Reset.log：最终源码编译、定向复原/旧提示，STEP10_PLAY_CHECK_COMPLETE failures=0。
- Logs/Step10-DocsImport.log：新文档/截图meta的原生导入。
- Logs/Step10-Baseline.json、GameBefore.unity、SceneDiff.txt、Preflight.json、Export.json、FinalAudit.json：旧文件哈希、原场景备份、每块增量、GUID及回写结果。Tools/Step10/export_verified.py全部前置检查成功后才导出。

首轮主Play内Unity Search.SearchDatabase/IndexationOnStartup的ArgumentOutOfRangeException有2次，定向复测1次；已读的Import/Play/Reset日志无TLS Curl35，没有游戏C#编译错误或业务异常。历史Editor脚本编译警告保留，不声称Console零异常，也不改引擎索引/证书/授权环境。

## 遗留与最短手测

NOT TESTED：Windows独立构建、多分辨率人工观感、用户长时间手动体验。两位孙女为本项目设定、Jas两装扮复用，非作者原始双人物身份；旧Step03动画朝向差异、Step06/08物品占位不改。本步无日程/寻路、室内、任务、节日/婚姻、存档或送礼动画。

Game→Play→F6，I将防风草放到快捷栏并选中；Grandma(69,22)南面朝上E，点两个话题并Back，再Give Gift：数量-1/关系+10，再送无变化。另一NPC同日仍可收；原农舍E睡觉后Grandma可再收。Esc/I/Tab或走远关窗，再检查鱼店、箱子与工作台原E。
