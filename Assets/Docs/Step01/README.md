# Step 01：物品与背包

## 1. 本 Step 目标与边界

提供 7 种可配置物品、24 格背包、共享前 8 格的快捷栏，以及两次点击完成的移动、合并、交换、拆半。Editor Play Mode 用 F6 注入固定物品、F7 清空；默认背包为空。

没有世界掉落、拾取、采集、工具使用、种植、商店、任务、存档、对话或时间系统。背包打开时保持玩家移动；I / Tab、Esc、数字键与 WASD 不重叠，打开背包不暂停世界。

## 2. 与前一步的联系

首次从 `Assets/Scenes/Peninsula_01.unity` 复制出 `Assets/Scenes/Peninsula_Game.unity`，后续都在 Game 场景迭代。沿用 `Player_Blonde` 的 Step00 Player Prefab 实例、PlayerMovement2D / FootSorting / PixelCameraFollow、四名 NPC、地形、Collider、Animator、16 PPU 世界和 64 PPU 玩家。

背包组件只加在 **Game 场景的玩家实例**，UI 与 EventSystem 是场景根对象，不回写 Step00 Player.prefab。Step01Setup 使用 Step00 的场景路径常量和文件夹辅助函数，但不执行 Step00 Builder；重跑 Step00 不覆盖 Game 场景。

资源来自已有 `Forage.png`、`Mines.png` 和 `Crops.png`，只追加独立 ItemIcon 切片，保留原 Sprite ID。`Item_Example` 未用作已确认物品；源图可视核对与占位状态见 `ITEM_ICON_MAP.md`。

```text
Step 00：半岛 / 玩家 / Input System / 素材
                    ↓ 首次复制场景
Step 01：Peninsula_Game + ItemDefinition + PlayerInventory + uGUI
                    ↓ AddItem(definition, count) → 剩余数量
Step 02：世界掉落与拾取（复用本步数据和背包引用）
```

## 3. 本步模块及技术重点

```text
ItemDefinition.asset（静态 id / 名称 / Sprite / maxStack）
          ↓ 引用
InventorySlot[24]（运行时 item + count，唯一权威数组）
          ↓ PlayerInventory 完成一次原子操作
OnChanged → InventoryUI.Refresh → 24 个背包视图 + 8 个快捷栏视图
          ↑ InventorySlotUI 将鼠标事件转发给操作 API
```

添加先补现有堆叠再占空格，返回剩余数量；删除先检查总数，足量才扣减。整堆转移支持移动、同类合并和异类交换；拆半取 `count / 2` 向下取整，只向空格或同类可容纳位置转移。完成一次数据变更只发一次事件，失败/无变化不通知，不把物品临时拿出数组。

快捷栏没有第二套物品数组，直接读取 0–7 格。格子返回的是结构体值，UI 无法通过修改其 count 回写背包；数量数组不序列化，因此不会误保存到场景或 ScriptableObject。

### 运行时脚本职责

- `Assets/Scripts/Items/ItemDefinition.cs`：ScriptableObject 静态配置，可通过 Create > Farm Lab > Item Definition 创建。Inspector 修改 id、displayName、icon、maxStack；不保存玩家数量。
- `Assets/Scripts/Inventory/PlayerInventory.cs`：包含 InventorySlot 值结构和 24 格状态，负责所有添加、删除、转移、拆分及快捷栏选中索引。UI/后续拾取端通过组件引用调用，不全局查找玩家。
- `InventoryUI.cs`：OnEnable/OnDisable 订阅与退订 OnChanged，刷新已经创建的视图。Update 只处理背包开关、Esc 和数字键；记录源格/拆半模式，不持有临时物品数量。
- `InventorySlotUI.cs`：接收 uGUI IPointerClickHandler 鼠标事件，转发给 InventoryUI。刷新 Sprite、数量和高亮，空格明确关闭旧图标；薄荷色为整堆来源、橙色为拆半来源、金色为快捷栏选中。
- `InventoryDebugInput.cs`：场景显式引用 7 个测试定义、玩家背包与 UI，Editor 的 F6/F7 用于联调。注入逻辑由 `UNITY_EDITOR` 限定，独立播放器隐藏 Editor 提示，不实现掉落或业务系统。

## 4. 关键资源与代码

| 路径 / 对象 | 配置与用途 |
|---|---|
| `Assets/Scenes/Peninsula_Game.unity` | 持续开发场景，Build Settings 第一项 |
| `Player_Blonde` / PlayerInventory | 唯一背包组件，只加场景实例，不改源 Prefab |
| `Step01_InventoryUI` | Canvas / Scaler / GraphicRaycaster / InventoryUI / InventoryDebugInput；显式引用玩家 |
| `BackpackPanel/Slots_8x3` | 24 个格子视图，默认关闭；右上角布局尽量让出玩家所在的屏幕中心 |
| `Hotbar/SharedSlots_0to7` | 底部始终显示，绑定同一 PlayerInventory 的前 8 格 |
| `EventSystem_Step01` | 新版 InputSystemUIInputModule，未混用旧输入 API |
| `Assets/Prefabs/UI/Step01/InventorySlot.prefab` | 可编辑的背景/图标/数量/序号/高亮格子 Prefab |
| `Assets/Data/Items/*.asset` | wood、stone、ore、fiber、parsnip_seed、parsnip、test_crystal；最后一项 maxStack=1，其余 99 |
| `Assets/Editor/Step01/Step01Setup.cs` | `Tools > Farm Lab > Setup Step 01`；首次复制和组装，重跑保留布局/配置 |
| `Step01Validation.cs` | 数据边界、事件次数、400 次确定性混合操作、重跑幂等性检查 |
| `Step01PlayCheck.cs` | 合成键盘/鼠标通过真实 Input System + EventSystem 的 Play Mode 验收和重启检查 |

UI 暂用内置 LegacyRuntime 英文字体，纯色 uGUI Image，不依赖 TMP 中文字库或第三方 UI 框架。以后可以在 Slot Prefab 替换边框；未把固定排版的 `1.png` 强制设成九宫格。

## 5. 对后一步的交付接口

Step 02 从掉落物持有 `ItemDefinition` 和数量，并通过 Inspector/出生时引用找到目标玩家的 `PlayerInventory`：

```csharp
int remaining = playerInventory.AddItem(definition, droppedCount);
// Step02 决定 remaining == 0 时移除掉落物，否则只保留 remaining。
```

拾取端不访问槽位或 UI，不假设背包一定放得下。图标直接读 `definition.icon`；后续商店/合成使用 `TryRemoveItem(definition, amount)`，不足不会部分扣款/扣材料。本步只提供 API，不替 Step 02 实现世界物体。

## 6. 跨 Step 依赖与注意事项

- `id` 需要唯一且长期稳定，与 Sprite 名无关；替换种子占位图只改 icon，不改 `parsnip_seed`。目前按 ItemDefinition 资产引用识别同类堆叠，避免创建不同资产但重复 id。
- 快捷栏索引固定映射背包 0–7；改变容量或布局时同时检查 InventoryUI 的数组配置、数字键范围和后续工具系统。
- 未来存档保存 `id + count + slotIndex`，不要序列化 UI，也不要把运行时数量写入 ItemDefinition。未来若在 Play Mode 动态降低 maxStack，应先设计存量整理；本步把它作为进入游戏前的静态配置。
- Setup 只在 Game 场景不存在时复制；只添加缺失的组件/UI/事件系统/物品资产，不重置已有定义、UI 布局或场景手工对象。修改既有界面请直接编辑 Game 场景和格子 Prefab。
- Step00 切片工具会保留本步额外切片，但它管理的场景和 Prefab 不应用于继续承载玩法。新添加的 `Dirt (Hoed).png` 留给农业 Step；本步没有处理它。
- 长期沿用 Step README 八节结构。修改 ItemDefinition 字段影响物品配置、掉落、交易、合成和存档；修改 AddItem 剩余数量语义会影响 Step02 的防丢失逻辑。

## 7. 测试方式与完成状态

最短测试：打开 Game 场景 → Play → F6 → I/Tab → 左键源格再左键目标进行移动/合并/交换；右键源格再左键目标拆半。再次点击源格或 Esc 取消；1–8 切换底栏高亮；F7 清空。关闭再打开背包不改数量，重启 Play 默认为空。

F6 每次追加：木头 120、石头 18、矿石 5、纤维 12、种子 8、防风草 3、单件测试晶体 1。容量不足会在 Console 报告 AddItem 的剩余数；按 F7 后再 F6 可得到固定起点。

`Tools > Farm Lab > Validate Step 01 data + setup` 更新 `VALIDATION.md`。`Run Step 01 complete acceptance` 先运行数据/幂等检查，再进入 Play，自动注入、点击、切换、行走，并重新进入一次 Play 检查无永久物品；结果是 `PLAYMODE_VALIDATION.md`。运行自动验收时暂时不要手动点击或按键。

实际执行环境、通过/未验证项目与截图见 `DELIVERY.md`；未执行 Windows 独立播放器构建。自动测试不能代替不同窗口比例下的主观布局/清晰度检查。

## 8. 遗留问题

防风草种子图标仍为明确标注的混合种子占位；英文名带 `*`，不代表已确认该物种图像。矿石为通用橙色碎块，未定义具体矿种；防风草使用成熟植株下半格用于联调。未把草莓/蓝莓候选绑定到物品。

背包面板和文字暂用英文；很窄的窗口及多种分辨率仍需人工检查。下一步应开发真实世界掉落/拾取，不能把 F6 调试注入当作采集或种植系统。
