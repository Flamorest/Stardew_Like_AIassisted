# 小范围室内精修

先读取Step12的INTERIOR_ASSET_MAP、INTERIOR_SPRITE_CUTS与Step14 SEASONAL_ASSET_MAP。仅对三个原室内各追加一个无碰撞地毯，不移动旧家具，不改室内门/床/柜台、相机/墙/地板/FootSorting和家庭“前客厅、侧餐厨、后双卧室”结构。农田与室外四季映射保留。

## 精确来源

Tools/Step16/make_art.py从原`Assets/素材/Furniture.png`（980×1488）直接RGBA crop，无缩放/重绘。原点左上，右下不含，完整预览Logs/Step16-RugCandidates.png。

|新PNG Assets/Art/Interiors/Step16/|矩形(x,y,w,h)|PPU/Pivot/Filter|实际摆位|
|---|---|---|---|
|GreenRug.png|(0,1392,64,48)|16 / (.5,.5) / Point|农舍(166,5)、家庭客厅(298,4)|
|BlueRug.png|(96,1392,64,48)|16 / (.5,.5) / Point|鱼店入口到柜台之间(235,5)|

无压缩/无Mipmap、SpriteRenderer排序-80，高于原地板-400，低于人物/家具脚底排序；无Collider、无交互组件。原PNG和meta不修改。使用原农田Sprite材质。房间下新增对象Step16_Rug，Setup检测已有后保留手调位置。

## 实际 Game View 对照

|房间|Before491×262|After491×262|
|---|---|---|
|农舍|![原农舍](Before-491x262-Farmhouse_Interior.png)|![农舍](After-491x262-Farmhouse_Interior.png)|
|鱼店|![原鱼店](Before-491x262-BeachShop_Interior.png)|![鱼店](After-491x262-BeachShop_Interior.png)|
|家庭|![原家庭](Before-491x262-BeachFamily_Interior.png)|![家庭](After-491x262-BeachFamily_Interior.png)|

不额外堆放厨房器具/新货架：旧功能家具、货架及通路已清楚，增加碰撞收益低于风险。以地毯减少地面重复并提示动线，符合本步轻量边界。原各家具Collider/排序/相机边界逐块保护，原生足印BFS和实际WASD验证入口、床、柜台、客厅、餐厨和两卧室，结果见VALIDATION与PLAYMODE_VALIDATION。
