# Step20 实现前审计

已读取根README/ARCHITECTURE/INTERFACE_CONTRACT，Step05/08/09/12/14/15/18/19文档与关键代码。

- GameTime.DayChanged在完成新日期后通知；日界动物按旧fedToday结算，再清标记、分配今日饲料，用年月日幂等标记；RestoreState不发日界。
- PlayerWallet.TryChangeCoins(long)、PlayerInventory/InventorySlots现有克隆试算/整笔提交，ShopCatalog/ShopStation保留原交易。动物购买用原钱包和简单4按钮，不重做商店；hay/产品追加原目录。
- 原PlayerInteraction唯一E入口要求Collider与IInteractable同根。动物/食槽/招牌复用它与InteractionUI；不另监听E。购买小面板接入InventoryUI的原模态互斥。
- InteriorTransition.UseDoor/RestoreLocation、InteriorRoom.Bind/entry/exit/cameraBounds已明确；新增两个房间并注册SaveRoom，旧三室内文件保护。活动区切换需要在原转场完成时通知，读档期间须静默。
- Step19 GridPathfinder.Search是公开4邻接A*算法，可接动物有界可站缓存；共享NPC缓存只适合.65×.4尺寸，不直接用于成年牛。动物复用算法，独立围栏/室内小范围净空；不改NPC路线/角色。
- Step18 Placement.Objects/At、ObstaclesChanged可复用，户外只读sceneId为空的SolidPrefab；Overlay不挡路。现有建造区27..36/62..69及保护通道不扩大。
- SaveSystem显式43items/3rooms/4NPC/58resources。v1追加可缺省动物集合、两食槽、nextAnimalId和lastProcessedDate；旧档无字段为空，不再创建赠送动物。恢复时先资源/放置/房间，再动物业务，最后AI，不触发喂养/结算。
- 约三个核心动物脚本：AnimalDefinition、FarmAnimal、AnimalHusbandry；购买/食槽小代理和UI如需独立文件才增加，不按物种复制类。

素材实际差异：鸡/幼鸡64×112，牛/羊/山羊128×160；Coop64×336，Farm Buildings919×412。牛虽另有Calf原图，遵任务书只做成年牛。指定Harvested Crops…Objects图集当前不存在（此前Step06也记录缺失），1.png是680×696空面板，不能冒充产品图集；已询问图标使用现有明确占位或本地路径。先完成动物/建筑逐格预览再生成正式Sprite。

保护：先记录Logs/Step20/Baseline.json，.s20复制Assets/Packages/ProjectSettings作独立原生Unity编辑/验证；保留所有既有PNG/meta/旧场景块，旧Setup不执行。正式LocalLow存档不写，测试独立槽。所有未运行检查一律不宣称通过。

补充：用户随后放入指定512×624产品图集。已实际核对M普通奶瓶(256,112)、G山羊奶(64,288)、白/棕蛋、羊毛和扎束草料(352,160)，全部使用真实图标，无占位。该原图另记AdditionalSources.json并保护。

## 最终实现与验证补充

最终使用三个动物核心脚本及必要的 AnimalStation 同根 Collider/E 代理。所有输入仍由原 PlayerInteraction/InventoryUI 分派，未新建另一套交互、时间、背包、交易或存档管理器。

Windows 首轮探针漏掉首个 uGUI 点击，导致鸡未喂与鸡日龄检查失败；保留 WindowsWrite-FirstPass 报告。探针改为逐次真实点击并核对背包 Hay 仅减少1，必要时重试，最终写档/独立新进程读档均通过。没有用业务 API 替代这组按钮操作。快速跨日时未完成进食路径可能残留，FarmAnimal 在新日未喂时清掉昨日进食状态，独立 Windows 已验证未喂室内动物休息。

剪毛初版截图受原树木遮挡，最终 Play 截图使用天气预览夹具切换雨天、真实 E 进入畜棚拍摄前后，不挪动原树木。正常户外遮挡仍明确列为限制。人工长时连续试玩与听感未测试。

原生场景只追加 Step20 对象及5处原服务引用/数组；原3室内、NPC与主角动画、既有 PNG/meta、原43个物品ID均按基线审计。构建产生的渲染/PlayerSettings缓存写入已还原，保留新增两室内的 BuildSettings 记录。正式 LocalLow 存档没有用于测试。
