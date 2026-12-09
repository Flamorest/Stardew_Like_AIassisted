# Step 02 交付记录

## 实际完成与文件

在现有 Peninsula_Game 中增量接入真实 Sprite 世界物品、快捷栏 G / Shift+G 丢弃、自动拾取、满包/部分拾取和地面合并。丢弃者必须先离开拾取圈再回来；没有使用固定时间解锁。原地腾出容量后也会重试拾取，兼容玩家刚体休眠；没有全图轮询或新 UI 框架。

新增：

- `Assets/Scripts/WorldItems/WorldItem.cs`：图标、item/count、Trigger、余量、离开范围锁和已进入玩家的局部拾取重试。
- `Assets/Scripts/WorldItems/WorldItemSpawner.cs`：`Spawn(ItemDefinition, int, Vector3, PlayerInventory = null)`，一次范围查询、同类合并、按 maxStack 分组和微小错位。
- `Assets/Scripts/WorldItems/PlayerDropInput.cs`：显式引用现有背包/Spawner，G 丢 1 件、Shift+G 只丢当前格。
- `Assets/Prefabs/WorldItems/Step02/WorldItem.prefab`：Trigger 半径 0.85，Icon 子对象复用 SpriteRenderer、FootSorting 和现有 Unlit 材质。
- `Assets/Editor/Step02/Step02Setup.cs`、`Step02Validation.cs`、`Step02PlayCheck.cs`：增量配置、数据/幂等检查、真实 Play 验收菜单。
- `Assets/Docs/Step02/README.md`、`VALIDATION.md`、`PLAYMODE_VALIDATION.md`、`DropPickup_Play.png` 及本记录。

修改：

- `Assets/Scripts/Inventory/PlayerInventory.cs`：仅新增 `TryRemoveFromSlot(int index, int amount, out ItemDefinition definition)`，复用原 Set 和 OnChanged。按种类删除、AddItem 返回余量、24 格数组和快捷栏语义不变。
- `Assets/Scenes/Peninsula_Game.unity`：Player_Blonde 场景实例加 PlayerDropInput，新增 Step02_WorldItems 根/Spawner 及木头 3、石头 2、纤维 5 三组预置。
- 根 `README.md`：增加 Step02 导航及操作说明。

原 Peninsula_01、Step00 Prefab/Tile/Clip、Step01 物品资产/图标切片/UI/测试菜单和原 PNG 保留；没有再复制 Step00 场景，也没有调用 Step01 Setup。既有场景 GUID 不变。

## 实际验证：分项结论

2026-10-21，Unity **6000.3.6f1**。为不干扰主工程中可能打开的场景，在工作区内短路径隔离副本中使用同样 Assets/Packages/ProjectSettings 执行；通过后按原生 Unity 生成文件及 `.meta` 接回主工程。临时副本不属于交付依赖。

| 类别 | 结果与证据 |
|---|---|
| **C# 编译** | 通过；实际 Unity 编译，无 `error CS`，`Logs/Step02-Play.log` 记录最终 `STEP02_PLAY_CHECK_COMPLETE failures=0` |
| **Editor / 数据检查** | **17 项通过**，见 VALIDATION。覆盖单格扣除与失败原子性、70+50=99+21、不同物品不合并、maxStack=1、合并中心距离、归一化显示、预置位置和配置引用 |
| **Setup 幂等** | 通过；重复执行保留原 Transform 布局、Step01 UI 引用、测试手工对象、已编辑的预置数量和 Prefab GUID；仍仅一个 Spawner、输入组件、背包和 EventSystem |
| **Play Mode 自动检查** | **42 项通过**，见 PLAYMODE_VALIDATION。输入通过真实 Input System，拾取通过实际 Rigidbody2D / Collider2D 回调及重试，不直接调用 OnTriggerEnter |
| **掉落/拾取核心** | 实际走近预置木头拾取；空格 G 无变化；数字 2 选同类第二格，G 减 1、Shift+G 只扣该格；站立不拾回、离开解锁、返回完整拾回；3 次循环数量守恒 |
| **满包/部分拾取** | 24 件单格晶体满包保留木头；98 木头 + 其余 23 格满时，地面 5 只拾 1 留 4；继续重叠不重复计数，腾出容量可继续拾取 |
| **Step00/01 回归** | uGUI 左键移动/合并/交换、右键 5 拆为 3+2、I/Tab/Esc/1–8、F6/F7；四方向移动/动画；树干和码头深水实际阻挡；农场实际走到海滩和鱼店；相机和四名 NPC 均通过 |
| **重新进入 Play** | 通过；背包为空，仅三组初始预置按 3/2/5 恢复，临时掉落/拾取没有保存进场景 |
| **接回后静态核对** | **284 个受保护既有资产文件 SHA-256 未变**；测试前主场景文件未被外部修改；新脚本与测试副本一致，原生资源/脚本 GUID 引用完整 |
| **截图检查** | 已查看实际 Play 截图 DropPickup_Play.png，木头/石头是不同原 Sprite，原背包仍显示。截图检查不等于用户人工试玩 |
| **用户手动视觉检查** | **未执行**；没有声称已在主工程窗口手工操作所有场景 |
| **尚未验证** | Windows 独立播放器构建、多宽高比 UI/视觉检查、大量世界堆的排布效果 |

首轮 Play 验收发现静止刚体休眠后，原地腾容量的重试没有发生；已通过缓存进入圈的玩家 Collider 并局部重试修正，最终同一场景通过。合并另按世界物品中心限制距离，避免 Circle 查询把拾取半径也算入合并半径。

Unity 自身的云服务 TLS / Search 数据库索引启动信息与游戏脚本检查分开记录，未绕过或修改许可证、Hub、Licensing Client、系统 .NET、证书或系统设置，未使用外部 dotnet 编译。最终只将场景、本步 Prefab、原生 `.meta` 和验证产物导回，未覆盖包或系统配置。

## 最短手动测试

1. 打开 **Assets/Scenes/Peninsula_Game.unity**，Play。走到出生点西南侧 (28,61) 木头附近，背包应增加 3，地面木头消失。
2. F6 加物品，按 1 或 2 选木头；G 丢 1 件、Shift+G 丢当前格整组。停住不应立即捡回，走开两格再返回应收回。I/Tab 可观察数量，F7 仍只清背包。
3. 满包/部分拾取最短复查：执行 `Tools > Farm Lab > Run Step 02 complete acceptance`，等待两次 Play 自动结束，阅读 PLAYMODE_VALIDATION。需要只看配置/数据时运行 `Validate Step 02 data + setup`。
4. 可在 Prefab Inspector 调整 CircleCollider2D.radius、WorldItem.visualSize，在场景预置上调整 item/count。`Setup Step 02` 保留既有修改，只补缺失对象。

## Step03 / Step04 衔接及真实局限

通过显式引用调用 `WorldItemSpawner.Spawn(ItemDefinition item, int count, Vector3 position, PlayerInventory droppedBy = null)`。Step03 工具/交互和 Step04 树石采集默认不传 droppedBy，生成物品可马上拾取；只有主动丢弃传自己的背包用于锁定。现有背包 AddItem 剩余数和新增单格扣除 API 可继续复用。

没有世界悬浮数量文字，数量看 Inspector；很多额外组仍可能部分重叠，未做复杂物理散落。当前逻辑针对一个玩家、同物体上的一个脚部 Collider，多玩家/子 Collider 需要后续实际需求出现时再验证。种子继续使用 Step01 已标注占位图，未创建采集、种植或存档。
