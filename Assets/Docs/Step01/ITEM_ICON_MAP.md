# Step 01 物品图标映射

坐标为源 PNG **左上角像素**。原 PNG 不改写；只追加切片，并保留现有 Sprite ID、PPU 和 Pivot。以下“已核对”指本次源图可视检查，不表示用户已确认物品物种；所有显示名暂用英文。`Item_Example` 和草莓/蓝莓候选均未用作正式物品定义。

| ID | 显示名 | PNG | x,y,w,h | Sprite | 核对状态 |
|---|---|---|---|---|---|---|
| `wood` | Wood | Forage.png | 64,184,24,28 | ItemIcon_Wood | 图形已核对：木材 |
| `stone` | Stone | Forage.png | 108,184,20,28 | ItemIcon_Stone | 图形已核对：石头 |
| `ore` | Ore | Mines.png | 32,112,16,16 | ItemIcon_Ore | 图形已核对：橙色矿石碎块；本步不定义矿种 |
| `fiber` | Fiber | Forage.png | 32,184,24,28 | ItemIcon_Fiber | 图形已核对：纤维束 |
| `parsnip_seed` | Parsnip Seeds* | Forage.png | 130,184,26,32 | ItemIcon_SeedPlaceholder | 占位/待确认：混合种子外观，不代表已确认防风草种子 |
| `parsnip` | Parsnip | Crops.png | 80,16,16,16 | ItemIcon_Parsnip | 图形已核对：既有防风草成熟植株下半格，用作联调图标 |
| `test_crystal` | Test Crystal | Mines.png | 32,80,16,16 | ItemIcon_Crystal | 图形已核对：紫色晶体，maxStack=1 专用测试物品 |

图标对应静态 `Assets/Data/Items/*.asset` 的 `icon` 字段。物品 ID 与图标文件名独立，后续替换种子占位图不需要改变 `parsnip_seed`。`1.png` 是固定排版图，本步使用纯色 uGUI 面板和格子，没有强行使用九宫格。

与 Step00 记录的差异：现在 `Dirt (Hoed).png` 已实际存在。本步不处理耕地状态，不改动该新素材或 Step00 场景。