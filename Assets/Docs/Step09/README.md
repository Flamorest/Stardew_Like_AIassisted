# Step09：商店与金币

## 1. 本步目标与边界

原海滩鱼店可以买四种种子，收购四种作物、四种资源和四种合成产物。玩家每次 Play 从 300G、空背包开始；买卖支持 x1/x5，整笔成功或失败。左侧分页 SHOP、右侧原 SATCHEL，世界时间继续推进。

价格是学习用参考值，没有声称经济平衡。不做库存/补货、营业时间、折扣、税、经营统计、商人日程、任务框架、存档或联网；箱子不自动供货。

## 2. 与前一步的联系

| 来源 | 确切复用 |
|---|---|
| Step00 | 原 FishShop 实例/Sprite/Collider、玩家、相机、地图与海滩路线 |
| Step01 | 同一 ItemDefinition、PlayerInventory、24 格/共享前8格、OnChanged、Canvas/EventSystem/原 SATCHEL |
| Step02 | WorldItem/Spawner、G/ShiftG、自动拾取；交易不生成地面物品 |
| Step03 | 原 PlayerInteraction 唯一 E 查询、IInteractable、InventoryUI.IsOpen 输入屏蔽 |
| Step04 | wood/stone/ore/fiber 现存 SO 与真实采集掉落 |
| Step05 | GameTime、TimeHUD、夜色、原 E 睡觉；商店不写时钟/暂停 |
| Step06 | 四种 seed/harvest ItemDefinition；播种季节仍由 FarmField 判断 |
| Step07 | InventorySlots 与两个独立 StorageChest、StorageUI 恢复背包布局 |
| Step08 | Clone/CopyFrom 试算、现有堆叠/跨格删除算法、CraftingUI 开关、四种产物 SO |

```text
原 E → ShopStation → ShopUI + 原 SATCHEL
      买卖试算 → 原 Slots.Clone / AddItem 或 TryRemoveItem
              → CopyFrom（配对提交金币）→ 两个变化事件 → UI
Step06 收获 / Step04 采集 / Step08 合成 ────────────────↑
```

## 3. 模块与核心逻辑

PlayerWallet 是独立整数余额，不占背包。ShopCatalog 只保存物品引用与静态单价，0 表示禁用对应方向，负数配置明确报错。ShopStation.CanTrade 与 Buy/Sell 共享 Prepare：正数数量/单价、long 乘法及 int 余额上限、足够金币、完整容量/完整存量全部先检查。种子、工具和未列商品不能卖。

买入仅在克隆上 AddItem，返回 **remaining** 必须为0；出售在克隆上 TryRemoveItem 跨格扣够整笔数量。不直接对真实背包先加后补偿。成功保留原 Slots 对象，通过 CopyFrom 一次提交；失败不发内容事件。主线程同步执行，没有线程锁或数据库补偿。

CopyFrom 新增可选 `Action beforeNotify`：复制槽位后、发背包事件前调用钱包的 TryChangeCoins。这样 CoinsChanged 监听者已经能读到最终槽位，背包监听者也已能读到最终金币。原单参数调用行为/相同状态无通知规则保留；本步正数交易必然改变槽位。回调仅用于已试算成功的配对提交，不能放新的失败检查。事件监听只刷新视图，不执行嵌套交易；同一站点提交期间拒绝重入。

ShopUI 打开、选择、翻页、背包/金币事件时刷新，不在 Update 扫描库存；Update 只检查站点状态和关闭距离。每页4行，Buy仅正买价，Sell仅正卖价且玩家持有。12种商品最多3页，最后一件卖完立即移除。x1/x5 分别试算可用性，显示各自原因。

## 4. 关键代码与 Inspector

| 路径/对象 | 配置 |
|---|---|
| Assets/Scripts/Economy/PlayerWallet.cs | 原 Player_Blonde 上；initialCoins=300，Coins只读，CoinsChanged，TryChangeCoins(long delta)唯一修改入口 |
| Assets/Scripts/Economy/ShopCatalog.cs | 同文件 ShopEntry 值结构，item/buyPrice/sellPrice |
| Assets/Data/Shops/BeachShop.asset | 16项现存物品，Inspector 调单价，不复制定义 |
| Assets/Scripts/Economy/ShopStation.cs | inventory/wallet/catalog/shopUI显式引用；CanTrade、Buy、Sell |
| FishShop/Step09_ShopDoor | 世界(73.5,25)，原建筑(75,25)的子对象；CircleTrigger半径.3；南面(73.5,23.9)向上E |
| Assets/Scripts/Economy/ShopUI.cs | 原 Canvas 上，左上558×504、4行、分页、Buy/Sell、x1/x5；closeDistance=3.5可改 |
| Assets/Scripts/Inventory/InventoryUI.cs | 最小 shopUI 引用与 Esc/I/Tab、SetOpen 互斥分支；原 IsOpen 语义保持 |
| Assets/Editor/Step09/ | 增量 Setup、Editor/API 验证、真实输入 Play 验证 |

鱼店使用原 Beach (Spring).png 的 FishShop 切片：160×160，脚底 pivot=(80,4)，门中心x约56，对应建筑中心左1.5单位。原建筑 Sprite/Collider/Transform 均保留；新入口触发器不挡路，没有新美术或全局 E 监听。

默认买价：parsnip_seed20、strawberry_seed100、blueberry_seed80、pumpkin_seed100。默认卖价：parsnip35、strawberry120、blueberry50、pumpkin160、wood2、stone2、ore15、fiber1、plank10、stone_brick10、rope8、simple_toolbox40；反方向均0。没有物品 ID 修正或新增 ItemDefinition。

Tools > Farm Lab > Setup Step 09 只补缺失配置；保留已编辑单价、初值、门位、UI位置/距离与GUID。增加/删除目录条目后重新打开商店刷新；不会自动重置玩家余额。初值只在下一次 Play 生效。

## 5. 交给后一步的接口

Step10 NPC 对话可继续使用原交互与店门，暂不安排商人。Step11 日程可移动海滩居民，须保留门前可达性；不改变 Buy/Sell API。Step13 任务可读取 wallet.Coins、玩家数量及 Buy/Sell 成功返回值，本步不建立任务事件框架。

Step15 保存 wallet.Coins、玩家每格 itemId/count、原 chestId/箱子槽位；静态目录/价格直接引用 SO，不保存商店运行副本。恢复余额可通过目标值与现值的差调用 TryChangeCoins；本步尚无存档文件。

## 6. 跨 Step 修改影响

AddItem 返回剩余量、TryRemoveItem 足量才扣、Clone 不带订阅、CopyFrom 保留数据对象/一次通知，是合成与交易共同契约。改容量/maxStack 会同时影响拾取、箱子、合成、交易。ItemDefinition ID/GUID 要稳定，替图仅改icon；价格只影响以后交易。

ShopUI/StorageUI/CraftingUI 都通过原 InventoryUI.SetOpen 打开背包并关闭其他模式。商店不移动原背包，箱子临时重排仍由 StorageUI 恢复。Esc/I/Tab 由 InventoryUI 唯一处理，一次关闭整套商店，不误开单背包。世界工具、种子、收获继续依赖原 IsOpen 屏蔽，没有新输入系统。

## 7. 测试与真实状态

最短手动复测：打开 Peninsula_Game → Play，从农场沿路到海滩鱼店左侧门前(73.5,23.9)向上E。Buy点防风草种子x1，300→280G；x5再变180G。Esc关闭，回农田翻地、种植、浇水、睡觉，成熟空手收获；回店Sell卖防风草，每个35G，再Buy种子。F8工具/F9种子仍为Editor调试，不是商店生产流程。

可售物品从玩家背包读取；箱子有货时先手动取出。Sell不足5件时x5禁用，满包可售出腾空。Esc/I/Tab、走远关闭，移动和时钟继续运行。详细执行结果见 [VALIDATION.md](VALIDATION.md)、[PLAYMODE_VALIDATION.md](PLAYMODE_VALIDATION.md)、[DELIVERY.md](DELIVERY.md)。完整原生验收入口：Tools > Farm Lab > Run Step 09 complete acceptance，运行时不要手动输入。

Unity 6000.3.6f1 原生执行 **40项 Editor/API 检查、58项 Play 检查，全部通过**。主流程含两次 Play，日夜分层另有短 Play 补充。已查看 [购买](Shop_Buy_Play.png)、[出售](Shop_Sell_Play.png)、[夜间](Shop_Night_Play.png) 实际491×262截图。日夜补充入口为 Tools > Farm Lab > Run Step 09 lighting supplement；自动输入验证不等于用户人工连续试玩。

## 8. 遗留问题

沿用 Step06 的种子簇/完整植株占位和 Step08 石砖/工具箱/绳索占位，未声称专用收获物原画。原角色的朝向差异见 Step03。界面沿用 LegacyRuntime 英文文字，低分辨率显示受原 Canvas 缩放限制。

NOT TESTED：Windows 独立构建、多分辨率人工观感、用户持续手动体验。无库存、折扣、经营日程、存档、经济平衡；这些边界不由本步验证代替。Unity 后台 Search/TLS 日志与功能失败分开记录在 DELIVERY。
