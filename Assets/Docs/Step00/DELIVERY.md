# Step 00 交付记录

## 实际交付

- `Assets/Scenes/Peninsula_01.unity`：96×80 固定春季半岛；农舍、12×8 留白农田、资源测试区、林间曲路、池塘、海边住宅、鱼店、四人家庭和码头。已加入 Build Settings，原 SampleScene 保留。
- 20 个可复用 Prefab：玩家、四名 NPC、三座完整建筑、十二种环境对象。18 个 Tile，八个动画 Clip 与一个 Animator Controller；仅三个小型运行时脚本。
- 春季源图及角色中选取 57 个明确尺寸切片，实际源图尺寸、Alpha、SHA-256 在 `SOURCE_INVENTORY.json`，映射在 `slices.json` 与 `ASSET_MANIFEST.md`，视觉联系表为 `SlicePreview.png`。
- 三个 Editor 菜单：生成/覆盖目标场景、Collider 路线与渲染检查、Play Mode 实际输入与行走验收。资源按稳定路径更新，Importer 保留已有切片 ID，不累计场景物体。
- `README.md` 包含前提、交付、后续复用和跨 Step 影响；根 README 记录统一 Step 文档规则。

## 真实验证结果

2026-10-21，在 **Unity 6000.3.6f1** 实际执行：

| 验证 | 结果 / 证据 |
|---|---|
| Unity C# 导入与执行生成工具 | 通过；`Logs/Step00-Build.log` 有 `STEP00_BUILD_COMPLETE` 和退出码 0，无 C# 编译错误 |
| 重跑资源与场景生成 | 已重跑；修复松树根部/树桩切片，降低海水重复纹理；最终仍为 20 Prefab、18 Tile，没有累计重复对象 |
| 出生点、四名 NPC 接近点、商店门前、码头路线 | Editor 实际 Collider 检查通过；`VALIDATION.md` |
| 海水与房屋碰撞、树冠留空、PPU 与排序关系 | Editor 检查通过；注意树冠检查为 Collider 留空及排序公式检查，尚非全地图逐棵人工遮挡验收 |
| 实际渲染 | Unity 相机输出 `Overview.png`、`Farm.png`、`Beach.png`，已检查建筑完整性、角色比例、主要切片；桌面 Editor 已正常打开 Peninsula_01 |
| Play Mode 四方向输入、Walk 朝向、Idle 停止并保留方向 | 通过；合成键盘事件进入真实 Input System，执行 PlayerMovement2D 的 Update / FixedUpdate；`PLAYMODE_VALIDATION.md` |
| Play Mode 农场 → 四名 NPC → 鱼店 → 码头 | **实际走完**，六个目标均通过；不是仅静态检查可达性 |
| Play Mode 深水阻挡、相机跟随至海滩 | 通过；`PLAYMODE_VALIDATION.md` |
| Windows 独立播放器构建、不同分辨率人工试玩 | 未执行 |

Play Mode 通过证据来自桌面 Editor 菜单的完整执行；首次批处理 Play 尝试未产出验收文件，`Logs/Step00-Play.log` 不作为通过依据。自动路线检查只存在于 Editor 验收代码，NPC 在游戏中没有寻路行为。

Unity Console 存在 Editor 自身的 UnityConnect Token Exchange / TLS 证书网络错误；这些错误与游戏脚本编译和上述离线场景验收分开记录，没有处理或绕过它们。没有修改 License、Unity Hub、Licensing Client、系统 .NET 或证书配置，没有运行外部 dotnet 编译。

## 最短手动检查

1. 打开 `Assets/Scenes/Peninsula_01.unity`，按 Play，用 WASD / 方向键沿小路向南再向东到海边，查看四名 NPC、鱼店和码头。
2. 走到树的南北两侧，观察树冠遮挡；靠近树干、农舍墙基、水边检查碰撞。不同 Game 窗口尺寸下检查 Pixel Perfect 的整数缩放/黑边和相机跟随感受。
3. 需要重建时运行 `Tools > Farm Lab > Build Step 00 (replace generated scene)`；会覆盖本步目标场景及生成资源，手工修改请先另存场景副本。

## 存在问题与边界

- 原目录没有 `Dirt (Hoed).png`，当前农田是普通泥土色留白，不代表干/湿耕地状态。
- 草莓、蓝莓的物种映射尚未可靠确认，只有候选引用；不要把候选直接用作物品 ID。防风草、南瓜的外观引用已整理。
- 海岸和草地边缘采用基础格折线，水线转角还有手工精修空间；本步没有开发自动地形笔刷。
- 路牌笑点仅写在对象名：不许向海里种萝卜、钓鱼税务站。牌面使用原图图形，不包含尚未准备字体的中文文字。
- 没有 HUD、背包、种植、掉落、交互、时间或 NPC 日程；房门暂不可进入。

## Step 01 接入

从 `Player_Blonde` / `Assets/Prefabs/Characters/Step00/Player.prefab` 添加背包组件；从 `Assets/素材/Forage.png` 和 `Item_Example` 开始核对并命名物品图标。复用现有场景、16px 网格和脚底排序；后续工具直接给环境 Prefab 加采集组件，农业使用 x=38…49、y=62…69 的留白农田，NPC 对话直接挂四个独立命名对象。
