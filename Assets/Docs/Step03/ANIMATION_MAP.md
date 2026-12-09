# Step 03 Animation Map

Coordinates use original 1254x1254 PNG top-left pixels. Source PNGs are unchanged.
Connected alpha shapes are selected before cropping so overlapping rectangle bounds do not import an adjacent character.
Original RGBA is preserved inside the selection plus 3px edge; remote alpha speckles are excluded. Detached nearby droplets are included.
All output: 384x384, 180 PPU, foot pivot (192,40) in Unity bottom-left coordinates = (0.5,0.104166667).
Body height about 250–274px / 180 = 1.39–1.52 units (old player about 1.44). Transform scale remains 1.
Source rows: Down, Left, Right, Up. Animator Direction: Down=0, Right=1, Up=2, Left=3.
Walk: 0,1,2,3 at 8fps; Idle: frame 0. Tools: 0,1,2,3 at 12.5fps, hit at index 2 (0.16s), end 0.32s.

| Output | Source | Crop x,y,w,h | Foot x,y |
|---|---|---|---|
| Walk_Down_0 | 行走.png | 99,60,189,264 | 192,319 |
| Walk_Down_1 | 行走.png | 390,58,186,266 | 477,321 |
| Walk_Down_2 | 行走.png | 681,58,183,266 | 766,321 |
| Walk_Down_3 | 行走.png | 970,58,186,266 | 1062,319 |
| Walk_Left_0 | 行走.png | 108,344,178,268 | 182,609 |
| Walk_Left_1 | 行走.png | 397,344,182,268 | 475,608 |
| Walk_Left_2 | 行走.png | 689,344,182,268 | 766,608 |
| Walk_Left_3 | 行走.png | 989,343,187,269 | 1057,601 |
| Walk_Right_0 | 行走.png | 89,631,190,271 | 202,899 |
| Walk_Right_1 | 行走.png | 377,631,191,271 | 492,899 |
| Walk_Right_2 | 行走.png | 667,631,191,271 | 774,899 |
| Walk_Right_3 | 行走.png | 960,631,190,271 | 1071,899 |
| Walk_Up_0 | 行走.png | 91,923,187,276 | 188,1196 |
| Walk_Up_1 | 行走.png | 387,918,191,280 | 481,1195 |
| Walk_Up_2 | 行走.png | 674,918,190,277 | 766,1191 |
| Walk_Up_3 | 行走.png | 963,918,195,277 | 1062,1191 |
| Axe_Down_0 | 斧头.png | 67,55,225,271 | 195,318 |
| Axe_Down_1 | 斧头.png | 390,4,194,322 | 478,317 |
| Axe_Down_2 | 斧头.png | 672,61,194,280 | 771,319 |
| Axe_Down_3 | 斧头.png | 962,55,225,270 | 1057,317 |
| Axe_Left_0 | 斧头.png | 52,343,250,273 | 186,613 |
| Axe_Left_1 | 斧头.png | 390,312,191,304 | 469,610 |
| Axe_Left_2 | 斧头.png | 601,348,282,267 | 775,609 |
| Axe_Left_3 | 斧头.png | 982,343,215,272 | 1055,611 |
| Axe_Right_0 | 斧头.png | 62,635,227,269 | 215,897 |
| Axe_Right_1 | 斧头.png | 389,616,196,288 | 504,900 |
| Axe_Right_2 | 斧头.png | 657,636,279,267 | 770,899 |
| Axe_Right_3 | 斧头.png | 958,634,200,275 | 1094,898 |
| Axe_Up_0 | 斧头.png | 63,927,223,280 | 183,1201 |
| Axe_Up_1 | 斧头.png | 376,905,205,302 | 486,1200 |
| Axe_Up_2 | 斧头.png | 667,941,251,266 | 760,1202 |
| Axe_Up_3 | 斧头.png | 969,927,222,280 | 1072,1203 |
| Pickaxe_Down_0 | 镐子.png | 74,61,214,257 | 201,313 |
| Pickaxe_Down_1 | 镐子.png | 397,30,210,288 | 508,312 |
| Pickaxe_Down_2 | 镐子.png | 672,68,185,270 | 763,312 |
| Pickaxe_Down_3 | 镐子.png | 957,61,204,254 | 1044,312 |
| Pickaxe_Left_0 | 镐子.png | 67,356,237,250 | 202,597 |
| Pickaxe_Left_1 | 镐子.png | 392,335,222,271 | 506,603 |
| Pickaxe_Left_2 | 镐子.png | 664,381,269,225 | 756,603 |
| Pickaxe_Left_3 | 镐子.png | 950,358,223,248 | 1076,603 |
| Pickaxe_Right_0 | 镐子.png | 92,641,237,251 | 194,889 |
| Pickaxe_Right_1 | 镐子.png | 402,622,189,274 | 514,893 |
| Pickaxe_Right_2 | 镐子.png | 676,660,255,235 | 762,892 |
| Pickaxe_Right_3 | 镐子.png | 952,641,232,254 | 1054,892 |
| Pickaxe_Up_0 | 镐子.png | 79,932,203,262 | 190,1191 |
| Pickaxe_Up_1 | 镐子.png | 398,902,207,307 | 504,1207 |
| Pickaxe_Up_2 | 镐子.png | 671,903,187,312 | 766,1210 |
| Pickaxe_Up_3 | 镐子.png | 967,932,232,262 | 1063,1191 |
| Hoe_Down_0 | 锄头.png | 108,61,204,264 | 194,322 |
| Hoe_Down_1 | 锄头.png | 388,30,205,295 | 501,318 |
| Hoe_Down_2 | 锄头.png | 692,76,182,270 | 787,322 |
| Hoe_Down_3 | 锄头.png | 975,59,221,266 | 1080,322 |
| Hoe_Left_0 | 锄头.png | 77,355,208,262 | 173,611 |
| Hoe_Left_1 | 锄头.png | 419,331,202,283 | 492,611 |
| Hoe_Left_2 | 锄头.png | 653,375,226,243 | 757,610 |
| Hoe_Left_3 | 锄头.png | 974,355,203,262 | 1072,610 |
| Hoe_Right_0 | 锄头.png | 104,646,205,261 | 194,899 |
| Hoe_Right_1 | 锄头.png | 370,627,214,274 | 504,898 |
| Hoe_Right_2 | 锄头.png | 687,659,238,248 | 782,900 |
| Hoe_Right_3 | 锄头.png | 968,645,216,262 | 1074,904 |
| Hoe_Up_0 | 锄头.png | 97,936,231,265 | 193,1198 |
| Hoe_Up_1 | 锄头.png | 388,910,210,298 | 494,1205 |
| Hoe_Up_2 | 锄头.png | 663,961,226,252 | 763,1210 |
| Hoe_Up_3 | 锄头.png | 977,935,229,265 | 1080,1197 |
| WateringCan_Down_0 | 水壶.png | 97,60,198,265 | 193,318 |
| WateringCan_Down_1 | 水壶.png | 383,57,197,268 | 482,322 |
| WateringCan_Down_2 | 水壶.png | 671,57,197,289 | 768,322 |
| WateringCan_Down_3 | 水壶.png | 960,59,197,266 | 1056,318 |
| WateringCan_Left_0 | 水壶.png | 91,345,214,263 | 198,604 |
| WateringCan_Left_1 | 水壶.png | 372,345,222,264 | 486,606 |
| WateringCan_Left_2 | 水壶.png | 644,345,237,264 | 758,606 |
| WateringCan_Left_3 | 水壶.png | 957,345,210,264 | 1064,606 |
| WateringCan_Right_0 | 水壶.png | 87,632,223,270 | 196,898 |
| WateringCan_Right_1 | 水壶.png | 372,632,234,270 | 484,898 |
| WateringCan_Right_2 | 水壶.png | 663,632,257,270 | 774,899 |
| WateringCan_Right_3 | 水壶.png | 960,632,215,270 | 1064,898 |
| WateringCan_Up_0 | 水壶.png | 87,924,201,274 | 186,1195 |
| WateringCan_Up_1 | 水壶.png | 378,920,232,278 | 478,1195 |
| WateringCan_Up_2 | 水壶.png | 642,918,229,280 | 768,1195 |
| WateringCan_Up_3 | 水壶.png | 961,918,205,280 | 1061,1195 |

## Known source issues

- Pickaxe / Left / frame 2: body/tool faces right despite the left-facing row. Retained exactly; refine this source frame later.
- Axe / Up / frame 2 swings to the right side; WateringCan / Up / frame 2 splashes left rather than forward.
- Body posture and hair silhouettes vary across sheets; feet are aligned but head/hair movement remains original.
- Sources are high-resolution pixel-like illustrations with soft alpha fringes, not a native 16px sprite grid.

## Tools.png icons

User explicitly approved the third-column front icons and bottom-row third grey can on 2026-10-22.
Production sprites are native slices in the original Tools.png; no resampling or source modification.

| ID | x,y,w,h | Sprite |
|---|---|---|
| axe | 36,158,10,18 | ToolIcon_axe |
| pickaxe | 32,92,16,20 | ToolIcon_pickaxe |
| hoe | 35,29,13,19 | ToolIcon_hoe |
| watering_can | 32,228,16,11 | ToolIcon_watering_can |
