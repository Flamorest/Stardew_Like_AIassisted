# 钓鱼表现精修

原中心306×232窗口→右上角(-10,-100)、176×226，仍在原Canvas/EventSystem中。原两条Filled Image使用相同方向：距离条减至0捕获、张力条涨至95%持续.3秒断线。状态字+色带：正常青绿、预警金色1.5Hz脉冲、挣扎橙红、疲劳绿色；张力超过80%显示红色并突出底条。提示由实际状态/数值驱动，没有假进度。

![改前实际GameView](UI-Before.png)

![改后预警](After-Sea-Mini-Warning.png)

![挣扎](After-Sea-Mini-Struggling.png)

![疲劳](After-Sea-Mini-Tired.png)

![491](After-Minigame-491x262.png)

![640](After-Minigame-640x360.png)

![960](After-Minigame-960x540.png)

九鱼ID、价格、水域、权重和所有数值参数未改。确定性三策略×九鱼×30/60/120Hz见Strategies.csv：策略0持续按住，1每.3秒反复松放，2观察Normal/Tired且张力<.78才收线。完成用时不是人工平衡结论；自动松放有效也不代表新手不用观察。仍需人工检验难鱼预警反应和0.8秒工具手感。音效沿用GameAudio原两个Source，落水/咬钩增加一条轻量水花线；没有新运行时脚本或物理系统。
