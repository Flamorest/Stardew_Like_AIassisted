# Step20 AnimalBoundary native Play verification

Synthetic Input System/uGUI and physics; staging/tools/temporary targets are explicit fixtures, not human play.

- PASS: Unfed day no age/product/feed
- PASS: Late deposit succeeds 0
- PASS: Late deposit succeeds 1
- PASS: Late deposit succeeds 2
- PASS: Late deposit succeeds 3
- PASS: Late deposits feed each Barn animal once only
- PASS: Empty bag deposit no stock loss
- PASS: Same-date settlement no repeated feeding
- PASS: F5 late-fed state valid
- PASS: F9 completes
- PASS: Restore animals/feed/positions exact before resume
- PASS: F9 completes
- PASS: Repeated F9 no duplicate IDs/no day
- PASS: Reject malformed duplicate IDs
- PASS: Reject malformed next ID
- PASS: Reject malformed unknown species
- PASS: Reject malformed wrong building
- PASS: Reject malformed age/adult mismatch
- PASS: Reject malformed NaN coordinates
- PASS: Reject malformed wrong room
- PASS: Reject malformed negative hay
- PASS: Reject malformed wrong settled date
- PASS: Reject malformed young product
- PASS: Reject malformed cow shorn
- PASS: uGUI purchase own species /chicken
- PASS: uGUI purchase own species /cow
- PASS: uGUI purchase own species /sheep
- PASS: uGUI purchase own species /goat
- PASS: Four purchase prices single deduction
- PASS: White cow shares adult logic and true white frames
- PASS: 20:00 moves same instances indoors
- PASS: F9 completes
- PASS: Night white-cow F9 preserves appearance/age
- PASS: Sunny return uses legal large-animal cells

FIXTURE: temporarily assign chicken arena to existing farm build zone solely for obstacle integration; original outdoor pens do not intersect that zone. No test target saved.
- PASS: Legal fence plus bounded animal route fixture
- PASS: Actual B/click placed original fence
- PASS: Animal physically reroutes to same target
- PASS: Original removal restores clear cell
- PASS: Real bed sleep auto-saves one new animal day
- PASS: F9 completes
- PASS: Sleep F9 does not re-run animal settlement
- PASS: Original4 NPCs still share A*
