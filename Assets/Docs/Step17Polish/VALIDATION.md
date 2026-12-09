# 验证记录

API/自动输入不等于人工体验。测试只写Logs隔离槽；源Baseline.json和最终Audit.json提供保护证据。

- PASS：WaterPlay：130项；根Logs/Step17Polish/WaterPlay.log。性质：Unity Play自动Input System/物理，摆位/材料/日期/数值策略为明确夹具。
- PASS：WaterRapid：20项；根Logs/Step17Polish/WaterRapid.log。性质：Unity Play自动Input System/物理，摆位/材料/日期/数值策略为明确夹具。
- PASS：FishingPlay：218项；根Logs/Step17Polish/FishingPlay.log。性质：Unity Play自动Input System/物理，摆位/材料/日期/数值策略为明确夹具。
- PASS：ExtraPlay：49项；根Logs/Step17Polish/ExtraPlay.log。性质：Unity Play自动Input System/物理，摆位/材料/日期/数值策略为明确夹具。

## Windows Write（实际非Development双进程，API摆位/暂停日历，不注入金币鱼竿鱼）

```text
PASS mode=write
PASS Non Development Release
PASS Fresh default300G/empty bag
FIXTURE: doorway/counter/shore positioning and paused calendar only; no rod/fish/coins injected. Inputs and fishing solver are real.
PASS Real E door+counter opens shop
PASS Ordinary new-game shop purchases rod100G
PASS Actual left click casts at original sea
PASS Actual bite window appears
PASS Actual Space opens tension/distance game
PASS F5 Busy while fishing
PASS F9 Busy while fishing
PASS Real reel/slack catches exactly1 fish
Catch_s=10.8836
fish=fish_sea_blue
PASS Actual F5 saves rod+fish in JSONv1
PASS Original2 AudioSources/one player/31 registered IDs
slot=C:\Users\sunsh\Desktop\Yan_SecondS\Portflio\StardewVal_Like/Logs/Step17Polish/WindowsFixture\save_01.json
Unity=6000.3.6f1

```

## Windows Read（实际非Development双进程，API摆位/暂停日历，不注入金币鱼竿鱼）

```text
PASS mode=read
PASS Non Development Release
PASS Fresh default300G/empty bag
FIXTURE: doorway/counter/shore positioning and paused calendar only; no rod/fish/coins injected. Inputs and fishing solver are real.
PASS New-process F9 restores200G/rod/fish, no live fishing
PASS Postload movement works
PASS Real E door+counter opens shop
PASS Postload actual fish sale exact configured price
PASS Original J journal works after load
PASS Post-sale F5 succeeds
PASS Repeat F9 does not duplicate fish/reward
PASS Actual legacy Step15v1 loads in Release
PASS New version1 returns after legacy load
PASS Original2 AudioSources/one player/31 registered IDs
slot=C:\Users\sunsh\Desktop\Yan_SecondS\Portflio\StardewVal_Like/Logs/Step17Polish/WindowsFixture\save_01.json
Unity=6000.3.6f1

```

- NOT TESTED：人工连续试玩与听感；没有主观平衡结论。
- 已知环境日志：Unity Editor Search启动索引异常/后台证书网络提示与游戏代码无关；完整日志保留，测试完成且无C#编译错误。
- PASS：三种视口实拍已目视检查，字符/进度条没有越界，面板不遮住实拍角色/浮漂。
- 已知保留：Up水壶水花/壶口方向待美术；原因见README。

- 已修正验证断言：Unity Clip末尾采样余量使length=.82，实际结束事件=.8。首次最终校验日志FinalImport-First.log保留。
