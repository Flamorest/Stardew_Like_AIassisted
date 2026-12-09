# Step21 交付

新增三个运行时文件ProcessingRecipe/ProcessingMachine/ProcessingUI；四Prefab、四PlaceableDefinition、九ProcessingRecipe、四CraftingRecipe、十二Item、十二裁切PNG及Step21原生Editor增量生成/配置检查。修改InventoryUI、PlayerInteraction、PlacedObject、PlacementController、SaveData、SaveSystem；主场景仅UI/引用与注册数组增量、原Shop尾部追加八产品。没有修改GameTime、动物、NPC、工具/钓鱼算法或旧室内。

运行：原Peninsula_Game场景；Windows为Builds/Step21-Windows/Step21.exe。材质/碰撞/footprint见新Prefab与Placeable；时间/数量见ProcessingRecipe；售价见BeachShop。

建议手工复核：

1. 采集木石，在原工作台末页制作四机器。
2. 快捷栏选设备，B/左键合法放置；水/门/农田拒绝。
3. E选择背包原料、开始，连点不再扣料。
4. 两台同类错时投料，进屋、睡觉返回核对进度。
5. Ready标识→E收取，满包保留，忙碌/待领不能Shift回收。
6. 原鱼店Sell出售，核对金币及堆叠。
7. 加工中/完成/收取后分别F5→退出→F9，重复读档。
8. 小窗口文字、美术替代可辨性、声音、长期经营手感仍请人工确认。

截图、真实结果与隔离路径见VALIDATION。测试输入使用Input System/uGUI，材料/时间与站位夹具明确标示，不冒充人工连续试玩。
