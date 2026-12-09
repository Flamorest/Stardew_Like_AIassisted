# 九鱼与鱼竿素材映射

均为原图RGBA精确裁切，无AI、无缩放/重绘。图集坐标左上原点，PPU16、Point、无压缩/无Mipmap、Pivot中心。源PNG/meta不修改。名称是游戏内暂名，并非可靠物种分类；游戏使用英文名以适配原LegacyRuntime字体。

tools2顶部四种鱼竿的第一种原木/竹木色款为(128,0,16,16)，不选后续绿色/粉色/蓝色升级变体。九鱼来自普通横向鱼形，未用珊瑚、贝、海草或螃蟹。淡水池为中央原池塘，不新造河流。

![实际生产图标](FISH_ICON_PREVIEW.png)

|Item ID|显示名|源|左上x,y,w,h|水域|价格G|难度/行为|
|---|---|---|---|---|---|---|
|fish_sea_blue|Bluefin|Assets/素材/Aquarium Fishes.png|[27, 7, 18, 11]|Sea|25|Easy / Steady|
|fish_sea_silver|Silver Scale|Assets/素材/Aquarium Fishes.png|[194, 5, 21, 13]|Sea|35|Easy / Steady|
|fish_sea_gold|Golden Stripe|Assets/素材/Aquarium Fishes.png|[217, 7, 21, 12]|Sea|45|Medium / Endurance|
|fish_sea_orange|Orangefin|Assets/素材/Aquarium Fishes.png|[170, 6, 20, 14]|Sea|60|Medium / Sprint|
|fish_sea_red|Redtail|Assets/素材/Aquarium Fishes.png|[363, 6, 19, 13]|Sea|80|Hard / Sprint|
|fish_sea_purple|Violet Fish|Assets/素材/Aquarium Fishes.png|[387, 6, 18, 11]|Sea|120|Hard / Endurance|
|fish_fresh_brown|Brown Riverfish|Assets/素材/Aquarium Fishes.png|[147, 6, 18, 13]|Freshwater|20|Easy / Steady|
|fish_fresh_green|Green Streamfish|Assets/素材/Aquarium Fishes.png|[121, 5, 21, 13]|Freshwater|35|Medium / Sprint|
|fish_fresh_jade|Jadefin|Assets/素材/Aquarium Fishes.png|[171, 101, 21, 12]|Freshwater|60|Hard / Endurance|
|fishing_rod|Wooden Rod|Assets/素材/tools2.png|[128, 0, 16, 16]|None|100| / |

鱼maxStack99；竿maxStack1、ToolKind.FishingRod追加为5，旧0–4数值保留。原店追加竿100G买入（不回收）和九鱼只卖；旧16商品顺序/价格不变。SaveSystem.items扩为31，旧21原ID/SO保留，SaveData v1无新字段。

复用Step16两个AudioSource：Cast→Water，Bite→Pickup，Caught→Success，Failed→Mine；均为此前原创WAV，不新增音频管理器或版权素材。世界浮漂为两段红/白像素LineRenderer和细鱼线，无复杂绳物理。
