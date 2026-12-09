# Step20 Animals native Play verification

Synthetic Input System/uGUI and physics; staging/tools/temporary targets are explicit fixtures, not human play.

- PASS: Default300G/empty bag/49 IDs/four free distinct species
- PASS: Cow starts adult; other3 young
- PASS: All starts valid bounded cells / no visual stretching
- PASS: Actual bounded autonomous wander with original frames
- PASS: Real Coop door/room/feeder
- PASS: Real Barn door/room/feeder
- PASS: Original fish shop opens
- PASS: Real hay purchase20 costs100G
- PASS: Real E feeder /coop
- PASS: Real E feeder /barn
- PASS: Four animals consume exactly1/day and independent troughs
Care id=2 cow: petted=True, ready=False, bag=0
- PASS: Real E care marked once
Care id=2 cow: petted=True, ready=False, bag=0
- PASS: Repeated care consumes/produces nothing
- PASS: First fed day cow milk ready; babies grow1
- PASS: Repeated daily entry idempotent
Care id=2 cow: petted=True, ready=False, bag=1
- PASS: Actual E collects exactly1 normal cow milk
F5: Saved
- PASS: Actual F5 writes husbandry v1
- PASS: F9 complete
- PASS: F9 exact business/feed/day markers
- PASS: F9 complete
- PASS: Repeated F9 no animal/NPC duplication
- PASS: Real original-shop sale exact1 /cow_milk

API FIXTURES BELOW: hay supplies/date advance/position and bag fill; prior workflow used ordinary300G.
- PASS: Exactly3 fed days chicken adult, sheep/goat young
- PASS: Exactly4 fed days sheep/goat adult
- PASS: Chicken3/sheep4/goat4 growth reached adult
- PASS: All four products ready after fed adult days
- PASS: Uncollected products stay single ready state over3 days
Care id=3 sheep: petted=True, ready=False, bag=1
- PASS: Sheep wool collected and switches sheared frames
Care id=1 chicken: petted=True, ready=False, bag=1
Care id=2 cow: petted=True, ready=False, bag=1
Care id=4 goat: petted=True, ready=False, bag=1
- PASS: Egg/milk/goatmilk enter original inventory
- PASS: Real original-shop sale exact1 /egg_brown
- PASS: Real original-shop sale exact1 /cow_milk
- PASS: Real original-shop sale exact1 /goat_milk
- PASS: Real original-shop sale exact1 /wool
- PASS: Wool regrows after3 fed days
Care id=3 sheep: petted=True, ready=True, bag=0
- PASS: Full bag retains wool and unshorn appearance
Care id=3 sheep: petted=True, ready=False, bag=1
- PASS: Free slot permits one wool recovery
- PASS: Rain switches same animal IDs to own indoor region
- PASS: Indoor Barn visible3 / Coop hidden1
- PASS: Rain indoor F5 writes actual current state
- PASS: F9 complete
- PASS: Rain indoor F9 preserves sheared and region
- PASS: Snow indoor ownership stable
- PASS: Sunny returns same animals outdoors
- PASS: Insufficient gold does not purchase adult cow
- PASS: Real E animal market uses modal input
- PASS: Actual purchase new unique persistent ID
- PASS: Full Barn rejects purchase without charge
Legacy validation reason=none
- PASS: Legacy no-animals v1 validates /Logs/Step15-SaveFixture/ApiSnapshot.json
- PASS: F9 complete
- PASS: Legacy stays empty, business preserved /Logs/Step15-SaveFixture/ApiSnapshot.json
- PASS: F9 complete
- PASS: Old repeated F9 never grants starter animals
Legacy validation reason=none
- PASS: Legacy no-animals v1 validates /Logs/Step19/WindowsFixture/save_01.json
- PASS: F9 complete
- PASS: Legacy stays empty, business preserved /Logs/Step19/WindowsFixture/save_01.json
- PASS: F9 complete
- PASS: Old repeated F9 never grants starter animals
- PASS: Formal slot untouched
