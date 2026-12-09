# Step16 自动化贯通游玩

真实Input System键鼠、uGUI和物理；不是人工试玩。默认新场景300G/空包开始。唯一初始玩法夹具：四工具（现有商店没有售卖工具）及secondsPerTick=10防止长路线过快跨日。NPC喜爱蓝莓和随机纤维不足若使用补充，将逐项明记。没有远程传送或API成长/推进日期；床边E跨日。存档仅Logs/Step16-ContinuousFixture。

- PASS: Default new game: 300G, empty 24 slots, Spring1, original4NPC [frame 112]
- PASS: Physical outdoor route + E enters BeachShop_Interior [frame 13484]
- PASS: E opens original counter ShopUI [frame 15060]
- PASS: uGUI buys5 parsnip seeds for100G [frame 15241]
- PASS: South E exits BeachShop_Interior [frame 17121]
- PASS: Real hoe/plant/water cell 39 [frame 30520]
- PASS: Real hoe/plant/water cell 40 [frame 33073]
- PASS: Real hoe/plant/water cell 41 [frame 35717]
- PASS: Real hoe/plant/water cell 42 [frame 38352]
- PASS: Real hoe/plant/water cell 43 [frame 41016]
- PASS: Physical outdoor route + E enters Farmhouse_Interior [frame 44444]
- PASS: Real bedside E advances exactly one day and autosaves [frame 46197]
- PASS: South E exits Farmhouse_Interior [frame 47717]
- PASS: Normal bed growth step 1 [frame 47717]
- PASS: Physical outdoor route + E enters Farmhouse_Interior [frame 48185]
- PASS: Real bedside E advances exactly one day and autosaves [frame 49957]
- PASS: South E exits Farmhouse_Interior [frame 51438]
- PASS: Normal bed growth step 2 [frame 51438]
- PASS: Physical outdoor route + E enters Farmhouse_Interior [frame 61831]
- PASS: Real bedside E advances exactly one day and autosaves [frame 63618]
- PASS: South E exits Farmhouse_Interior [frame 65186]
- PASS: Normal bed growth step 3 [frame 65186]
- PASS: Physical outdoor route + E enters Farmhouse_Interior [frame 75663]
- PASS: Real bedside E advances exactly one day and autosaves [frame 77379]
- PASS: South E exits Farmhouse_Interior [frame 78911]
- PASS: Normal bed growth step 4 [frame 78911]
- PASS: Empty hand harvest and physics pickup5 mature parsnips [frame 87032]
- PASS: Physical outdoor route + E enters BeachShop_Interior [frame 97969]
- PASS: E opens original counter ShopUI [frame 99565]
- PASS: Actual grown produce sale credits35G once [frame 99949]
- PASS: South E exits BeachShop_Interior [frame 101879]
- PASS: Actual gathering / dropped pickup Pine [frame 108269]
- PASS: Actual gathering / dropped pickup Pine [frame 113421]
- PASS: Actual gathering / dropped pickup Stone [frame 115110]
- PASS: Actual gathering / dropped pickup Stone [frame 118246]
- PASS: Actual gathering / dropped pickup Weed [frame 119909]
- PASS: Actual gathering / dropped pickup Weed [frame 122846]
- PASS: Actual gathering / dropped pickup Weed [frame 126825]
- PASS: Actual gathering / dropped pickup Weed [frame 129615]
- PASS: Actual gathering / dropped pickup Weed [frame 132463]
- PASS: Actual gathering / dropped pickup Weed [frame 138330]
- PASS: Actual gathering / dropped pickup Weed [frame 141039]

FIXTURE: random/finite reachable fiber shortfall supplied 2 after real gathering; not counted as gathered.

- PASS: Shift click stores wood in chest_beach [frame 149094]
- PASS: Shift click withdraws exact stack chest_beach [frame 149398]
- PASS: Shift click stores wood in chest_farm [frame 163096]
- PASS: Shift click withdraws exact stack chest_farm [frame 163392]
- PASS: Workbench uGUI wood3 -> plank1 [frame 166071]
- PASS: Workbench uGUI fiber12 -> rope3 [frame 166776]
- PASS: Physical approach / E talks to grandpa [frame 176941]
- PASS: Dialogue branch 0 [frame 177121]
- PASS: Liked gift +10 and daily lock 0 [frame 177483]
- PASS: Original giver quest accept repair_pier [frame 177664]
- PASS: Quest reward commits once repair_pier [frame 177844]
- PASS: Physical approach / E talks to grandma [frame 179026]
- PASS: Dialogue branch 1 [frame 179205]
- PASS: Liked gift +10 and daily lock 1 [frame 179561]
- PASS: Original giver quest accept family_dinner [frame 179742]
- PASS: Quest reward commits once family_dinner [frame 179923]

FIXTURE: one Spring-unobtainable blueberry for granddaughter A liked-gift branch.

- PASS: Physical approach / E talks to granddaughter_a [frame 181371]
- PASS: Dialogue branch 2 [frame 181550]
- PASS: Liked gift +10 and daily lock 2 [frame 181909]
- PASS: Original giver quest accept forest_trip [frame 182089]
- PASS: Actual forest trigger after accept [frame 190320]
- PASS: Physical approach / E talks to granddaughter_a [frame 198621]
- PASS: Quest reward commits once forest_trip [frame 198801]
- PASS: Physical approach / E talks to granddaughter_b [frame 201140]
- PASS: Dialogue branch 3 [frame 201320]
- PASS: Liked gift +10 and daily lock 3 [frame 201674]
- PASS: Original giver quest accept little_crafter [frame 201854]
- PASS: Quest reward commits once little_crafter [frame 202036]
- PASS: All four completed, exact290G total rewards [frame 202160]
- PASS: Physical outdoor route + E enters BeachFamily_Interior [frame 203150]
- PASS: Family living/dining and both rear bedrooms physically reachable [frame 214026]
- PASS: South E exits BeachFamily_Interior [frame 217769]
- PASS: J shows4 completed rows [frame 217890]
- PASS: Actual F5 writes isolated v1 [frame 218274]
- PASS: F9 restores coins/all quests/inventory and releases input [frame 218516]
- PASS: Repeat F9 no duplicated drops/rewards/weather [frame 218638]
- PASS: WASD works after load [frame 218758]
- PASS: Successful sound event playback occurred / exactly2 Sources [frame 218758]

## 范围与补充证据

80 PASS的最后一次从新游戏连续运行，最终Spring1年5日09:50、525G、四任务Completed。初始4工具，时钟只放慢；实际七处草后补2纤维、喜爱分支补1蓝莓。4次床E成长，真实种收5株/出售1株、物理采集/两箱/制作/森林触发/四人交流全部贯通。不是人工试玩。

F5后钱包-7为API扰动，G当前格可能空，不作为真实消费的证据；真实交易在贯通及Release另有精确核对。资源HP、全部库存、SilentLoad事件、四季、Busy及六面板屏蔽见VALIDATION的独立夹具段。

Windows Release实际退出/重启：Step16-WindowsWrite.txt的5个断言和Read.txt的12个断言均通过。第二进程先确认300G/空包再F9回农舍，之后WASD/南门E/鱼店柜台买种子-20G/锄地播种/Rain湿润/NPC话题/J/F5通过；摆位/1234G/Rain/工具种子为明确测试夹具，不计作自然经营。

![Release实际农舍保存](Release-Write.png)

![Release重新加载后继续经营](Release-Read.png)

所有文件路径Logs/Step16-WindowsFixture；正式存档未写。人工听音/长时人工/其他机器NOT TESTED。
