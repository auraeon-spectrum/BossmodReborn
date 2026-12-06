namespace BossMod.Dawntrail.Ultimate.FRU;

// Where the Summoner stood still (at least 4s within 1.5 units) in Japanese kills on FFLogs, keyed by the enemy cast that had just started.
// Kept only when the stop shows up in at least 60% of the kills and 80% of those stops lie within 4 units of each other.
// 5 Summoner kills. Whole fight, phases 1 to 5.
sealed class FRUIdleSpots(BossModule module) : Components.IdleSpots(module,
[
    (40168u, 1, 100.5f, 106f), (40170u, 2, 100f, 105f), (40128u, 1, 103.5f, 97f), (40291u, 2, 100f, 101f), (40286u, 1, 99.5f, 100.5f),
    (40282u, 1, 102f, 106.5f), (40290u, 1, 102f, 108.5f), (40270u, 1, 103.5f, 108.5f), (40181u, 1, 102.5f, 100f), (40174u, 2, 100f, 100.5f),
    (40240u, 1, 102f, 102.5f), (40247u, 2, 100f, 99.5f), (40306u, 1, 100.5f, 106.5f), (40318u, 4, 100f, 108.5f), (40326u, 1, 99.5f, 106.5f),
    (40306u, 3, 100f, 104.5f)
]);
