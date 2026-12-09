# Step11 NPC行走映射

先检查原图顶部四行小角色，未将表情、肖像、动作道具帧当Walk。4人分别使用Lewis、Marnie、Jas第一装扮与x192蓝帽装扮。没有镜像、重绘或改旧PNG/meta/Step10肖像。

坐标均以原图左上为原点。每格16×32，PPU16，Pivot=(.5,0)即(8,0)，Scale1。Down/Right/Up/Left沿用工程方向0/1/2/3。每行4帧，Idle用第0帧；Walk以7FPS循环，Inspector可改。重复的休止姿态照原图保留；distinct为逐像素唯一帧数，不把重复帧冒充新绘制帧。

|NPC|源图|方向|四帧矩形(x,y,w,h)|不同帧数|
|---|---|---|---|---|
|Grandpa|Lewis.png|Down|(0, 0, 16, 32), (16, 0, 16, 32), (32, 0, 16, 32), (48, 0, 16, 32)|4|
|Grandpa|Lewis.png|Right|(0, 32, 16, 32), (16, 32, 16, 32), (32, 32, 16, 32), (48, 32, 16, 32)|4|
|Grandpa|Lewis.png|Up|(0, 64, 16, 32), (16, 64, 16, 32), (32, 64, 16, 32), (48, 64, 16, 32)|4|
|Grandpa|Lewis.png|Left|(0, 96, 16, 32), (16, 96, 16, 32), (32, 96, 16, 32), (48, 96, 16, 32)|4|
|Grandma|Marnie.png|Down|(0, 0, 16, 32), (16, 0, 16, 32), (32, 0, 16, 32), (48, 0, 16, 32)|4|
|Grandma|Marnie.png|Right|(0, 32, 16, 32), (16, 32, 16, 32), (32, 32, 16, 32), (48, 32, 16, 32)|3|
|Grandma|Marnie.png|Up|(0, 64, 16, 32), (16, 64, 16, 32), (32, 64, 16, 32), (48, 64, 16, 32)|4|
|Grandma|Marnie.png|Left|(0, 96, 16, 32), (16, 96, 16, 32), (32, 96, 16, 32), (48, 96, 16, 32)|3|
|GranddaughterA|Jas.png|Down|(0, 0, 16, 32), (16, 0, 16, 32), (32, 0, 16, 32), (48, 0, 16, 32)|3|
|GranddaughterA|Jas.png|Right|(0, 32, 16, 32), (16, 32, 16, 32), (32, 32, 16, 32), (48, 32, 16, 32)|4|
|GranddaughterA|Jas.png|Up|(0, 64, 16, 32), (16, 64, 16, 32), (32, 64, 16, 32), (48, 64, 16, 32)|3|
|GranddaughterA|Jas.png|Left|(0, 96, 16, 32), (16, 96, 16, 32), (32, 96, 16, 32), (48, 96, 16, 32)|4|
|GranddaughterB|Jas.png|Down|(192, 0, 16, 32), (208, 0, 16, 32), (224, 0, 16, 32), (240, 0, 16, 32)|3|
|GranddaughterB|Jas.png|Right|(192, 32, 16, 32), (208, 32, 16, 32), (224, 32, 16, 32), (240, 32, 16, 32)|3|
|GranddaughterB|Jas.png|Up|(192, 64, 16, 32), (208, 64, 16, 32), (224, 64, 16, 32), (240, 64, 16, 32)|3|
|GranddaughterB|Jas.png|Left|(192, 96, 16, 32), (208, 96, 16, 32), (224, 96, 16, 32), (240, 96, 16, 32)|3|

64张派生PNG位于Assets/Art/NPC/Step11/{NPC}/{Direction}_{0..3}.png。原像素/原图SHA256/alpha底边详表在Assets/Editor/Step11/animation_map.json。可复现脚本Tools/Step11/prepare_art.py；[实际帧预览](NPC_WALK_PREVIEW.png)。

使用NpcScheduleMover内的Sprite数组直接驱动原SpriteRenderer，不额外添加Animator/AnimationClip或第二套动画播放器。原场景Edit状态仍保留原NPC静态Sprite，Play时才逐帧换图。所有方向均有独立原图Walk相位，没有静态占位方向。两位孙女是项目设定，非素材作者原始双人物身份。

原32像素格底边作共同脚底锚点，不按发饰/每帧Alpha包围盒重设Pivot。步伐源画在格内有细小摆动；不使用Transform上下抖动模拟走路。实际Game方向与脚底排序另在Play报告中验证；独立构建和连续人工观感未验证。
