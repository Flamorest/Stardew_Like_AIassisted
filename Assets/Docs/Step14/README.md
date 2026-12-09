# Step14：四季与天气

## 1. 目标与边界

在原 Peninsula_Game 增量实现四季地表/植被/建筑外观、每日 Sunny/Rain/Snow、雨雪粒子与 HUD、雨水农业、NPC 户外避雨/避雪和三个 Additive 室内同步。原唯一玩家、相机、时钟、钱包和四名 NPC 保持。未实现存档、雷暴、积雪碰撞、结冰、NPC 入室或天气任务。

## 2. 与 Step00–13 的联系

Step00 原 Grid/Tilemap/PPU16/建筑/碰撞与素材切片；Step01–04 原库存、工具、采集掉落及树桩状态；Step05 原 GameTime、02:00 日界、昼夜与日期黑幕；Step06 原12×8农田、作物成长/季节限制；Step07–09 原两箱、制作、商店和钱包；Step10–11 原关系、赠礼、三个时段和 BFS；Step12 原三个室内、CurrentRoom/IsTransitioning；Step13 同一 Journal、四个原任务发布者、J 模态与任务奖励。仅 FarmField / NpcScheduleMover 两个旧运行脚本作小改，未重建旧半岛或调用前置 Setup。

## 3. 模块与事件流

三个新运行脚本：WeatherSystem 管日期幂等决策和真正变化事件；SeasonalVisuals 管显式 Tile/Sprite 四季映射；WeatherVFX 管两套有上限的 ParticleSystem、相机视野跟随、室内可见性和附属天气 Text。

GameTime 完成新日期后依次 SeasonChanged（若跨季）→DayChanged→TimeChanged→HourChanged（若小时变化）。天气监听季/日两事件，但同一日期只决策一次。农业每日循环先结算昨日水分、清除不适季作物并干燥，再 Ensure 天气、记住已结算日期、湿润已耕地；天气事件只有农田已结算当前日期才可施雨。因此不依赖订阅顺序，也不依赖每天一定有 WeatherChanged。

NPC 仍由时间/天气事件选原三时段或 shelter，沿原缓存 BFS 和物理 Cast 行走。新日期天气事件不提前替尚未归位的 NPC 规划，NewDay 复位后只规划一次；相同目标/朝向/时段不重复 BFS。Talking 仍只暂停当前对话者。

## 4. 文件与 Inspector 配置

运行代码：Assets/Scripts/Weather/{WeatherSystem,SeasonalVisuals,WeatherVFX}.cs。原场景新增 Step14_Weather 根及其 Precipitation/Rain/Snow 子物体；在原 TimeHUD 内追加 SUNNY/RAIN/SNOW 小字，未新增 Canvas。weather.clock、field.weather、四个 mover.weather 和 VFX 的原相机/转场引用均显式接线。

WeatherSystem：seed=1414，Spring Rain .30、Summer .20、Fall .35、Winter Snow .40，晴天为余数；运行观察 currentWeather/已决策日期。当天已决策后改 seed/概率不会重抽，当日测试可用 Preview 菜单，下一日正常使用新参数。

SeasonalVisuals：11组原Tile→四季Tile，两张原地表Tilemap、49个原场景Renderer；36棵树有独立四季树桩引用。76张精确派生PNG与44个新Tile放 Assets/Art/Seasons/Step14，原图/meta/Prefab不覆写。[精确映射与四列预览](SEASONAL_ASSET_MAP.md)。夏松原对应栏空，保留春松；海水/岸线/沙地/码头/杂草等明确保留原样。

VFX：rainRate100 / speed14 / width.0625 / length.5 / max256；snowRate20 / speed2 / size.1 / max192。Play初始化/天气切换时读取参数，粒子跟随原相机，只读其视野，不修改镜头/边界；室内或切换中 StopAndClear，出屋恢复当天状态。世界粒子排序4000，原夜色Overlay Canvas5与业务Canvas10在其上。保留原昼夜色调，未额外叠天气滤镜。

四名 NPC shelter 使用已验证的原晚间安全格：Grandpa(56,25)、Grandma(60,25)、A(54,25)、B(62,25)，面朝上；各自独立，未堵三个门，不进入室内。可在原 mover Inspector 调整。重复 Setup 只补缺失引用/资源，保留 seed/概率、目标、粒子参数和 UI 手调。

## 5. 向 Step15 / Step16 提供的接口

Step15 应恢复原 GameTime 年/季/日/扩展分钟、WeatherSystem seed/概率与 numeric date hash v1（或持久化当天天气及已决策日期）、室内 Scene/玩家与外部返回站位、农田96格水分/作物、采集状态、NPC 位置/关系/赠礼日期、钱包/箱/库存及四任务状态。恢复日期后先还原农田状态，再刷新当天天气/季节/室内可见性；不能把加载当新一天再次生长。本步没有实现保存/加载。Step16 可统一 UI、环境美术与体验。

## 6. 跨 Step 修改影响

FarmField 新增可空天气引用（旧场景仍可运行）、当日已结算日期和施雨入口；保留原成长/收获/作物限制。晴天不会提前清除手浇的水，雪不会自动浇水。预览雨天只湿润，不立即增长；雨转晴不会抹去当天已有湿度。

SeasonalVisuals 不实例化资源；砍树前更新 future stumpSprite，倒树后按 Stage 切桩，Removed/已销毁对象跳过；初始桩不追加第二次桩阶段。只换贴图，原Collider/Transform/HP/掉落/门/FootSorting不改。原土壤和Crop上层不映射。

NPC 身份/Profile/赠礼与任务引用不变。天气对话中换目标只更新缓存路线，关窗继续走。VFX 每帧只读已接线室内状态与相机位置，没有地图/NPC/Renderer 扫描或逐滴GameObject。三个室内Scene字节保护，HUD不拦截Raycast，原日期黑幕覆盖天气和所有业务UI。

## 7. 验证与最短手测

原生 Editor/API 结果见 [VALIDATION](VALIDATION.md)，实际 Input System/uGUI/物理结果与截图见 [PLAYMODE_VALIDATION](PLAYMODE_VALIDATION.md)，交付审计见 [DELIVERY](DELIVERY.md)。日志位于 Logs/Step14-*；验证在项目内隔离副本完成，最终只导出通过审计的新增资产和原场景增量。

1. 打开原 Assets/Scenes/Peninsula_Game.unity → Play，观察时间旁天气；正常锄地、种子、浇水。
2. Tools > Farm Lab > Step 14 Preview > Rain / Snow / Sunny 观察户外粒子、耕地和 NPC。此菜单仅 Editor，当天天气可强制预览；正常游戏没有新快捷键。
3. Spring/Summer/Fall/Winter visuals only 比较同视角外观；这些菜单只换外观，不改日期/背包/任务/作物/NPC。测试后点 Restore current season；正常跨季由原GameTime事件驱动。
4. 农舍门 E，屋内无粒子；走床边 E 次日，出屋恢复当天天气。鱼店柜台买卖、家庭门往返；检查 J、赠礼、箱子、制作、G/ShiftG。
5. 停止再Play恢复原初始规则。Setup Step14可补接线；Validate Step14为Editor检查；Run Step14 complete acceptance 会使用声明的测试fixture，不是自然游玩记录。

## 8. 局限与后续

夏松保留春图，沙滩/海岸保留原季节；无动态遮雨屋檐检测，NPC避雨点仅户外安全活动点；无群体避让/室内日程。ParticleSystem是视野内简单像素线/白点，未做风/积雪/天气滤镜。停止Play不保存数据。Windows独立构建、人工多分辨率与长期连续手动游玩：NOT TESTED。Unity后台Search/TLS/授权消息与项目编译结果分开记录，未修改外部环境。
