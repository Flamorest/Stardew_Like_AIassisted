# Step20 exact source map

Coordinates are top-left pixels. Existing PNGs are never modified. All sprites Point / no compression / no mipmap / PPU16.

Animal rows: 16px Down0/Right1/Up2/Left3, four original frames each. 32px Down0/Right1/Up2; Left explicitly flips the Right row because no independent left walk row exists. Extra rows4+ are not used. Pivot (.5,.125) means foot reference14/28px from top. No generated interpolation or scaled calf substitute.

Product sheet arrived during audit after user supplied it. Confirmed cow_milk(256,112) is the plain M milk bottle, not the G goat bottle(64,288). hay(352,160) is the tied yellow hay bundle. No placeholder icons used.

|Sprite|Source|Rect top-left|Pivot|Flip|
|---|---|---|---|---|
|chick_Down_0|Assets/素材/Chick (Brown).png|[0, 0, 16, 16]|[0.5, 0.125]|False|
|chick_Down_1|Assets/素材/Chick (Brown).png|[16, 0, 16, 16]|[0.5, 0.125]|False|
|chick_Down_2|Assets/素材/Chick (Brown).png|[32, 0, 16, 16]|[0.5, 0.125]|False|
|chick_Down_3|Assets/素材/Chick (Brown).png|[48, 0, 16, 16]|[0.5, 0.125]|False|
|chick_Right_0|Assets/素材/Chick (Brown).png|[0, 16, 16, 16]|[0.5, 0.125]|False|
|chick_Right_1|Assets/素材/Chick (Brown).png|[16, 16, 16, 16]|[0.5, 0.125]|False|
|chick_Right_2|Assets/素材/Chick (Brown).png|[32, 16, 16, 16]|[0.5, 0.125]|False|
|chick_Right_3|Assets/素材/Chick (Brown).png|[48, 16, 16, 16]|[0.5, 0.125]|False|
|chick_Up_0|Assets/素材/Chick (Brown).png|[0, 32, 16, 16]|[0.5, 0.125]|False|
|chick_Up_1|Assets/素材/Chick (Brown).png|[16, 32, 16, 16]|[0.5, 0.125]|False|
|chick_Up_2|Assets/素材/Chick (Brown).png|[32, 32, 16, 16]|[0.5, 0.125]|False|
|chick_Up_3|Assets/素材/Chick (Brown).png|[48, 32, 16, 16]|[0.5, 0.125]|False|
|chick_Left_0|Assets/素材/Chick (Brown).png|[0, 48, 16, 16]|[0.5, 0.125]|False|
|chick_Left_1|Assets/素材/Chick (Brown).png|[16, 48, 16, 16]|[0.5, 0.125]|False|
|chick_Left_2|Assets/素材/Chick (Brown).png|[32, 48, 16, 16]|[0.5, 0.125]|False|
|chick_Left_3|Assets/素材/Chick (Brown).png|[48, 48, 16, 16]|[0.5, 0.125]|False|
|chicken_Down_0|Assets/素材/Chicken (Brown).png|[0, 0, 16, 16]|[0.5, 0.125]|False|
|chicken_Down_1|Assets/素材/Chicken (Brown).png|[16, 0, 16, 16]|[0.5, 0.125]|False|
|chicken_Down_2|Assets/素材/Chicken (Brown).png|[32, 0, 16, 16]|[0.5, 0.125]|False|
|chicken_Down_3|Assets/素材/Chicken (Brown).png|[48, 0, 16, 16]|[0.5, 0.125]|False|
|chicken_Right_0|Assets/素材/Chicken (Brown).png|[0, 16, 16, 16]|[0.5, 0.125]|False|
|chicken_Right_1|Assets/素材/Chicken (Brown).png|[16, 16, 16, 16]|[0.5, 0.125]|False|
|chicken_Right_2|Assets/素材/Chicken (Brown).png|[32, 16, 16, 16]|[0.5, 0.125]|False|
|chicken_Right_3|Assets/素材/Chicken (Brown).png|[48, 16, 16, 16]|[0.5, 0.125]|False|
|chicken_Up_0|Assets/素材/Chicken (Brown).png|[0, 32, 16, 16]|[0.5, 0.125]|False|
|chicken_Up_1|Assets/素材/Chicken (Brown).png|[16, 32, 16, 16]|[0.5, 0.125]|False|
|chicken_Up_2|Assets/素材/Chicken (Brown).png|[32, 32, 16, 16]|[0.5, 0.125]|False|
|chicken_Up_3|Assets/素材/Chicken (Brown).png|[48, 32, 16, 16]|[0.5, 0.125]|False|
|chicken_Left_0|Assets/素材/Chicken (Brown).png|[0, 48, 16, 16]|[0.5, 0.125]|False|
|chicken_Left_1|Assets/素材/Chicken (Brown).png|[16, 48, 16, 16]|[0.5, 0.125]|False|
|chicken_Left_2|Assets/素材/Chicken (Brown).png|[32, 48, 16, 16]|[0.5, 0.125]|False|
|chicken_Left_3|Assets/素材/Chicken (Brown).png|[48, 48, 16, 16]|[0.5, 0.125]|False|
|cow_brown_Down_0|Assets/素材/Cow (Brown).png|[0, 0, 32, 32]|[0.5, 0.125]|False|
|cow_brown_Down_1|Assets/素材/Cow (Brown).png|[32, 0, 32, 32]|[0.5, 0.125]|False|
|cow_brown_Down_2|Assets/素材/Cow (Brown).png|[64, 0, 32, 32]|[0.5, 0.125]|False|
|cow_brown_Down_3|Assets/素材/Cow (Brown).png|[96, 0, 32, 32]|[0.5, 0.125]|False|
|cow_brown_Right_0|Assets/素材/Cow (Brown).png|[0, 32, 32, 32]|[0.5, 0.125]|False|
|cow_brown_Right_1|Assets/素材/Cow (Brown).png|[32, 32, 32, 32]|[0.5, 0.125]|False|
|cow_brown_Right_2|Assets/素材/Cow (Brown).png|[64, 32, 32, 32]|[0.5, 0.125]|False|
|cow_brown_Right_3|Assets/素材/Cow (Brown).png|[96, 32, 32, 32]|[0.5, 0.125]|False|
|cow_brown_Up_0|Assets/素材/Cow (Brown).png|[0, 64, 32, 32]|[0.5, 0.125]|False|
|cow_brown_Up_1|Assets/素材/Cow (Brown).png|[32, 64, 32, 32]|[0.5, 0.125]|False|
|cow_brown_Up_2|Assets/素材/Cow (Brown).png|[64, 64, 32, 32]|[0.5, 0.125]|False|
|cow_brown_Up_3|Assets/素材/Cow (Brown).png|[96, 64, 32, 32]|[0.5, 0.125]|False|
|cow_brown_Left_0|Assets/素材/Cow (Brown).png|[0, 32, 32, 32]|[0.5, 0.125]|True|
|cow_brown_Left_1|Assets/素材/Cow (Brown).png|[32, 32, 32, 32]|[0.5, 0.125]|True|
|cow_brown_Left_2|Assets/素材/Cow (Brown).png|[64, 32, 32, 32]|[0.5, 0.125]|True|
|cow_brown_Left_3|Assets/素材/Cow (Brown).png|[96, 32, 32, 32]|[0.5, 0.125]|True|
|cow_white_Down_0|Assets/素材/Cow (White).png|[0, 0, 32, 32]|[0.5, 0.125]|False|
|cow_white_Down_1|Assets/素材/Cow (White).png|[32, 0, 32, 32]|[0.5, 0.125]|False|
|cow_white_Down_2|Assets/素材/Cow (White).png|[64, 0, 32, 32]|[0.5, 0.125]|False|
|cow_white_Down_3|Assets/素材/Cow (White).png|[96, 0, 32, 32]|[0.5, 0.125]|False|
|cow_white_Right_0|Assets/素材/Cow (White).png|[0, 32, 32, 32]|[0.5, 0.125]|False|
|cow_white_Right_1|Assets/素材/Cow (White).png|[32, 32, 32, 32]|[0.5, 0.125]|False|
|cow_white_Right_2|Assets/素材/Cow (White).png|[64, 32, 32, 32]|[0.5, 0.125]|False|
|cow_white_Right_3|Assets/素材/Cow (White).png|[96, 32, 32, 32]|[0.5, 0.125]|False|
|cow_white_Up_0|Assets/素材/Cow (White).png|[0, 64, 32, 32]|[0.5, 0.125]|False|
|cow_white_Up_1|Assets/素材/Cow (White).png|[32, 64, 32, 32]|[0.5, 0.125]|False|
|cow_white_Up_2|Assets/素材/Cow (White).png|[64, 64, 32, 32]|[0.5, 0.125]|False|
|cow_white_Up_3|Assets/素材/Cow (White).png|[96, 64, 32, 32]|[0.5, 0.125]|False|
|cow_white_Left_0|Assets/素材/Cow (White).png|[0, 32, 32, 32]|[0.5, 0.125]|True|
|cow_white_Left_1|Assets/素材/Cow (White).png|[32, 32, 32, 32]|[0.5, 0.125]|True|
|cow_white_Left_2|Assets/素材/Cow (White).png|[64, 32, 32, 32]|[0.5, 0.125]|True|
|cow_white_Left_3|Assets/素材/Cow (White).png|[96, 32, 32, 32]|[0.5, 0.125]|True|
|lamb_Down_0|Assets/素材/Sheep (Baby).png|[0, 0, 32, 32]|[0.5, 0.125]|False|
|lamb_Down_1|Assets/素材/Sheep (Baby).png|[32, 0, 32, 32]|[0.5, 0.125]|False|
|lamb_Down_2|Assets/素材/Sheep (Baby).png|[64, 0, 32, 32]|[0.5, 0.125]|False|
|lamb_Down_3|Assets/素材/Sheep (Baby).png|[96, 0, 32, 32]|[0.5, 0.125]|False|
|lamb_Right_0|Assets/素材/Sheep (Baby).png|[0, 32, 32, 32]|[0.5, 0.125]|False|
|lamb_Right_1|Assets/素材/Sheep (Baby).png|[32, 32, 32, 32]|[0.5, 0.125]|False|
|lamb_Right_2|Assets/素材/Sheep (Baby).png|[64, 32, 32, 32]|[0.5, 0.125]|False|
|lamb_Right_3|Assets/素材/Sheep (Baby).png|[96, 32, 32, 32]|[0.5, 0.125]|False|
|lamb_Up_0|Assets/素材/Sheep (Baby).png|[0, 64, 32, 32]|[0.5, 0.125]|False|
|lamb_Up_1|Assets/素材/Sheep (Baby).png|[32, 64, 32, 32]|[0.5, 0.125]|False|
|lamb_Up_2|Assets/素材/Sheep (Baby).png|[64, 64, 32, 32]|[0.5, 0.125]|False|
|lamb_Up_3|Assets/素材/Sheep (Baby).png|[96, 64, 32, 32]|[0.5, 0.125]|False|
|lamb_Left_0|Assets/素材/Sheep (Baby).png|[0, 32, 32, 32]|[0.5, 0.125]|True|
|lamb_Left_1|Assets/素材/Sheep (Baby).png|[32, 32, 32, 32]|[0.5, 0.125]|True|
|lamb_Left_2|Assets/素材/Sheep (Baby).png|[64, 32, 32, 32]|[0.5, 0.125]|True|
|lamb_Left_3|Assets/素材/Sheep (Baby).png|[96, 32, 32, 32]|[0.5, 0.125]|True|
|sheep_Down_0|Assets/素材/Sheep.png|[0, 0, 32, 32]|[0.5, 0.125]|False|
|sheep_Down_1|Assets/素材/Sheep.png|[32, 0, 32, 32]|[0.5, 0.125]|False|
|sheep_Down_2|Assets/素材/Sheep.png|[64, 0, 32, 32]|[0.5, 0.125]|False|
|sheep_Down_3|Assets/素材/Sheep.png|[96, 0, 32, 32]|[0.5, 0.125]|False|
|sheep_Right_0|Assets/素材/Sheep.png|[0, 32, 32, 32]|[0.5, 0.125]|False|
|sheep_Right_1|Assets/素材/Sheep.png|[32, 32, 32, 32]|[0.5, 0.125]|False|
|sheep_Right_2|Assets/素材/Sheep.png|[64, 32, 32, 32]|[0.5, 0.125]|False|
|sheep_Right_3|Assets/素材/Sheep.png|[96, 32, 32, 32]|[0.5, 0.125]|False|
|sheep_Up_0|Assets/素材/Sheep.png|[0, 64, 32, 32]|[0.5, 0.125]|False|
|sheep_Up_1|Assets/素材/Sheep.png|[32, 64, 32, 32]|[0.5, 0.125]|False|
|sheep_Up_2|Assets/素材/Sheep.png|[64, 64, 32, 32]|[0.5, 0.125]|False|
|sheep_Up_3|Assets/素材/Sheep.png|[96, 64, 32, 32]|[0.5, 0.125]|False|
|sheep_Left_0|Assets/素材/Sheep.png|[0, 32, 32, 32]|[0.5, 0.125]|True|
|sheep_Left_1|Assets/素材/Sheep.png|[32, 32, 32, 32]|[0.5, 0.125]|True|
|sheep_Left_2|Assets/素材/Sheep.png|[64, 32, 32, 32]|[0.5, 0.125]|True|
|sheep_Left_3|Assets/素材/Sheep.png|[96, 32, 32, 32]|[0.5, 0.125]|True|
|sheared_Down_0|Assets/素材/Sheep (Sheared).png|[0, 0, 32, 32]|[0.5, 0.125]|False|
|sheared_Down_1|Assets/素材/Sheep (Sheared).png|[32, 0, 32, 32]|[0.5, 0.125]|False|
|sheared_Down_2|Assets/素材/Sheep (Sheared).png|[64, 0, 32, 32]|[0.5, 0.125]|False|
|sheared_Down_3|Assets/素材/Sheep (Sheared).png|[96, 0, 32, 32]|[0.5, 0.125]|False|
|sheared_Right_0|Assets/素材/Sheep (Sheared).png|[0, 32, 32, 32]|[0.5, 0.125]|False|
|sheared_Right_1|Assets/素材/Sheep (Sheared).png|[32, 32, 32, 32]|[0.5, 0.125]|False|
|sheared_Right_2|Assets/素材/Sheep (Sheared).png|[64, 32, 32, 32]|[0.5, 0.125]|False|
|sheared_Right_3|Assets/素材/Sheep (Sheared).png|[96, 32, 32, 32]|[0.5, 0.125]|False|
|sheared_Up_0|Assets/素材/Sheep (Sheared).png|[0, 64, 32, 32]|[0.5, 0.125]|False|
|sheared_Up_1|Assets/素材/Sheep (Sheared).png|[32, 64, 32, 32]|[0.5, 0.125]|False|
|sheared_Up_2|Assets/素材/Sheep (Sheared).png|[64, 64, 32, 32]|[0.5, 0.125]|False|
|sheared_Up_3|Assets/素材/Sheep (Sheared).png|[96, 64, 32, 32]|[0.5, 0.125]|False|
|sheared_Left_0|Assets/素材/Sheep (Sheared).png|[0, 32, 32, 32]|[0.5, 0.125]|True|
|sheared_Left_1|Assets/素材/Sheep (Sheared).png|[32, 32, 32, 32]|[0.5, 0.125]|True|
|sheared_Left_2|Assets/素材/Sheep (Sheared).png|[64, 32, 32, 32]|[0.5, 0.125]|True|
|sheared_Left_3|Assets/素材/Sheep (Sheared).png|[96, 32, 32, 32]|[0.5, 0.125]|True|
|kid_Down_0|Assets/素材/Goat (Baby).png|[0, 0, 32, 32]|[0.5, 0.125]|False|
|kid_Down_1|Assets/素材/Goat (Baby).png|[32, 0, 32, 32]|[0.5, 0.125]|False|
|kid_Down_2|Assets/素材/Goat (Baby).png|[64, 0, 32, 32]|[0.5, 0.125]|False|
|kid_Down_3|Assets/素材/Goat (Baby).png|[96, 0, 32, 32]|[0.5, 0.125]|False|
|kid_Right_0|Assets/素材/Goat (Baby).png|[0, 32, 32, 32]|[0.5, 0.125]|False|
|kid_Right_1|Assets/素材/Goat (Baby).png|[32, 32, 32, 32]|[0.5, 0.125]|False|
|kid_Right_2|Assets/素材/Goat (Baby).png|[64, 32, 32, 32]|[0.5, 0.125]|False|
|kid_Right_3|Assets/素材/Goat (Baby).png|[96, 32, 32, 32]|[0.5, 0.125]|False|
|kid_Up_0|Assets/素材/Goat (Baby).png|[0, 64, 32, 32]|[0.5, 0.125]|False|
|kid_Up_1|Assets/素材/Goat (Baby).png|[32, 64, 32, 32]|[0.5, 0.125]|False|
|kid_Up_2|Assets/素材/Goat (Baby).png|[64, 64, 32, 32]|[0.5, 0.125]|False|
|kid_Up_3|Assets/素材/Goat (Baby).png|[96, 64, 32, 32]|[0.5, 0.125]|False|
|kid_Left_0|Assets/素材/Goat (Baby).png|[0, 32, 32, 32]|[0.5, 0.125]|True|
|kid_Left_1|Assets/素材/Goat (Baby).png|[32, 32, 32, 32]|[0.5, 0.125]|True|
|kid_Left_2|Assets/素材/Goat (Baby).png|[64, 32, 32, 32]|[0.5, 0.125]|True|
|kid_Left_3|Assets/素材/Goat (Baby).png|[96, 32, 32, 32]|[0.5, 0.125]|True|
|goat_Down_0|Assets/素材/Goat.png|[0, 0, 32, 32]|[0.5, 0.125]|False|
|goat_Down_1|Assets/素材/Goat.png|[32, 0, 32, 32]|[0.5, 0.125]|False|
|goat_Down_2|Assets/素材/Goat.png|[64, 0, 32, 32]|[0.5, 0.125]|False|
|goat_Down_3|Assets/素材/Goat.png|[96, 0, 32, 32]|[0.5, 0.125]|False|
|goat_Right_0|Assets/素材/Goat.png|[0, 32, 32, 32]|[0.5, 0.125]|False|
|goat_Right_1|Assets/素材/Goat.png|[32, 32, 32, 32]|[0.5, 0.125]|False|
|goat_Right_2|Assets/素材/Goat.png|[64, 32, 32, 32]|[0.5, 0.125]|False|
|goat_Right_3|Assets/素材/Goat.png|[96, 32, 32, 32]|[0.5, 0.125]|False|
|goat_Up_0|Assets/素材/Goat.png|[0, 64, 32, 32]|[0.5, 0.125]|False|
|goat_Up_1|Assets/素材/Goat.png|[32, 64, 32, 32]|[0.5, 0.125]|False|
|goat_Up_2|Assets/素材/Goat.png|[64, 64, 32, 32]|[0.5, 0.125]|False|
|goat_Up_3|Assets/素材/Goat.png|[96, 64, 32, 32]|[0.5, 0.125]|False|
|goat_Left_0|Assets/素材/Goat.png|[0, 32, 32, 32]|[0.5, 0.125]|True|
|goat_Left_1|Assets/素材/Goat.png|[32, 32, 32, 32]|[0.5, 0.125]|True|
|goat_Left_2|Assets/素材/Goat.png|[64, 32, 32, 32]|[0.5, 0.125]|True|
|goat_Left_3|Assets/素材/Goat.png|[96, 32, 32, 32]|[0.5, 0.125]|True|
|egg_white|Assets/素材/Harvested Crops, Seed Packets, Minerals, Food, Equipment & Misc. Objects.png|[128, 112, 16, 16]|[0.5, 0.5]|False|
|egg_brown|Assets/素材/Harvested Crops, Seed Packets, Minerals, Food, Equipment & Misc. Objects.png|[192, 112, 16, 16]|[0.5, 0.5]|False|
|cow_milk|Assets/素材/Harvested Crops, Seed Packets, Minerals, Food, Equipment & Misc. Objects.png|[256, 112, 16, 16]|[0.5, 0.5]|False|
|goat_milk|Assets/素材/Harvested Crops, Seed Packets, Minerals, Food, Equipment & Misc. Objects.png|[64, 288, 16, 16]|[0.5, 0.5]|False|
|wool|Assets/素材/Harvested Crops, Seed Packets, Minerals, Food, Equipment & Misc. Objects.png|[128, 288, 16, 16]|[0.5, 0.5]|False|
|hay|Assets/素材/Harvested Crops, Seed Packets, Minerals, Food, Equipment & Misc. Objects.png|[352, 160, 16, 16]|[0.5, 0.5]|False|
|CoopExterior|Assets/素材/Farm Buildings.png|[0, 128, 96, 112]|[0.5, 0]|False|
|BarnExterior|Assets/素材/Farm Buildings.png|[0, 0, 112, 108]|[0.5, 0]|False|
|Trough|Assets/素材/Coop.png|[16, 280, 32, 24]|[0.5, 0]|False|
## 室内与边界的真实复用

原Step12 Floor Tile：Town Interiors.png (128,112,16,16)，WallUpper(112,16,16,16)、WallBase(112,48,16,16)、Trim(64,96,16,16)，PPU16/居中Pivot；侧墙仅旋转Tilemap单格矩阵，未改原Tile资产。原Step00 Fence.prefab继续使用Outdoors(Spring)的Fence图/碰撞，并对本步新实例添加FootSorting；没有修改源Prefab。

CoopExterior截(0,128,96,112)，BarnExterior截(0,0,112,108)，排除图集底端独立零件，不重绘/缩放。Trough使用Coop.png(16,280,32,24)灰色容器作为饲料交互，未声称其纹理中已有Hay。
