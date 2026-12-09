# Step10 Editor / API 验证

Unity 6000.3.6f1 / 2026-10-23 09:53:16Z UTC

直接 API 与 Editor 夹具；真实键鼠/跨日订阅另见 Play 报告。

- PASS: Four original NPCs retain one interaction/collider each and unique profile IDs
- PASS: Original NPC transforms and original sprites retained
- PASS: One shared closed dialogue uses original Canvas/EventSystem, no open bag
- PASS: Profiles only hold static data; each starts0, runtime state on original NPC
- PASS: Distinct portrait/two topics/preferences: grandpa
- PASS: Explicit night > friendship >=40 > normal; midnight stays night: grandpa
- PASS: Distinct portrait/two topics/preferences: grandma
- PASS: Explicit night > friendship >=40 > normal; midnight stays night: grandma
- PASS: Distinct portrait/two topics/preferences: granddaughter_a
- PASS: Explicit night > friendship >=40 > normal; midnight stays night: granddaughter_a
- PASS: Distinct portrait/two topics/preferences: granddaughter_b
- PASS: Explicit night > friendship >=40 > normal; midnight stays night: granddaughter_b
- PASS: Existing world/economy retained
- PASS: Empty selected hotbar rejects without any events
- PASS: Tool gift is rejected without deletion/relationship change
- PASS: Liked gift removes1 from exact selected slot, +10 and one event each
- PASS: Repeated gift attempt same NPC/day does not consume or notify
- PASS: Neutral gift is exactly+3 and removes last1
- PASS: Disliked gift -5 clamps3 to0
- PASS: Liked gift +10 clamps95 to100
- PASS: At100 relationship stays100; valid gift still consumes1/uses day
- PASS: Items outside selected hotbar are not silently scanned for gift
- PASS: Chest-only stock never supplies a gift
- PASS: 12 synchronous attempts accept exactly1 gift
- PASS: Gift APIs never alter static profile or wallet
- PASS: Conflicting liked/disliked preference is a clear configuration error
- PASS: Setup twice preserves edited profile text/preferences/initial relationship/UI/distance/GUID
- PASS: Setup creates no duplicates and leaves original backpack layout intact
