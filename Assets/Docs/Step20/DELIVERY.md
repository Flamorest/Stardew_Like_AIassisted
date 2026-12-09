# Step20 交付与手动复核

新运行时：Animals/AnimalDefinition.cs、FarmAnimal.cs、AnimalHusbandry.cs（三核心），AnimalStation.cs（原E交互的小型站点代理）。新增Editor/Step20的Setup、Inspect、Input、Check、Boundary；Art/Animals/Step20精确裁切、Data/Animals/Step20四定义、6个新Item、1个动物Prefab、2个新室内。

修改原运行时：SaveData/SaveSystem、InteriorRoom/InteriorTransition、InventoryUI、PlacementController、PlayerInteraction；旧钓鱼Editor测试增加可缺省字段预检与动态动物位置比较规则。主场景仅增量加入设施/围栏/代理/面板/服务引用，原三个室内、原人物/动画/场景对象和原ID保护。Shop目录尾部追加6条，BuildSettings尾部追加2室内。

运行Windows：Builds/Step20-Windows/Step20.exe（BuildOptions.None）；文档/图片在Assets/Docs/Step20，原日志在Logs/Step20。QA探针源码为Tools/Step20/ReleaseProbe.cs.txt，仅隔离构建副本临时编译，正常启动没有探针对象/额外物品。

建议手动验证8个动作：

1. Play到农田东侧，看鸡舍/畜棚；确认农田、原住宅门和主道路仍可用。
2. 招牌E，检查四种购买价；余额不足/容量4满后再买不扣钱。
3. 原鱼店Buy末页买Hay，分别在鸡舍/畜棚食槽E存入，观察两库存独立；同日多放不会重复喂同一只。
4. 晴天在户外、下雨/夜间进对应建筑，靠近每类动物E，观察名字、有效日龄、喂食与今日照顾反馈。
5. 原床E跨日：牛奶先可领取，幼鸡3、幼羊/幼山羊4次有效日界成熟；继续喂养后收蛋/山羊奶。
6. 羊E收毛后看剪毛外观，3个有效喂养日长毛；背包满时不能把待收物清掉。
7. 产品到原鱼店Sell，核对数量和金币；再次领取当天同一产物不重复入包。
8. 户外/新室内、雨雪/夜间、剪毛前后F5→继续操作→F9；旧档应无免费新增动物，重复F9数量/ID/两食槽不叠加。

人工长时试玩/听感NOT TESTED；自动化与API夹具分别见VALIDATION，不冒充真人游玩。原树木对户外可见性的遮挡、简化群体穿行、固定设施/有限活动区是已知边界。
