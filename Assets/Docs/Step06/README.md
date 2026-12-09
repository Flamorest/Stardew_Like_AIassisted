# Step06：农田、土壤水分与作物

## 1. 本步目标与边界

在既有 Game 场景的 12×8 留白农田（x38…49、y62…69）实现翻地、播种、浇水、跨日生长、普通/重复收获。初始农田未翻耕、背包为空，重进 Play 恢复初始。

| 作物 | 季节 | 成熟需浇水天数 | 每次产出 | 再生需浇水天数 |
|---|---|---:|---:|---:|
| Parsnip 防风草 | Spring | 4 | 1 | 0 |
| Strawberry 草莓候选 | Spring | 8 | 1 | 4 |
| Blueberry 蓝莓 | Summer | 13 | 3 | 4 |
| Pumpkin 南瓜 | Fall | 13 | 1 | 0 |

没有种满预设田地，不做肥料、体力、灌溉、温室、巨型作物、商店、动物、资源重生或存档。

## 2. 与前一步的联系

复用 Step00 的同一 Grid、世界与脚底排序，Step01 的 ItemDefinition / PlayerInventory / 快捷栏 / UI，Step02 的 WorldItemSpawner 与真实自动拾取。复用 parsnip_seed、parsnip 原资产与 GUID，新增另外三种作物的六个物品定义。

Step03 唯一左键分发保留 UI 射线屏蔽、背包屏蔽与工具锁。Hoe/Can 仍在动画 0.16 秒命中时发 GridToolHit；非工具物品/空手改发 GridPrimaryAction。两条分支互斥，并调用同一 ForwardCell 坐标计算。没有第二份农业鼠标 Update。

只订阅 Step05 的 GameTime.DayChanged；不新增时钟、不再次推进日期、不订阅 SeasonChanged 重复清除。Step04 GatherableResource 无需修改：Axe/Pickaxe 仍走原 IToolTarget 路径。

## 3. 本步模块与技术逻辑

```text
原左键 + 朝向 → ForwardCell
  ├─ 工具动画命中 → GridToolHit → Till / Water
  └─ 非工具事件 → 匹配种子 / 空手 → TryPlant / TryHarvest
                         ↓
              FarmCell[]（唯一运行状态）
                         ↓
              SoilTilemap + 按脚底排序的作物 Sprite
                         ↑
DayChanged：昨日湿润则成长/再生 → 清除不适应新季节的作物 → 全部干燥
                         ↓ 成熟空手点击
先检查 CanSpawn → 先清除作物/进入再生 → 原 Spawn → 原 WorldItem → 原背包
```

两个新增运行时脚本。FarmCell 为值结构，TryGetCell 返回副本；运行数组不序列化。空地没有作物对象，种下后才创建轻量 SpriteRenderer，无逐格脚本或 Update。采用 CropVisuals 作为 CropTilemap 的轻量等价表现：静态作物按现有 FootSorting.Order(rootY) 排序，能够与移动人物按脚底正确互相遮挡。

生长图像按浇水天数线性映射，未要求每种作物精确逐阶段周期。重复作物收获后显示独立无果 Sprite，未浇水不再生。收获状态先结算再调用掉落，连续点击不会重复产出。

## 4. 关键脚本、资产与 Inspector 参数

| 文件 / 对象 | 用途 |
|---|---|
| Assets/Scripts/Farming/CropDefinition.cs | seedItem、harvestItem、stages、regrowSprite、matureDays、regrowDays、harvestCount、allowedSeasons |
| Assets/Scripts/Farming/FarmField.cs | 原点/宽高、运行数组、工具/非工具/跨日订阅，Till、Water、TryPlant、TryHarvest、TryGetCell |
| PeninsulaGrid_16px/Farmland | 唯一 FarmField；SoilTilemap 排序 -150，CropVisuals 只含运行期作物 |
| Assets/Data/Crops/*.asset | 四份可编辑作物定义，状态不写入 SO |
| Assets/Art/Farming/ | 37 张非破坏性派生 Sprite，两个 Soil Tile |
| Assets/Editor/Step06/ | 增量 Setup、原生接线检查、两次 Play 验收 |
| Tools/Step06/prepare_art.py | 实际 PNG 裁切、映射与素材预览；从工程根运行，需 Pillow |

新增作物：创建普通种子/产物 ItemDefinition（唯一稳定 id），创建 CropDefinition 并填完整阶段与参数，加入 FarmField.crops 即可，不改输入、背包、掉落或农业算法。F9 的 seeds 数组只用于 Editor 联调，可另行加入新品种。

Setup 只添加缺失引用/对象/资产；已有 originCell、width/height、SO 参数、Tile、物品 GUID 与 UI 布局均保留。派生 PNG 首次由本步 Setup 配置后标记导入器，重跑不覆盖其手动设置。日后调整尺寸/原点应在 Edit Mode 完成并验证可走范围，再重进 Play。

## 5. 向下一步交付的接口

Step07 箱子可沿用普通物品/背包 API 存放收获品。Step09 商店买 seedItem、卖 harvestItem，不读图像推断物种。Step14 雨天可遍历有效格调用 Water(cell)，跨季仍由 DayChanged 统一响应。Step15 将来保存 cell 坐标、tilled/watered、稳定物品/作物标识及 growthDays/regrowProgress/regrowing；本步不加入保存框架。

## 6. 跨 Step 依赖与修改影响

Grid cell 是世界格坐标，不是农田局部索引；Contains/Index 统一转换。更改 Grid 比例、原点或作物 Pivot 会影响根部与工具命中，需一起复查。

DayChanged 到达时日期/季节已经是新一天，但水分仍属于上一天：必须先成长，再按新季节清除，最后干燥。改变事件顺序、季长、成熟或再生天数，会影响农业与未来天气/存档。成熟计时上限停止递增，生长天数与再生进度分开。

物品按同一 ItemDefinition 引用堆叠。替换图标保持 id/GUID；修改 icon 同时改变背包与世界掉落。CanSpawn 失败明确报错并保留成熟作物。掉落不传 droppedBy，沿用资源采集立即可拾取规则；不复制满包处理逻辑。

## 7. 人工测试与实际验证状态

最短体验：打开 Peninsula_Game → Play → F7、F8、F9。1/2/3/4 是斧头/镐子/锄头/水壶，5/6/7/8 是防风草/草莓候选/蓝莓/南瓜种子。走到农舍右侧浅色田地，面向一格，3+左键翻地，5+左键播防风草，4+左键浇水。回到农舍左侧门前面向门按 E，次日作物成长一次、土壤变干；累计四个浇水日后成熟。

收获需选空快捷栏格：I 打开背包，把某个快捷栏物品移动到第 9 格以后，关闭背包、用数字键选择空格，再面向成熟作物左键。走近掉落自动入包。每秒十分钟的原时钟持续运行，02:00 同样跨日，注意长时间操作也会过夜。夏季才能种蓝莓、秋季才能种南瓜。

F9 每次追加四种种子各 16 粒，仅 UNITY_EDITOR 生效；F6/F7/F8 原语义保留。发行版本无调试注入且隐藏 Editor 提示。没有默认送种子。

真实执行项目见 [VALIDATION.md](VALIDATION.md)、[PLAYMODE_VALIDATION.md](PLAYMODE_VALIDATION.md) 与 [DELIVERY.md](DELIVERY.md)。完整验收入口为 Tools > Farm Lab > Run Step 06 complete acceptance，运行时不要手动操作键鼠。报告区分真实输入、API 边界测试与批量正常跨日事件，不把 API 调用冒充人工输入。

Unity 6000.3.6f1 实际通过 **14 项 Editor 检查与 67 项 Play 检查**，包含第二次 Play 状态复原。已查看 [干湿土截图](Soil_DryWet_Play.png)、[真实生长阶段截图](Crop_Growth_Play.png)、[满包收获截图](Harvest_Play.png)。主工程原窗口占用期间在同工程隔离副本验收，核对场景增量后回写；Unity Search 索引初始化异常与一次故意断开 Spawner 的边界错误见交付记录。

24 格完全占满时不存在可选的空快捷栏格，因此满包收获边界由 TryHarvest API 验证；正常空手点击单独验收。释放一格后可正常空手采摘，再由原拾取规则处理剩余空间。

## 8. 遗留与后续建议

草莓行仍为视觉候选；专用种子袋/收获物图集缺失。防风草沿用已有两个占位 icon；其余种子使用原图种子簇，三种产物显示名带 *、明确使用完整成熟植株占位。准确切片与可信度见 [CROP_ASSET_MAP.md](CROP_ASSET_MAP.md)、[CropSlicePreview.png](CropSlicePreview.png)。

干湿土是同形暖棕/深棕中心纹理的本游戏用途定义，原文件无语义标签。采用方形边界，未做自动边缘拼接；来源和 3×3 预览见 [SOIL_ASSET_MAP.md](SOIL_ASSET_MAP.md)、[SoilSlicePreview.png](SoilSlicePreview.png)。

保留 Step03 已知原画朝向差异；未修改角色动画、地图或旧资源。没有连续人工试玩、多分辨率人工观感或 Windows 独立构建验收；只有实际完成后才能补记。
