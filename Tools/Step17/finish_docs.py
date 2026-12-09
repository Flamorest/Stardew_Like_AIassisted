from pathlib import Path
from PIL import Image, ImageDraw
import shutil,re
r=Path.cwd();c=r/'.s17';d=c/'Assets/Docs/Step17';d.mkdir(exist_ok=True)
def montage(name,entries,columns=2):
 w,h=640,390;out=Image.new('RGB',(w*columns,h*((len(entries)+columns-1)//columns)),(19,34,30));draw=ImageDraw.Draw(out)
 for n,(label,file) in enumerate(entries):
  x=n%columns*w;y=n//columns*h;draw.text((x+12,y+8),label,fill=(235,196,115));out.paste(Image.open(d/file).convert('RGB'),(x,y+30))
 out.save(d/name)
montage('GAMEPLAY_BEFORE_AFTER.png',[(f'{phase} / {label}',f'{phase}-{file}.png') for label,file in [('Walk right','Walk-1'),('Axe right','Tool-0-1'),('Pickaxe down','Tool-1-0'),('Hoe up','Tool-2-2'),('Watering up (source splash points right)','Tool-3-2')] for phase in ['Old','New']])
montage('FISHING_SEQUENCE.png',[(label,file+'.png') for label,file in [('Casting','Sea-Casting'),('Waiting','Sea-Waiting'),('Bite - SPACE edge','Sea-Bite'),('Normal - reel','Sea-Mini-Normal'),('Struggling - slack','Sea-Mini-Struggling'),('Caught - actual item icon','Sea-Caught')]])
frames=[]
for i in range(4):
 out=Image.new('RGBA',(600,350),(22,36,32,255));draw=ImageDraw.Draw(out)
 for n,di in enumerate(['Left','Right']):
  draw.text((n*300+12,5),f'{di} frame {i} - actual production sprite',fill=(235,196,115))
  sprite=Image.open(c/f'Assets/Art/Characters/Step17/Walk_{di}_{i}.png').crop((170,180,470,500));out.alpha_composite(sprite,(n*300,30));draw.line((n*300,330,n*300+299,330),fill=(200,150,70))
 frames.append(out.convert('RGB'))
frames[0].save(d/'WALK_SEQUENCE.gif',save_all=True,append_images=frames[1:],duration=125,loop=0,disposal=2)
p=d/'ANIMATION_MAP_STEP17.md';p.write_text(p.read_text(encoding='utf-8').replace('Reeling 8fps','Reeling 8.33fps'),encoding='utf-8')
validation=(d/'VALIDATION.md').read_text(encoding='utf-8');play=(d/'PLAYMODE_VALIDATION.md').read_text(encoding='utf-8')
vp=validation.count('- PASS:');pp=play.count('- PASS:')
readme='''# Step17 — 钓鱼与角色完整动作

## 1. 本步目标与边界

重新扫描本次九张角色源图，生成176张正式帧、40个Clip和独立Controller，接回原玩家；加入海6/池塘3种鱼、可购买的原木鱼竿和张力×距离小游戏。继续使用24格背包、前8格快捷栏。鱼饵、耐久、品质、技能、烹饪与真实绳物理留待后续。

## 2. 与 Step00–16 的联系

Step03原Animator/工具事件负责动作，Step09原鱼店负责100G购竿及九鱼出售；Step12原Additive转场取消钓鱼；Step14原季节天气保持，水域只读取原地图；Step15沿用JSON v1和ID注册，Step16原Canvas/EventSystem/深绿金色UI与两个AudioSource继续使用。未运行旧Setup，旧资源保留。

## 3. 核心模块与流程

派生帧统一640×640、180PPU，脚底Pivot(320,160)，人物站立身体约260px；同一源图只用一种Nearest缩放，工具举高不放大身体。详见[逐帧映射](ANIMATION_MAP_STEP17.md)、[正式帧预览](ANIMATION_PREVIEW_STEP17.png)、[侧面短序列](WALK_SEQUENCE.gif)。左右0/2帧按用户授权，仅把原腿鞋像素向中心移18px制作非AI收腿帧；原PNG未改。

原ToolController左键入口选择鱼竿→真实Ground/Water/Surf/Board查询+前向障碍检测→Casting(.5s)→Waiting(2–5s)→BiteWindow(1.1s)→Minigame→Caught/Failed→Idle。只选本水域配置并按权重抽一次。Space按住收线且加张力，松开降张力但鱼游远；Normal→Warning→Struggling→Tired循环，分别改变节奏与反抗。成功距离0，断线或逃远失败。成功唯一结算：原背包加1，满包则原Spawner岸上落1。结果显示真实抽中鱼图标。[阶段实拍](FISHING_SEQUENCE.png)。

## 4. 文件与可调参数

| 入口 | 职责和参数 |
|---|---|
| Scripts/Fishing/FishingController.cs / Player_Blonde | 唯一流程状态机、biteDelay2–5、biteSeconds1.1、四阶段动画、取消、一次结算与Cue事件 |
| Scripts/Fishing/FishingUI.cs / Step17_FishingUI | 数值和单窗口；reelSpeed.11/slackSpeed.025/tensionGain.09/release.30；高张力.95持续.3秒断线；距离.99持续.6秒逃脱 |
| Scripts/Fishing/FishDefinition.cs / Data/Fishing | item/region/weight/resistance/sprintStrength/stateDurations；简单/中等/难权重3/2/1，反抗.3/.6/.85 |
| Scripts/Fishing/FishingWater.cs / Step17_FishingWorld | 真实Tilemap与碰撞查询；2–4格可调至5，池塘原地图椭圆中心44,49半径4.8,3.2 |
| Animation/Step17 | Direction0下1右2上3左；Idle/Walk/ToolActive/Fishing；40个Clip，禁止另一个运行时写sprite链路 |
| Data/Items / Data/Shops/BeachShop.asset | 新10个ID，原16商品后追加；鱼堆99/竿堆1；售价见[图标映射](FISH_ASSET_MAP.md) |
| GameAudio | Cast复用water，Bite复用pickup，Caught复用success，Failed复用mine；沿用原音量Inspector |

Walk8fps；工具12.5fps五帧/.4秒，Down斧镐锄与全部水壶在索引2(.16s)命中，其他斧镐锄索引3(.24s)，结束.4s。Casting10fps，Waiting选1/2帧5fps，Reeling8.33fps（Warning×1.35/挣扎×1.8/疲劳×.65），Catch8.33fps/.6秒。

只负责本步的Editor入口为 Tools/Farm Lab/Step17/Setup 与 Setup animation only。已存在的Clip/Item/Fish不重写，已有UI、Fish权重、音量及原资源身份保留；Native Validate实际重复Setup两次证明。工具脚本在Tools/Step17，生成映射可追溯源坐标与SHA；日常调参不必重新跑切片工具。

## 5. 向后续步骤提供的接口

FishDefinition.item可作为任务/食谱/商品引用；region/weight可扩充新水域候选，RollFish(region,value)支持固定随机值验证。FishingController.Cue是四个轻量声音事件，CurrentFish/State/LastResult供后续观察。捕获仍走原AddItem/Spawn，不另建任务总线或钱包。

## 6. 跨 Step 修改影响

旧运行时仅改5处桥接：ItemDefinition追加FishingRod=5；PlayerToolController原左键分支转入钓鱼；InventoryUI统一世界锁/快捷栏锁；SaveSystem.Stable活动钓鱼Busy；GameAudio订阅Cue。原枚举0–4、旧21物品、58资源ID、4NPC/任务、两箱及三个室内保持。SaveData.cs字节不变；注册表21→31，商店16→26。正在钓鱼不写盘。Esc、移除鱼竿、强制解锁、转场、跨日和睡觉清理鱼线/UI/动画速度；F5/F9活动中Busy。天气和农田跨日算法未改。

## 7. 验证方法和证据

COUNTS。详见[原生检查](VALIDATION.md)、[Play输入回归](PLAYMODE_VALIDATION.md)及[交付](DELIVERY.md)。Editor自然路线从300G空包出生点WASD进店、实际uGUI买竿、走到海边和池塘真实钓鱼，卖鱼并F5；仅临时放慢日历。后续满包/日期/九鱼序列使用明确API夹具。Release使用位置夹具缩短步行，购买/抛竿/小游戏/出售/F5/F9均真实输入，鱼竿鱼金币不注入。实际旧Step15v1复制到隔离槽读取；不写用户正式存档。

真实小游戏截屏：[491×262](Minigame-491x262.png)、[640×360](Minigame-640x360.png)、[960×540](Minigame-960x540.png)。[旧新对照](GAMEPLAY_BEFORE_AFTER.png)为实际Game View；完整四向图均在本目录。人工试玩与听感：NOT TESTED。完整旧步骤人工重玩：NOT TESTED，旧算法/资产保护另有SHA审计。

最短复测：启动Builds/Step17-Windows/Step17.exe→海滩鱼店E进门/柜台E，Buy第二页买100G原木竿→出门走到岸边，数字1–8选竿，朝清水左键→!时Space→正常/疲劳收线，预警/挣扎松开→鱼进原包，回店Sell→F5，重启F9。Esc随时取消；活跃时E/G/切槽/I/J/F5/F9不能干扰。

## 8. 限制与后续优化

水壶源图Up索引2/3仍向右喷水（精确裁切见映射），沿用原图并记录，未AI重绘；行走金发与工具偏棕金源色差保留。动画示意鱼不代表结算鱼。鱼名为游戏暂定名称，无生物学分类承诺；普通鱼形图标来自Aquarium Fishes。池塘暂代河流淡水池，无季节禁钓。鱼线为极简两点LineRenderer，难鱼平衡仍需人工试玩；所有9鱼同一数值算法，未开发复杂物理或自动存半程状态。\n'''
readme=readme.replace('COUNTS',f'原生检查{vp}项PASS；Play回归{pp}项PASS（其中数值/存档夹具另有标记）；Windows结果见下列交付记录')
(d/'README.md').write_text(readme,encoding='utf-8')
windows=[]
for phase in ['Write','Read']:
 p=r/f'Logs/Step17-Windows{phase}.txt'
 if p.exists():windows.append('### Windows '+phase+'\n\n```text\n'+p.read_text(encoding='utf-8')+'```\n')
delivery=f'''# Step17 交付

两个目标已接线：176正式角色Sprite/40 Clip/新Controller，及海6淡3鱼+可购买原木鱼竿/张力距离钓鱼。源PNG、旧Meta/Step03动画全部保留。用户授权的非AI收腿补帧仅发生于派生帧。唯一玩家、原Tilemap、原碰撞/相机/FootSorting继续使用。

## 实际文件与场景差异

新增4个运行时：FishingController、FishingUI、FishDefinition、FishingWater。修改5个原运行时：ItemDefinition、PlayerToolController、InventoryUI、SaveSystem、GameAudio（见README桥接职责）。新增Art/Characters/Step17的176PNG、Animation/Step17的40Clip+Controller、Art/Fishing/Step17的10图标、Data/Fishing的9配置、Data/Items的10物品、Editor/Step17和本目录文档/实拍。

主场景1214个原YAML对象块全部保留，原生增加75块至1289：原玩家追加FishingController并替换Sprite/Controller引用；原Canvas加一个钓鱼根节点/窗口/状态条；新增查询与鱼线根节点、动画标记；原Save/输入/音频/转场只追加引用。三个室内场景字节不变。BeachShop原16条逐字节保留前缀，仅追加10商品；SaveData.cs v1字节不变，注册21→31。

ID：`fish_sea_blue`, `fish_sea_silver`, `fish_sea_gold`, `fish_sea_orange`, `fish_sea_red`, `fish_sea_purple`, `fish_fresh_brown`, `fish_fresh_green`, `fish_fresh_jade`, `fishing_rod`。九鱼堆99、售价25/35/45/60/80/120/20/35/60G；原木竿100G/堆1。精确源PNG左上角矩形见[FISH_ASSET_MAP](FISH_ASSET_MAP.md)，逐帧坐标、PPU/Pivot和授权像素编辑见[ANIMATION_MAP](ANIMATION_MAP_STEP17.md)。原图均Point/无损派生，不使用AI资产。

## 验证与证据

- 开始审计先完成，检查点A先于钓鱼玩法：130 PASS（四向行走/四工具有效无效/旧真实农田树石与40Clip引用）；配置13 PASS，最终导入及工具事件17 PASS，共{vp}项原生检查。
- 真实Play回归共{pp} PASS：默认出生自然购买海/池塘钓鱼及售鱼，后续明确API夹具覆盖九鱼权重、所有鱼数值成功/一直按住失败、两箱/G/ShiftG/拾取、满包唯一落地、六模态、Esc/超时/移除竿/日期/睡眠/转场、F5/F9 Busy与新旧v1无重复恢复。
- 同一数值模型60Hz观察松放：简单10.85秒；金线20.82、橙鳍18.40、赤尾24.77、紫纹21.92、青溪18.40、翠鳍21.92秒。30/120Hz相同4秒输入距离差小于.02。它们是确定性API测量；自然Play真实鱼种/动作见报告，不能当成人类操作体验。
- 普通Windows x64 BuildOptions.None，路径 `Builds/Step17-Windows/Step17.exe`，保留Step16。真实双进程测试记录如下。位置/暂停日历为夹具，竿/鱼/金币未注入；实际商店购买和小游戏不是Editor F8。Release专用可选QA入口仅在-step17-probe参数时创建，普通启动无测试对象。
- 旧Step15真实JSONv1复制读取并对完整业务状态比较，Release再读777G旧文件；新31ID存档、箱与掉落恢复重复读无奖励。所有IO在Logs隔离槽。
- 人工连续试玩、人工听感：**NOT TESTED**。无失败伪报；早期测试夹具选错快捷栏、Editor Reset回调和一次本地UPM启动失败已修复/重试，首次日志保留。

![实际旧新动作](GAMEPLAY_BEFORE_AFTER.png)

![实际钓鱼阶段](FISHING_SEQUENCE.png)

额外：[侧面实际Sprite序列](WALK_SEQUENCE.gif)，[正式176帧](ANIMATION_PREVIEW_STEP17.png)，[491×262](Minigame-491x262.png)/[640×360](Minigame-640x360.png)/[960×540](Minigame-960x540.png)。完整输入与夹具细分见[PLAYMODE_VALIDATION](PLAYMODE_VALIDATION.md)，资产/纯API见[VALIDATION](VALIDATION.md)。

## 已知问题与入口

源WateringCan Up2/3仍右向喷水、Walk与新工具源发色色差保留；源图未被替换/AI修改。收腿是用户同意的现有腿鞋像素平移，未来可提供艺术家绘制的完整侧步帧。小游戏/两点鱼线属原型，需要人工平衡与听感复测；鱼名是游戏暂名，无品质/技能/烹饪。全部调参入口、最短人工复测步骤在README。磁盘最终保护结果以根Logs/Step17-FinalAudit.json为准。\n'''
(d/'DELIVERY.md').write_text(delivery+'\n'+''.join(windows),encoding='utf-8')
root=r/'README.md';base=(r/'Logs/Step17-Before/README.md').read_bytes();assert root.read_bytes().startswith(base)
root.write_bytes(base+'''\n\n## Step17：钓鱼与完整角色动作\n\n当前角色改用176张本次源图正式帧、40个Clip；九鱼、100G原木竿与张力×距离小游戏接入原背包/鱼店/两箱/掉落/JSON v1。左键抛竿，咬钩Space，按住收线/松开降张力，Esc取消；活动中F5/F9 Busy。Windows非Development产物为Builds/Step17-Windows/Step17.exe。操作、源图瑕疵、真实输入与API夹具范围见[Step17 README](Assets/Docs/Step17/README.md)和[DELIVERY](Assets/Docs/Step17/DELIVERY.md)。人工试玩与听感NOT TESTED。\n'''.encode('utf-8'))
print('Native checks',vp,'Play checks',pp,'PNG',len(list(d.glob('*.png'))),'Release reports',len(windows))
