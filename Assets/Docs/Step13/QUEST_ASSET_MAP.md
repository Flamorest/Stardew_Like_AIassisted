# Step13 资产与来源

没有新增美术PNG、图标、头像、动画、Tile或材质；森林区域只有可编辑Trigger，没有碰撞阻挡或伪地图底图。原始PNG/meta和已有NPC图像保持原样。

任务日志、对话任务条用原业务Canvas内uGUI Image/Text/Button，沿用Step10深绿(.085,.14,.14,.98)、金(.91,.75,.43)和Unity内置LegacyRuntime.ttf；不新建Canvas/EventSystem。四任务SO只引用原wood、stone、parsnip、rope ItemDefinition，不复制物品资产。

七张Quest_*_Play.png均由本次真实Game View捕获，是验证证据，不作为正式玩法背景或UI纹理。Step13_FarmForest是(32,54)的2×2区域，原生脚底路径/实体余量扫描保留在Logs/Step13-ForestScan.txt；最初(30,54)候选接近Oak，未用作最终触发器。
