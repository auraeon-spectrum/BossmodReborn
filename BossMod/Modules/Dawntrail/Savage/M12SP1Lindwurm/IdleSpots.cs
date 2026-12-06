namespace BossMod.Dawntrail.Savage.M12SLindwurm;

// Where the Summoner stood still (at least 4s within 1.5 units) in Japanese kills on FFLogs, keyed by the enemy cast that had just started.
// Kept only when the stop shows up in at least 60% of the kills and 80% of those stops lie within 4 units of each other.
// 6 Summoner kills.
sealed class M12SP1IdleSpots(BossModule module) : Components.IdleSpots(module,
[
    (0u, 0, 100.5f, 103f), (46295u, 2, 100f, 100f), (46257u, 1, 100f, 101f), (47555u, 1, 101f, 100f), (47548u, 1, 99.5f, 98f)
]);
