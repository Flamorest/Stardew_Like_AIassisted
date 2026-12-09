# Step19 AI native Play verification

Synthetic Input System/uGUI and physics; staging/tools/temporary targets are explicit fixtures, not human play.

- PASS: One shared A* and4 original IDs /43items
First NPC (57.05, 24.00) -> (57.50, 23.90) Walking, clear=True
- PASS: First NPC physically walks original morning route
- PASS: Real E opens original moving resident dialogue
Other residents: grandma (69.50, 22.05) -> (70.00, 22.50) Walking; granddaughter_a (63.50, 20.05) -> (63.50, 20.00) Walking; granddaughter_b (79.50, 17.05) -> (79.00, 17.50) Walking
- PASS: Talking holds feet; other3 continue or finish their routes
- PASS: Talking faces player original idle frame
- PASS: Original topic text
- PASS: Real gift retains original transaction
- PASS: Second gift cannot consume
- PASS: Original quest accept
- PASS: 12:00 stores latest talker target without movement/replan
- PASS: Close replans latest period from actual feet
- PASS: Afternoon all4 actual feet reach original targets
- PASS: Afternoon sampled ground/solid clearance and FootSorting
- PASS: Afternoon original stand frame0
Afternoon moving unique sprites=8,4,8,1
- PASS: Original E identity /grandma
- PASS: Original E identity /granddaughter_a
- PASS: Original E identity /granddaughter_b
- PASS: Evening all4 actual feet reach original targets
- PASS: Evening sampled ground/solid clearance and FootSorting
- PASS: Evening original stand frame0
Evening moving unique sprites=8,9,9,9
- PASS: New day targets without home teleport
- PASS: Daily gift resets; friendship preserved
- PASS: Morning all4 actual feet reach original targets
- PASS: Morning sampled ground/solid clearance and FootSorting
- PASS: Morning original stand frame0
Morning moving unique sprites=9,9,9,8
- PASS: Rain uses original4 shelter targets
- PASS: Rain all4 actual feet reach original targets
- PASS: Rain sampled ground/solid clearance and FootSorting
- PASS: Rain original stand frame0
Rain moving unique sprites=9,8,9,8
- PASS: Snow same shelter no duplicate plans
- PASS: Sunny all4 actual feet reach original targets
- PASS: Sunny sampled ground/solid clearance and FootSorting
- PASS: Sunny original stand frame0
Sunny moving unique sprites=9,9,9,8

FIXTURE: temporary farm target / supplies below; original schedules do not naturally cross build zone. No schedule data saved.
- PASS: Unmodified legal farm zone has straight temporary route
Farm fixture start=(24, 62, 0) fence=(27, 62, 0) goal=(30, 62, 0)
- PASS: Before fence route crosses future cell
- PASS: Real B/click legally places future fence
- PASS: Moving NPC replans around fence
Detour: (25, 62, 0) -> (26, 62, 0) -> (26, 61, 0) -> (27, 61, 0) -> (28, 61, 0) -> (29, 61, 0) -> (30, 61, 0) -> (30, 62, 0)
- PASS: Actual detour arrives without fence contact
- PASS: Real Shift removal clears occupancy
- PASS: Removal permits straight7 cells
- PASS: Unreachable Blocked stable without frame retries
- PASS: Successful obstacle commit for retry
- PASS: Blocked retries once on obstacle change
- PASS: Real F5 saves intermediate feet/v1
- PASS: Load completes
- PASS: F9 restores middle position and replans, not endpoint
- PASS: Load completes
- PASS: Repeated F9 one rebuild/same4 instances
- PASS: Load never replays day/gift/quest
- PASS: Additive keeps4 residents/one nav /Farmhouse_Interior
- PASS: Indoor furniture never changes outdoor obstacles
- PASS: Additive keeps4 residents/one nav /BeachShop_Interior
- PASS: Additive keeps4 residents/one nav /BeachFamily_Interior
- PASS: Resource stage refreshes cache once
- PASS: Resource local cache equals live geometry
- PASS: Isolated save never formal LocalLow
