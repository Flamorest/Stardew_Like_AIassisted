# Step17 Fishing native Play verification

Synthetic Input System/uGUI and physics; staging/tools/temporary targets are explicit fixtures, not human play.

- PASS: Fresh300G/24empty slots; no Editor tool/rod injection

NATURAL INPUT ROUTE: default spawn/300G/empty bag, physical WASD/doors/counter/normal rod purchase; no teleport/material injection. Clock slowed to10s/tick for this test only.

- PASS: Physical shoreline shop door E
- PASS: Physical counter E opens original shop
- PASS: Rod visible on original buy page2
- PASS: uGUI normal purchase1 rod100G

Existing loose stone was automatically picked up along the real route; rod selected by actual number key at slot 2, not assumed to be slot1.

- PASS: Natural physical shore click starts Sea cast
- PASS: World line/bobber enter real water
- PASS: Fishing blocks1-8/I/J/G/E and retains rod
- PASS: Space edge answers bite and opens tension window
- PASS: Actual F5 Busy in minigame
- PASS: Actual F9 Busy in minigame
- PASS: Observe/slack/reel policy catches fish
- PASS: Sea success exactly1 actual fish / actual result icon
- PASS: Physical shoreline shop door E
- PASS: Physical counter E opens original shop
- PASS: uGUI fish sale exact configured price, no duplicate fish
- PASS: Natural pond click selects Freshwater pool
- PASS: Space edge answers bite and opens tension window
- PASS: Actual F5 Busy in minigame
- PASS: Actual F9 Busy in minigame
- PASS: Observe/slack/reel policy catches fish
- PASS: Natural pond catches exactly1 freshwater fish
- PASS: New fish/rod real F5 creates v1 JSON

BOUNDARY/API FIXTURES from here: safe shore/indoor staging, accelerated bite wait0.12s, full bag, dates/weather, nine-item JSON and copied legacyv1. Tool/space/Escape/F5/F9 inputs still pass through actual Input System.

- PASS: Nine fish+rod and two chest slot23 restore through v1
- PASS: Repeat F9 neither fish reward/drop nor weather reroll
- PASS: Actual Step15 legacyv1 F9 restores without migration/rewards
- PASS: Return from legacy to new fish checkpoint
- PASS: Config smart policy catches within90s fish_sea_blue
  duration=10.85s (pure numeric fixture)
- PASS: Always held breaks line fish_sea_blue
- PASS: Config smart policy catches within90s fish_sea_silver
  duration=10.85s (pure numeric fixture)
- PASS: Always held breaks line fish_sea_silver
- PASS: Config smart policy catches within90s fish_sea_gold
  duration=20.82s (pure numeric fixture)
- PASS: Always held breaks line fish_sea_gold
- PASS: Config smart policy catches within90s fish_sea_orange
  duration=18.40s (pure numeric fixture)
- PASS: Always held breaks line fish_sea_orange
- PASS: Config smart policy catches within90s fish_sea_red
  duration=24.77s (pure numeric fixture)
- PASS: Always held breaks line fish_sea_red
- PASS: Config smart policy catches within90s fish_sea_purple
  duration=21.92s (pure numeric fixture)
- PASS: Always held breaks line fish_sea_purple
- PASS: Config smart policy catches within90s fish_fresh_brown
  duration=10.85s (pure numeric fixture)
- PASS: Always held breaks line fish_fresh_brown
- PASS: Config smart policy catches within90s fish_fresh_green
  duration=18.40s (pure numeric fixture)
- PASS: Always held breaks line fish_fresh_green
- PASS: Config smart policy catches within90s fish_fresh_jade
  duration=21.92s (pure numeric fixture)
- PASS: Always held breaks line fish_fresh_jade
- PASS: 30/120Hz four-second distance within0.02
- PASS: Actual left click casts at Sea
- PASS: Esc cancels/unlocks/clears all transient visuals Casting
- PASS: Actual left click casts at Sea
- PASS: Esc cancels/unlocks/clears all transient visuals Waiting
- PASS: Actual left click casts at Sea
- PASS: Esc cancels/unlocks/clears all transient visuals BiteWindow
- PASS: Actual left click casts at Sea
- PASS: Esc cancels/unlocks/clears all transient visuals Minigame
- PASS: Actual left click casts at Sea
- PASS: Missed bite fails with reason/no reward
- PASS: Actual left click casts at Sea
- PASS: Space edge answers bite and opens tension window
- PASS: Actual F5 Busy in minigame
- PASS: Actual F9 Busy in minigame
- PASS: Observe/slack/reel policy catches fish
- PASS: Full bag produces exactly1 shore fish, not bag+drop
- PASS: Original stationary pickup retry collects full-bag fish once
- PASS: Actual left click casts at Sea
- PASS: Rod removed by external inventory API cancels safely
- PASS: Actual left click casts at Sea
- PASS: Day fade cancels fishing without stuck lock
- PASS: Actual left click casts at Sea
- PASS: Additive transition cancels fishing/clears bobber
- PASS: Indoors rejects casting
- PASS: Facing land from shoreline rejects cast
- PASS: Distant inland rejects cast
- PASS: Actual left click casts at Freshwater
- PASS: Season/weather retains freshwater landing Spring
- PASS: Actual left click casts at Freshwater
- PASS: Season/weather retains freshwater landing Summer
- PASS: Actual left click casts at Freshwater
- PASS: Season/weather retains freshwater landing Fall
- PASS: Actual left click casts at Freshwater
- PASS: Season/weather retains freshwater landing Winter

Human play/listening NOT TESTED. Actual screenshots include640 native workflow; compact minigame captures at491/640/960 below are staged real Input System rounds.

- PASS: Actual left click casts at Sea
- PASS: Actual left click casts at Sea
- PASS: Actual left click casts at Sea

## Additional real-input regression (API staging/materials explicitly used)

- PASS: Real G drops exactly1 fish
- PASS: Real ShiftG drops remaining fish without instant owner pickup
- PASS: Actual leave/return picks all fish back once
- PASS: Real E opens original chest chest_beach
- PASS: Real Shift transfer stores fish chest_beach
- PASS: Real Shift withdraw preserves fish count chest_beach
- PASS: Real E opens original chest chest_farm
- PASS: Real Shift transfer stores fish chest_farm
- PASS: Real Shift withdraw preserves fish count chest_farm
- PASS: All9 fish legal sale / exact delta fish_sea_blue
- PASS: All9 fish legal sale / exact delta fish_sea_silver
- PASS: All9 fish legal sale / exact delta fish_sea_gold
- PASS: All9 fish legal sale / exact delta fish_sea_orange
- PASS: All9 fish legal sale / exact delta fish_sea_red
- PASS: All9 fish legal sale / exact delta fish_sea_purple
- PASS: All9 fish legal sale / exact delta fish_fresh_brown
- PASS: All9 fish legal sale / exact delta fish_fresh_green
- PASS: All9 fish legal sale / exact delta fish_fresh_jade
- PASS: Rod remains non-sale tool
- PASS: Actual world click cannot cast through valid-water modal bag
- PASS: Rod cannot drop through modal bag
- PASS: Actual world click cannot cast through valid-water modal chest
- PASS: Rod cannot drop through modal chest
- PASS: Actual world click cannot cast through valid-water modal craft
- PASS: Rod cannot drop through modal craft
- PASS: Actual world click cannot cast through valid-water modal shop
- PASS: Rod cannot drop through modal shop
- PASS: Actual world click cannot cast through valid-water modal talk
- PASS: Rod cannot drop through modal talk
- PASS: Actual world click cannot cast through valid-water modal journal
- PASS: Rod cannot drop through modal journal
- PASS: ShiftG blocked during active fishing
- PASS: Actual always-held input breaks line with reason/no reward
- PASS: Actual released input lets fish escape without reward
- PASS: Real walking is blocked at water collision
- PASS: Solid obstruction blocks front-water cast
- PASS: Original surf and dock tiles are not landing water
- PASS: 02:00 rollover cancels fish/UI/lock exactly once
- PASS: Forced original sleep cancels fish and keeps original fade
- PASS: Bed autosave completes after cancellation with validv1
