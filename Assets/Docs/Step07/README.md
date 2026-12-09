# Step07：两个独立储物箱与跨容器转移

## 1. 本 Step 目标与边界

农场和海滩各有一只独立的 24 格箱子，靠近面向按 E 打开。同屏显示原玩家背包和当前箱子；支持全堆移动、同类合并、异类整堆交换、右键拆半、Shift+左键快捷转移。关闭再打开保留存量，新一次 Play 恢复空箱和空背包。

不做箱子物品化、制作/摆放、改名、过滤排序、自动整理、远程仓库、联网或存档。两个箱子的容量固定 24，不做任意尺寸容器 UI。

## 2. 与前一步的联系

| 来源 | 本步实际复用 |
|---|---|
| Step00 | 原农场 (23,64) 与海滩 (69,25) 两只 Crate 场景实例，保留 Sprite、位置、Collider、FootSorting 和历史 Prefab |
| Step01 | 原 InventorySlot、ItemDefinition、24 格背包/前 8 格快捷栏、槽 Prefab、Canvas、GraphicRaycaster 与 EventSystem |
| Step02 | 原 G/Shift+G、WorldItemSpawner/WorldItem、满包与部分拾取；没有箱子掉落分支 |
| Step03 | 只通过原 PlayerInteraction 的 E + Collider 查询调用 IInteractable.Interact；不新增 E 输入或目标扫描 |
| Step04 | 真实采集材料仍先进入玩家背包，再由玩家放入箱子，不自动全图搜箱 |
| Step05 | 时间、睡觉、昼夜继续运行，跨日不清空箱子，不主动暂停时间 |
| Step06 | 种子和产物都是原普通 ItemDefinition，能存进箱；原 GridPrimaryAction 与农业代码不改动 |

旧文件只局部修改 PlayerInventory.cs、InventoryUI.cs、InventorySlotUI.cs 及 Game 场景，根 README 加导航。PlayerInventory 的算法移到共享 InventorySlots 并内部委托，所有旧方法签名、返回值、事件、SelectedHotbar 保持。旧工具/农业/采集/掉落/时间脚本、原图、物品与源 Prefab 不修改。

## 3. 模块与核心编程逻辑

```text
PlayerInventory.Slots ←→ InventorySlots.Transfer / QuickTransfer ←→ StorageChest.Slots
        ↓ OnChanged                                                ↓ OnChanged
原 24 格背包与共享快捷栏 ←── StorageUI：当前箱、来源侧/索引/拆半 ──→ 24 格箱视图
```

InventorySlots 是普通 C# 数据类，每个实例独占自己的 24 格数组。UI 只保存来源索引和侧别，选中时不拿走道具。右键选择数量 floor(count/2)；整堆可以交换异类，拆半不交换；合并只扣真正能容纳的数量。QuickTransfer 先算另一侧容量，再补同类、填空位；两边都写完后才各通知一次，同一容器内部变化只通知一次。失败不改数据、不发数据变化通知。

箱数据不在 UI 或 SO 内。关闭只是退订事件并清选择；切箱也不清槽位。PlayerInventory.OnChanged 转发到同一个数据事件，快捷栏 0–7 始终引用玩家数组。G/Shift+G 仍只读取玩家 SelectedHotbar，与鼠标选择哪个箱槽无关。

## 4. 关键代码与 Inspector

| 文件 / 对象 | 参数与作用 |
|---|---|
| Assets/Scripts/Inventory/InventorySlots.cs | 共用 24 格数据、Add/Remove、Transfer、QuickTransfer、OnChanged |
| Assets/Scripts/Inventory/PlayerInventory.cs | 旧 API 包装、SelectedHotbar，新增只读 Slots 数据入口 |
| Assets/Scripts/Storage/StorageChest.cs | IInteractable、chestId、displayName、storageUI、每箱独立 Slots |
| Assets/Scripts/Storage/StorageUI.cs | 当前箱、跨侧选择/转移、事件刷新、原背包布局保存/恢复、距离关闭 |
| Step01_InventoryUI / StorageUI | 复用原 Canvas；panel 指 Step07_Storage，chestSlots 24，closeDistance 默认 3.5 单位 |
| StorageChest_Farm | 原 Crate (23,64)，chestId=`chest_farm`，显示 FARM CHEST |
| StorageChest_Beach | 原 VeryImportantBarrel_ActuallyACrate (69,25)，chestId=`chest_beach`，显示 BEACH CHEST |
| Assets/Editor/Step07/ | Setup Step 07、原生数据验证、两次真实 Play 验收 |

箱子沿用既有 1.4×0.5 BoxCollider2D、offset=(0,.15)，只改 Game 实例功能与名称。没有新贴图或新箱子 Prefab，也不把历史 Crate Prefab 全变成储物箱。

打开箱子时原 BackpackPanel 临时成为双栏根节点的左面板，保持原尺寸，锚点放到中心左侧；右侧只新增 24 个箱视图。关闭时恢复原父级、兄弟顺序、锚点、Pivot、位置、尺寸和 Scale。普通背包界面保持原位置。没有重复玩家背包数据或第二个背包面板/Canvas/EventSystem。

E 开箱；左键源→目标移动/合并/交换；右键源→左键目标拆半；Shift+左键优先快捷转到另一侧。Esc/I/Tab 任一关闭整个储物界面并取消来源。1–8 仍选玩家快捷栏；G/Shift+G 仍从玩家快捷栏丢。可移动，离当前箱超过 closeDistance 自动关闭；只在箱子打开时检查距离。

Setup 仅补缺失功能、引用和 UI，重跑不覆盖 chestId、位置、显示名、UI 布局或关闭距离。进入 Play 前所有箱子为空，无自动默认物品。F6/F7/F8/F9 沿用，F7 只清玩家背包。

## 5. 向下一步的接口

Step08 制作目前从 PlayerInventory.TryRemoveItem 扣玩家材料；是否允许邻近箱供料，应在那一步按需求设计，不在本步自动搜所有箱。Step09 交易继续读写玩家背包，不自动访问箱子。

Step15 将来按 chestId 对应保存每格 `(itemId,count)`，恢复到该实例的 Slots；槽位值结构、独立数据入口和稳定 chestId 已明确，但没有序列化、文件格式或保存管理器。

## 6. 跨 Step 修改影响

PlayerInventory 的旧 API 和 OnChanged 语义影响自动拾取、丢弃、工具、种子扣除与未来制作/交易；不要把 AddItem 返回余量误作成功数。InventorySlots 的通知在提交两侧后发出，未来修改转移算法需保持数量守恒和同步观察的一致性。

ItemDefinition 仍按相同资产引用判同类，maxStack 在进入游戏前配置，改它会影响所有容器、地面分堆与显示。不要创建重复 id 的另一份定义。chestId 是未来实例识别字段，不能用显示名代替。

InventoryUI.IsOpen 仍由原 BackpackPanel.activeSelf 表达：箱子打开时它也保持开启，所以旧 PlayerToolController 自动屏蔽工具和播种/收获，不加第二套世界点击例外。InventoryUI 统一处理 Esc/I/Tab，InventorySlotUI 只做薄层侧别与 Shift 点击分发。原 E 最近目标规则不改；移动箱子或改变 Collider 后需复查睡觉、NPC 与可达站位。

## 7. 测试方式与实际完成状态

最短人工复查：Game → Play → F6。走到农舍左侧木箱南面 `(23,62.9)`，朝上 E，看到 SATCHEL 与 FARM CHEST。左键木头 99 再点箱中空格，右键箱中木头再左键玩家空格取回一半；Shift+左键尝试快捷转移。Esc 关闭，再 E 看存量保留。I/Tab 在开箱时关闭整个双栏，平时仍打开原单背包。

走到海滩鱼店西侧原木箱 `(69,25)`，在其南面朝上 E；BEACH CHEST 初始独立为空。把石头存入，确认农场箱存量不串。面向农舍门 E 睡觉和四名 NPC E 对话仍按原规则。

验证菜单为 Tools > Farm Lab > Run Step 07 complete acceptance。实际编译、API 边界、输入/物理/uGUI、数量守恒和重进 Play 记录见 [VALIDATION.md](VALIDATION.md)、[PLAYMODE_VALIDATION.md](PLAYMODE_VALIDATION.md)、[DELIVERY.md](DELIVERY.md)。公开 API 的数据测试与真实合成输入测试分别说明，不把预期当通过。运行验收时不要同时手动输入。

Unity 6000.3.6f1 实际完成 **27 项 Editor/数据检查与 52 项 Play 检查，含两次 Play，最终 failures=0**。真实游戏画面见 [农场双栏](Chest_Open_Play.png)、[海滩双栏](Beach_Chest_Play.png)，两侧 48 格均完整可见，关闭后原布局恢复。实际验收在同工程隔离副本完成，核对原场景与 GUID 后回写；Unity 内置 Search/后台 TLS 日志另见交付记录。

## 8. 遗留问题

没有跨场景存档、在线共享、任意尺寸箱 UI、自动整理、箱子建造摆放、开盖动画或音效。两个箱只保持当前 Play 会话存量。

源作物占位与 Step03 原画问题保持原样，详见历史 Step06/Step03 文档。低分辨率下文字受原像素相机与 Canvas 缩放限制；实际 Game 截图用于核对可见性，不等于多分辨率人工验收。未执行 Windows 独立构建或用户连续人工试玩。
