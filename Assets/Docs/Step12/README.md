# Step12：室内场景与双向门

## 1. 本 Step 目标与边界

三个真实、独立可编辑 Scene：Farmhouse_Interior、BeachShop_Interior、BeachFamily_Interior。户外 E 进屋，室内南门 E 返回；农舍床边 E 睡觉、鱼店柜台 E 交易。四口之家是前客厅、侧餐厨、走廊后双卧室，并有简化洗漱间。

只做静态家具、碰撞与室内外切换。没有家具自由摆放、房屋升级、室内 NPC 活动、任务、存档、天气、室内专用灯光或音效。NPC 继续在户外按 Step11 日程移动。

## 2. 与前一步的联系

Step11 的四个原 NPC / Profile / NpcInteractable / NpcScheduleMover 保持原实例、ID、帧数组、日程及关系；未复制居民。Step00 地图、玩家、唯一相机、FootSorting 保留。Step03 的 PlayerInteraction 是唯一 E 查询者，四方向和工具动画不改。Step05 的 SleepInteractable、GameTime、日历/夜色/跨天淡变复用；Step09 的 ShopStation、ShopCatalog、PlayerWallet、ShopUI 和交易算法复用；Step10 对话与赠礼状态保留。

Step01/02 背包、快捷栏、丢弃拾取；Step04 资源；Step06 农田；Step07 两箱；Step08 工作台均留在主世界。不关闭半岛根节点，也不重新创建这些对象。

```text
Step00–11 主世界与唯一运行状态
                  ↓ 持续加载
Step12 三室内 Scene + E 双向门 + 原睡觉/交易
       ├─ Step13 室内任务/剧情触发
       ├─ Step14 季节、天气、昼夜表现
       └─ Step15 保存所在场景/门/位置与原世界状态
```

## 3. 本步模块与核心技术

InteriorTransition 用 LoadSceneAsync(Additive) 加载一个室内。保存按 E 时的实际户外 Rigidbody2D 位置、面向、相机边界和背景色；短暂关闭工具/丢弃/背包快捷输入、锁移动，关闭互斥业务面板，.12秒淡入、加载/传送、.12秒淡出。没有 Time.timeScale=0 或伪跨日。黑幕是原业务 Canvas 的一个子 Image，未增加 Canvas。

InteriorRoom 显式提供 entry、exit、cameraBounds、功能点及 NPC 未来锚点。加载完成后只扫描新 Scene 的根对象一次并 Bind；功能点调用原睡觉或 ShopUI，没有 Update 全场景查找。出门传回保存位置/面向，卸载对应 Scene，并恢复相机/输入；E 按下沿加切换标志防止自动返回。

相机仍为原 PixelCameraFollow；小于视口的边界轴固定在房间中心，避免 Clamp 的上下限反转。房间相机下方留3单位空白，使门不被原快捷栏遮住；大房间仍需正常探索。室内临时使用深色相机背景，退出完整恢复。Step05 夜色照常覆盖世界，原 HUD 和业务 UI 不受染色，未另做室内灯光。

室内 G/Shift+G 仍经原 PlayerDropInput / WorldItemSpawner：掉落的父对象属于持续加载的 Game Scene，所以离屋卸载家具不会删掉物品；再入同屋、走回其位置可拾回。不会把物品传送到户外门口。

## 4. 关键代码、素材与 Inspector

四个运行组件在 Assets/Scripts/Interiors/：InteriorTransition、InteriorDoor（IInteractable）、InteriorRoom、InteriorAction（仅 Sleep/Shop 代理）。修改原代码仅 PlayerMovement2D.SetFacing、PixelCameraFollow 小房间边界、ShopUI.Open(station,anchor=null) / InteractionAnchor；原单参数商店调用兼容。

三个 Scene 在 Assets/Scenes/Interiors/；打开 Peninsula_Game 后 Play，不要单独 Play 只有静态物件的室内 Scene。户外门约为农舍(25.5,64.8)、鱼店(73.5,25)、家庭住宅实际绿色门(59,26.8)。测试辅助站位(26,63.6)、(73.5,23.6)、(59,25.6)，面朝上 E；实际回程位置在交互时保存。家庭门根据 BeachHome 原 Sprite x56 / pivot x40 测得，没有虚构房屋。

室内入口分别(168,2)、(235,2)、(302,2)，出口同 x、y=.7。床 E 点(169.4,8)，建议站(168.3,8)朝右；柜台 E 点(235,10.8)，建议站(235,9.3)朝上。完整分区和碰撞见 [INTERIOR_LAYOUT.md](INTERIOR_LAYOUT.md)。门的 scenePath / doorId、房间 entry / cameraBounds、功能点 kind 均显式可查。

23张派生 PNG、4个 Tile 在 Assets/Art/Interiors/Step12/；PPU16、Point、无压缩、无 Mipmap；家具底部 Pivot，简单脚底 BoxCollider，地面无碰撞，墙用 TilemapCollider2D。原图四张已目视核实；Pierre 成品图只参考流线。准确来源、左上裁切矩形和碰撞见 [INTERIOR_SPRITE_CUTS.md](INTERIOR_SPRITE_CUTS.md) 与 [实际切片/拼接预览](INTERIOR_ASSET_PREVIEW_STEP12.png)。床旁独立床头柜复用 Cabinet 切片，Farmhouse 原书柜在右前侧，洗漱间用独立洗手台简化。

Tools > Farm Lab > Setup Step 12 仅首次建立缺失房间，之后保留整个房间布局；只补缺失户外门/转场并增补 Build Scene 列表，不调用旧 Builder/Setup。手工改家具后重跑不会归位。四张源图、用户 INTERIOR_ASSET_MAP、历史场景/Prefab、定义/动画和旧 meta 均保护。

## 5. 向下一步交付的接口

Step13 可在室内静态对象实现原 IInteractable，或从 InteriorTransition.CurrentRoom / IsTransitioning 识别所在房间，再明确接入任务；未提前写任务系统。Step14 可按当前房间调整天气/昼夜，恢复时读取同一 GameTime；当前夜色完整沿用。

Step15 应保存稳定 Scene 路径、InteriorDoor.doorId、玩家位置/面向、原背包/钱包/田地/箱/掉落/NPC关系与日程。回程点目前仅在本次运行的转换组件内；读档到室内时也要恢复它，不能只保存室内位置。未来锚点对应 grandpa、grandma、granddaughter_a、granddaughter_b 原 ID；本步没有移动 NPC 入室的接口或保存器。

## 6. 跨 Step 依赖与修改影响

修改门路径必须同步 Build Scenes、门 scenePath、未来存档 ID；改门碰撞/位置要重新验证原 E 的 reach1/radius.55、建筑碰撞和门前通路。旧睡觉/商店门口组件保留，只禁用各自 Collider；不得重新启用，否则会抢 E。TimeHUD 旧“门口睡觉”提示已改为“DOOR: E ENTER | BED: E SLEEP”。历史 Step05/09 README 的门口行为由本步更新。

ShopUI 自动关窗使用 InteractionAnchor，室内代理传当前柜台；若忘传会仍以远方旧鱼店门口计算距离。买卖算法和 SO/GUID 未改。时间、DayChanged 事件顺序影响田地/每日礼物/NPC晨间路线；转场不能发这些事件。地图比例、脚底 Collider、Tilemap 层和相机边界改动都要重验走道和家具遮挡。

原项目已有业务 Canvas 与 Step05 夜色 Canvas 两个用途；本步保持原数量，未为了字面“一个Canvas”删除夜色。唯一玩家/主相机/时钟/钱包/EventSystem不变。

## 7. 人工测试和实际验证状态

打开 Peninsula_Game→Play，WASD/方向键移动，门前朝门 E。农舍中央绕过圆桌，走到右上床左侧朝右 E：日期只进一天、已浇水作物生长。南门前朝下 E 返回，物品/金币/箱/农田/掉落/关系应保持。室内 I/Tab 开关背包，G/Shift+G 丢弃；走开再回来拾取。

沿原路到海滩，鱼店门前朝上 E 入室；沿中央通道向北，到柜台 E，点击 BUY/SELL、x1/x5 使用原价格。走离柜台3.5单位或 Esc/I/Tab 关窗。家庭住宅绿色门前朝上 E，先到客厅；右边餐厨、左中洗漱间、经中部开放走廊和两处门洞到后双卧室，再原路出门。居民当前仍在户外按早/午/晚日程活动，可照旧对话和送礼。

Tools > Farm Lab > Validate Step 12 做 Editor/API 检查；Run Step 12 complete acceptance 在两次 Play 中运行合成 Keyboard/Mouse 输入、真实物理和 uGUI，勿同时手动输入。户外门站位/种田初态/时间边界为明确测试夹具，不冒充全程从出生点走到海滩。室内路线确实逐段 WASD 行走；详见 [VALIDATION.md](VALIDATION.md)、[PLAYMODE_VALIDATION.md](PLAYMODE_VALIDATION.md)、[DELIVERY.md](DELIVERY.md)。

Unity6000.3.6f1 最终52项Editor/API、67项Play检查通过，含第二次Play初态恢复和床头柜/夜色/整组掉落定向复测。首轮接线与选格夹具失败记录和修复见DELIVERY。

实际 Game View 截图：Farmhouse_Interior_Play.png、BeachShop_Interior_Play.png、BeachFamily_Interior_Play.png、BeachFamily_Living_Play.png、Interior_Bed_Sleep_Play.png、Interior_Shop_Trade_Play.png、Farmhouse_Night_Play.png。原491×262视口；家庭住宅比镜头大，需要走动查看。未用 AI 概念图或整张 Pierre 图冒充截图。

Windows独立Build、人工多分辨率观感、长期手动连续游玩：NOT TESTED。原生日志中的 Search/TLS/后台授权提示与项目编译/业务结果分开记录。

## 8. 遗留问题

家具目前是静态陈设，不提供收纳/摆放/装修交互。家中只预留床边与客厅活动锚点，NPC室内日程以后接入，不能把它们当成已经入室的居民。洗漱间只放洗手台；床头柜复用木柜切片；鱼店复用原杂货商品显示柜，未增加钓鱼玩法或鱼类商品。

室内照常沿用夜色，无独立窗光；没有转场/脚步音效、任务、天气或存档。掉落随主场景保留在对应室内坐标，离屋不会自动收进包。关闭 Play 后仍按原规则恢复初态，运行状态尚不落盘。
