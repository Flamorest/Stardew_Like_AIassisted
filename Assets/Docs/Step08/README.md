# Step08：即时合成与多级配方

## 1. 目标与边界

在农舍东侧草地新增一处工作台，面向按 E 打开配方窗口。每次即时制作一份，只使用玩家背包材料，结果放回同一个背包对象。

| 配方 ID / 产物 | 材料 | 产出 |
|---|---|---:|
| plank / 木板 | wood ×3 | 1 |
| stone_brick / 石砖 | stone ×3 | 1 |
| rope / 绳索 | fiber ×4 | 1 |
| simple_toolbox / 简易工具箱 | plank ×2 + stone_brick ×1 | 1 |

四种产物均为 ToolKind=None、maxStack=99 的普通物品。没有放置/使用效果、配方解锁、制作时间、批量队列、自动箱子供料、升级、体力、交易或存档；制作本身不推进日期、不暂停原时钟。

## 2. 与前面步骤的联系

| 来源 | 本步实际调用 |
|---|---|
| Step00 | 同一 Game 场景、Grid/碰撞、FootSorting；复用 Crate 外观建立一个新工作台实例，不改原储物箱 |
| Step01 | 原 ItemDefinition、PlayerInventory、24 格背包与共享前 8 格，原 OnChanged 刷新 |
| Step02 | 新产物仍经原 G/Shift+G、WorldItemSpawner 和自动拾取流转，不改掉落代码 |
| Step03 | CraftingStation 实现 IInteractable.Interact(InteractionUI)，原 PlayerInteraction 独占 E 检测；工具屏蔽仍读 InventoryUI.IsOpen |
| Step04 | 配方直接引用既有 wood、stone、fiber 资产，真实砍树/采矿材料可以直接制作 |
| Step05 | 原 GameTime/HUD/睡觉保持；工作台不写 IsPaused 或 Time.timeScale |
| Step06 | 农田/种子/收获代码不改，窗口打开时播种/收获和工具受原背包状态屏蔽 |
| Step07 | 唯一堆叠/扣除算法为 InventorySlots；新增 Clone/CopyFrom，小范围补充快照能力，箱子转移代码不改 |

Step07 README 曾建议后续直接用 PlayerInventory.TryRemoveItem 扣材料；本步实际在 Slots 的临时副本上调用同一 TryRemoveItem，再统一提交，保证容量失败时不会先扣真实材料。旧 PlayerInventory 的 API、数据对象和事件订阅均保留。

## 3. 技术模块与核心数据流

```text
原 E → CraftingStation → CraftingUI 选配方 / 点击 CRAFT
  → 原 Slots.Clone（不复制事件）
  → 临时 Slots.TryRemoveItem 逐项扣料，跨槽合计
  → 临时 Slots.AddItem 尝试全部产物，返回余量必须为 0
  → 原 Slots.CopyFrom 一次提交 → 原 OnChanged → 背包/快捷栏/配方状态刷新
```

任一步失败都丢弃临时状态，真实所有槽位与事件完全不变。扣料后再试放入产物，所以满包时完全消耗一格材料腾出的空位可以使用；如果试加产物只成功一部分，也整体失败。没有先扣真实材料再补偿的路径。

CopyFrom 复制槽位值，保留原数据对象与订阅；相同状态不通知，有变化提交后通知一次。快速多次调用每次读最新背包，不缓存库存。UI 只存当前配方索引；按钮和材料计数在打开、选择和 OnChanged 时刷新，不在 Update 每帧查询库存。

## 4. 关键代码与 Inspector 配置

| 路径 / 对象 | 职责与可调字段 |
|---|---|
| Assets/Scripts/Crafting/CraftingRecipe.cs | SO：id、displayName、ingredients[] 的 item/amount、result、resultCount；材料项是同文件值结构 |
| Assets/Scripts/Crafting/CraftingStation.cs | inventory、craftingUI、recipes[4]；CanCraft(out reason)、TryCraft；统一试算路径 |
| Assets/Scripts/Crafting/CraftingUI.cs | 四个配方行、图标/文字、材料详情、原因与 Craft 按钮；closeDistance 默认 3.5 |
| Assets/Scripts/Inventory/InventorySlots.cs | 仅追加 Clone、CopyFrom，不复制增删/容量算法 |
| Assets/Scripts/Inventory/InventoryUI.cs | 仅追加 craftingUI 引用与互斥关闭分支，仍为唯一 Esc/I/Tab 入口 |
| Assets/Data/Recipes/*.asset | 四份配方，Inspector 数组顺序就是按钮顺序 |
| Assets/Data/Items/*.asset | 新增 plank、stone_brick、rope、simple_toolbox；旧物品不复制/改名 |
| North_Farm/Step08_Workbench | 新 Crate 实例 (34,66)，场景实测在房屋东侧与农田西侧之间，Collider 1.4×0.5 / offset=(0,.15) |
| Step01_InventoryUI/Step08_Crafting | 同一 Canvas 左上配方板，原背包保持原位置/父级/尺寸，底栏保留 |
| Assets/Editor/Step08/ | 增量 Setup、原生数据验证、真实 Play 验收 |

修改材料数、产出数、产物和图标在对应 SO；修改站点位置、背包/UI/配方引用在工作台组件；关闭距离、面板位置和样式在 CraftingUI/RectTransform。保持 id 唯一稳定。本步固定四行配方 UI；若以后增加第五种，需同步新增视图，不建立任意尺寸生成框架。

Setup 只补缺失资源、对象和引用；重跑保留已编辑的工作台位置、配方参数、物品 GUID 和 UI 配置，不调用以前步骤的构建工具。

## 5. 向后续步骤的接口

Step09 可以把四种产物作为普通 ItemDefinition 买卖，仍按玩家背包增删，不自动访问箱子。未来建造/家具可以消耗木板、石砖；配方本身不赋予物品放置能力。

Step15 保存玩家/箱子每格 itemId 与 count 即可，箱子沿用 chestId；配方是静态 SO，不保存运行制作队列。本步没有制作等待状态或任何存档框架。

## 6. 跨 Step 修改影响

改变物品 ID/GUID 会影响堆叠引用、配方依赖、箱子、交易和将来存档；替换图标只改 icon。maxStack 会同时影响背包、箱子、地面分堆和合成容量试算，进入游戏前配置，不在运行中降低上限。

Clone 不复制事件，CopyFrom 不能替换 PlayerInventory.Slots 对象或通知多次，否则旧背包、快捷栏、箱子/配方的订阅会失效或重复。修改 AddItem 返回余量语义会破坏原子性。

CraftingUI.Open 通过原 InventoryUI.SetOpen(true) 打开背包并关闭储物模式；StorageUI.Open 也走此入口，所以切换互斥。InventoryUI.IsOpen 的原定义不变，世界工具/农业不需要新例外。关闭配方窗口也关闭背包，Esc/I/Tab 同一帧不会误弹另一界面。原背包布局不改，箱子模式的临时重排仍由原 StorageUI 负责恢复。

## 7. 手动步骤与实际验证

最短复查：重新打开 Peninsula_Game → Play → F6。走到农舍右侧木箱外观工作台 (34,66) 南面 `(34,64.9)`，朝上按 E。左侧点 Plank，再点 CRAFT 制作两次；点 Stone Brick 制作一次；点 Simple Toolbox 制作一次。木板 2 与石砖 1 应变为工具箱 1。点 Rope 可用纤维 4 做一份。

真实采集也可直接供料：F8 注入工具，砍树获取木头、采石/矿获取石头，除草有 70% 概率掉纤维；再到工作台 E。材料分散在多个玩家槽仍可扣除；只有箱子有材料时不能制作，先 E 开箱用 Shift+左键取到玩家背包。

Esc/I/Tab 关闭配方与背包；走远自动关闭。G/Shift+G 可丢已做产物，走开再回来拾取。1–8、F6/F7/F8/F9、普通背包与箱子操作继续沿用，默认不送产物或材料。

原生检查、快照/容量 API 测试与真实输入结果见 [VALIDATION.md](VALIDATION.md)、[PLAYMODE_VALIDATION.md](PLAYMODE_VALIDATION.md)、[DELIVERY.md](DELIVERY.md)。完整验收入口为 Tools > Farm Lab > Run Step 08 complete acceptance；运行时不要手动输入。报告明确区分数据/API、真实 E/鼠标和界面生命周期 API 切换检查。

Unity 6000.3.6f1 实际完成 **27 项 Editor/数据检查与 44 项 Play 检查，含两次 Play，最终 failures=0**。已查看 [可制作状态](Crafting_Play.png) 与 [工具箱制作后](Toolbox_Play.png) 两张真实截图。源码、GUID、旧场景逐块审查后从同工程隔离副本回写；Unity Search/TLS 内部日志与未执行项见交付记录。

## 8. 已知问题与后续建议

工作台仍使用木箱外观，石砖/工具箱图标是占位，绳索为程序化像素占位，木板复用板纹；实际来源与裁切见 [ASSET_MAP.md](ASSET_MAP.md)。没有声称找到专用原画，也没有改写源图或已有 Sprite fileID。

NOT TESTED：Windows 独立构建、用户连续人工体验、多分辨率人工观感。图标用途映射已检查，主观美术验收仍未执行。源角色朝向差异和原作物候选图沿用历史记录；本步无使用效果、自动箱子供料、配方解锁、批量制作、建造、商店和存档。
