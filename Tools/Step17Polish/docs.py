from pathlib import Path
from PIL import Image,ImageDraw
import shutil,json,re
r=Path.cwd();c=r/'.p17';d=r/'Assets/Docs/Step17Polish';d.mkdir(exist_ok=True)
for direction in ['Down','Right','Up','Left']:
 for version,durations in [('Before',[80]*5),('After',[180,100,180,180,160])]:
  frames=[]
  for i in range(5):
   out=Image.new('RGB',(320,340),(20,36,31));frame=Image.open(r/f'Assets/Art/Characters/Step17/WateringCan_{direction}_{i}.png').resize((320,320),Image.Resampling.NEAREST);out.paste(frame,(0,20),frame)
   ImageDraw.Draw(out).text((8,5),f'{direction} / {version} / frame{i} / {durations[i]}ms',fill=(235,195,115));frames.append(out)
  frames[0].save(d/f'Water-{direction}-{version}.gif',save_all=True,append_images=frames[1:],duration=durations,loop=0,disposal=2)
for direction in range(4):shutil.copy2(c/f'Assets/Docs/Step17/New-Tool-3-{direction}.png',d/f'Water-Valid-{direction}.png')
shutil.copy2(r/'Assets/Docs/Step17/Sea-Mini-Normal.png',d/'UI-Before.png')
for pattern in ['Sea-*.png','Pond-*.png','Minigame-*.png','Failure-*.png','Natural-*.png']:
 for p in (c/'Assets/Docs/Step17').glob(pattern):shutil.copy2(p,d/('After-'+p.name))
for name in ['Water-Regression','Water-Rapid','Fishing-Regression']:
 shutil.copy2(r/f'Logs/Step17Polish/{name}.md',d/(name+'.md'))
shutil.copy2(c/'Assets/Docs/Step17/PLAYMODE_VALIDATION.md',d/'Full-Play-Regression.md')
shutil.copy2(r/'Logs/Step17Polish/Strategies.csv',d/'Strategies.csv')
readme='''# Step17P 动作与钓鱼精修

## 1. 本次目标与边界

仅调整四个水壶Clip、现有钓鱼UI/反馈和轻量鱼线水花；不重新切图，不重绘角色。Rival Walk/Idle及176张人物Sprite、PPU/Pivot/Transform/Collider/Sorting、Animator结构保持。没有新增运行时脚本。

## 2. 与前序步骤的联系

Step03工具单次Animation Event继续驱动Step06农田，Step05跨日/睡眠与Step14天气照旧。Step15 JSON v1、31物品注册、九鱼价格/水域、Step16两个AudioSource和原HUD保持。Step17唯一钓鱼FSM、背包/两箱/商店/唯一满包落地复用；当前行走以RivalWalk为准，旧发色色差诊断已过时，本次未据此更改外观。

## 3. 模块与流程

WateringCan原五帧非匀速0/.18/.28/.46/.64秒，末帧保持到.8秒；.28秒唯一接触/.8秒唯一结束。原ToolController命中去重、锁定朝向/移动与湿地判定继续生效，未加入计时器第二条触发链。斧镐锄仍.4秒。

钓鱼仍Casting→Waiting→BiteWindow→Minigame→Caught/Failed→Idle；键位不变。面板由中心306×232改为右上HUD下方176×226。距离0捕获，张力95%持续.3秒断线；颜色与文字都来自真实Mood和Tension。预警金色低频脉冲、挣扎橙红、疲劳绿色；原Reeling按1/1.15/1.35/.7倍播放，避免原1.8倍快闪。四向手部线起点可调，小水花仅一条复用材质的5点LineRenderer，无粒子系统/新音效管理器。

## 4. 文件与可调参数

Animation/Step17/WateringCan_*.anim是水壶时间与事件的唯一正式入口，非匀速时间详见ANIMATION_TIMING.md；Editor/Step17Polish/Step17PolishSetup菜单可明确重设水壶时序。紧凑布局只首次应用，已有MoodBand后保留手工布局。FishingController的reelingSpeeds、rodAnchors、struggleShake，以及FishingUI的四种状态色/warningPulseHz可Inspector调整。FishDefinition的weight/resistance/sprintStrength/stateDurations与UI reel/slack/tension速率仍是原参数，九种鱼本次未改数值。

## 5. 后续接口

沿用FishDefinition、RollFish和Cue四类音效事件，后续可人工调参或由美术提供正确Up水壶动作；没有提前开发新鱼类AI、品质、鱼饵、体力或复杂动画框架。

## 6. 跨Step修改影响

运行时仅FishingUI.cs/FishingController.cs有表现层改动；PlayerToolController仅更新注释。水域/农业/交易/天气/NPC/任务/存档算法均未改。源PNG及所有既有meta保持。主场景只调整已有钓鱼UI并接入MoodBand/水花，三个室内字节不变。F5/F9 Busy、Esc/转场/睡觉/跨日清理继续生效，小水花也随取消/成功/失败隐藏。

## 7. 验证与最短人工步骤

先水壶130项动作回归，再20项快速连点/接触/湿地/解锁；之后海/淡水自然输入、三策略30/60/120Hz夹具、两箱/丢弃/满包/室内/天气/存读档及Windows双进程验证。精确数量与实际性质见VALIDATION.md；这不是人工体验结论。测试存档全部在Logs隔离槽。

1. Editor用原F8准备四工具，在农田四向浇水，观察0.8秒准备/出水/收回。
2. 快速连点，确认只湿润一次且结束能立即移动；再用斧镐锄确认仍利落。
3. 普通新游戏去鱼店第二页100G买竿，海边/池塘左键抛竿，!时Space；正常/疲劳收线，预警/挣扎松开。
4. 491×262、640×360、960×540检查右侧面板与角色/浮漂，观察张力降低。
5. 获鱼、出售、F5保存，退出新进程F9读取；钓鱼中F5/F9应Busy，Esc可取消。

新版包：Builds/Step17Polish-Windows/Step17Polish.exe。旧包保留。

## 8. 限制与后续优化

人工连续试玩与听感NOT TESTED。Up水壶第2/3帧仍待美术修正：壶身与壶口均向右倾倒，水花与壶口连通；仅平移水花将使其脱离壶口，翻转/移动水壶会改变手部遮挡。本次遵循任务书保留方案，不制造错误遮挡，不改人物本体或源图。九鱼平衡仅确定性策略复核，不能替代人工手感评判。\n'''
(d/'README.md').write_text(readme,encoding='utf-8')
timing=['# 动画时序','','所有176张角色PNG、本次全部原meta不变；没有AI、重切图或改发色。','', '|动作|帧起点秒|结束/事件|','|---|---|---|','|四向Walk|0,.125,.25,.375|.5秒循环，8fps；Idle沿用各向0帧|','|斧/镐/锄|0,.08,.16,.24,.32|.4秒结束；Down索引2(.16)，其他索引3(.24)接触|','|四向WateringCan|0,.18,.28,.46,.64|.8秒结束，索引2(.28)唯一接触；Clip采样50Hz，非匀速|','|Casting|0,.1,.2,.3,.4|.5秒；.3秒放浮漂，.5秒等待|','|Waiting|1/2帧，每帧.2|5fps低频循环|','|Reeling|0,.12,.24,.36,.48|原Clip8.33fps×Mood1/1.15/1.35/.7|','|Catch|0,.12,.24,.36,.48|.6秒；状态.65秒恢复Idle|','','水壶持帧时长180/100/180/180/160ms：出水索引2+3共360ms，准备180ms，倾倒过渡100ms，收回160ms。四向一致，只保留原姿势差异。']
for direction in ['Down','Right','Up','Left']:timing+=['',f'## {direction}', '',f'![改前80ms每帧](Water-{direction}-Before.gif)', '',f'![改后非匀速](Water-{direction}-After.gif)']
(d/'ANIMATION_TIMING.md').write_text('\n'.join(timing)+'\n',encoding='utf-8')
(d/'FISHING_POLISH_NOTES.md').write_text('''# 钓鱼表现精修

原中心306×232窗口→右上角(-10,-100)、176×226，仍在原Canvas/EventSystem中。原两条Filled Image使用相同方向：距离条减至0捕获、张力条涨至95%持续.3秒断线。状态字+色带：正常青绿、预警金色1.5Hz脉冲、挣扎橙红、疲劳绿色；张力超过80%显示红色并突出底条。提示由实际状态/数值驱动，没有假进度。

![改前实际GameView](UI-Before.png)

![改后预警](After-Sea-Mini-Warning.png)

![挣扎](After-Sea-Mini-Struggling.png)

![疲劳](After-Sea-Mini-Tired.png)

![491](After-Minigame-491x262.png)

![640](After-Minigame-640x360.png)

![960](After-Minigame-960x540.png)

九鱼ID、价格、水域、权重和所有数值参数未改。确定性三策略×九鱼×30/60/120Hz见Strategies.csv：策略0持续按住，1每.3秒反复松放，2观察Normal/Tired且张力<.78才收线。完成用时不是人工平衡结论；自动松放有效也不代表新手不用观察。仍需人工检验难鱼预警反应和0.8秒工具手感。音效沿用GameAudio原两个Source，落水/咬钩增加一条轻量水花线；没有新运行时脚本或物理系统。\n''',encoding='utf-8')
reports=[('WaterPlay','STEP17_A_COMPLETE failures=0'),('WaterRapid','STEP17_Rapid_COMPLETE failures=0'),('FishingPlay','STEP17_Fishing_COMPLETE failures=0'),('ExtraPlay','STEP17_Extra_COMPLETE failures=0')]
v=['# 验证记录','','API/自动输入不等于人工体验。测试只写Logs隔离槽；源Baseline.json和最终Audit.json提供保护证据。','']
for name,marker in reports:
 text=(r/f'Logs/Step17Polish/{name}.log').read_text(encoding='utf-8',errors='replace');assert marker in text and 'STEP17_CHECK FAIL' not in text and 'error CS' not in text
 v.append(f'- PASS：{name}：{text.count("STEP17_CHECK PASS ")}项；根Logs/Step17Polish/{name}.log。性质：Unity Play自动Input System/物理，摆位/材料/日期/数值策略为明确夹具。')
for phase in ['Write','Read']:
 p=r/f'Logs/Step17Polish/Windows{phase}.txt'
 if p.exists():assert p.read_text().startswith('PASS');v+=['',f'## Windows {phase}（实际非Development双进程，API摆位/暂停日历，不注入金币鱼竿鱼）','','```text',p.read_text(),'```']
v+=['','- NOT TESTED：人工连续试玩与听感；没有主观平衡结论。','- 已知环境日志：Unity Editor Search启动索引异常/后台证书网络提示与游戏代码无关；完整日志保留，测试完成且无C#编译错误。','- PASS：三种视口实拍已目视检查，字符/进度条没有越界，面板不遮住实拍角色/浮漂。','- 已知保留：Up水壶水花/壶口方向待美术；原因见README。']
(d/'VALIDATION.md').write_text('\n'.join(v)+'\n',encoding='utf-8')
(d/'DELIVERY.md').write_text('''# Step17P 交付

修改原运行时FishingController.cs、FishingUI.cs；PlayerToolController仅更正时序注释。新增Editor/Step17Polish两个原生Setup/回归脚本和Tools/Step17Polish证据工具。没有新增运行时架构。

原生资产修改仅四个WateringCan Clip及主场景的钓鱼UI、表现配置/水花引用。所有角色Sprite/源PNG/meta、Walk/Idle/其余36个Clip/Controller、九鱼配置/物品/商店、室内与经营存档算法保护不变。4个水壶Clip：0.8秒、0.28秒唯一接触；其他工具0.4秒。精确实测与保护清单见VALIDATION.md和根Logs/Step17Polish/Audit.json。

已完成先工具后钓鱼的分阶段验收，真实自然输入海边/池塘各捕获、原鱼店购买/售卖、新旧JSON v1、九鱼三策略多频率、两箱/掉落/满包、取消/断线/逃走、忙碌/跨日/睡觉及三个室内回归。Windows非Development另建Builds/Step17Polish-Windows，实际启动/重启验证；旧包保留。人工试玩/听感NOT TESTED。

对照与时序见ANIMATION_TIMING.md（四向生产Sprite改前/改后短序列和有效操作图）及FISHING_POLISH_NOTES.md（实际UI改前改后与三状态/三视口）。Up水壶源动作仍待美术修正，已按任务书保留方案说明，不伪称方向已修好。

最短复测：Editor F8准备水壶→四向浇水与快速连点→检查原三工具利落；新游戏鱼店100G买竿→海边左键/!时Space→观察金色预警松线、绿色疲劳收线→获鱼/售鱼/F5→重启F9。检查491/640/960窗口以及Esc取消。详细入口和八节说明见README。\n''',encoding='utf-8')
root=r/'README.md';base=(r/'Logs/Step17Polish/RootREADME-Before.md').read_bytes();assert root.read_bytes().startswith(base)
root.write_bytes(base+'\n\n## Step17P 动作与钓鱼精修\n\n四向水壶改为非匀速0.8秒、0.28秒唯一接触；现有钓鱼面板紧凑右置，颜色预警与较柔和拉扯节奏，Rival行走/原素材/九鱼数值与SaveData v1保留。说明、对照、测试性质及已知Up水壶待美术修正见[Step17Polish](Assets/Docs/Step17Polish/README.md)。新版Builds/Step17Polish-Windows/Step17Polish.exe，人工试玩/听感NOT TESTED。\n'.encode('utf-8'))
shutil.copytree(d,c/'Assets/Docs/Step17Polish',dirs_exist_ok=True)
print('Five documents and real production/native evidence saved')
