# Step16 交付

完成UI/反馈/基础音效/轻量室内精修、连续经营与Windows64 Release验证。无新大玩法、无SaveData格式升级；人工试玩/人工听感/其他机器兼容未执行。

## 实际文件与场景

- 新增1个运行时脚本：`Assets/Scripts/Polish/GameAudio.cs`。
- 修改14个原运行时脚本：CraftingStation/CraftingUI、ShopStation/ShopUI、FarmField、GatherableResource、InteractionUI/NpcInteractable/PlayerInteraction、InventoryUI/PlayerInventory、QuestJournal、PlayerDropInput、WorldItem。主要为成功事件、短结果文字、复用前向E提示及统一模态屏蔽。
- 新增6个Editor文件：Step16Setup/Validation/PlayCheck/Boundary/Capture/BuildCheck。只运行本步Setup，不调用旧Builder/Setup。
- Tools/Step16另有7个Python辅助脚本、一个Release探针C#文本和art_cuts.json，不属于运行时代码。
- 主Game场景增量接线；三个原室内各新增一个无碰撞地毯，所有旧家具/碰撞/相机/门/床/柜台保留；没有修改Prefab、原SO/PNG/meta、海岸/农田网格和季节源映射。
- 8个原创WAV由Tools/Step16/make_audio.py确定性生成；2张RGBA地毯直接裁自原Furniture.png，精确坐标见ART_POLISH_NOTES/art_cuts.json。
- 8份本步文档、98张实际截图（44 Before+48 After+4连续+2Release）；完整基线/导出清单/逐块保护检查在Logs/Step16-{Baseline,Preflight,Export,FinalAudit}.json。原始UI/代码备份在Logs/Step16-Before。

## 真实验收

|类别|结果|证据|
|---|---|---|
|原生配置|24 PASS，重复Setup保留UI锚点/音量/58ID/3室内字节；原生足印BFS门床柜台/餐厨/两卧室|VALIDATION、Step16-Boundary.log|
|存档/API定向回归|27 PASS，JSON坏数据/ID/全部槽/农田阶段/资源Whole-Stump-Removed往返/关系任务/静默事件/跨日|同上独立API段|
|本步边界|26 PASS，四季/雨声/重复室内恢复、六模态真实G/ShiftG/E/工具屏蔽、日期淡幕/工具/Additive Busy、锁释放|同上新边界段|
|新游戏连续输入|80 PASS，真实WASD/E/动画/物理/uGUI/F5/F9，四床跨日、5株成长收获、出售1株35G、采集/两箱/制作、四NPC喜爱礼物及四任务奖励合计290G，最终525G|PLAYMODE_VALIDATION、Step16-Continuous.log|
|Windows Release|BuildOptions.None，Windows64，主场景+3室内，0构建错误，报告164686711字节|Builds/Step16-Windows/Step16.exe、Step16-WindowsBuild.{txt,log}|
|Release双进程|17个断言PASS（写5/读12），实际非Development、首进程E/F5、退出后新进程F9、继续移动/进店购买/锄地播种/对话/J/F5|Step16-WindowsWrite/Read.{txt,log}和文档中Release截图|
|音频输出|实际窗口AudioListener峰值RMS .10541/.10504、DSP前进.384s、SuccessClip解码RMS .15182；室内外和静默F9启停通过|上述Release报告与AUDIO_ASSET_MAP|

贯通夹具明确：默认300G/空包开始，初始4工具（原型无工具获取流程）；secondsPerTick=10只放慢时钟，不API推进日期；七处草真实收集后仅补2纤维，另补1蓝莓用于春季不可自然获取的喜爱礼物分支。所有长途路线为实际WASD，没有远程传送；4天作物成长完全由床E推进。存档恢复前的钱包-7是API扰动，G当前格可能为空，不把该扰动当真实消费；真实交易在贯通与Release均单独精确核对。

Release测试另有明确摆位/少量工具种子/1234G/Rain夹具，不能当作自然经营。可选探针源码保留Tools/Step16/PlayerReleaseProbe.cs.txt，只在副本临时编译进这个Release并通过`-step16-probe`显式启用；没有DEVELOPMENT_BUILD条件，`Debug.isDebugBuild=false`实际通过。普通启动不创建探针，交付Assets中没有探针脚本。FARM_LAB_SAVE_SMOKE只用于原SaveSystem隔离路径入口，无业务替代算法。

## 性能与响应（实测样本）

|场景/方式|FPS|Main Thread均值|GC Alloc|活动粒子/AudioSource|
|---|---:|---:|---|---|
|Editor Play后台空闲3s，0.1s轮询采样|2837.249|0.3335ms|8978.4B/采样帧，包含Editor|64雪 / 2|
|实际Release室内640×360，3s|239.6827|4.1612ms|计数器不可用，非0|0 / 2|
|实际Release室外Rain640×360，3s|239.6945|4.1618ms|计数器不可用，非0|129 / 2|

ProfilerRecorder Internal/Main Thread、Memory/GC Allocated In Frame；FPS用实际Time.frameCount/墙钟。Editor是后台循环，不能与可见Player直接比较或当正常GameView体验帧率。Release探针请求targetFrameRate60，实际约240，未锁60；保留原QualitySettings，按实际窗口/显示同步结果记录。Main Thread为引擎计数器全段，不能理解成纯业务计算耗时。隐藏窗口先前不渲染的约12000FPS废弃，不用于性能结论。

Editor同步Save10.0651ms；Load观察204.7519ms（含0.1s轮询）。Release农舍进入275.1138ms、F5观察248.7144ms、F9观察242.0239ms（均含探针按键等待/转场淡幕，不是精确纯I/O延迟）。数据在Step16-EditorMetrics.txt、Step16-Latency.txt和Release报告；仅本机短样本，不宣称长期/其他硬件表现。运行源码无每帧全局Find，提示局部缓冲限频；雨256/雪192粒子上限；音频固定2个Source，重复加载无泄漏。没有无依据性能重写。

## 失败历史及处理

连续首轮工作台边缘格中心不可站，第二轮玩家路线误忽略NPC实体；修正测试站位/BFS，并把家庭目标换为原生足印证明可达点；保留First/Second/PreflightInterrupted报告。最后从新游戏完整80项通过。没有为通过测试改变NPC算法/原碰撞。

配置幂等测试最初比较随Canvas变化的localPosition，改为anchoredPosition；模态测试最初将玩家放到NPC/箱体中心，引起物理微移，差异日志证明只有玩家位置变化，改安全南侧站位后77项通过。保留Boundary-First/Second/Third报告和ModalDifference日志。

首次隐藏Windows进程截图全黑、音频初次40ms采样为0，且转场结束同帧的雨声断言早于LateUpdate；隐藏运行的所有原报告保留为Windows*-Hidden。改成实际交互窗口、跨DSP缓冲采样及等待一次音频刷新后，两进程17项通过、画面和输出均真实存在。业务源码未为探针改算法。

Unity构建在副本自动写URP运行缓存/预过滤和Standalone batching三文件，差异保留Step16-BuildChanged-*.diff，已用源基线完整恢复，不导回源ProjectSettings。后台Search索引越界、License/TLS通知与退出ComputeBuffer释放提示单独保留，不等同项目C#编译错误；未修改License/Hub/.NET/证书或外部环境。

最终Setup审查还补强了未保存锚点/音量与已停用音频根的保留：原场景已打开时不重载，菜单先走原生保存提示；识别停用的Step16根，不重复生成。加入该条件后再次完整77项通过。场景逐块审计：Game1196→1214，家庭124→127，鱼店68→71，农舍78→81；全部1466个旧块保留，Game263个旧块改动限UI/提示配置，室内每间仅根Transform新增一个子引用，旧家具/碰撞/渲染器逐字节保留。

## 最短本机复测与限制

1. Editor打开Peninsula_Game并Play，F8准备四工具后F5；默认沿用300G/空包，Release没有Editor调试注入键，先用Editor准备存档再在Release F9继续。自动验收没有替你写正式槽。
2. 启动Builds/Step16-Windows/Step16.exe，F9继续；WASD、E进店/柜台买种子，1–8选锄头/种子/水壶，农田操作，农舍床E睡觉。
3. I/Tab看包、E两箱/工作台、与四NPC对话及礼物/任务，J看四行；F5后改变状态再F9。切换491×262与常见16:9窗口检查文字、雨声与床/门通路。
4. 人工听音、长期连续人工试玩、不同显示器DPI/其他机器兼容：NOT TESTED。仅供本地个人学习，未外部发布。
