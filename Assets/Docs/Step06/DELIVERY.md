# Step06 交付记录

2026-10-23，Unity 6000.3.6f1 / URP 2D，现有 StardewVal_Like 工程的增量农业实现。

## 已交付

- Game 场景原农田 x38…49、y62…69，96 格初始未翻耕。Farmland 下新增 SoilTilemap、CropVisuals；只有一个运行农业组件，不给每格添加 Update。
- 两个核心脚本：CropDefinition 与 FarmField（含 FarmCell 值结构）。翻地、水分、原子播种、按昨日浇水跨日成长、普通/重复收获、跨季清除、禁用/启用订阅恢复。
- 四份作物 SO：防风草、草莓候选、蓝莓、南瓜。复用原防风草两个物品，新增三种作物的种子/产物六个物品。ItemDefinition 共 17 个唯一 id。
- 37 张原图裁切派生 PNG、两个 Soil Tile、作物/土壤映射、完整帧与 3×3 连铺预览。原 PNG/.meta 不改写。
- PlayerToolController 最小增量：非工具/空手发 GridPrimaryAction，和工具命中共用 ForwardCell。UI 屏蔽、动作锁、工具动画与旧目标检测保留。
- InventoryDebugInput 新增 Editor-only F9，各种子追加 16 粒。旧 F6/F7/F8 语义、默认空背包保留。原提示仅追加 F9 文本，不改 UI 布局。
- 增量 Setup、原生验证、真实 Input System / 物理 / uGUI 的两次 Play 验收和三张游戏截图。根 README 新增导航，Step00—05 文档不覆盖。

## 实际验证

**14 项 Editor 检查、67 项 Play 检查通过，最终 failures=0。** 报告分别为 VALIDATION.md 与 PLAYMODE_VALIDATION.md。

真实输入覆盖四方向 Hoe/Can、命中帧前后与重复点击、移动锁、UI 点击屏蔽、选中种子播种、空手收获、E 睡觉生长与过渡防重入、G/Shift+G、背包转移、砍树采矿及四名 NPC 对话。批量成长通过现有 GameTime.AdvanceToNextDay 触发真实 DayChanged，不改农业数组。另覆盖播种失败不扣种、成熟天数、两种重复收获、季节清除、自动 02:00、Spawner 配置失败保留作物及再次 Play 复原。

蓝莓两次各产出 3 个，地面+背包守恒。24 格完全占满与“选空快捷栏”不能同时成立，因此满包收获用 TryHarvest API 覆盖；随后站入拾取圈、满包保留、腾出一格后静止拾取都走真实物理，未直接调用触发器。该区别在 Play 报告与 README 中明确说明。

实际查看三张 Game 截图：Soil_DryWet_Play.png（混合干湿土）、Crop_Growth_Play.png（真实跨日得到的种子/幼苗/成熟防风草）、Harvest_Play.png（满包的蓝莓掉落）。作物与玩家前后关系还检查了实际 Renderer 排序。截图来自同一 Game 场景，不是效果图。

## 增量保护与导出

主工程原编辑器占用期间使用项目内 `.s6` 隔离副本，使用同一 Unity 版本和已有包缓存；没有执行任何旧 Builder。新脚本和图片 GUID 在首次 Setup 前对齐，原生创建资源/场景，再按已测试源码与原场景磁盘哈希核对回写。

导出预审：原场景 589 个序列化块全保留，变为 598；仅三个旧块改变：InventoryDebugInput 增加 seeds 引用、原 Editor 提示追加 F9、Grid 子列表增加 Farmland。全部旧位置/旋转/缩放、父级与 Prefab 属性覆盖保持完整。131 张既有 PNG、350 份既有 .meta 的 SHA-256 均不变。

既有文件最终只修改 Game 场景、PlayerToolController.cs、InventoryDebugInput.cs，另在根 README 追加导航。历史场景、Prefab、时间/采集/背包/掉落脚本和原物品资产全部保留。完整等价文件清单与导出哈希记录在 Logs/Step06-Export.json，基线在 Logs/Step06-Baseline.json。

## 已知问题与未执行事项

缺少专用种子袋/收获物图集；草莓行仍为候选，原防风草图标继续占位，另外三种产物明确以完整成熟植株占位（显示名 *）。不把植株图当作已经确认的独立果实。精确来源见 CROP_ASSET_MAP.md。干/湿语义是本游戏对同形浅棕/深棕纹理的用途定义，边缘为简单方形。

最终批处理日志 Logs/Step06-Play.log 中有 UnityEditor.Search.SearchDatabase / IndexationOnStartup 的两次索引越界记录，属于已有 Editor Search 初始化问题；没有 C# 编译错误，验收完成。另有一次故意断开 Spawner.itemParent 的显式错误日志，用于验证成熟作物不会丢失，测试后恢复引用。不能声称整个 Editor Console 零异常。

未执行 Windows 独立播放器构建、用户连续人工试玩、多窗口比例人工视觉验收；自动化与截图查看不能冒称用户已验收。Step03 已知原画方向问题保持原状。没有修改许可、Hub、Licensing Client、系统 .NET、证书或系统配置。

打开原 Game 场景即可体验；若 Unity 一直持有回写前的内存场景，请重新打开 Peninsula_Game.unity。调试操作见 README 第七节。
