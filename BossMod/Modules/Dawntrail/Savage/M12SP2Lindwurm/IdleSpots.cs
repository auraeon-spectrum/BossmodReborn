namespace BossMod.Dawntrail.Savage.M12S2Lindwurm;

// Where the Summoner stood still (at least 4s within 1.5 units) in Japanese kills on FFLogs, keyed by the enemy cast that had just started.
// Kept only when the stop shows up in at least 60% of the kills and 80% of those stops lie within 4 units of each other.
// 6 Summoner kills.
sealed class M12SP2IdleSpots(BossModule module) : Components.IdleSpots(module,
[
    (46305u, 1, 103.5f, 105f), (46341u, 1, 99.5f, 103.5f), (46376u, 2, 101.5f, 104f), (46368u, 2, 102f, 106f), (46377u, 1, 118.5f, 96f),
    (46188u, 1, 100.5f, 100.5f)
]);
