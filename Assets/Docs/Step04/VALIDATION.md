# Step 04 原生 Unity 数据与接线验证

Unity 6000.3.6f1 / 2026-10-22 12:38:06Z UTC

- PASS: Oak configured on existing scene instances: 19
- PASS: Pine configured on existing scene instances: 17
- PASS: OakStump configured on existing scene instances: 1
- PASS: PineStump configured on existing scene instances: 1
- PASS: Stone configured on existing scene instances: 12
- PASS: Ore configured on existing scene instances: 1
- PASS: Weed configured on existing scene instances: 7
- PASS: Every resource has one IToolTarget, valid configuration and existing spawner
- PASS: Step03 tree/stone probes removed from Game scene
- PASS: All configured drop positions have .4-unit clear margin, including deep water collision
- PASS: Weeds use nonblocking trigger colliders
- PASS: Tree stumps use existing sprites and smaller collider area
- PASS: Existing wood/stone/ore/fiber assets are referenced directly
- PASS: Repeated setup preserves edited HP, drop probability, position and component count
- PASS: Validation restores all required object references
- PASS: All original transform data preserved after reruns
- PASS: Invalid inclusive drop range produces explicit configuration error

## 导出与保护检查

- PASS: 所有 124 个原有 PNG、317 个原有 .meta 均逐字节不变；原物品、角色动画、Prefab 和基线场景保持不变。
- PASS: 原场景 110 个 Transform 块不变；仅移除四个已确认的 ToolTargetProbe；Prefab 引用和父节点完整保留。
- PASS: 已有 Assets 文件只修改 Game 场景和 Step03Setup 的探针让位检查；所有原运行时脚本不变。
- PASS: 回写前原场景 Hash 未发生并发变化；导出资源/Editor 源码与已测试副本逐字节一致。
- PASS: 原有 Prefab 属性覆写保留，只有 8 个快捷栏格根 Rect 的 Anchor/SizeDelta 由原 uGUI GridLayout 在保存时重新序列化；GridLayout 的 cellSize、间距、位置和 UI 控制引用均未修改，真实点击/移动/拆分测试通过。

## 实际环境与限制

主编辑器执行过初次接线和首轮验证；其窗口后来被手动操作并最小化，最终完整验证在同一工程的 .s4 短路径副本执行。没有重建地图，使用本地既有 Unity/PackageCache。最终通过 17 项原生检查、61 项真实 Play 检查，两次 Play 后退出验证 Editor。

批处理启动/重载期间 UnityEditor.Search.SearchDatabase 的索引初始化出现 ArgumentOutOfRangeException；未中断编译和玩法验收，日志保留于 Logs/Step04-Play.log，未修改 Unity、授权或系统环境。不能宣称整个 Editor Console 零异常。

三张实际 Game 截图已检查树身、退开后可见的树桩、清除后外观。用户人工连续动画、多分辨率观感及独立播放器构建仍未验证。
