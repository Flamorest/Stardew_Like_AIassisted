# Step12 最终 Sprite 裁切表

原点均为原 PNG 左上，矩形右/下不含。所有 PNG 是直接 RGBA crop，无重绘/缩放/去背景。PPU16、Point、无压缩/无 Mipmap；center=(.5,.5)，feet=(.5,0)。矩形含原透明边缘。Collider 为世界单位，家具 feet 上方简化足迹；详情以 Scene Inspector 为准。

|Sprite / 派生文件（Assets/Art/Interiors/Step12/）|原图|x,y,w,h|Pivot|Collider|场景|
|---|---|---|---|---|---|
|Floor.png|Assets/素材/Town Interiors.png|[128, 112, 16, 16]|center|none|all|
|WallUpper.png|Assets/素材/Town Interiors.png|[112, 16, 16, 16]|center|wall tile|all|
|WallBase.png|Assets/素材/Town Interiors.png|[112, 48, 16, 16]|center|wall tile|all|
|Trim.png|Assets/素材/Town Interiors.png|[64, 96, 16, 16]|center|wall tile; side rotation +/-90|all|
|Door.png|Assets/素材/Town Interiors.png|[16, 96, 32, 16]|feet|trigger .3|all|
|FarmBed.png|Assets/素材/Farmhouse.png|[96, 0, 32, 48]|feet|1.7 x 2.5 at y1.3|farm|
|FarmTable.png|Assets/素材/Farmhouse.png|[0, 80, 48, 48]|feet|2.5 x 1.7 at y1|farm|
|FarmBookcase.png|Assets/素材/Farmhouse.png|[64, 32, 32, 48]|feet|1.7 x .8 at y.5|farm|
|Stove.png|Assets/素材/Town Interiors.png|[48, 1456, 16, 32]|feet|.9 x 1.4 at y.8|farm,family|
|Sink.png|Assets/素材/Town Interiors.png|[64, 1456, 16, 32]|feet|.9 x 1.4 at y.8|farm,family|
|Cabinet.png|Assets/素材/Town Interiors.png|[32, 1456, 16, 32]|feet|.9 x 1.4 at y.8|farm,family|
|Fridge.png|Assets/素材/Town Interiors.png|[80, 1440, 16, 48]|feet|.9 x 1.2 at y.7|family|
|DoubleBed.png|Assets/素材/Furniture.png|[64, 1024, 48, 64]|feet|2.7 x 3.4 at y1.8|family|
|SingleBed.png|Assets/素材/Furniture.png|[0, 1024, 32, 64]|feet|1.7 x 3.4 at y1.8|family|
|Sofa.png|Assets/素材/Furniture.png|[0, 208, 48, 32]|feet|2.7 x 1.2 at y.7|family|
|Table.png|Assets/素材/Furniture.png|[0, 576, 32, 32]|feet|1.8 x 1.2 at y.7|family|
|DiningTable.png|Assets/素材/Furniture.png|[224, 416, 64, 48]|feet|3.7 x 2 at y1.1|family|
|Chair.png|Assets/素材/Furniture.png|[0, 0, 16, 32]|feet|.8 x .7 at y.4|family|
|Bookcase.png|Assets/素材/Furniture.png|[80, 640, 32, 48]|feet|1.7 x .8 at y.5|family,shop|
|Plant.png|Assets/素材/Furniture.png|[0, 688, 16, 32]|feet|.65 x .65 at y.4|all|
|Counter.png|Assets/素材/Town Interiors.png|[208, 416, 128, 64]|feet|7.7 x 1.5 at y.8|shop|
|Shelf.png|Assets/素材/Furniture.png|[80, 640, 32, 48]|feet|1.7 x .8 at y.5|shop|
|Goods.png|Assets/素材/Town Interiors.png|[416, 416, 32, 48]|feet|1.7 x 1.5 at y.8|shop|

Pierre 全图及 P02/P03 仅参考货架间通道与北柜台，未裁作底图。Town T01/T02/T03、T05/T06/T07、T11 和 Furniture F01/F03/F05/F06/F07/F13、Farmhouse H02/H03 为实际选用子集；其他 ROI 已查看但未使用。孙女床选完整 F13 单人床（任务允许实际尺寸调整），不是 F02 的椅背/床架候选。洗漱间用独立 Sink，未杜撰浴室素材。
