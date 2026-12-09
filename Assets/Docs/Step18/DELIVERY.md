# Step18 交付

新增3个运行时文件：PlaceableDefinition/PlacementController/PlacedObject。修改7个桥接文件：InventoryUI、PlayerToolController、PlayerDropInput、CraftingStation、CraftingUI、SaveData、SaveSystem。无新管理器/存档服务/背包系统；新箱子与工作台复用原组件、UI、槽和交易。

新增12定义/12 Item/12配方/9 inactive实体Prefab/14无碰撞Tile及14个真实派生16px PNG。其余图标直接引用旧Sprite，工作台复用原Crate图案；12类来源和尺寸以PLACEMENT_ASSET_MAP/PLACEMENT_DATA_MAP为准。主场景增量接线、Overlay/预览/帮助/两颗分页按钮，原三个室内及其固定家具文件字节不改。原始PNG与既有meta、旧动画、旧31 Item/16配方前4条/26商品前缀保护结果见根Audit.json。

新游戏正常获取：鱼店购买放置品或50G斧/镐→采材→原工作台分页制作。实际Play跑通5栅栏制作/放5拆2、两种无碰撞路、农舍6类、动态箱独立/非空禁止拆/满包掉1、原UI实际存取/制作、睡觉、跨场景、新旧JSON及重复F9。旧钓鱼完整回归和Windows非Development放置→保存→重启读取的原始结果见VALIDATION，人工NOT TESTED。

已知边界：区域较保守、不能旋转/公共区域施工/地毯家具叠放，无四季动态家具换色。逻辑室内对象与Overlay由主场景持有，使用对齐原点与局部Grid坐标；不因此修改原室内Scene。扩大范围需同步保护门/床/固定设施，未做全图BFS。

最短复测：买/制作放置物→前8格选中→B看绿/红完整占地→左键放、Shift左键拆、右键/Esc退→E试新箱/工作台→农舍摆家具再进出→F5、多放一件、F9并重复→重启读取。普通包Builds/Step18-Windows/Step18.exe，旧构建保留。
