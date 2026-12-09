# Step07 交付记录

2026-10-23，Unity 6000.3.6f1 / URP 2D。

## 实现结果

农场原 (23,64) 与海滩原 (69,25) 两只 Crate 场景实例分别接入独立 24 格储物箱，名为 StorageChest_Farm / StorageChest_Beach，稳定 ID 为 chest_farm / chest_beach。未移动箱子、NPC、睡觉点或装饰物，未修改源 Crate Prefab。

面向按 E 使用原 IInteractable 打开双栏；左键移动/合并/交换、右键源再左键目标拆半、Shift+左键向另一侧快捷转移。满箱只转移实际容量；关闭不拿走/临时保管任何物品。Esc/I/Tab 关闭整个储物界面，走远超过 3.5 单位自动关闭。默认玩家和箱子全空，第二次 Play 恢复初始。

原背包面板仅在运行时临时移到左栏，关闭恢复父级、兄弟顺序与全部布局值；只新增 24 个箱槽视图，复用原 Slot Prefab、Canvas 与 EventSystem。原 InventoryUI.IsOpen 在开箱时仍为真，工具和播种/收获继续受同一屏蔽规则保护。G/Shift+G 只从玩家快捷栏丢物。

## 实际修改文件

新增运行代码：

- Assets/Scripts/Inventory/InventorySlots.cs：真正共用的普通 C# 槽位数据与转移算法。
- Assets/Scripts/Storage/StorageChest.cs：既有 E 接口、稳定 ID、每箱独立数据。
- Assets/Scripts/Storage/StorageUI.cs：当前箱、选择、刷新、布局恢复和距离关闭。

局部修改既有代码：

- Assets/Scripts/Inventory/PlayerInventory.cs：内部委托共享数据，保留旧全部公开 API、返回余量、精确槽删除、SelectedHotbar 与事件语义。
- Assets/Scripts/Inventory/InventoryUI.cs：单一键盘入口处理箱子模式的 Esc/I/Tab，与 StorageUI 引用。
- Assets/Scripts/Inventory/InventorySlotUI.cs：薄层侧别和 Shift 点击分发。

其他交付：Assets/Editor/Step07/Step07Setup.cs、Step07Validation.cs、Step07PlayCheck.cs；唯一修改的 Game 场景；本目录四份 Markdown 和两张真实游戏截图；Tools/Step07/export_verified.py；根 README 只追加 Step07 导航。新增资产均由 Unity 原生生成 .meta。完整文件与哈希清单见 Logs/Step07-Export.json。

## 核心验证结果

**27 项 Editor/数据检查、52 项真实 Play 检查通过，最终 failures=0，含两次 Play。** 详见 VALIDATION.md、PLAYMODE_VALIDATION.md。原生导入编译日志为 Logs/Step07-Import.log，完整游戏验收为 Logs/Step07-Play.log。

数据检查通过公开 API 覆盖原背包添加/删除/精确槽删除、余量、合并/移动、奇数拆半、maxStack=1、SelectedHotbar/OnChanged；跨侧合并 98→99 留余量、整堆交换、拆半禁换异类、5→3+2、只剩一格容量时移动 1、快捷填同类再填空、满箱无变化，以及三份独立数据的 500 次确定性混合操作。变化通知在两边提交后发出，失败不通知。

真实输入覆盖从出生点步行到农场箱并面向 E、玩家与箱子鼠标双向转移、右键拆半、高亮、Shift 优先、整堆交换、满箱/部分容量、Esc/I/Tab、重开保留、原单背包操作与布局恢复；开箱时四件工具/种子点击不穿透，存入选中工具/种子后快捷栏立即反映空格，关闭后也不能再挥出已存工具或使用已存种子。

真实斧头/镐子采集所得木头、石头，以及真实锄地/播种/浇水、E 睡觉推进、空手收获并拾取的防风草，都经真实鼠标存入农场箱。额外三天作物成熟通过原 GameTime.AdvanceToNextDay 触发 DayChanged，不直接修改农业数组。睡觉没有清空箱内材料。

农场到海滩走实际 Collider2D 路线，E 打开独立空海滩箱，存入石头后农场箱内容保持；四名 NPC E 不受影响。G/Shift+G 在选择箱槽时仍只丢玩家快捷栏；满玩家背包的世界物品保留、部分拾取、腾出格后静止重试均沿用真实物理，不溢出到箱子。

第二次 Play 验证空箱/空背包、初始空农田、日期、三份预置世界物品和 58 个完整资源恢复。测试的精确初始数量由公开 API 准备；鼠标操作、E、拾取均明确走真实输入与物理，不直接调用 Interact/点击处理/触发回调。

## 场景与资源保护

使用同工程短路径 `.s7` 隔离验证，首次原生编译后先对齐新脚本 GUID，再增量接线。没有执行任何旧 Setup/Builder 去替换功能。导出前确认主场景磁盘哈希未并发变化、源码与已测试副本一致，逐块比较原场景。

原 598 个序列化块全保留，变为 704。只改变五个旧块：原 Canvas 根加 StorageUI 组件、InventoryUI 加 StorageUI 引用、Canvas 子列表加储物界面，以及两只指定 Crate 的名字和新增组件。原 Transform、旧背包布局、Collider、Prefab 引用和其他属性覆盖保持；仅两只指定木箱的实例名称是有意变化。

**173 张既有 PNG、420 份既有 .meta 的 SHA-256 全部不变。** 历史场景、源 Prefab、动画、物品 SO、时间/工具/农业/采集/掉落脚本和 Step00—06 文档均未改写。基线、导出前审计和导出清单在 Logs/Step07-Baseline.json、Step07-Preflight.json、Step07-Export.json。

## 避免过度设计的选择

只新增三个有实际职责的运行类；槽位算法提取一次，PlayerInventory 保留包装 API，不复制 ChestInventory。箱子不是 PlayerInventory MonoBehaviour，没有伪造箱子快捷栏。只有一个 StorageUI，不建立全局 Manager、容器接口体系、事件总线、Service/Repository 或持久化层。

容量固定 24，UI 复用原背包面板和 Slot Prefab；不为任意尺寸或多分辨率添加分支框架。距离只在开箱时检查，E 继续由旧玩家组件检测，世界点击继续由原背包状态屏蔽。

## 最短人工复查

1. 打开 Peninsula_Game → Play → F6。走到农舍左侧木箱南面 (23,62.9)，面朝上按 E。
2. 左键玩家木头，再左键箱中空格；右键箱中木头，再左键玩家空格取回一半；Shift+左键检查快捷转移。
3. Esc 关箱再 E，确认存量保留；I/Tab 开箱时关闭双栏，平时打开普通背包。走远应自动关闭。
4. 到海滩鱼店西侧箱子 (69,25) 南面按 E，确认独立为空并可存石头；农舍 E 睡觉、海滩四 NPC 对话及种田仍可使用。

## 遗留与未执行

实际截图 Chest_Open_Play.png、Beach_Chest_Play.png 已查看，低分辨率画面内两侧 48 格完整可见。文字沿用原 Canvas 缩放与英文字体，未做用户多分辨率人工观感验收。未执行 Windows 独立播放器构建或用户连续人工试玩。

批处理日志仍有 Unity 内置 Search 索引初始化的越界记录，部分 Unity 后台请求还有 TLS 证书校验日志；没有中断原生编译、输入测试或最终退出。不能据此宣称整个 Editor Console 零异常。未修改许可证、Hub、系统 .NET、证书或系统配置。

本步无存档、箱子摆放制作、自动整理、共享仓库或开盖效果；Step06 素材候选/占位与 Step03 原画问题保持原样。如主 Unity 窗口仍持有回写前内存场景，请重新打开 Game 场景加载新接线。
