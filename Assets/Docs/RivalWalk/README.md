# Rival 行走替换

仅用Rival.png左侧前四列/前四行女角色，源512×640 RGBA、4倍像素图。行顺序下/右/上/左，第五行表情与右侧男角色未使用。无重绘、补帧或AI。

保持原16个Walk PNG路径和meta身份；4 Walk Clip、4 Idle Clip及整个Controller不改。Walk8fps，0→1→2→3循环；Idle引用各方向0帧。工具/钓鱼160张帧与全部Clip、场景、玩家Transform/Collider/PPU均不改。

先无损还原16×32逻辑像素，再Nearest11倍→176×352，等价源图×2.75；统一放640×640透明画布(232,128)，脚底源(32,128)对齐输出左上(320,480)，Unity Pivot(320,160)，180PPU。源身体23逻辑像素→253px，约1.406世界单位；同一倍率保留原图自然的头部起伏，脚底不漂移。

![四方向正式帧](Rival-Walk-Frames.png)

![8fps序列](Rival-Walk.gif)

|正式Sprite|源左上(x,y,w,h)|
|---|---|
|Walk_Down_0|[0, 0, 64, 128]|
|Walk_Down_1|[64, 0, 64, 128]|
|Walk_Down_2|[128, 0, 64, 128]|
|Walk_Down_3|[192, 0, 64, 128]|
|Walk_Right_0|[0, 128, 64, 128]|
|Walk_Right_1|[64, 128, 64, 128]|
|Walk_Right_2|[128, 128, 64, 128]|
|Walk_Right_3|[192, 128, 64, 128]|
|Walk_Up_0|[0, 256, 64, 128]|
|Walk_Up_1|[64, 256, 64, 128]|
|Walk_Up_2|[128, 256, 64, 128]|
|Walk_Up_3|[192, 256, 64, 128]|
|Walk_Left_0|[0, 384, 64, 128]|
|Walk_Left_1|[64, 384, 64, 128]|
|Walk_Left_2|[128, 384, 64, 128]|
|Walk_Left_3|[192, 384, 64, 128]|

机器可读坐标/输入输出SHA：根目录Tools/RivalWalk/walk_map.json。旧16张帧备份于Logs/RivalWalk/Before。Step17原映射/预览是上一次交付的历史快照，本次行走以此文档为准。重新执行Step17全量美术切片会还原其旧Walk；如需重做应最后运行Tools/RivalWalk/prepare_walk.py。

验证结果在VALIDATION.md；工具和钓鱼由现有回归验证并另外对全部既有资产做SHA保护审计。人工试玩/听感：NOT TESTED。
