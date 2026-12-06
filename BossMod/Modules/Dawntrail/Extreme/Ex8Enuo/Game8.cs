namespace BossMod.Dawntrail.Extreme.Ex8Enuo;

// Where the Summoner stood still (at least 4s within 1.5 units) in Japanese kills on FFLogs, keyed by the enemy cast that had just started.
// Kept only when the stop shows up in at least 60% of the kills and 80% of those stops lie within 4 units of each other.
// 6 Summoner kills. Waymarks in those kills: A (100,88) B (112,100) C (100,113) D (88,100), 1 (91,91) 2 (109,91) 3 (109,109) 4 (91,109).
sealed class Ex8IdleSpots(BossModule module) : Components.IdleSpots(module,
[
    (0u, 0, 100.5f, 107f), (50032u, 1, 107f, 100f), (49978u, 1, 101f, 103f), (50033u, 1, 106.5f, 100f), (50010u, 1, 92.5f, 93.5f),
    (50046u, 1, 103.5f, 101f), (50047u, 1, 103f, 103.5f), (50033u, 2, 107f, 101f), (48475u, 2, 101f, 100.5f), (50033u, 3, 107.5f, 100f)
]);

// 6 Summoner kills: Addle went on Lightless World 5, Dimension Zero 5, Meteorain 4, Almagest 3; nothing else more than twice.
sealed class Ex8AutoAddle(BossModule module) : Components.AutoAddle(module, [(uint)AID.Meteorain, (uint)AID.Almagest, (uint)AID.LightlessWorldCastbar, (uint)AID.DimensionZeroCastbar]);
