# Step 02：世界掉落与自动拾取

## 1. 本 Step 目标与边界

将快捷栏物品转换成真实 Sprite 的地面物品，并通过玩家 Collider 自动放回现有背包。支持 G 丢 1 件、Shift+G 丢当前格整组、地面同类堆叠、满包保留、部分拾取保留余量，以及离开范围后才能拾回亲手丢弃物的规则。

不实现砍树、工具伤害、采矿、资源重生、掉落表、种植、交易、存档、任务、NPC AI、联网或通用交互系统。世界物品不产生实体碰撞，不推人或阻路，没有抛物线或反弹动画。

## 2. 与前一步的联系

继续编辑 **`Assets/Scenes/Peninsula_Game.unity`**，不再复制场景。复用 Step00 的地图、PlayerMovement2D、Rigidbody2D/Collider2D、相机、四名 NPC、FootSorting，以及 Step01 的七个 ItemDefinition、图标、PlayerInventory、快捷栏选中状态和 OnChanged UI 刷新。

PlayerInventory 仅新增以下方法，原 AddItem、按种类删除、转移、拆半与事件语义保留：

```csharp
bool TryRemoveFromSlot(int index, int amount, out ItemDefinition definition)
```

成功只扣指定格，返回扣除前物品定义，归零清空并通知一次；越界、空格、数量不足或非正数均不改变任何格，definition 返回 null。它与 `TryRemoveItem` 跨格按种类删除不同，保证丢弃第 2 格木头不会扣到第 1 格。

## 3. 本步模块及技术重点

```text
选中快捷栏 → PlayerDropInput（G / Shift+G）
             ↓ CanSpawn 配置检查 + TryRemoveFromSlot
WorldItemSpawner.Spawn → 附近同类先合并 → 按 maxStack 创建余下组
             ↓ Sprite + CircleCollider2D Trigger
WorldItem → PlayerInventory.AddItem → remaining
             ├─ 0：禁用触发器，销毁物体
             └─ >0：地面保留准确余量
                     ↓ OnChanged → 原背包/快捷栏 UI
```

**WorldItem** 保存运行时 item/count、图标引用、拾取圈和临时丢弃者锁。OnTriggerEnter/Stay 只接受含 PlayerInventory 的 Collider；另外缓存范围内的这一个玩家 Collider，在 FixedUpdate 重试，解决静止刚体休眠后不再收到 Stay 回调的问题，不做全图查询。每次实际拾取都使用 AddItem 的返回余量；归零后先禁用触发器，避免延迟 Destroy 期间重复入包。

**WorldItemSpawner** 在每次生成前同步 Transform，用一次附近 Circle 查询找世界物品，并额外检查物体中心距离，防止拾取圈半径把合并范围扩大。同类按同一 ItemDefinition 资产引用合并，余量按 maxStack 分组；小范围像素对齐偏移让多组图标可观察。没有 Update 搜索、单例、对象池或快捷栏知识。

**PlayerDropInput** 只读现有 SelectedHotbar，用 G 的 wasPressedThisFrame 产生一次操作。先确认物品/Prefab/父节点可用，再精确扣当前格；落点是玩家脚底附近的脚部 Collider 中心，加上很小的分组偏移，不向前扔一整格。

亲手丢弃时记录该玩家；站在范围内不会解锁，合并进入旧堆也会对整堆加锁。根据玩家 Collider 到拾取圈的真实几何距离判断已经离开，再返回才允许拾取；不是等待固定秒数。若传入的玩家一开始就在范围外，则无需等待一次永远不会发生的 Exit。

## 4. 关键资源与代码

| 路径 / 对象 | 用途与 Inspector 配置 |
|---|---|
| `Assets/Scripts/WorldItems/WorldItem.cs` | item/count 可在 Inspector 观察；visual、pickupTrigger、visualSize 配置显示和范围 |
| `Assets/Scripts/WorldItems/WorldItemSpawner.cs` | prefab、itemParent、mergeRadius；唯一场景生成器 |
| `Assets/Scripts/WorldItems/PlayerDropInput.cs` | Player_Blonde 场景实例；显式引用 inventory 和 spawner |
| `Assets/Scripts/Inventory/PlayerInventory.cs` | 只新增 TryRemoveFromSlot，未复制背包数组 |
| `Assets/Prefabs/WorldItems/Step02/WorldItem.prefab` | 根 CircleCollider2D 为 Trigger、半径 0.85；Icon 子对象用 SpriteRenderer + 原 FootSorting；根 scale=1 |
| `Step02_WorldItems` | Game 场景根对象，挂 Spawner，动态物品放在其下 |
| `Preset_Wood_3` / `Preset_Stone_2` / `Preset_Fiber_5` | 农舍草地预置：分别 (28,61)、(32,59)、(27,58)，初始解锁，出生时不自动拾取 |
| `Assets/Editor/Step02/Step02Setup.cs` | `Tools > Farm Lab > Setup Step 02`，只增加缺失项 |
| `Step02Validation.cs` / `Step02PlayCheck.cs` | Editor 数据/幂等检查与真实 Input System、物理、uGUI 的 Play 验收 |

继续使用同一 ItemDefinition.icon，没有新增图集切片。源图已是 Point / 无压缩 / 无 Mipmap，世界图标按 Sprite 边框最大尺寸归一到约 0.85 单位，保持图像比例；实际不透明部分大小随原图留白略有不同。只缩放 Icon 子对象，拾取圈半径不随图标尺寸改变；修改范围请编辑 Prefab 的 CircleCollider2D。

## 5. 对后一步的交付接口

```csharp
void WorldItemSpawner.Spawn(ItemDefinition item, int count, Vector3 position,
                           PlayerInventory droppedBy = null)
```

Step03 工具/交互可通过 Inspector 引用 Spawner；Step04 树木、石头采集完成后，在资源的地面锚点调用 `spawner.Spawn(definition, amount, groundPosition)`。默认 droppedBy=null，采集产生的物品可立即拾取；只有玩家主动丢弃才传自己的背包作为锁定对象。调用方无需访问快捷栏或创建新的拾取 UI。

单个世界堆的初始化方法为 `WorldItem.Initialize(ItemDefinition definition, int amount, PlayerInventory droppedBy = null)`，amount 要求 1..maxStack；多组数量交给 Spawner 拆分。Spawn 对缺失配置/无效物品数量报清楚错误，不静默吞掉资源；玩家按 G 时会先检查配置，失败不扣背包。

## 6. 跨 Step 依赖与注意事项

```text
Step00 地图 / 角色 / 碰撞
          ↓
Step01 ItemDefinition + PlayerInventory + UI
          ↓
Step02 WorldItem + Spawn + Drop/Pickup
          ↓
Step03 工具 / 交互 → Step04 砍树采矿与资源掉落
          ↓
Step05 时间 / Step06 农业 / 后续商店、合成与存档
```

- maxStack 是进入游戏前的静态物品配置，影响背包和地面两套堆叠；运行时降低上限后的存量整理不属于本步。不要制造重复 id 的不同 ItemDefinition 资产。
- AddItem 返回“剩余数”的约定影响拾取守恒；修改签名或返回语义必须同步 WorldItem 和后续拾取/交易测试。TryRemoveFromSlot 的单格原子语义影响主动丢弃。
- 玩家当前只有一个同物体上的脚部 Collider；给它增加子 Collider、多角色库存或更改碰撞 Layer 时，应重新验证触发、拾取锁与候选玩家引用。世界物品仍为 Default Layer Trigger，原世界碰撞矩阵不修改。
- FootSorting 沿用 Icon 对象所在的地面锚点 Y；只改图标 scale，不改原角色的 Pivot、PPU、Collider 或相机。
- Setup **不调用 Step00 Builder 或 Step01 Setup，不复制/重建 Game 场景**。既有 UI、地图、NPC 布局、Prefab 和已编辑预置数量保留；删除了本步预置对象后再执行 Setup，会补回缺失的命名预置物。
- 后续 Step README 继续说明实际复用、新增、交付和影响。修改 Spawner 签名会影响当前 PlayerDropInput 及后续工具/采集；修改锁与触发器会影响站立丢弃和满包重试。

## 7. 测试方式与完成状态

打开 Game 场景并 Play，出生时背包为空。先走到农舍西南侧 (28,61) 的木头，确认自动得到 3 件；再按 F6 注入，1/2 选择木头格，G 丢 1 件、Shift+G 丢当前格整组。停在原地应留在地上，走开约两格再回来应收回；F7 仍只清空背包，不删除世界物品。

满包最短检查：运行 `Tools > Farm Lab > Run Step 02 complete acceptance`，其中会使用 24 件单格晶体占满，再检查木头不消失；随后配置 98/99 木头和其余 23 格晶体，检查地面木头 5 只拾 1、保留 4。也可在 Play 中用已有公共 API 或调试器设置同样数据。

`Validate Step 02 data + setup` 更新 VALIDATION；完整验收使用合成 Keyboard/Mouse 经真实 Input System、Rigidbody2D 和 Collider2D，包含背包点击回归、树干/海水实际阻挡、农场到海滩行走，以及第二次 Play 的初始状态复原，不直接调用 OnTriggerEnter。实际通过项、执行环境与未执行项见 `DELIVERY.md`、`VALIDATION.md`、`PLAYMODE_VALIDATION.md`。

## 8. 遗留问题

没有世界物品悬浮数量文字，数量通过 Inspector 的 count 查看。大量超额组的偏移只做紧凑排布，很多组时仍可能重叠，未开发复杂散落/物理系统；常见的 99+21、两个单件晶体可区分。种子图标继续沿用 Step01 的明确占位，未新增未核实物品。

只支持当前一个玩家脚部 Collider 的本地场景，尚未做多玩家/子 Collider 适配；这不是当前功能。Windows 独立播放器构建、多分辨率人工视觉检查与是否在主窗口人工试玩，以 DELIVERY 的实际记录为准。
