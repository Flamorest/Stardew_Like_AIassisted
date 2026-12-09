# Step 15 Play Mode 验证

Unity 6000.3.6f1 / 2026-10-24 07:36:42Z UTC

合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。

- PASS: Fresh Play ignores existing disk slot and retains original defaults (frame 16)
- PASS: Editor ShiftF9 injects seeds without loading; plain F9 reserved (frame 331)
- PASS: Real hoe/rain/sow produce wet growing crop (frame 1611)
- PASS: Real can waters sunny dry cell (frame 3158)
- PASS: Real axe creates stump and wood pickup (frame 5554)
- PASS: Real pickaxe leaves partial HP for checkpoint (frame 6390)
- PASS: Real gift sets daily cap before save (frame 7064)
- PASS: Real quest turn-in before save gives100G once (frame 8197)
- PASS: Actual forest walk marks Active visited without reward (frame 10602)
- PASS: Real original chest E (frame 10972)
- PASS: Real Shift stores original stack (frame 11377)
- PASS: Real Shift withdraws unchanged stack (frame 11750)
- PASS: Real original chest E (frame 12321)
- PASS: Real Shift stores original stack (frame 12734)
- PASS: Real Shift withdraws unchanged stack (frame 13150)
- PASS: Real craft4fiber produces1rope (frame 14208)
- PASS: Real indoor BUY before save (frame 16682)
- PASS: Real indoor wood SELL before save (frame 17443)
- PASS: Real bag rearrangement preserves exact slot23 (frame 20115)
- PASS: Real G drops1 before save (frame 20698)
- PASS: Real ShiftG drops remaining stack (frame 20864)
- PASS: Real F5 writes readable JSON to separate test slot and Saved feedback (frame 21662)
- PASS: Real F9 restores every gameplay field after inventory/coins/crop/resource/quest/weather/date mutations (frame 22396)
- PASS: Restore closes J/modal, unlocks original inputs and does not reroll weather (frame 22396)
- PASS: NPC position/facing exactly restored at final notification before normal movement resumes (frame 22396)
- PASS: Earlier checkpoint restores same Whole tree, partial stone, stump and gift/quest state (frame 22396)
- PASS: Repeated F9 neither duplicates drops nor rewards (frame 22889)
- PASS: Loaded owner-locked G stack unlocks after actual leave/return (frame 23685)
- PASS: Real tools remove restored whole tree and partial stone (frame 28120)
- PASS: Both directions: earlier Whole then later Removed checkpoint restore same original objects (frame 28754)
- PASS: Real indoor F5 stores room/door/return point and logical room drop 0 (frame 30050)
- PASS: Real F9 returns to exact saved room/pose, original objects, hidden particles 0 (frame 31225)
- PASS: Actual indoor restored drop picks up once 0 (frame 31733)
- PASS: Original south E exits to saved actual return point 0 (frame 32320)
- PASS: Real indoor F5 stores room/door/return point and logical room drop 1 (frame 33663)
- PASS: Real F9 returns to exact saved room/pose, original objects, hidden particles 1 (frame 34826)
- PASS: Actual indoor restored drop picks up once 1 (frame 35309)
- PASS: Original south E exits to saved actual return point 1 (frame 35889)
- PASS: Real indoor F5 stores room/door/return point and logical room drop 2 (frame 37465)
- PASS: Real F9 returns to exact saved room/pose, original objects, hidden particles 2 (frame 38652)
- PASS: Actual indoor restored drop picks up once 2 (frame 39121)
- PASS: Original south E exits to saved actual return point 2 (frame 39704)
- PASS: Real bed E autosaves only stable next date/crop/rain after fade (frame 42514)
- PASS: Real F5/F9 during unfinished tool action reject without write or persistent input lock (frame 43246)
- PASS: Loading bed autosave restores once without growing another day (frame 44989)
- PASS: F5 during date fade rejects;02:00 never triggers bed autosave (frame 47021)
- PASS: F9 after rejected busy action restores usable input and saved date (frame 47229)

真实输入经合成Keyboard/Mouse→原Input System/uGUI/物理；API/fixture包括远程站位、额外材料/箱内容、跨日/冬季状态、两份已验证测试JSON切换及床前湿作物。只写Logs/Step15-SaveFixture，不碰用户正式槽。Windows独立验证另见下节；人工多分辨率/长期游玩：NOT TESTED。

## Windows独立程序（独立于以上50项Editor Play）

Windows64 Development构建成功，0构建错误；两个独立进程在Logs/Step15-WindowsFixture依次通过合成Keyboard F5写盘、F9读取。读进程先确认300G/空包初态，再验证1234G/木23/种子2、已播种湿田growth0、Active+visited森林任务与输入解锁。原正式路径没有被测试覆盖。日志：Logs/Step15-{Build,WindowsWrite,WindowsRead}.log；可读结果：Step15-WindowsBuild/Write/Read.txt。该开发构建含仅测试参数启用的临时探针，普通启动不运行探针；发行版性能/多分辨率与人工长期游玩未测。
- PASS: Third Play retains file but initializes world without autoload (frame 1)
- PASS: Real F9 across separate Play restores actual disk autosave and indoor return metadata (frame 175)
- PASS: After disk restart: E exit, I/Tab/J remain functional (frame 2316)

## 读档后原业务与进屋中拒绝快捷键定向回归

- PASS: Followup loads disk bed snapshot and exits through original E (frame 1835)
- PASS: After load chest stores original bag stack (frame 2548)
- PASS: After load chest returns wood while preserving other saved contents (frame 2888)
- PASS: After load chest stores original bag stack (frame 3712)
- PASS: After load chest returns wood while preserving other saved contents (frame 4037)
- PASS: After load workbench consumes fixture4fiber into one additional rope (frame 4855)
- PASS: After load indoor shop BUY works (frame 6924)
- PASS: After load indoor SELL uses restored wallet/inventory (frame 7663)
- PASS: After load independent new-day gift works with restored date (frame 10477)
- PASS: After load Ready exploration turn-in awards exactly50G (frame 11227)
- PASS: F9 from dialogue rolls reward/gift back without duplicate reward (frame 11482)
- PASS: Actual F9 during additive entrance rejects and preserves file/one room/input (frame 13336)
- PASS: After load hoe and can retain correct dry/wet behavior (frame 15066)
- PASS: After load API growth fixture then actual mature harvest/pickup (frame 15565)
