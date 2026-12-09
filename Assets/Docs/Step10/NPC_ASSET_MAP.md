# Step10 NPC 肖像来源

原图、原 meta、现存世界 Sprite/GUID 全部保留。原图中已有大头像，未使用角色站立帧充当肖像，也没有生成/重绘角色。现有自动 Sprite 切片部分跨两个表情或只含脸部；本步采用独立64×64派生PNG，避免修改原图meta和历史Sprite ID。

| 原图 / 实际尺寸 | 目标NPC / 派生图 | 左上原点像素矩形(x,y,w,h) | Unity底部原点矩形 |
|---|---|---|---|
| Assets/素材/Lewis.png / 448×256 | grandpa / Assets/Art/NPC/Step10/Grandpa.png | (64,64,64,64) | (64,128,64,64) |
| Assets/素材/Marnie.png / 576×288 | grandma / Assets/Art/NPC/Step10/Grandma.png | (64,96,64,64) | (64,128,64,64) |
| Assets/素材/Jas.png / 384×224 | granddaughter_a / Assets/Art/NPC/Step10/GranddaughterA.png | (64,32,64,64) | (64,128,64,64) |
| 同上 | granddaughter_b / Assets/Art/NPC/Step10/GranddaughterB.png | (256,32,64,64) | (256,128,64,64) |

四张均为第一张正常表情、保留原RGBA像素。Single Sprite、Pivot=(.5,.5)、64 PPU、Point、无压缩/无MipMap、FullRect、禁用自动PhysicsShape。UI显示128×128参考像素，实际491×262时约48×48屏幕像素；原世界角色PPU/脚底/Collider/排序不变。

四个名字是本项目设定；Lewis/Marnie/Jas是原图文件名。两位孙女使用Jas图的两种装扮（原图x0与x192的站立角色分别对应紫色装扮和蓝帽装扮），不代表原素材作者设定她们是两个人。原图大头像紫发饰上有绿色细节，按原像素保留。

可复现脚本：Tools/Step10/prepare_portraits.py（Pillow）。源图全览与4张裁切并排检查在 Logs/Step10-NPC-Sources.png、Step10-Portraits-Preview.png；导出审计再次逐像素对照源矩形，并核对原PNG/meta哈希。实际四人的Game对话截图另见本目录 Dialogue_*_Play.png。
