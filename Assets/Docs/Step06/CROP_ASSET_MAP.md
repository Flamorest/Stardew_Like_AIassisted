# Step06 作物素材审查

已查看真实 RGBA 原图。坐标均从 PNG 左上角起算；所有原 PNG/.meta 不修改。
图集未带物种文字。防风草（根）、蓝莓（蓝果）、南瓜（橙色大果）视觉对应较强；草莓红果灌木仍为候选，不能视为作者标签确认。

每张派生阶段图保留完整 16×32 透明画布，16 PPU、Point、无压缩。根 Pivot 对齐 cell 中心；高植株不裁半格。

| 作物 | 顺序/用途 | Crops.png (x,y,w,h) | Sprite / 派生 PNG | Pivot 像素（左下原点） | 核对 |
|---|---|---|---|---|---|
| parsnip | 0 | `(0, 0, 16, 32)` | `parsnip_0` | `(8,3)` | 完整轮廓与果色已目视核对；名称推断 |
| parsnip | 1 | `(16, 0, 16, 32)` | `parsnip_1` | `(8,3)` | 完整轮廓与果色已目视核对；名称推断 |
| parsnip | 2 | `(32, 0, 16, 32)` | `parsnip_2` | `(8,3)` | 完整轮廓与果色已目视核对；名称推断 |
| parsnip | 3 | `(48, 0, 16, 32)` | `parsnip_3` | `(8,3)` | 完整轮廓与果色已目视核对；名称推断 |
| parsnip | 4 | `(64, 0, 16, 32)` | `parsnip_4` | `(8,3)` | 完整轮廓与果色已目视核对；名称推断 |
| parsnip | 5 | `(80, 0, 16, 32)` | `parsnip_5` | `(8,3)` | 完整轮廓与果色已目视核对；名称推断 |
| strawberry | 0 | `(0, 576, 16, 32)` | `strawberry_0` | `(8,1)` | 草莓候选/待核对 |
| strawberry | 1 | `(16, 576, 16, 32)` | `strawberry_1` | `(8,1)` | 草莓候选/待核对 |
| strawberry | 2 | `(32, 576, 16, 32)` | `strawberry_2` | `(8,1)` | 草莓候选/待核对 |
| strawberry | 3 | `(48, 576, 16, 32)` | `strawberry_3` | `(8,1)` | 草莓候选/待核对 |
| strawberry | 4 | `(64, 576, 16, 32)` | `strawberry_4` | `(8,1)` | 草莓候选/待核对 |
| strawberry | 5 | `(80, 576, 16, 32)` | `strawberry_5` | `(8,1)` | 草莓候选/待核对 |
| strawberry | 6 | `(96, 576, 16, 32)` | `strawberry_6` | `(8,1)` | 草莓候选/待核对 |
| strawberry | 收获后无果植株 | `(112, 576, 16, 32)` | `strawberry_regrow` | `(8,1)` | 草莓候选/待核对 |
| blueberry | 0 | `(128, 128, 16, 32)` | `blueberry_0` | `(8,4)` | 完整轮廓与果色已目视核对；名称推断 |
| blueberry | 1 | `(144, 128, 16, 32)` | `blueberry_1` | `(8,4)` | 完整轮廓与果色已目视核对；名称推断 |
| blueberry | 2 | `(160, 128, 16, 32)` | `blueberry_2` | `(8,4)` | 完整轮廓与果色已目视核对；名称推断 |
| blueberry | 3 | `(176, 128, 16, 32)` | `blueberry_3` | `(8,4)` | 完整轮廓与果色已目视核对；名称推断 |
| blueberry | 4 | `(192, 128, 16, 32)` | `blueberry_4` | `(8,4)` | 完整轮廓与果色已目视核对；名称推断 |
| blueberry | 5 | `(208, 128, 16, 32)` | `blueberry_5` | `(8,4)` | 完整轮廓与果色已目视核对；名称推断 |
| blueberry | 6 | `(224, 128, 16, 32)` | `blueberry_6` | `(8,4)` | 完整轮廓与果色已目视核对；名称推断 |
| blueberry | 收获后无果植株 | `(240, 128, 16, 32)` | `blueberry_regrow` | `(8,4)` | 完整轮廓与果色已目视核对；名称推断 |
| pumpkin | 0 | `(0, 288, 16, 32)` | `pumpkin_0` | `(8,3)` | 完整轮廓与果色已目视核对；名称推断 |
| pumpkin | 1 | `(16, 288, 16, 32)` | `pumpkin_1` | `(8,3)` | 完整轮廓与果色已目视核对；名称推断 |
| pumpkin | 2 | `(32, 288, 16, 32)` | `pumpkin_2` | `(8,3)` | 完整轮廓与果色已目视核对；名称推断 |
| pumpkin | 3 | `(48, 288, 16, 32)` | `pumpkin_3` | `(8,3)` | 完整轮廓与果色已目视核对；名称推断 |
| pumpkin | 4 | `(64, 288, 16, 32)` | `pumpkin_4` | `(8,3)` | 完整轮廓与果色已目视核对；名称推断 |
| pumpkin | 5 | `(80, 288, 16, 32)` | `pumpkin_5` | `(8,3)` | 完整轮廓与果色已目视核对；名称推断 |
| pumpkin | 6 | `(96, 288, 16, 32)` | `pumpkin_6` | `(8,3)` | 完整轮廓与果色已目视核对；名称推断 |

## 物品图标与可信度

工程没有 Harvested Crops / Seed Packets 专用物品图集（实际扫描 Assets/素材）。因此不伪造“已确认”的独立收获物图标。

| Item ID | 实际图标来源（左上坐标） | 状态 |
|---|---|---|
| parsnip_seed | 既有 Forage.png (130,184,26,32) | 保留混合种子占位及原 GUID/icon |
| parsnip | 既有 Crops.png (80,16,16,16) | 保留成熟植株下半格占位及原 GUID/icon |
| strawberry_seed | Crops.png (0,592,16,16)，`strawberry_seed_icon` | 种子簇外观；无独立种子袋，物种推断 |
| strawberry | Crops.png (96,576,16,32)，`strawberry_produce_placeholder` | **成熟植株占位**，不是独立果实；显示名带 * |
| blueberry_seed | Crops.png (128,144,16,16)，`blueberry_seed_icon` | 种子簇外观；无独立种子袋，物种推断 |
| blueberry | Crops.png (224,128,16,32)，`blueberry_produce_placeholder` | **成熟植株占位**，不是独立果实；显示名带 * |
| pumpkin_seed | Crops.png (0,304,16,16)，`pumpkin_seed_icon` | 种子簇外观；无独立种子袋，物种推断 |
| pumpkin | Crops.png (96,288,16,32)，`pumpkin_produce_placeholder` | **成熟植株占位**，不是独立果实；显示名带 * |

重复收获：stage 0…6 为初生→成熟；原列 7 仅用作无果 regrowSprite，绝不把它当成熟帧。成熟与再生均由运行数据判断。
以后有可靠产物图标时只替换 ItemDefinition.icon，保持 id/GUID。草莓正式图像可以替换 stages，不改变农业逻辑。
