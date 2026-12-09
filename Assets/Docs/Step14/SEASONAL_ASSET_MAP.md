# Step14 四季精确素材映射

先核对12张季节源图和 Trees/Bushes 原图，再逐件目视检查。下表为实际使用裁切，左上像素原点，右/下不含。所有76张派生图为源 RGBA 直接裁切，无重绘、无缩放、无去背景；PPU16、Point、无压缩、无Mipmap、FullRect，保留透明边缘。Pivot使用原Step00数值，脚底与原Sprite对齐；不改Transform、Collider或排序。无AI/占位素材。

源图实际尺寸（四季同组均一致）：Outdoors 656×1664、Beach 272×496、Pelican Town 512×1152；Trees 486×1280、Bushes 128×352。已检查透明背景与所用构件完整轮廓；冬树栏偏移及夏松空栏按下表单独处理。

![四列实际切片预览](SEASONAL_PREVIEW.png)

|原Sprite / Tile|季节|源图|左上(x,y,w,h)|Pivot|说明|
|---|---|---|---|---|---|
|Grass|Spring|Assets/素材/Outdoors (Spring).png|(0, 112, 16, 16)|[0.5, 0.5]|verified corresponding part|
|Grass|Summer|Assets/素材/Outdoors (Summer).png|(0, 112, 16, 16)|[0.5, 0.5]|verified corresponding part|
|Grass|Fall|Assets/素材/Outdoors (Fall).png|(0, 112, 16, 16)|[0.5, 0.5]|verified corresponding part|
|Grass|Winter|Assets/素材/Outdoors (Winter).png|(0, 112, 16, 16)|[0.5, 0.5]|verified corresponding part|
|GrassVariant|Spring|Assets/素材/Outdoors (Spring).png|(0, 208, 16, 16)|[0.5, 0.5]|verified corresponding part|
|GrassVariant|Summer|Assets/素材/Outdoors (Summer).png|(0, 208, 16, 16)|[0.5, 0.5]|verified corresponding part|
|GrassVariant|Fall|Assets/素材/Outdoors (Fall).png|(0, 208, 16, 16)|[0.5, 0.5]|verified corresponding part|
|GrassVariant|Winter|Assets/素材/Outdoors (Winter).png|(0, 208, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathNW|Spring|Assets/素材/Outdoors (Spring).png|(0, 128, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathNW|Summer|Assets/素材/Outdoors (Summer).png|(0, 128, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathNW|Fall|Assets/素材/Outdoors (Fall).png|(0, 128, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathNW|Winter|Assets/素材/Outdoors (Winter).png|(0, 128, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathN|Spring|Assets/素材/Outdoors (Spring).png|(16, 128, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathN|Summer|Assets/素材/Outdoors (Summer).png|(16, 128, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathN|Fall|Assets/素材/Outdoors (Fall).png|(16, 128, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathN|Winter|Assets/素材/Outdoors (Winter).png|(16, 128, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathNE|Spring|Assets/素材/Outdoors (Spring).png|(32, 128, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathNE|Summer|Assets/素材/Outdoors (Summer).png|(32, 128, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathNE|Fall|Assets/素材/Outdoors (Fall).png|(32, 128, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathNE|Winter|Assets/素材/Outdoors (Winter).png|(32, 128, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathW|Spring|Assets/素材/Outdoors (Spring).png|(0, 144, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathW|Summer|Assets/素材/Outdoors (Summer).png|(0, 144, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathW|Fall|Assets/素材/Outdoors (Fall).png|(0, 144, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathW|Winter|Assets/素材/Outdoors (Winter).png|(0, 144, 16, 16)|[0.5, 0.5]|verified corresponding part|
|Path|Spring|Assets/素材/Outdoors (Spring).png|(16, 144, 16, 16)|[0.5, 0.5]|verified corresponding part|
|Path|Summer|Assets/素材/Outdoors (Summer).png|(16, 144, 16, 16)|[0.5, 0.5]|verified corresponding part|
|Path|Fall|Assets/素材/Outdoors (Fall).png|(16, 144, 16, 16)|[0.5, 0.5]|verified corresponding part|
|Path|Winter|Assets/素材/Outdoors (Winter).png|(16, 144, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathE|Spring|Assets/素材/Outdoors (Spring).png|(32, 144, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathE|Summer|Assets/素材/Outdoors (Summer).png|(32, 144, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathE|Fall|Assets/素材/Outdoors (Fall).png|(32, 144, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathE|Winter|Assets/素材/Outdoors (Winter).png|(32, 144, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathSW|Spring|Assets/素材/Outdoors (Spring).png|(0, 160, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathSW|Summer|Assets/素材/Outdoors (Summer).png|(0, 160, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathSW|Fall|Assets/素材/Outdoors (Fall).png|(0, 160, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathSW|Winter|Assets/素材/Outdoors (Winter).png|(0, 160, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathS|Spring|Assets/素材/Outdoors (Spring).png|(16, 160, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathS|Summer|Assets/素材/Outdoors (Summer).png|(16, 160, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathS|Fall|Assets/素材/Outdoors (Fall).png|(16, 160, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathS|Winter|Assets/素材/Outdoors (Winter).png|(16, 160, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathSE|Spring|Assets/素材/Outdoors (Spring).png|(32, 160, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathSE|Summer|Assets/素材/Outdoors (Summer).png|(32, 160, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathSE|Fall|Assets/素材/Outdoors (Fall).png|(32, 160, 16, 16)|[0.5, 0.5]|verified corresponding part|
|PathSE|Winter|Assets/素材/Outdoors (Winter).png|(32, 160, 16, 16)|[0.5, 0.5]|verified corresponding part|
|Oak|Spring|Assets/素材/Trees.png|(0, 0, 48, 96)|[0.5, 0.125]|verified corresponding part|
|Oak|Summer|Assets/素材/Trees.png|(144, 0, 48, 96)|[0.5, 0.125]|verified corresponding part|
|Oak|Fall|Assets/素材/Trees.png|(288, 0, 48, 96)|[0.5, 0.125]|verified corresponding part|
|Oak|Winter|Assets/素材/Trees.png|(438, 0, 48, 96)|[0.5, 0.125]|verified corresponding part|
|OakStump|Spring|Assets/素材/Trees.png|(32, 96, 16, 32)|[0.5, 0]|verified corresponding part|
|OakStump|Summer|Assets/素材/Trees.png|(176, 96, 16, 32)|[0.5, 0]|verified corresponding part|
|OakStump|Fall|Assets/素材/Trees.png|(320, 96, 16, 32)|[0.5, 0]|verified corresponding part|
|OakStump|Winter|Assets/素材/Trees.png|(470, 96, 16, 32)|[0.5, 0]|verified corresponding part|
|Pine|Spring|Assets/素材/Trees.png|(0, 320, 48, 96)|[0.5, 0.08333333333333333]|verified corresponding part|
|Pine|Summer|Assets/素材/Trees.png|(0, 320, 48, 96)|[0.5, 0.08333333333333333]|summer pine slot empty; retain the original spring pine/stump, no invented art|
|Pine|Fall|Assets/素材/Trees.png|(288, 320, 48, 96)|[0.5, 0.08333333333333333]|verified corresponding part|
|Pine|Winter|Assets/素材/Trees.png|(438, 320, 48, 96)|[0.5, 0.08333333333333333]|verified corresponding part|
|PineStump|Spring|Assets/素材/Trees.png|(32, 416, 16, 32)|[0.5, 0]|verified corresponding part|
|PineStump|Summer|Assets/素材/Trees.png|(32, 416, 16, 32)|[0.5, 0]|summer pine slot empty; retain the original spring pine/stump, no invented art|
|PineStump|Fall|Assets/素材/Trees.png|(320, 416, 16, 32)|[0.5, 0]|verified corresponding part|
|PineStump|Winter|Assets/素材/Trees.png|(470, 416, 16, 32)|[0.5, 0]|verified corresponding part|
|Bush|Spring|Assets/素材/Bushes.png|(0, 96, 32, 32)|[0.5, 0.125]|verified corresponding part|
|Bush|Summer|Assets/素材/Bushes.png|(32, 96, 32, 32)|[0.5, 0.125]|verified corresponding part|
|Bush|Fall|Assets/素材/Bushes.png|(64, 96, 32, 32)|[0.5, 0.125]|verified corresponding part|
|Bush|Winter|Assets/素材/Bushes.png|(96, 96, 32, 32)|[0.5, 0.125]|verified corresponding part|
|Farmhouse|Spring|Assets/素材/Pelican Town (Spring).png|(0, 0, 128, 144)|[0.5, 0.027777778]|verified corresponding part|
|Farmhouse|Summer|Assets/素材/Pelican Town (Summer).png|(0, 0, 128, 144)|[0.5, 0.027777778]|verified corresponding part|
|Farmhouse|Fall|Assets/素材/Pelican Town (Fall).png|(0, 0, 128, 144)|[0.5, 0.027777778]|verified corresponding part|
|Farmhouse|Winter|Assets/素材/Pelican Town (Winter).png|(0, 0, 128, 144)|[0.5, 0.027777778]|verified corresponding part|
|BeachHome|Spring|Assets/素材/Beach (Spring).png|(0, 192, 80, 112)|[0.5, 0.035714286]|verified corresponding part|
|BeachHome|Summer|Assets/素材/Beach (Summer).png|(0, 192, 80, 112)|[0.5, 0.035714286]|verified corresponding part|
|BeachHome|Fall|Assets/素材/Beach (Fall).png|(0, 192, 80, 112)|[0.5, 0.035714286]|verified corresponding part|
|BeachHome|Winter|Assets/素材/Beach (Winter).png|(0, 192, 80, 112)|[0.5, 0.035714286]|verified corresponding part|
|FishShop|Spring|Assets/素材/Beach (Spring).png|(0, 336, 160, 160)|[0.5, 0.025]|verified corresponding part|
|FishShop|Summer|Assets/素材/Beach (Summer).png|(0, 336, 160, 160)|[0.5, 0.025]|verified corresponding part|
|FishShop|Fall|Assets/素材/Beach (Fall).png|(0, 336, 160, 160)|[0.5, 0.025]|verified corresponding part|
|FishShop|Winter|Assets/素材/Beach (Winter).png|(0, 336, 160, 160)|[0.5, 0.025]|verified corresponding part|

实际接线：Ground / Paths 两张既有Tilemap中的11类地表Tile；原场景Oak/Pine及初始树桩、Bush、三栋建筑的显式SpriteRenderer引用。Tile颜色/变换/flags/格子坐标保持，农田上层干湿Tile与Crop不映射。所有Tile colliderType复制原Tile；原地形深水碰撞完全不改。树干原Collider为.75×.55、offset(0,.15)，倒树桩沿用资源系统.65×.5；初始桩不会被赋予第二个树桩阶段。Bush、房屋的原Collider和门站位均保留。

Trees冬季完整48px树冠位于x438（不是x432）；冬季桩x470。四季树脚Pivot及透明高度不变。夏季松树对应栏为空，明确保留春季松树/桩；秋松与冬雪松有真实源变化。Bush同一行四个32px完整轮廓分别暗绿、花、黄绿、蓝绿。海水/浅水/Surf岸线/沙地/Board码头、Weed/石矿/礁石/箱/栅栏/告示牌未映射，保留原样，避免无根据的夏季海滩物件替换与海岸错位；未宣称全部源资源自动季节化。
