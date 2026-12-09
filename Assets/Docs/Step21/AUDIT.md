# Step21 实现前审计

GameTime.TimeChanged/DayChanged与RestoreState/RefreshDisplay是真实时间入口，扩展日界可到26:00；绝对分钟按年/季/日×1440+MinuteOfDay（不取模），使用long。默认早晨06:00，下一日06:00仍单调。不使用现实时间。

InventorySlots.Clone/TryRemoveItem/AddItem/CopyFrom支持整笔事务；CraftingStation.TryCraft与CraftingUI原分页追加4配方；ShopStation原目录只追加产品Sell。原49ID保留，Step20已落地且293检查通过，egg_white/egg_brown/cow_milk/goat_milk/wool存在，默认鸡产棕蛋，白蛋保留数据配方。

Step18 PlacedObject按sceneId/cell占格，PlacedRecord保存定义与箱槽；本步仅追加recipeId/startMinute，两者空/0即Idle。Restore在时间恢复之后重建实例，Bind显式注入原game/UI，不扫描世界。Remove先拒绝非Idle机器。原合法区域/保护通道不扩大。

UI增加同Canvas深绿金字小面板，InventoryUI唯一模态阻断接入；IInteractable仍由原PlayerInteraction监听E。产品NotifyPickup沿用Step16声音。约三个运行时脚本：ProcessingRecipe静态SO、ProcessingMachine实例FSM、ProcessingUI显示与配方选择。

基线Logs/Step21/Baseline.json；.s21独立原生Unity副本验证/生成资源，旧Setup不执行；原PNG/meta/场景块保护。正式LocalLow不用于测试。素材预览先生成并实看，无法确认专用品以替代明确记录。未运行检查不宣称通过。

## 实现后补充

九配方原料全部存在；白蛋只有Step20登记数据，默认棕鸡不产白蛋，白蛋配方仅夹具验证，正常取得可用棕蛋。原PNG/meta、五室内、动物与NPC/人物资源按基线保护。场景只追加ProcessingUI及面板，对原六块仅修改UI组件/孩子引用与注册数组，Shop尾部加八产品，不改旧售价。

两类时间检查分开：静态跨季/年扩展分钟差与真实原时钟逐tick/床E生产完成；Windows三个独立进程检查Processing→Ready保存恢复→领取Idle再恢复。回归旧建造/箱台/钓鱼真实入口，NPC实际地图A* API另报告。首轮夹具长帧跨日截断、旧房门站位、ShopEntry struct索引回写修正已在VALIDATION保留。

编译/构建只在.s21隔离副本，Windows BuildOptions.None；探针仅明确CLI参数激活，源码保留Tools/Step21/Probe.cs.txt，正常游戏没有赠机器或原料。正式LocalLow槽不用于测试。隐藏游戏窗口的截图为黑屏，切换可见窗口重跑以取得有效画面；不把黑屏当作视觉通过。构建渲染/PlayerSettings缓存已还原，BuildSettings不变。人工长期体验/听感未测试。
