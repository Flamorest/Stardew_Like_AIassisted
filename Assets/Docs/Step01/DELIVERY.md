# Step 01 交付记录

## 实际改动

- 新增持续开发场景 `Assets/Scenes/Peninsula_Game.unity`，首次复制 Step00 基线，作为 Build Settings 第一项；后续 Setup 不重新复制或覆盖布局。
- 玩家场景实例 `Player_Blonde` 增加 PlayerInventory。新增根对象 `Step01_InventoryUI` 和新版输入模块的 EventSystem；保留原移动、动画、相机、碰撞和四名 NPC。
- 新增 5 个运行时文件：`Assets/Scripts/Items/ItemDefinition.cs`，以及 `Assets/Scripts/Inventory/` 的 PlayerInventory（含 InventorySlot）、InventoryUI、InventorySlotUI、InventoryDebugInput。
- 新增 `Assets/Data/Items/` 下 7 个 ItemDefinition、`Assets/Prefabs/UI/Step01/InventorySlot.prefab`。Forage/Mines/Crops 仅追加 7 个 ItemIcon 切片，原 PNG 不改写，原切片 ID 保留。
- 新增 `Assets/Editor/Step01/` 的 Setup、数据检查、Play 验收菜单。文档包含 README、ITEM_ICON_MAP、两份实际验证报告及本记录；根 README 更新 Step 导航。

Inspector 可修改物品的 id、英文显示名、Sprite 和 maxStack；UI 的 CanvasScaler、位置、颜色、格子 Prefab 和序列化引用均可直接编辑。Setup 重跑保留已有物品和 UI 配置，不会恢复成初始值。

## 真实验证

2026-10-21，使用 **Unity 6000.3.6f1** 在隔离的工程副本中实际编译、执行数据检查并两次进入 Play Mode；通过后将 Unity 原生生成的 Scene、Prefab、ItemDefinition 和 `.meta` 接回当前工程。桌面控制未能定位主工程窗口，因此没有宣称已经在主工程窗口人工试玩。

| 检查 | 结果与证据 |
|---|---|
| C# 编译、原生 AssetDatabase 生成 | 通过；`Logs/Step01-Play.log`，无 C# 编译错误 |
| 120 木头 → 99+21、现有堆优先、合并余量、交换、空格移动 | 通过；`VALIDATION.md` |
| 奇数 5 拆半 → 3+2、数量 1 不拆、目标满/同格/越界/空源 | 通过；无数量复制或丢失 |
| 足量删除、不足量原子失败、满包余量、maxStack=1 | 通过；包含事件次数和不变状态检查 |
| 400 次确定性混合数据操作 | 总量及堆叠不变量通过 |
| 重跑 Setup | 保留测试手工布局、原物品 GUID；仅一个玩家背包、Canvas 和 EventSystem |
| 真实 Input System 键盘事件 | F6/F7、I/Tab、Esc、数字 8 高亮通过 |
| 真实 Mouse → InputSystemUIInputModule → uGUI 点击 | 选择、整堆移动、合并、交换、右键拆半到第 24 格通过；没有绕过事件系统直接调用点击函数 |
| 共享快捷栏、空格清旧图标、关闭取消待转移状态 | 通过；`PLAYMODE_VALIDATION.md` |
| 既有移动与四方向动画、农场 → 海滩 → 商店、相机与四名 NPC | Play 中实际行走通过 |
| 第二次进入 Play | 空背包、默认关闭面板，没有永久调试物品 |
| 接回后的静态完整性 | 138 个受保护 Step00 文件/原 PNG 的 SHA-256 未变；三张扩展图集的原 GUID 和所有旧 Sprite fileID 未变；新运行时脚本 GUID 一致 |
| UI 画面 | 实际 Play 截图 `Inventory_Play.png` 已检查；本次无窗口 Game 视图为 491×262 |

原生生成资源导出清单及哈希保存在 `Logs/Step01-Export.json`，基线在 `Logs/Step01-Baseline.json`。隔离副本只用于验收，交付不依赖该副本。

无窗口验收曾因 Editor 消耗按键边沿、未推进游戏帧而失败；已在 **Editor 验收脚本** 中安排 Dynamic 输入更新、游戏帧推进和临时游戏输入路由，最终报告全部通过。游戏运行时代码没有为通过测试增加输入回退。

Unity 启动日志仍有云服务 TLS 报错及隔离副本的 Search 数据库索引异常；堆栈属于 UnityEditor.Search，不是背包数组操作。未修改 License、Hub、Licensing Client、证书、系统 .NET 或系统长路径设置。未运行外部 dotnet 编译。

## 最短操作测试

1. 打开 **`Assets/Scenes/Peninsula_Game.unity`**，按 Play；默认空背包，底部有 8 格快捷栏。
2. **F6** 注入物品；**I / Tab** 打开右上方 8×3 背包。
3. **左键源格 → 左键目标**：移动、合并或交换；**右键源格 → 左键目标**：向下取整拆半。再次点击源格或 **Esc** 取消。
4. **1–8** 选择快捷栏；**F7** 清空。关闭/打开背包不改数量，退出 Play 再进入应为空。
5. 如需复查，运行 `Tools > Farm Lab > Run Step 01 complete acceptance`；自动测试期间不要手动操作鼠标键盘。

## 未验证与遗留

- 未执行 Windows 独立播放器构建、主工程窗口手动试玩及多种宽高比人工验收。
- 防风草种子使用明确带 `*` 的混合种子占位图；图标语义见 ITEM_ICON_MAP。草莓/蓝莓没有正式定义。
- UI 使用英文内置字体，尚无中文字体方案。当前新增的 Dirt (Hoed).png 保留给后续农业，本步不处理耕地。

## Step 02 接口

掉落物只需持有 ItemDefinition 和 count，通过显式玩家引用调用 `PlayerInventory.AddItem(definition, count)`，用返回值保留未装入数量。无需操作 UI 或指定格子；图标读取 `definition.icon`。后续商店/合成通过 `TryRemoveItem` 原子扣除，未来存档使用稳定 id/count/slotIndex；本步未提前实现这些系统。
