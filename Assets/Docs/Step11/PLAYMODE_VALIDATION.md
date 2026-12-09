# Step 11 Play Mode 验证

Unity 6000.3.6f1 / 2026-10-24 01:24:08Z UTC

合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。

- PASS: Play starts at original4 spawn positions/identities with one morning plan (frame 1)
- PASS: All4 autonomous kinematic NPCs move while test clock is paused (frame 1)
- PASS: Original real E catches moving Grandpa on same root/collider (frame 65)
- PASS: Only current dialogue NPC stops; other3 continue their routes (frame 215)
- PASS: Actual gift during Talking removes1, gives10 and preserves exact stopped position (frame 545)
- PASS: Closing dialogue resumes original cached route without new BFS or relationship reset (frame 846)
- PASS: All4 actually reach morning goals and face assigned Idle direction (frame 6164)
- PASS: Morning arrival uses Idle frame0 and original moving foot sorting (frame 6164)
- PASS: 12:00 during dialogue updates all targets once but keeps current NPC stopped (frame 6691)
- PASS: 13:00 in same period does not re-run BFS or move current talker (frame 6776)
- PASS: All4 actually reach afternoon goals and face assigned Idle direction (frame 13906)
- PASS: Afternoon executes updated goal, keeps friendship/daily cap and safe routes (frame 13906)
- PASS: Original E shows own portrait/name/topics after travel: grandma (frame 15296)
- PASS: Own actual topic1 remains usable: grandma (frame 15537)
- PASS: Original E shows own portrait/name/topics after travel: granddaughter_a (frame 15808)
- PASS: Own actual topic1 remains usable: granddaughter_a (frame 16037)
- PASS: Original E shows own portrait/name/topics after travel: granddaughter_b (frame 16317)
- PASS: Own actual topic1 remains usable: granddaughter_b (frame 16580)
- PASS: 18:00 during A dialogue caches evening destination without drift (frame 16917)
- PASS: All4 actually reach evening goals and face assigned Idle direction (frame 22014)
- PASS: 00:00 stays same evening/game day; no new BFS and gift cap stays used (frame 22443)
- PASS: 02:00 auto-day closes bound dialogue, resets home and plans morning exactly once (frame 22552)
- PASS: All4 actually reach new-day morning goals and face assigned Idle direction (frame 28858)
- PASS: All16 person/direction combinations use multiple actual walk sprites (frame 28858)
- PASS: New day accepts second actual gift, cumulative relationship becomes20 (frame 29214)
- PASS: Re-enabling mover picks current period once, without resetting relationship/daily gift (frame 29482)
- PASS: Real farmhouse E uses same new-day morning route and daily reset (frame 30490)
- PASS: All4 actually reach post-sleep morning goals and face assigned Idle direction (frame 36080)
- PASS: All natural trajectories stayed on valid terrain/solids; no periodic BFS spam (frame 36080)
- PASS: Unreachable goal stays Idle and reports exactly once without teleport/retries (frame 36420)
- PASS: Actual collider sweep waits for player without pushing or dynamic replan (frame 37199)
- PASS: Player leaves and NPC resumes same cached route to goal (frame 37952)
- PASS: Original fish-shop E/real Buy is reachable with mobile NPCs (frame 38641)
- PASS: Unrelated Shop UI does not globally pause walking NPCs (frame 38900)
- PASS: Original beach chest E remains reachable (frame 39499)
- PASS: Original farm chest E remains reachable (frame 40099)
- PASS: Original workbench E and actual Craft remain usable (frame 40898)
- PASS: No-profile farm sign keeps original timed E prompt (frame 41444)
- PASS: Old sign still auto-closes (frame 43932)
- PASS: Original tree/ore tools and physical drops still supply materials (frame 48650)
- PASS: Original Hoe/plant/Can restores wet crop with mobile NPCs (frame 51163)
- PASS: One shared DayChanged grows crop once and preserves relationship (frame 51163)

移动由真实Kinematic Rigidbody2D/FixedUpdate/Collider.Cast执行，轨迹随物理时间变化采样检查地形与实体，Sprite按真实Renderer采样。早/午/晚及午夜边界用Editor设置前一tick后调用正常AdvanceTime，时间暂停仅是观察夹具，NPC仍正常更新。实际E捕获移动对象、话题/送礼/关闭、农舍睡觉、箱子/商店/合成/工具/农田回归均为合成Keyboard/Mouse经过Input System与uGUI；精确站位由Editor准备。无路/玩家阻挡两项明确使用临时运行配置，结束恢复；故意无路产生一条预期Warning。没有运行旧步骤完整验收。



定向复测：重进Play复原与移动中对话，朝向按玩家实际相对位置核对。
- PASS: Second Play restores original spawn positions/identities,0 relationship and morning plan (frame 2)
- PASS: Second Play restores old empty bag/chests,300G,date/field/presets/resources (frame 2)
- PASS: Followup real E catches moving NPC and correct portrait (playerFacing=2, state=Talking) (frame 456)
- PASS: Followup topic and facing match actual relative position (actual=0, expected=0, sprite=Down_0) (frame 775)
- PASS: Followup gift keeps NPC stopped and changes only selected item/relationship (frame 1032)
- PASS: Followup closes and resumes same plan without resetting gift cap (frame 1456)
