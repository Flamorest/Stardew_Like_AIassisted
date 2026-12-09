# Step13 实际交付

Unity6000.3.6f1 / Windows。已在原Peninsula_Game增量交付四个可领取/提交任务、一个常驻Journal、J日志、NPC任务条和森林Trigger；没有创建新的玩家、NPC、钱包、时钟、Canvas或EventSystem。原主世界和三间室内、背包/资源/农业/箱/制作/交易/关系/日程保持。

新增：Assets/Scripts/Quests的QuestDefinition、QuestJournal、QuestUI、QuestAreaTrigger（材料结构和两个枚举同文件）；Assets/Data/Quests的RepairPier / FamilyDinner / ForestTrip / LittleCrafter；Assets/Editor/Step13的Setup / Validation / PlayCheck；5份本步文档和7张真实Game View PNG。没有新增玩法美术PNG或复制已有ItemDefinition/头像/动画。

原代码只有5个必要增量：NpcInteractable.ChangeFriendship(delta,beforeNotify)供奖励且保留每日送礼；NpcDialogueUI新增任务条/事件订阅；InventoryUI拥有J和原统一关闭/互斥；PlayerToolController改用共享世界输入屏蔽；PlayerDropInput增加日志屏蔽。QuestUI打开时复用原OnToolAnimationEnd取消待命中动作，不另写动画/命中逻辑。钱包、库存、时钟、NPC路径/移动和Step12转场代码未改。

Game场景1057→1117序列化块，原1057块全部保留，只改7旧块：玩家Prefab实例追加Journal组件；原Canvas组件/孩子列表各追加一项；原InventoryUI追加QuestUI引用；NpcDialogueUI追加5个任务引用；原NPC面板孩子列表追加任务条；SceneRoots追加森林区域。没有移动或覆盖任何原NPC/玩家/房屋/Collider/相机/旧UI的参数，原三室内场景与工程设置原样保护。完整哈希/旧块差异/导出证据见Logs/Step13-{Baseline,SceneDiff,Preflight,Export,FinalAudit}。

实现为3个核心文件+极短区域Trigger，没有Singleton、事件总线、SaveService、条件树或逐帧库存轮询。准备真实数据后用Clone/TryRemoveItem/CopyFrom提交；奖励前先检查钱包int上限，原NPC好感入口Clamp，全部状态完成后才通知。探索只记录Active任务首次到达，返回原NPC才结算，不自动领。

最终验证：**41项Editor/API通过（13项配置、28项运行API），59项真实输入/Play检查通过**。原生编译0个项目C#错误，主验收和并行API定向日志均STEP13_PLAY_CHECK_COMPLETE failures=0。API定向把四项同时设Active后完成，未重复计入旧API报告；原核心报告备份Logs/Step13-CoreDataReport.md。

API实际覆盖：唯一性/稳定ID/映射/静态配置、旧Canvas数量保持2（业务Canvas+原Step05夜色Canvas）、重复Setup保留手调奖励/区域位置大小/UI；四项同时Active，错误原NPC、未接取到访忽略、接受与提交不可重复；仅箱内材料、缺料、出售/原DropSelected后资格失效；跨槽足量删除、钱包接近int上限失败无变化；每个任务精确金币/好感和Bag/Coins/Friendship/Changed事件次数，所有观察者读到最终数据，重入拒绝；探索重复到访无自动奖、好感溢出Clamp/赠礼独立、跨日保留。

真实输入实际覆盖：移动中Grandpa原E/话题/Back/送礼/接受；真实斧头砍两树及树桩、镐子敲三石并自动拾取，石不足时TURN IN禁用、凑齐后准确扣10木5石和100G；Grandma真实点击交3防风草，+80G/+10并能再独立送礼；原工作台实际点击用8fiber制作2rope，回B交付+60G/+10；WASD从区域外走入(32,54)，J显示Ready，回A领50G；四任务合计290G且完成按钮禁用。

J真实阻止斧头、G/ShiftG、播种、成熟收获，Esc/I/Tab与J都可关闭；工具/种植/收获关闭后恢复。另在工具命中前快速打开J，确认取消待命中、清移动锁且树HP不变。进三室内前打开J，由原门E关闭它且保留同一Journal及状态；原床E/02:00保持Completed，也另测Active且visited的未完成探索跨睡觉/卸载/02:00仍保留。店内实际BUY并明确选木头SELL；两箱实际E/Shift点击存取；重新Play恢复未接取/visited=false、300G、空背包/箱/田地、初始关系/资源和主世界出生点。

Fixture边界：户外远程站位通过Rigidbody辅助，不宣称从出生点全程走到海滩或每个采集点；采集动作/拾取、任务按钮、工作台点击、区域外到区内直线WASD、室内路径、床/店/箱均走真实Input System/uGUI/物理。防风草3+礼物1、礼物石1、fiber8和成熟田/种子/时间边界属于声明的API/Editor夹具。原生API边界在单独Play会话执行；不把直接TryAccept/TryTurnIn/VisitArea当成玩家按键。

实际修正历史：初个(30,54)候选的2.8×2.8余量碰到Oak，改为原生验证完整清空且有路径的(32,54)，未移动原树。首轮Editor检查误从玩家找Canvas上的QuestUI，修正测试引用，记录Logs/Step13-InitialData.log。首轮真实输入52PASS/1FAIL是卖出默认选中的收获防风草却断言木头2G，修正夹具为先点击木头行；并补充J取消待命中和未完成跨日后完整重跑59PASS，原失败报告/日志保留Logs/Step13-FirstPlayReport.md / FirstPlay.log。项目原商店算法未改。

已查看七张真实491×262 Game View；日志居中、任务条在原对话左上方，原头像/两话题/礼物/关闭不挪位，HUD/快捷栏可见。没有AI概念图或新地图美术。森林不加区域装饰或导航标记，目标由对话/日志给坐标与描述。

NOT TESTED：Windows独立构建、人工多分辨率观感、长期手动连续游玩。Unity后台Search索引异常、Curl或授权提示与项目业务检查分开统计；未修改License/Hub/.NET/证书/系统配置，也未声称Console零后台异常：

```json
{
  "Step13-Import.log": {
    "compileErrors": 0,
    "searchExceptions": 0,
    "curlMessages": 1,
    "backgroundAuthMessages": 1
  },
  "Step13-Play.log": {
    "compileErrors": 0,
    "searchExceptions": 3,
    "curlMessages": 0,
    "backgroundAuthMessages": 1
  },
  "Step13-Api.log": {
    "compileErrors": 0,
    "searchExceptions": 1,
    "curlMessages": 0,
    "backgroundAuthMessages": 1
  }
}
```

根README仅追加Step13导航，旧Step文档不改；验证在项目内隔离.s13完成，对齐新GUID、检查所有旧资产后导出，再清理副本并保留原Library/PackageCache。日志与报告保留供复查。四任务只在当前Play保留，无存档/天气/任务链或NPC入室日程。
