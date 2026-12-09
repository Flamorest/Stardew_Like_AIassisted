# Step09 实际交付

2026-10-23，Unity 6000.3.6f1 / Windows。已在原工程的工作区隔离副本使用原生 Unity 完成编译、场景增量接线、Editor/API 检查和真实输入 Play；核对原场景与新增脚本 GUID 后回写。没有执行旧 Builder，也没有调整 Hub、License、.NET 或证书。

## 改动范围

- 新增4个运行时脚本：PlayerWallet、ShopCatalog（同文件ShopEntry）、ShopStation、ShopUI；3个Editor脚本：Step09Setup/Validation/PlayCheck。
- 新增 BeachShop.asset，16项原 ItemDefinition 引用：4买/12卖，无新物品或游戏美术。
- 原 Player_Blonde 增加一个钱包，初值300G。原 FishShop 新增门边 CircleTrigger/ShopStation 子对象，世界(73.5,25)，原 Sprite、碰撞、位置不改。
- 同一 Step01 Canvas 新增左侧4行分页商店，右侧使用原 SATCHEL。没有新 Canvas/EventSystem/背包数组；Esc/I/Tab和3.5距离关闭，与原储物/合成互斥。
- 两个旧脚本最小增量：InventoryUI 添加 shopUI 引用/关闭分支；InventorySlots.CopyFrom 添加可选通知前回调，配对提交钱包后再通知背包。原 AddItem/TryRemoveItem/Transfer/Clone 等算法不改。
- Game 场景由798到942个序列化对象块。全部798旧块仍在，仅5块必要接线变化：玩家Prefab实例增加Wallet、Canvas增加ShopUI/子面板、InventoryUI新增shopUI引用、FishShop实例增加门子物体。其余旧块（含Transform/Prefab覆盖）逐字一致。
- 178张旧PNG、462份旧meta，以及其余旧场景/Prefab/物品/SO/动画/历史文档/项目配置全部按 SHA256 核对保留。根README只追加导航。新增3张PNG是验收截图，不是游戏美术。

## 实际验证

**40项 Editor/API + 58项 Play 检查，0 FAIL**。详细逐项记录见 VALIDATION.md 与 PLAYMODE_VALIDATION.md。

主流程两个Play：从农场沿实际Collider路线WASD走到鱼店、原E开店、鼠标Buy1(300→280)、Buy5(280→180)、不足金币/满包/部分容量/满栈、Sell1/5跨格、出售后行消失、三页商品、快速点击、箱子独立、四工具/种子/空手防穿透、时间继续、Esc/I/Tab、离开距离、界面互斥、原背包布局恢复。

经营闭环实际通过：UI买1种子300→280；真实锄头/播种/水壶；原农舍E睡觉生长一次，其余3天调用正常Water/AdvanceToNextDay；空手点击收获、物理拾取；E回店鼠标卖作物280→315，再买种子315→295。首次农场至鱼店全程真实走路；其余长途/准备站位用Editor辅助，未冒充全程连续行走。

原斧头采木、镐子采石/矿、原工作台实际鼠标合成木板/石砖、鱼店实际卖出两产物增加20G；G/ShiftG丢弃与走开返回拾取、两箱E和独立99存量、四NPC原E台词、四方向锄头动作结束解锁均通过。第二次Play恢复300G、空包/空箱、原日期/农田/地面预设和58个完整资源。

另一次短Play检查：通过时钟API准备20:00，原E打开的商店和背包文字保持原颜色且排序在世界夜色上方；次日晨间恢复透明夜色，淡入淡出结束，界面保持关闭、金币300。日夜脚本未改动。已查看3张实际491×262截图。

## 日志与审计

- Logs/Step09-Import.log：首次原生编译。
- Logs/Step09-Play.log：40项Editor/API及两次Play主流程，最终failures=0。初版验收脚本完成日志标签误沿用 `STEP08_PLAY_CHECK_COMPLETE`，报告内容/执行方法为Step09；已修正标签，短补充再次编译执行见下条。
- Logs/Step09-Lighting.log：最终源码编译/日夜短Play，`STEP09_PLAY_CHECK_COMPLETE failures=0`。
- Logs/Step09-DocsImport.log：新增文档/截图meta原生导入。
- Logs/Step09-Baseline.json、GameBefore.unity、SceneDiff.txt、Preflight.json、Export.json、FinalAudit.json：哈希、原场景备份、逐块变化及回写核对；Tools/Step09/export_verified.py 在全部前置检查成功后才写入。

Unity内部 `Search.SearchDatabase/IndexationOnStartup` 的 ArgumentOutOfRangeException 在主流程2次、最终日夜补充1次；后台TLS Curl35在首轮导入2次、主流程6次。没有游戏C#编译错误或业务测试失败。历史Editor脚本中的编译警告保留；未尝试修复引擎索引或证书/授权环境。首次日夜检查已通过，仅修正完成标签后重跑短补充；原日志保留为 Step09-FirstLighting.log。

## 真实遗留

NOT TESTED：Windows独立播放器构建、多分辨率人工清晰度、用户长时间连续手动操作。本步没有声称经济平衡、生产存档、商店库存/每日补货、营业时间、折扣或商人AI完成。部分种子/作物/合成图标继续沿用历史占位与物种候选；英文低分辨率字体、Step03原画朝向差异不在本步调整。价格和金币初值可以Inspector修改，Setup两次保留性已实际验证。
