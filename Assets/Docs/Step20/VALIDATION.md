# Step20 验证事实

Unity6000.3.6f1，.s20独立Assets/Packages/ProjectSettings副本。API与Input System键鼠/uGUI、原Physics2D和独立Windows进程分开记录。测试玩家站位/日界API、后段Hay/金币/满包夹具均在原报告标明；未覆盖正式LocalLow存档。截图是实际Game View/独立游戏，不是绘制界面。

|验收项|状态|证据|
|---|---|---|
|四类免费初始/购买/不足金币/容量|PASS|Play / Boundary|
|两建筑门与两个室内/返回|PASS|Play|
|原帧/成长/成年牛/白牛/剪毛|PASS|预览 / Play / Boundary|
|有界自主游荡/水墙/栅栏改路|PASS|Play / Boundary|
|饲料库存独立/晚补/单日一次|PASS|Play / Boundary|
|缺料无成长生产/日结幂等|PASS|Boundary|
|四产品收取和原店出售|PASS|Play|
|羊毛3有效日再生/满包保留|PASS|Play|
|晴雨雪/20:00同ID栖息地切换|PASS|Play / Boundary|
|幼年/成年/剪毛/白牛/室内外F9|PASS|Play / Boundary|
|解锁前位置/业务精确/无重放日界|PASS|Boundary|
|旧档空动物/原完整业务/重复F9|PASS|Play / PlacementRegression|
|原箱台/农业/钓鱼/建造/NPC A*|PASS|原回归与NpcRegression|
|独立槽保护正式存档|PASS|所有harness与Windows显式参数|

|Windows非Development实测|PASS|Build.txt / WindowsWrite.txt / WindowsRead.txt|
|人工长时间连续游玩/听感|NOT TESTED|自动化不代替人工|

最终计数：{"Play": 58, "Boundary": 42, "PlacementRegression": 42, "FishingRegression": 83, "NpcRegression": 40}；Windows 28，总计 **293**。只统计最终通过运行；检查失败历史保留在First/Second/Third/FourthPass与Compile日志。

首轮修正：按钮bool方法不能直接作UnityAction；测试不能调用InventorySlots内部通知；进食目标最初共点，改为不同站位；照顾夹具必须进入动物实际所在房间，不能在室外传到室内坐标；JsonUtility缺省嵌套引用会生成全零对象，旧档需按空集合规则归一化；购买后应保留市场面板。旧钓鱼快照比较新增动物后会捕获正常恢复后位移，改为像NPC一样排除瞬时位置，动物精确位置在恢复通知解锁前单独验证，业务字段仍全量比较。

动态栅栏夹具只临时改鸡活动区到原Step18合法区，实际B/左键放、动物保持同目标改道、原Remove恢复；正常鸡舍/畜棚围栏不天然与建造区相交。没有扩大CanPlace规则。

环境：Editor后台SearchInit ArgumentOutOfRange/TLS日志与项目业务异常区分记录；不修改License/Hub/系统.NET。最终编译/业务异常状态以各完成标记、Final.log和Audit.json为准。

截图：Buildings、CoopInterior、BarnInterior、MilkCollected、Sheared、BarnAnimalsRain、AnimalFenceDetour及Windows实际画面。原主角/工具/钓鱼动画、四NPC及三室内字节保护，精确哈希见Logs/Step20/Audit.json与Export.json。
