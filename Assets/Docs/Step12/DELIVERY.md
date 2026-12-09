# Step12 交付与实际验收

已交付三个Unity Scene、4个运行组件、23张精确派生PNG、4个Tile、3个Editor搭建/验证/Play工具和本文档/截图。运行组件是Interiors目录的InteriorTransition / Door / Room / Action（Kind枚举同文件）；没有新Manager或持久化框架。Scene：Assets/Scenes/Interiors/{Farmhouse_Interior,BeachShop_Interior,BeachFamily_Interior}.unity。

原Game场景仅新增3门、一个转场根、原Canvas内一张黑幕；旧1036个序列化块全部保留。旧块只改5处：两处旧门CircleCollider禁用；原业务Canvas孩子列表追加黑幕；TimeHUD睡觉提示改为门进屋/床睡觉；SceneRoots列表追加新根。原房屋/四NPC/玩家/箱/资源/田地Transform、Prefab引用和原业务接线保留，无重新生成半岛。新增原对象引用所需stripped Transform块由Unity原生保存，不手写YAML。

原运行脚本仅3个小改：PlayerMovement2D增加SetFacing；PixelCameraFollow处理小房间轴居中；ShopUI增加当前InteractionAnchor和Open的可选参数，Close清理锚点。交易算法、钱包、库存、时钟、农业、NPC关系/移动、工具/掉落代码均未改。ProjectSettings只改EditorBuildSettings，把3间屋追加到原3个启用场景之后；未发现额外BuildProfile场景覆盖资产。原始PNG及meta、旧Prefab/Scene/Item/Crop/Profile/角色动画、用户INTERIOR_ASSET_MAP均按开工SHA256保护。

原生流程：项目内短路径隔离副本.s12，通过Unity6000.3.6f1导入、原生Editor API生成场景/Tile/Importer和接线；未调用Step00全地图Builder或任何旧Setup。准备素材工具Tools/Step12/prepare_art.py是直接Pillow RGBA crop，不生成AI美术。GUID对齐后验收；导出有全量基线、旧Scene块精确差异与元数据检查，证据在Logs/Step12-{Baseline,SceneDiff,Preflight,Export,FinalAudit}。验证副本最终清理，源工程Library/PackageCache保留。

最终52项Editor/API通过：唯一性/显式依赖/Build Scenes、23张PNG导入、三Scene结构、真实Collider足迹BFS到床/柜台/各家庭区域、墙阻挡、卧室/锚点、重复Setup保留房间全部字节与户外门位置。最终67项Play通过：第一轮完整58项（含第二次Play恢复初态）及最终床头柜/夜色/整组掉落定向9项。

真实输入：户外门站位由夹具辅助，原E进入/退出；室内逐段WASD绕家具到功能点与6个家庭分区；床E推进原日期且田地成长；柜台E及买卖点击、3.5距离关闭/Esc；I/Tab背包；G和Shift+G、离开再拾取、掉落跨卸载保留；多屋往返保留对象身份与世界数据；原两箱E、工作台E/制作点击、NPC E/赠礼点击、镐敲石、锄地/播种/浇水回归。睡觉/02:00各触发一次，午间事件每名NPC只加一次规划，原户外日程持续。

API夹具明确：初始背包/两箱测试内容、初始一格作物/浇水、四人首份赠礼、资源已损一击、11:50/01:50/19:50时间。时间由前一tick正常AdvanceTime推进；旧功能回归末段清包/注入四工具和种子是Editor F7/F8/F9键，种子格按真实物品选择。没有直接调用Interact/onClick来声称玩家操作。SceneManager加载数量、原实例ID、原Slots引用、两箱、掉落ID、资源HP、关系与gift cap均参与断言。

失败和修复保留：首轮Editor2项失败：InventoryDebugInput实际在Canvas而非玩家，修正显式引用；一个卧室目标足迹压到双人床边，改为床侧安全格，其他卧室可达性通过。记录Logs/Step12-FirstDataReport.md / FirstData.log。首轮Play55项通过、1项播种/浇水回归失败：捡到的石头占用了此前假定的种子格，夹具改为查实际种子所在快捷格后发数字键；完整重跑58项通过，并执行第二Play。原首轮报告/日志在Logs/Step12-FirstPlayReport.md / FirstPlay.log。核心场景切换、交易、睡觉、状态保留均未因夹具问题跳过。

农舍最终补独立床头柜、将书柜移到右前侧后，重新跑52项Editor与床前真实走路/E睡觉/往返/夜色/掉落9项，并更新农舍3张截图；其他屋与业务代码未因此改动。初版夜色6项的历史报告/日志保留在Logs/Step12-InitialNightReport.md / InitialNight.log，最终报告只保留58项核心检查和9项最终定向检查，不重复计数。

视觉复查：先查看4张原图及家具/墙地面放大图，再查看实际23切片、墙角/门洞拼接预览与7张真实491×262 Game View。首轮门被快捷栏遮住，调整新Scene下侧相机留白并完整复跑；室内背景深色、退出恢复原相机背景，另有夜色实测。家庭宽28高20单位，比原镜头大，Living和Interior截图分别展示前公共区与后卧室，未替换广角相机或拼概念底图。

界面提示、门/房间/锚点/功能点坐标和操作步骤见README/INTERIOR_LAYOUT；所有选用Sprite来源和Collider见INTERIOR_SPRITE_CUTS/实际预览。房间只首次创建；重复Setup保留手工家具位置，不把旧Builder当补丁。用户INTERIOR_ASSET_MAP原文件不覆盖。

NOT TESTED：Windows独立构建、人工多分辨率和长期手动游玩。没有声称Console零后台异常；原生日志的Search索引、Curl/TLS、授权后台提示统计如下，项目C#编译错误均为0，最终Play失败0。这些后台消息未通过修改License/Hub/.NET/证书/系统设置处理。

```json
{
  "Step12-Import.log": {
    "compileErrors": 0,
    "searchExceptions": 0,
    "tlsMessages": 1,
    "backgroundAuthMessages": 1
  },
  "Step12-Data.log": {
    "compileErrors": 0,
    "searchExceptions": 0,
    "tlsMessages": 0,
    "backgroundAuthMessages": 1
  },
  "Step12-Play.log": {
    "compileErrors": 0,
    "searchExceptions": 2,
    "tlsMessages": 0,
    "backgroundAuthMessages": 1
  },
  "Step12-Night.log": {
    "compileErrors": 0,
    "searchExceptions": 1,
    "tlsMessages": 0,
    "backgroundAuthMessages": 1
  }
}
```

室内NPC仅预留锚点，尚未启用入室日程；家具静态、洗手台简化、鱼店显示柜沿用学习素材，当前夜色与旧系统一致。无任务/天气/存档；所有运行进度仍只在Play会话内保留。
