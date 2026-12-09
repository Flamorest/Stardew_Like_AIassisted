# Play Mode acceptance

Unity 6000.3.6f1; 2026-10-21 09:15:15Z UTC. Synthetic keyboard drives the actual PlayerMovement2D Update and Rigidbody2D FixedUpdate.

- PASS: Keyboard movement D
- PASS: Matching walk animation D
- PASS: Keyboard movement W
- PASS: Matching walk animation W
- PASS: Keyboard movement A
- PASS: Matching walk animation A
- PASS: Keyboard movement S
- PASS: Matching walk animation S
- PASS: Idle preserves last Down direction and stops velocity
- PASS: All character frames retain one Transform scale and 64 PPU
- PASS: Walked to (57, 23)
- PASS: Walked to (69, 21)
- PASS: Walked to (63, 19)
- PASS: Walked to (79, 16)
- PASS: Walked to (75, 23)
- PASS: Walked to (76, 9)
- PASS: Pier end blocks entry into deep water
- PASS: Camera followed player to the beach

This is a real Play Mode automation check, not a human visual/smoothness assessment. Grid routes use conservative clearance. No gameplay systems are added by this Editor-only test.
