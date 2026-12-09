# Step17 交付

两个目标已接线：176正式角色Sprite/40 Clip/新Controller，及海6淡3鱼+可购买原木鱼竿/张力距离钓鱼。源PNG、旧Meta/Step03动画全部保留。用户授权的非AI收腿补帧仅发生于派生帧。唯一玩家、原Tilemap、原碰撞/相机/FootSorting继续使用。

## 实际文件与场景差异

新增4个运行时：FishingController、FishingUI、FishDefinition、FishingWater。修改5个原运行时：ItemDefinition、PlayerToolController、InventoryUI、SaveSystem、GameAudio（见README桥接职责）。新增Art/Characters/Step17的176PNG、Animation/Step17的40Clip+Controller、Art/Fishing/Step17的10图标、Data/Fishing的9配置、Data/Items的10物品、Editor/Step17和本目录文档/实拍。

主场景1214个原YAML对象块全部保留，原生增加75块至1289：原玩家追加FishingController并替换Sprite/Controller引用；原Canvas加一个钓鱼根节点/窗口/状态条；新增查询与鱼线根节点、动画标记；原Save/输入/音频/转场只追加引用。三个室内场景字节不变。BeachShop原16条逐字节保留前缀，仅追加10商品；SaveData.cs v1字节不变，注册21→31。

ID：`fish_sea_blue`, `fish_sea_silver`, `fish_sea_gold`, `fish_sea_orange`, `fish_sea_red`, `fish_sea_purple`, `fish_fresh_brown`, `fish_fresh_green`, `fish_fresh_jade`, `fishing_rod`。九鱼堆99、售价25/35/45/60/80/120/20/35/60G；原木竿100G/堆1。精确源PNG左上角矩形见[FISH_ASSET_MAP](FISH_ASSET_MAP.md)，逐帧坐标、PPU/Pivot和授权像素编辑见[ANIMATION_MAP](ANIMATION_MAP_STEP17.md)。原图均Point/无损派生，不使用AI资产。

## 验证与证据

- 开始审计先完成，检查点A先于钓鱼玩法：130 PASS（四向行走/四工具有效无效/旧真实农田树石与40Clip引用）；配置13 PASS，最终导入及工具事件17 PASS，共160项原生检查。
- 真实Play回归共123 PASS：默认出生自然购买海/池塘钓鱼及售鱼，后续明确API夹具覆盖九鱼权重、所有鱼数值成功/一直按住失败、两箱/G/ShiftG/拾取、满包唯一落地、六模态、Esc/超时/移除竿/日期/睡眠/转场、F5/F9 Busy与新旧v1无重复恢复。
- 同一数值模型60Hz观察松放：简单10.85秒；金线20.82、橙鳍18.40、赤尾24.77、紫纹21.92、青溪18.40、翠鳍21.92秒。30/120Hz相同4秒输入距离差小于.02。它们是确定性API测量；自然Play真实鱼种/动作见报告，不能当成人类操作体验。
- 普通Windows x64 BuildOptions.None，路径 `Builds/Step17-Windows/Step17.exe`，保留Step16。真实双进程测试记录如下。位置/暂停日历为夹具，竿/鱼/金币未注入；实际商店购买和小游戏不是Editor F8。Release专用可选QA入口仅在-step17-probe参数时创建，普通启动无测试对象。
- 旧Step15真实JSONv1复制读取并对完整业务状态比较，Release再读777G旧文件；新31ID存档、箱与掉落恢复重复读无奖励。所有IO在Logs隔离槽。
- 人工连续试玩、人工听感：**NOT TESTED**。无失败伪报；早期测试夹具选错快捷栏、Editor Reset回调和一次本地UPM启动失败已修复/重试，首次日志保留。

![实际旧新动作](GAMEPLAY_BEFORE_AFTER.png)

![实际钓鱼阶段](FISHING_SEQUENCE.png)

额外：[侧面实际Sprite序列](WALK_SEQUENCE.gif)，[正式176帧](ANIMATION_PREVIEW_STEP17.png)，[491×262](Minigame-491x262.png)/[640×360](Minigame-640x360.png)/[960×540](Minigame-960x540.png)。完整输入与夹具细分见[PLAYMODE_VALIDATION](PLAYMODE_VALIDATION.md)，资产/纯API见[VALIDATION](VALIDATION.md)。

## 已知问题与入口

源WateringCan Up2/3仍右向喷水、Walk与新工具源发色色差保留；源图未被替换/AI修改。收腿是用户同意的现有腿鞋像素平移，未来可提供艺术家绘制的完整侧步帧。小游戏/两点鱼线属原型，需要人工平衡与听感复测；鱼名是游戏暂名，无品质/技能/烹饪。全部调参入口、最短人工复测步骤在README。磁盘最终保护结果以根Logs/Step17-FinalAudit.json为准。

### Windows Write

```text
PASS mode=write
PASS Non Development Release
PASS Fresh default300G/empty bag
FIXTURE: doorway/counter/shore positioning and paused calendar only; no rod/fish/coins injected. Inputs and fishing solver are real.
PASS Real E door+counter opens shop
PASS Ordinary new-game shop purchases rod100G
PASS Actual left click casts at original sea
PASS Actual bite window appears
PASS Actual Space opens tension/distance game
PASS F5 Busy while fishing
PASS F9 Busy while fishing
PASS Real reel/slack catches exactly1 fish
Catch_s=23.63674
fish=fish_sea_orange
PASS Actual F5 saves rod+fish in JSONv1
PASS Original2 AudioSources/one player/31 registered IDs
slot=C:\Users\sunsh\Desktop\Yan_SecondS\Portflio\StardewVal_Like/Logs/Step17-WindowsFixture\save_01.json
Unity=6000.3.6f1
```
### Windows Read

```text
PASS mode=read
PASS Non Development Release
PASS Fresh default300G/empty bag
FIXTURE: doorway/counter/shore positioning and paused calendar only; no rod/fish/coins injected. Inputs and fishing solver are real.
PASS New-process F9 restores200G/rod/fish, no live fishing
PASS Postload movement works
PASS Real E door+counter opens shop
PASS Postload actual fish sale exact configured price
PASS Original J journal works after load
PASS Post-sale F5 succeeds
PASS Repeat F9 does not duplicate fish/reward
PASS Actual legacy Step15v1 loads in Release
PASS New version1 returns after legacy load
PASS Original2 AudioSources/one player/31 registered IDs
slot=C:\Users\sunsh\Desktop\Yan_SecondS\Portflio\StardewVal_Like/Logs/Step17-WindowsFixture\save_01.json
Unity=6000.3.6f1
```
