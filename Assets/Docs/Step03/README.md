# Step 03：新角色、工具动作与简单交互

## 1. 目标与边界

在现有 `Peninsula_Game.unity` 中将玩家 Idle、Walk、工具动作全部换成这次的金发少女。四件工具使用普通背包格，左键播放四方向动作；部分树石提供命中闪色，锄头和水壶标记前方 Grid 格，E 与海滩四名 NPC 交谈。

本步不做资源 HP、破碎、掉落表、耐久、真实翻地/浇水、种植、对话树、好感度或 NPC 移动。默认背包依然为空。

## 2. 与前一步的联系

复用 Step00 的同一个 `Player_Blonde`、Rigidbody2D、CapsuleCollider2D、FootSorting、PixelCameraFollow、地图和四名 NPC 原位置。仅替换 Game 场景玩家的 Sprite/Animator 引用；历史 Rival、Step00 Clip/Controller/Prefab 和 `Peninsula_01.unity` 保留。

复用 Step01 的 ItemDefinition、24 格 PlayerInventory、共享 8 格快捷栏、OnChanged、uGUI Canvas/EventSystem。ItemDefinition 只增加默认 None 的 ToolKind；原七种物品资产不重写。InventoryDebugInput 增加独立 tools 数组与 Editor-only F8，原 F6/F7 不变。

复用 Step02 的 PlayerDropInput、TryRemoveFromSlot、WorldItem、WorldItemSpawner：工具也能 G/Shift+G 丢弃并在离开拾取圈后返回拾回，没有另建装备栏或拾取输入。

```text
Step00 玩家/世界 → Step01 物品/背包 → Step02 掉落/拾取
                                      ↓
Step03 选中 ToolKind → Animator → 命中事件 → IToolTarget / GridToolHit
                                      ↓
                         Step04 资源采集 / Step06 农业
```

## 3. 技术与代码逻辑

五张源图均为 1254×1254 RGBA。离线 `Tools/Step03/prepare_art.py` 按真实 Alpha 连通人物定位四行四帧，保留工具、附近分离水滴及原透明边缘，排除相邻人物，生成 80 张 384×384 衍生 PNG。没有改写原图，也没有去除黑色描边或重新生成角色。

统一脚底位于输出左上坐标 (192,344)，Unity Pivot=(192,40)，PPU=180。身体约 250–274px，对应约 1.39–1.52 世界单位，与原玩家约 1.44 接近；Scale 保留 1。工具/水花不能作为脚底，因此对误判帧有人工核对坐标覆盖。逐帧裁切、脚底、源图 Hash、方向、生效帧见 [ANIMATION_MAP.md](ANIMATION_MAP.md) 与 `Assets/Editor/Step03/art_map.json`，实际帧见 [AnimationPreview.png](AnimationPreview.png)。

唯一 Sprite 播放者是 Animator。Direction 沿用 Down=0、Right=1、Up=2、Left=3。Walk 四帧 8fps，Idle 使用各方向 Walk 第 0 帧；16 个工具 Clip 各四帧 12.5fps、总时长 0.32 秒，0.16 秒进入第 2 帧时调用 OnToolAnimationHit，0.32 秒调用 OnToolAnimationEnd。

PlayerToolController 从当前快捷栏 ItemDefinition.toolKind 选择动作，锁住移动与方向，拒绝重入。命中时才做附近 Collider 查询，同一目标按接口去重；Tree 接受 Axe，Stone 接受 Pickaxe。Hoe/WateringCan 在该时刻计算 Grid cell、短暂描边并发出 GridToolHit。结束恢复 Idle，下一次移动输入恢复 Walk。

背包打开时屏蔽工具左键但继续移动；关闭时对鼠标当前坐标执行 UI Raycast，防止第一次点击快捷栏穿透。空格和普通材料不使用工具。PlayerInteraction 在 E 按下沿查询前方最近 IInteractable，NpcInteractable 将 Inspector 台词交给现有 Canvas 上的 InteractionUI，4 秒自动关闭或 Esc 关闭。

## 4. 关键文件和 Inspector

| 文件/对象 | 配置 |
|---|---|
| `Assets/Scripts/Player/PlayerMovement2D.cs` | 保留 speed=4；Facing/FacingVector、SetActionLocked |
| `Assets/Scripts/Player/PlayerToolController.cs` | inventoryUI、grid、cellMarker；reach=1、hitRadius=.45 |
| `Assets/Scripts/Interaction/PlayerInteraction.cs` | ui；reach=1、radius=.55 |
| `Assets/Scripts/Interaction/ToolTargetProbe.cs` | acceptedTool、hitColor；(20,64)/(51,71) 树，(24,57)/(22,58) 石/矿 |
| `Assets/Scripts/Interaction/NpcInteractable.cs` | speaker、line 可在场景实例 Inspector 编辑 |
| `Assets/Scripts/Interaction/InteractionUI.cs` | 现有 Canvas 子面板、文字、duration=4 |
| `Assets/Animation/Step03/Girl.controller` | 8 个 Idle/Walk + 16 个 Tool 状态、24 个 Clip |
| `Assets/Art/Characters/Step03/` | 五张原图对应 80 张实际播放帧 |
| `Assets/Editor/Step03/Step03Setup.cs` | 原生导入、切图标、动画、增量场景接线；重跑不重复对象 |

四个新物品均在 `Assets/Data/Items/`、maxStack=1：`axe`/Axe、`pickaxe`/Pickaxe、`hoe`/Hoe、`watering_can`/WateringCan。

图标为用户确认的 `Tools.png` 第三列正面斧头/镐子/锄头和底排第三灰色水壶。准确像素矩形与 Sprite 名见帧表，原像素对照见 [ToolIconPreview.png](ToolIconPreview.png)。生产使用原图原生 Sprite 切片，角色帧不充当背包图标。

Setup 入口 `Tools > Farm Lab > Setup Step 03`；需要重做离线帧时先在工程根目录运行 Python 脚本。已有 Clip、Controller、工具物品及交互组件的 Inspector 参数优先保留；新建缺失资源。改变切片策略或时序后要同步帧表与 Clip，而非期待 Setup 覆盖手工编辑的 Clip。

## 5. 给后一步的接口

Step04：树木/岩石实现 `IToolTarget.Accepts(ToolKind)` 和 `OnToolHit(ToolKind)`，替换对应场景实例的 ToolTargetProbe。一次动作一次命中已由 PlayerToolController 保证；具体 HP、破碎与掉落由资源组件实现。材料生成直接调用现有：

```csharp
spawner.Spawn(itemDefinition, count, transform.position);
// AddItem 仍返回 remaining；不要把返回值误当成功数量。
```

Step06：订阅玩家 `PlayerToolController.GridToolHit`：

```csharp
void OnEnable() => playerTools.GridToolHit += ApplyToCell;
void OnDisable() => playerTools.GridToolHit -= ApplyToCell;
void ApplyToCell(ToolKind tool, Vector3Int cell) { /* 校验农田范围，再翻地/浇水 */ }
```

该事件在动作命中帧触发，传入世界 Grid 的格坐标，不带工具耐久或土壤状态。本步只反馈所指格子，农业组件必须验证实际可耕地范围。IToolTarget 与 IInteractable 是小接口，不依赖全局管理器。

## 6. 跨 Step 依赖与修改影响

改 Direction 编号要同步 PlayerMovement2D、Controller 条件和状态名。改 Clip 命中/结束事件会影响锁、目标检测和农业回调；缺少结束事件会使动作锁无法释放。改 PPU/Pivot 会影响脚底排序、视觉比例和目标距离，不要用改玩家 Transform/Collider 纠正单帧素材问题。

改 ItemDefinition 的工具类型决定左键动作；改 icon 同时影响背包、快捷栏与 WorldItem。旧七个物品默认 ToolKind.None，不改变其堆叠与 AddItem 语义。场景新增组件只接在 Game 实例，不 Apply 到 Step00 Prefab。禁止运行覆盖式 Step00 Builder 重建 Game 场景。

## 7. 测试与真实完成状态

最短手测：打开 Game 场景进入 Play；WASD 走停确认四方向；F7→F8，1–4 左键动作；到 (20,64) 树前用 Axe、(24,57) 石前用 Pickaxe；Hoe/Can 看前方方框；I 打开背包移动工具，G/Shift+G 丢下再离开返回；海滩四 NPC 面前 E、Esc 关闭。

真实原生数据结果见 [VALIDATION.md](VALIDATION.md)，真实 Input System/物理/uGUI Play 验证见 [PLAYMODE_VALIDATION.md](PLAYMODE_VALIDATION.md)。Game 截图见 [Tools_Play.png](Tools_Play.png)、[Dialogue_Play.png](Dialogue_Play.png)，16 个方向动作的实际 Game View 截图局部拼版见 [GameActionPreview.png](GameActionPreview.png)（只裁切并最近邻放大，不重绘）。命中格采用 .125 单位的两像素宽描边，已在实际截图中确认可见。这些记录与截图来自当前工程，不是重建地图或另建验证工程。

动画预览和 Game 截图已用于检查，但逐方向逐工具的连续观感仍需用户人工查看 Game View；自动化通过不能代表用户已人工确认全部动作美术。

## 8. 遗留问题

源图 Pickaxe/Left/第 2 帧（第三帧）人物与工具转向右；Axe/Up/第 2 帧侧挥；WateringCan/Up/第 2 帧水花偏左。这些原画问题按指定素材保留，未镜像替代或混回 Rival。头发轮廓、站姿/身体高度在各张原图间略有变化；脚底对齐不能消除原画姿态差异。精确文件/帧号见帧表。

原图有柔边和细碎透明噪点，属于高分辨率像素风插画，缩到当前 16 PPU 世界的低分辨率 Game View 后细节会减少；可以后续人工精修或在独立步骤调整显示分辨率。本步保留现有像素相机配置。

农业范围限制、资源 HP/破碎/掉落仍留给 Step06/Step04；本步格子描边只用于验证命中格，不代表该格可耕种。
