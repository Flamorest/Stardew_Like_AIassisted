# Step 00：半岛室外测试场景

## 1. 本 Step 目标与边界

建立 96×80 基础格的固定春季半岛：北部农舍和 12×8 留白农田，中部弯曲林间道路与池塘，南部家庭住宅、鱼店、四名静态 NPC 和码头。玩家出生在农舍旁，使用 WASD / 方向键四方向移动。

本步仅提供可探索环境、动画与碰撞。背包、工具、掉落、种植、时间推进、对话、寻路、交易、任务、天气和存档均未实现；Editor 的路线搜索仅用于验收，不进入游戏运行时。路牌是普通可删装饰，笑点文本保留在对象名和文档中，没有文字系统。

## 2. 与前一步的联系

前提是现有 Unity Universal 2D 项目和 `Assets/素材` 中 26 张 PNG，没有 Step -1。实际版本为 6000.3.6f1，URP 17.3.0、Input System 1.18.0、2D Sprite / Tilemap 均已安装。

沿用 `Assets/Settings/UniversalRP.asset` 和 `Renderer2D.asset`，QualitySettings 的各质量级别实际引用 URP；GraphicsSettings 的全局默认管线为空，但不影响当前质量级别的管线选择。`activeInputHandler=1` 为新版输入；保留模板 Input Actions，当前仅用 Keyboard 直接读取必要按键。`SampleScene.unity` 和原有项目资源保留。

```text
Unity Universal 2D 空项目 + Assets/素材
                 ↓
Step 00：Peninsula_01 / Sprite / Prefab / 玩家移动
                 ↓
Step 01：物品数据与背包（复用玩家、场景和物品源图）
                 ↓
后续：掉落 / 采集 / 农业 / NPC / 时间 / 存档
```

## 3. 本步模块及技术重点

- **导入与切片**：唯一映射为 `Assets/Editor/Step00/slices.json`，坐标从左上角计算。Importer 使用 Point、无压缩、无 Mipmap、FullRect，保留已有 Sprite ID；大树、房屋和角色按实际跨格尺寸切片。源 PNG 不改写。
- **坐标与比例**：16px = 1 单位、Tilemap 格长 1。`Rival.png` 左半金发人物的源像素已放大 4 倍，所以用 64 PPU；其他选用图用 16 PPU，全部 Transform scale 为 1。
- **Tilemap**：Water 铺海底，Ground 铺草地/沙地，Paths 铺路与农田留白，GroundDetails 放旋转水线/木板，DeepWaterCollision 为隐藏的实心碰撞格。场景内容在 Editor 中一次生成并保存，运行时不生成随机地图。
- **排序与碰撞**：地面 order 为负，角色/树/建筑按脚底世界 Y 得到 `2000-round(Y*16)`。静态与移动物体共享 FootSorting，树冠与角色互相遮挡；Collider 只覆盖树干/建筑地基。海水碰撞使用静态 Rigidbody2D + TilemapCollider2D + CompositeCollider2D 合并，码头格留出可走区域。
- **像素相机**：16 PPU、参考 426×240、整数倍渲染纹理和 Windowbox，Orthographic 跟随脚底上方 1.5 单位并钳制到地图边界。场景使用 URP 2D Unlit 材质，避免灯光缺失导致素材变黑。

### 三个运行时脚本

`Assets/Scripts/Player/PlayerMovement2D.cs`：在 Update 中读取新版 Input System 的 Keyboard，并向 Animator 写入 Walking、Direction。FixedUpdate 设置无重力 Rigidbody2D 的速度，CapsuleCollider2D 参与碰撞；水平键优先，因此不会斜向加速，松键保留最后朝向。

`Assets/Scripts/Player/FootSorting.cs`：所有可遮挡 SpriteRenderer 共用同一脚底 Y 排序公式。LateUpdate 在编辑状态和运行状态都更新 order，移动 Prefab 时不需要手工重算；SpriteSortPoint 同时设为 Pivot。

`Assets/Scripts/Camera/PixelCameraFollow.cs`：通过 Inspector 中的 target 引用跟随玩家，不使用 GameManager 或全局搜索。LateUpdate 按当前相机视口钳制中心，并对齐到 1/16 单位像素网格；PixelPerfectCamera 负责画面整数缩放。

## 4. 关键资源与代码

| 路径 / 对象 | 用途 |
|---|---|
| `Assets/Scenes/Peninsula_01.unity` | 可编辑室外场景；玩家为 `Player_Blonde` |
| `Assets/Prefabs/Characters/Step00/Player.prefab` | Rigidbody2D、脚底 Capsule、Animator、移动和排序 |
| 同目录 `NPC_Grandpa/Grandma/Granddaughter_A/Granddaughter_B.prefab` | Lewis、Marnie、Jas 蝴蝶结与蓝帽造型，无行为脚本 |
| `Assets/Prefabs/Buildings/Step00/` | Farmhouse、BeachHome、FishShop 三座完整建筑 |
| `Assets/Prefabs/Environment/Step00/` | Oak/Pine、两种树桩、Stone、Ore、Bush、Weed、栅栏、箱子、路牌、礁石 |
| `Assets/Art/Tiles/Step00/` | 18 个可复用 Tile，包括隐藏碰撞格 |
| `Assets/Animation/Step00/` | 八个 Idle/Walk Clip 和 Player.controller；帧只改变 Sprite 引用 |
| `Assets/Editor/Step00/Step00Builder.cs` | 一键切片、创建/更新资源、覆盖生成场景；布局坐标可直接修改 |
| `Step00Art.cs` / `slices.json` | Spring 和人物明确切片、PPU、Pivot 映射 |
| `Step00Validation.cs` / `Step00PlayCheck.cs` | Editor 路线与渲染验证 / 真正 Play Mode 的合成键盘验收 |
| `Tools/Step00/audit_assets.py` | 源 PNG 尺寸、Alpha、SHA-256、切片越界与预览；需要 Pillow |

## 5. 对后一步的交付接口

Step 01 可以给 `Player_Blonde` / Player.prefab 添加背包组件，物品图标从 `Assets/素材/Forage.png` 及其 `Item_Example` Sprite 开始，先定义明确物品语义再扩展切片。不要将图标候选名直接当作物品 ID；源文件为 160×220，可按需要添加少量有意义的切片。

后续采集组件直接挂到 Oak/Pine/Stone/Ore/Weed Prefab；农业系统使用 `PeninsulaGrid_16px`，农田范围为 x=38…49、y=62…69，可将当前留白视觉替换为真实耕地。NPC 组件直接挂四个已命名对象；住宅位于 (58,27)、鱼店 (75,25)，无需重搭聚落。所有依赖通过 Inspector / Prefab 引用连接，不把对象名当作运行时查找协议。

## 6. 跨 Step 依赖与注意事项

- **长期规则**：以后每个 Step README 都沿用这八部分，明确前提、交付和影响。必须用实际文件/对象回答「我复用了什么、新增了什么、下一步复用什么、改动本步会影响谁」。
- 本步碰撞均为 Default Layer，触发器尚未使用。以后新增掉落物/拾取触发器时明确碰撞矩阵；不要让可拾取对象阻塞当前主路线。
- 改 Pivot、PPU 或 Transform scale 会同时影响动画比例、碰撞偏移、遮挡和农业格坐标。切片名与源 `.meta` GUID 应保持稳定；Importer 更新会保留其他已有切片。
- 构建菜单会**覆盖 Peninsula_01 和 Step00 生成 Prefab/Tile/Clip**，不会迁移或删除原图、SampleScene 或其他场景。生成前 Unity 会提示保存当前未保存场景；若已有手工修改，请先另存副本。Controller 首次创建，之后保留该 Controller 的手工调整。
- 其他季节只保留源图和映射方向；不保证同坐标换图已经逐项正确。干/湿耕地源文件缺失；未来农业系统需要补充可靠切片。

## 7. 测试方式与完成状态

1. 打开 `Peninsula_01.unity`，确认 Console 无脚本错误；按 Play，使用 WASD / 方向键走过农场、树林、住宅、鱼店和码头。
2. 在树的南北侧观察前后遮挡，贴近树干、房屋地基、水边检查碰撞。四名 NPC 不移动，建筑门暂不可进入。
3. `Tools > Farm Lab > Validate Step 00 + render previews` 会执行真实场景 Collider 的出生点和路线检查，并更新 `VALIDATION.md`、Overview/Farm/Beach.png。
4. `Tools > Farm Lab > Run Play Mode acceptance check` 会自动进入 Play，以合成键盘检查移动、朝向、Idle、通往所有 NPC 的路线和水边碰撞，再退出 Play；结果在 `PLAYMODE_VALIDATION.md`。运行时请暂时不手动操作键盘。

已完成的真实验证以以上两份自动生成记录及 `DELIVERY.md` 为准。自动测试不等于人工试玩；相机主观平滑度和不同窗口分辨率的清晰度仍建议在实际 Game 视图检查。未执行 Windows 独立播放器构建。

## 8. 遗留问题

缺少 `Dirt (Hoed).png`，尚无真正干/湿耕地；草莓、蓝莓的物种映射未完成可靠确认，不能直接绑定对应物品数据。海岸采用逐格折线及旋转水线，转角仍可手工精修。Jas 蓝帽造型来自原图的另一服装组，当前仅作区别两位孙女的静态外观。
