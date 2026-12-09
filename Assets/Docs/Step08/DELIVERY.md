# Step08 交付记录

2026-10-23，Unity 6000.3.6f1 / URP 2D；在原 Game 场景增量完成即时合成。

## 已做成的功能与文件

- 新增运行时 CraftingRecipe、CraftingStation、CraftingUI，位于 Assets/Scripts/Crafting/。只有三个新类；材料项是配方内 Serializable 值结构，没有新 Manager/Service/注册表。
- InventorySlots.cs 仅增加 Clone/CopyFrom，复用原增删/堆叠规则；InventoryUI.cs 仅补 craftingUI 引用与互斥开关。PlayerInventory、StorageUI/Chest、工具、农业、掉落、采集和时间代码不改。
- 新增 Assets/Data/Recipes/ 下四份配方；Assets/Data/Items/ 下 plank、stone_brick、rope、simple_toolbox 四份普通物品。成本依次为 wood3、stone3、fiber4、plank2+stone_brick1，均产出 1，ToolKind=None/maxStack=99。
- North_Farm/Step08_Workbench 在 (34,66)，用既有 Crate Prefab 的新实例承载；不改变两只储物箱。实际 Collider 与道路/农田检查后放在农舍东侧草地间隙，南面 (34,64.9) 可走到并面向 E。
- 同一原 Canvas 左侧配方板，右侧原背包保持原布局与父级。选配方显示实际拥有/需求，CRAFT 只做一次，材料或容量不足禁用并显示原因；Esc/I/Tab 或走远关闭，箱子与制作窗口互斥。工作台不暂停时钟。
- 一个新程序化绳索占位 PNG，其余图标复用原 Sprite，来源和占位状态见 ASSET_MAP.md；原 PNG/.meta/fileID 不改。
- Editor/Step08 三份增量 Setup/Validation/PlayCheck；本目录五份 Markdown 和两张真实游戏截图；Tools/Step08/export_verified.py；根 README 追加导航。

## 原子制作的保证

每次先复制 24 格值，不复制事件；在临时容器按材料顺序扣除，再用原 AddItem 试放全部产物。任何失败都不接触真实背包；成功时 CopyFrom 保留原 Slots 对象和订阅，只发一次变化事件。材料完全用尽腾出的格子能装产物，试加只装下一部分则整次失败。没有扣真实材料再回滚补偿的分支，也没有 UI 库存副本或箱子供料扫描。

## 实际测试结果

**27 项原生 Editor/数据检查、44 项 Play 检查通过，最终 failures=0，包含两次 Play。** 原生编译日志 Logs/Step08-Import.log；完整验收 Logs/Step08-Play.log；逐项报告 VALIDATION.md、PLAYMODE_VALIDATION.md。

公开 API 数据测试覆盖：Clone 独立且不复制监听、提交保留对象与监听、相同提交不通知；木头 5→2+木板1、第二次不足不变、跨槽 2+2 扣3、多材料中途不足原子失败、绳索与工具箱多级关系；满包消耗整格后复用、产物同类堆叠、满产物栈失败、临时产物只装下一部分也不提交；重复材料行聚合、无效配方、25 次连续调用只成功10次、箱内材料不自动供料。成功一次通知，失败没有通知。

真实输入测试经过 Input System、GraphicRaycaster、InputSystemUIInputModule 和 Collider2D：

- 实际斧头/镐子采集并自动拾取木头、石头；走到工作台，原 E 打开窗口；真实按钮把采集材料做成木板/石砖。F6 补充原调试纤维，制作绳索及木板2+石砖1→工具箱，原背包/快捷栏即时刷新。
- 真实快速点击只做出负担得起的2份；满包释放材料槽成功，容量不足按钮禁用，点击不扣料；四件工具、种子、空手在界面间隙点击也不穿透。
- Esc/I/Tab 正确关闭且库存/布局不变；实际往返农场箱存材料、工作台不读取箱库存、取到玩家后才可再制作；箱中内容不被制作隐式修改。
- 做出的绳索 G/Shift+G 丢弃、走开/返回拾回；工作台关闭后 Hoe/种子/Can 恢复真实种田，农舍 E 跨日生长、HUD/过渡及四名 NPC E 回归正常。
- 开制作窗口时正常 GameTime.Update/HUD 实际继续 tick；第二次 Play 无额外产物，玩家/两箱为空，原日期、空农田、三份预置掉落和 58 个资源恢复；工作台/UI 不复制。

报告中的两项 API lifecycle 界面切换直接调用 Open 检查同帧互斥，明确不冒充 E。容量/连点的初始库存使用公开 API 准备；采集/农业/NPC 准备站位由 Editor 辅助。工作台和农场箱之间实际行走，制作按钮和真实 E 路径独立验证。未直接调用点击处理器或触发器回调冒充输入。

已查看 Crafting_Play.png（工具箱材料齐全/Ready）与 Toolbox_Play.png（制作后产物/材料不足），配方、按钮与原 24 格背包都在真实低分辨率 Game View 内可见。图标用途映射核对不等于用户主观美术验收。

## 增量与资源保护

使用同工程短路径 `.s8` 副本验证；首次原生编译后先对齐新脚本/图片 GUID，再创建资源和接线。没有运行任何旧 Builder/Setup 生成整张地图。导出前比较原场景磁盘哈希，确认源码与已测试副本一致，再仅回写本步新资源和 Game 场景。

原场景 704 个序列化块全部保留，变为 798。仅四个旧块变化：Canvas 根多一个 CraftingUI 组件、InventoryUI 新引用、Canvas 子列表多配方板、North_Farm 子列表多工作台。原玩家/箱子/NPC/资源/睡觉点位置、Collider、农田和旧 Prefab 属性覆盖全部保留。

**175 张既有 PNG、435 份既有 .meta 的 SHA-256 全部不变。** 历史 Scene、Prefab、物品/作物 SO、动画与 Step00—07 文档保持；旧文件只改 Game 场景、InventorySlots.cs、InventoryUI.cs，另在根 README 追加一条导航。详细清单见 Logs/Step08-Baseline.json、Step08-Preflight.json、Step08-Export.json。

## 最短复查与可调参数

Game → Play → F6 → 农舍东侧 (34,66) 工作台南面朝上 E。Plank 制作两次，Stone Brick 一次，再 Simple Toolbox 一次；Rope 每次消耗纤维4。Esc/I/Tab 关闭。箱内材料须先取出到玩家。

Inspector 可改 CraftingRecipe 的 id/名称/ingredients/result/resultCount；工作台的显式背包/UI/四配方引用和位置；CraftingUI 的 closeDistance（默认3.5）与面板样式。保持稳定 ID，四行 UI 与工作台配方数组数量同步。重复 Setup 保留手工位置、配方值与 UI 配置。

Step09 可按普通 ItemDefinition 买卖四种产物；未来建造可消耗木板/石砖，当前没有放置能力。Step15 保存玩家/箱子 itemId/count，配方仍为静态 SO，不引入制作存档状态。

## 已知问题 / NOT TESTED

工作台是木箱外观占位，石砖/工具箱图标非专用原画，绳索是程序化占位，详见 ASSET_MAP。没有配方解锁、批量、自动箱子供料、使用效果、商店、建造或存档。

NOT TESTED：Windows 独立构建、用户连续人工体验、多分辨率人工观感及正式主观美术验收。原 Step03 角色朝向与 Step06 作物候选问题保持历史记录。

最终日志有 UnityEditor.Search.SearchDatabase / IndexationOnStartup 的两次索引越界，以及 Unity 后台 TLS 校验日志；没有 C# 编译错误，验收和最终退出完成。没有隐瞒或宣称修好这些内部错误，也不声称整个 Console 零异常。未修改许可、Hub、系统 .NET、证书或环境配置。

若主 Unity 窗口仍显示回写前的内存场景，请重新打开 Peninsula_Game.unity。
