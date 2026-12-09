# Actual-map A* API assertions

- PASS One shared instance and original4 IDs
- PASS grandpa schedule (57, 24, 0) -> (75, 16, 0)
- PASS Every edge cardinal, unit cost
- PASS grandpa schedule (75, 16, 0) -> (66, 21, 0)
- PASS Every edge cardinal, unit cost
- PASS grandpa schedule (66, 21, 0) -> (56, 25, 0)
- PASS Every edge cardinal, unit cost
- PASS grandpa schedule (56, 25, 0) -> (56, 25, 0)
- PASS Every edge cardinal, unit cost
- PASS grandma schedule (69, 22, 0) -> (71, 22, 0)
- PASS Every edge cardinal, unit cost
- PASS grandma schedule (71, 22, 0) -> (62, 22, 0)
- PASS Every edge cardinal, unit cost
- PASS grandma schedule (62, 22, 0) -> (60, 25, 0)
- PASS Every edge cardinal, unit cost
- PASS grandma schedule (60, 25, 0) -> (60, 25, 0)
- PASS Every edge cardinal, unit cost
- PASS granddaughter_a schedule (63, 20, 0) -> (65, 18, 0)
- PASS Every edge cardinal, unit cost
- PASS granddaughter_a schedule (65, 18, 0) -> (51, 36, 0)
- PASS Every edge cardinal, unit cost
- PASS granddaughter_a schedule (51, 36, 0) -> (54, 25, 0)
- PASS Every edge cardinal, unit cost
- PASS granddaughter_a schedule (54, 25, 0) -> (54, 25, 0)
- PASS Every edge cardinal, unit cost
- PASS granddaughter_b schedule (79, 17, 0) -> (61, 21, 0)
- PASS Every edge cardinal, unit cost
- PASS granddaughter_b schedule (61, 21, 0) -> (77, 18, 0)
- PASS Every edge cardinal, unit cost
- PASS granddaughter_b schedule (77, 18, 0) -> (62, 25, 0)
- PASS Every edge cardinal, unit cost
- PASS granddaughter_b schedule (62, 25, 0) -> (62, 25, 0)
- PASS Every edge cardinal, unit cost
- PASS Sea and empty/out-of-bounds not walkable
- PASS No route into sea / far unreachable goal
- PASS Start equals goal returns1
- PASS 4-neighbour Manhattan optimal U detour cost12
- PASS Disconnected free target safely empty
Fallback example: (65, 12, 0) -> (65, 13, 0)
- PASS Blocked actual map goal finite nearby reachable stand
- PASS Queries use a single static build

checks=40; queries=21; worstMs=4.191; staticBuilds=1
