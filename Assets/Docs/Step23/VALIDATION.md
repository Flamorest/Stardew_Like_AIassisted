# 真实验证与未测项

Unity6000.3.6f1，.s23独立Assets/Packages/ProjectSettings副本。正式LocalLow不用于测试；PlayFixture/WindowsFixture在Logs/Step23，原加工回归在.s23/Logs/Step21/PlayFixture（结束前复制证据）。

Generation.txt：30固定Seed×5层=150组，包含完整地图/房间/实体指纹一致、入口/出口连通、岩石不堵主路、安全区与房间数量检查。Seed0五层逻辑概览另有PNG，四主题以实际GameView为准。未用单张地图冒充随机质量。

Play-write.txt及Windows-write/read.txt：正常场景注册、原店交易购剑/镐，真实E入洞、原镐动画接触破岩、原掉落自动入包、真实E推进五层、三类型FSM/剑动画击杀、无敌间隔、F5/F9、未拾取掉落数量、主动返回后同档恢复。Windows新进程恢复5F/HP75与破坏/击杀差异、重复F9无重复演员、第五层完成、死亡回农舍保留库存金币，并能重新进洞返回。

测试明确供应/夹具：暂停时钟、玩家站位、固定seed12345与隔离敌人目标/攻击样本间补HP；商店Buy调用原事务API。工具/剑左键、楼梯/入口E、F5/F9均真实Input System。不是人工连续试玩。ProcessingRegression复用原101项加工输入流程，只适配物品注册总数65，覆盖四机器新Sprite制作/放置/加工/取货/保存加载。Placement/Fishing/NpcRegression分别原箱台建造、钓鱼实际输入与真实半岛A* API；具体结果以完成标记和报告为准。

失败保留：首轮随机深层可能缺某敌类型，补深层保底后复跑150地图与战斗；首轮加工夹具只改Length65漏改Distinct61，改为65后重跑，未改原加工业务；源图候选以声明为准。入口初版被旧农舍屋顶影响辨识，最终仅移动新增入口和放大标识，旧屋不挪动。

后台Editor SearchInit ArgumentOutOfRange、Windows退出ComputeBuffer析构警告与业务异常分别记录；不宣称Console零警告，不修改License/Hub/.NET。最终编译/构建/导出保护看Build.txt/Final.log/Audit.json。

人工长期连续游玩、声音、四向姿态自然度与难度平衡NOT TESTED；已实现功能不以人工体验通过措辞替代。截图为实际Play/Windows（Theme1–5、PickaxeSwing、Sword方向、Combat、Restored、Loaded、FifthComplete、DeathReturn、Entrance），四机器对照和数据概览另标性质。
