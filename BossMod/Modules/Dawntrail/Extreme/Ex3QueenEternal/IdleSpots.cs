namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

// Where the Summoner stood still (at least 4s within 1.5 units) in Japanese kills on FFLogs, keyed by the enemy cast that had just started.
// Kept only when the stop shows up in at least 60% of the kills and 80% of those stops lie within 4 units of each other.
// 6 Summoner kills. Summoners rarely stand still in the same place in this fight, so only two stops qualify.
sealed class Ex3IdleSpots(BossModule module) : Components.IdleSpots(module,
[
    (40970u, 1, 110.5f, 95.5f), (41000u, 1, 99f, 95f)
]);
