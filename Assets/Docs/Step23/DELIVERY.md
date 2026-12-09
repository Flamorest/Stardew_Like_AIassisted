# Step23 交付

运行Peninsula_Game原场景；Windows为Builds/Step23-Windows/Step23.exe。剑/镐在原鱼店Buy；快捷栏1–8选择，左键使用。农舍东北MINE入口E，E楼梯逐层到5F完成或入口E回农场，HP0回农舍门前。F5/F9沿原单槽。

新增Scripts/Mine五文件、Editor/Step23原生Setup/150地图检查、Art/Mine/Step23的48裁切图、Data/Mine/Step23四主题Tile、一个Mine_Interior场景、四Item。Prefab/Items的四加工机仅换视觉；新增入口与玩家剑显示/战斗组件。修改InteriorRoom/InteriorTransition、PlayerToolController、PlayerInteraction、SaveData/SaveSystem。原动画/五室内与NPC/动物脚本不改。

Inspector调参：Mine_Interior场景MineLevel的fixedSeed、mapWidth44–48/mapHeight28–32、floors与themes；原Player上的PlayerCombat调剑damage/cooldown/immunity。HP固定学习版100；怪感知/蓄力/冲刺参数在MineEnemy状态代码集中。更多尺寸需同步SaveRoom边界与校验，不提供中途更换生成版本迁移。

人工建议：

1. 从正常农场走到新入口，确认旧屋/田/道路仍好走。
2. 商店买剑/镐，四向普通挥剑、工具切换、UI屏蔽。
3. 四机器旧档加载与新放置，确认候选织布机辨识度。
4. 五层自由探索，近身/冲刺/蓄力三类敌人手感与墙碰撞。
5. 满包时掉落保留在地面，及时拾取后再切层。
6. 受伤、失败返回与HP恢复，不丢背包金币。
7. 洞内F5→退出→F9，重复加载检查已挖/已杀和掉落。
8. 小窗口阅读、声音和长时间难度仍待人工验收。

最终入口：(35.5,71.5)，农舍东北草地，木梁门与MINE标识。
