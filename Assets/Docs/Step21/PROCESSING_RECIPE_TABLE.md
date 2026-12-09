# 真实加工配方

四台机器均由原工作台 wood×8+stone×3→设备×1，原料与设备ToolKind=None、maxStack99。原49ID保留，追加12ID到61。

|配方ID|机器|投入×1|产出×1|游戏分钟|原料售价→产品售价|
|---|---|---|---|---:|---:|
|process_egg_white|mayo_machine|egg_white|mayonnaise|120|20→80G|
|process_egg_brown|mayo_machine|egg_brown|mayonnaise|120|20→80G|
|process_cow_milk|cheese_press|cow_milk|cheese|180|60→150G|
|process_goat_milk|cheese_press|goat_milk|goat_cheese|240|90→230G|
|process_strawberry|preserves_jar|strawberry|strawberry_jam|240|120→200G|
|process_blueberry|preserves_jar|blueberry|blueberry_jam|240|50→180G|
|process_pumpkin|preserves_jar|pumpkin|pickled_pumpkin|360|160→350G|
|process_wool|loom|wool|cloth|300|80→120G|
|process_parsnip|preserves_jar|parsnip|pickled_parsnip|180|35→100G|

鸡蛋/奶/羊毛直接引用Step20已登记产品；四作物来自Step06。默认鸡产棕蛋，白蛋数据配方保留并用测试夹具验证，当前无正常白鸡产白蛋取得路径，不在本步修改养殖。产品只卖不买；机器只制作不出售，原目录顺序不变。
