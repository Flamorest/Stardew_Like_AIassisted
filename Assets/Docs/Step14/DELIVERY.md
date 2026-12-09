# Step14 实际交付

已在原 Peninsula_Game 接入可玩的四季/每日天气：76张精确RGBA派生Sprite、44个新Tile，11类地表和49个原Renderer显式映射；晴/雨/雪日天气，原HUD小字、两套有粒子上限的原生ParticleSystem；雨水农业、四名原NPC户外安全目标，以及原三个室内隐藏/出屋恢复。不重建半岛、不复制玩家/相机/时钟/Canvas/NPC，不实现存档。

新增运行时只有 WeatherSystem、SeasonalVisuals、WeatherVFX 三文件。原代码仅 FarmField（昨日成长/干燥之后确认今日天气并施雨，当前日事件防串日，新Till遇雨湿润）和 NpcScheduleMover（显式天气/shelter，原时间事件/BFS/物理行走，跨日先归位再一次计划）。原 GameTime、资源/库存/钱包/关系/任务/转场/镜头/夜色逻辑未改。

原场景1117→1185序列化块，1117旧块全部保留，只改7个旧块：FarmField追加weather引用、四Mover追加weather+shelter、原TimeHUD孩子列表追加天气Text、SceneRoots追加天气根。旧Transform/Collider/资源HP/Prefab覆盖/门/原UI参数全部保护；三室内Scene、旧PNG306张、旧meta693个、全部旧数据资产/Prefab/动画、Packages与ProjectSettings按开工SHA保护。精确场景差异见 Logs/Step14-SceneDiff.txt；预检/导出/最终审计见 Logs/Step14-{Preflight,Export,FinalAudit}.json。

原生验证使用 Unity6000.3.6f1，工程内短路径隔离副本.s14，独立Library并复用只读PackageCache链接；仅调用本步Setup/Validation/PlayCheck，不调用前置全量Builder。PNG由 Tools/Step14/prepare_art.py 精确裁切；Importer、Tile、Scene、meta由Unity原生生成，不手写YAML。全部新GUID对齐、最终编译和字节核对后导出，完成后清理副本且保留原PackageCache和所有日志。

最终 **61项Editor/API通过、52项Play/真实输入检查通过，0失败**。其中Editor配置35项、Play会话中的API26项；完整输入回归49项，再追加雪天视野/室内外3项，不把定向结果重复计入原检查。四季各同区域Game View、雨雪/三室内/退出、对话与J共15张真实491×262截图已逐张查看。SEASONAL_PREVIEW为素材对照，不充当Game View。

API覆盖：3360数值日期稳定且当季天气合法、概率0/1/seed；同日50查询不重抽；春28→夏1/秋28→冬1/冬28→次年春1一次决策/季更/每人一次路线；晴→晴无天气事件仍正常季更；两种DayChanged订阅顺序的昨日干/湿、今天雨/晴、连续雨天、雨天新Till、冬雪不湿、原季节作物清除；四季Tile位置/颜色/矩阵不变、桩不复活/资源不重生、重复季节无工作；同日天气目标覆盖及Rain→Snow相同目的地不重复BFS；夜间原日程。原生碰撞检查四个安全点与从home及三个原时段目标的路径、门距、重复Setup保留seed/概率/速率/shelter/HUD和三室内字节。

真实输入覆盖：四NPC晴/雨/雪实际FixedUpdate走到各自目标；坏天气四原NPC E/接任务、原话题/赠礼及Grandpa交付；J阻止工具/G且正确遮盖天气；原斧砍全树/桩和镐敲石掉落拾取、锄地遇雨湿润/播种、水壶、成熟后实际收获拾取；三门真实E进出、室内按原碰撞路径WASD到床/柜台、床E一天/一次天气与农田顺序、原商店买卖/钱包/J互斥、两箱实际Shift点击存取、工作台实际制作、G/ShiftG离开再拾取；夜色及02:00日期黑幕、第三次Play重置。

明确fixture：户外远程站位用原Rigidbody辅助；强制Sunny/Rain/Snow与视觉季节预览；礼物/任务材料/种子/fiber初始注入；时间边界和后续作物成熟通过原公共API加速；收获前移走第8快捷格物品以空手。未将传送/直接API当作自然全程游玩。四季对照只换外观，日历仍Spring1；实际跨季另由API正常AdvanceToNextDay验证。屋内睡觉通过真实床E，店/箱/工作台/礼物/任务均经原Input System/uGUI，未直接调用点击处理函数。

失败历史保留：首轮验收脚本用了不支持LINQ Cast的BoundsInt.PositionEnumerator，编译CS1929；改为正常foreach，日志 Logs/Step14-FirstCompile.log。此错误只在新Editor验收脚本，首次运行时/Setup原生编译已通过。修复后完整61+49和雪定向3项全部通过，最终项目C#错误0；没有掩盖失败或跳过核心测试。

夏季松树槽为空，明确复用春松/桩；冬树的原图x438及冬桩x470已检查完整轮廓。海水/岸线/沙地/Board和无可信对应的小道具保留原样；见 SEASONAL_ASSET_MAP.md 精确来源、Pivot与裁切预览。室内/地图碰撞没有季节变化。没有额外天气滤镜，保留原夜色。NPC避雨点是户外近住宅活动点，不是进屋或动态屋檐遮雨。

Windows独立构建、人工多分辨率、长期连续手动：**NOT TESTED**。Unity后台Search索引、Curl/TLS、授权提示独立统计在 Logs/Step14-LogStats.json；这些消息不等同项目编译/业务失败，未修改License/Hub/.NET/系统证书或外部环境。Step15应集中恢复日期、天气算法/seed/概率或当日结果、室内返回点、农田/资源/背包/关系/任务等状态；本步不保存数据。
