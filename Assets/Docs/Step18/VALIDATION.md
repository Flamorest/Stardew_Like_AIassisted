# Step18 验证

严格区分自动输入与API夹具；人工试玩/听感NOT TESTED。所有F5/F9及睡觉写盘在Logs/隔离槽，不覆盖正式存档。

- PASS：完整建造Play，55断言；根Logs/Step18/Play.log。
- PASS：边界/实际箱台存取，40断言；根Logs/Step18/Boundary.log。
- PASS：既有钓鱼回归，83断言；根Logs/Step18/FishingRegression.log。

## Windows Write 非Development实际进程

摆位/暂停日历为API夹具，购买/按B/鼠标放拆/F5/F9为真实输入，无材料/物品/金币注入。

```text
PASS mode=write
PASS Non Development /43 IDs /default300G empty
FIXTURE: positioning at shop/counter/farm and paused calendar; no item/material/coin injection. Real Input System/uGUI and save file.
PASS Real E enters existing shop
PASS Ordinary fence purchase10G
PASS Real B enables legal farm preview candidate
PASS Preview green and full footprint
PASS Actual left click consumes1 and creates1
PASS Actual F5 writes placement v1
PASS Original2 fixed chests and2 AudioSources
slot=C:\Users\sunsh\Desktop\Yan_SecondS\Portflio\StardewVal_Like/Logs/Step18/WindowsFixture\save_01.json
Unity=6000.3.6f1

```

## Windows Read 非Development实际进程

摆位/暂停日历为API夹具，购买/按B/鼠标放拆/F5/F9为真实输入，无材料/物品/金币注入。

```text
PASS mode=read
PASS Non Development /43 IDs /default300G empty
FIXTURE: positioning at shop/counter/farm and paused calendar; no item/material/coin injection. Real Input System/uGUI and save file.
PASS Fresh-process F9 restores one fence and290G
PASS Movement works after load
PASS Repeat F9 no duplication/refund
PASS Actual Shift click recovers1
PASS Post-removal F5 writes empty placement set
PASS Original2 fixed chests and2 AudioSources
slot=C:\Users\sunsh\Desktop\Yan_SecondS\Portflio\StardewVal_Like/Logs/Step18/WindowsFixture\save_01.json
Unity=6000.3.6f1

```

## 实际证据

![室外有效预览](Step18-Outdoor-Green.png)

![室外无效预览](Step18-Outdoor-Red.png)

![室内家具](Step18-Interior.png)

![重进屋](Step18-Reentered.png)

![读档后](Step18-Loaded.png)

- 原生最终配置/四场景/幂等检查与保护清单：根Logs/Step18/Final.log、Audit.json；以实际标记为准。
- 已知环境日志：Unity Editor Search初始索引异常与后台证书提示，游戏测试继续完成；修正过的测试枚举器编译错误、鼠标Z平面问题的首次日志保留，没有隐瞒失败。
