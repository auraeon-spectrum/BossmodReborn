namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

// Caster positions at each cast start in 8 Japanese kills; only rows where at least 80% of the kills agree within 4 units.
// These kills push phase 1 before the ice platform, so there are no rows for it.
sealed class Ex3IdleSpots(BossModule module) : Components.IdleSpots(module,
[
    (40972u, 1, 101f, 99f), (40995u, 1, 104.5f, 97f), (40997u, 1, 100f, 93f), (41038u, 1, 100f, 101f), (41011u, 1, 105f, 99.5f),
    (40988u, 2, 105f, 100f), (40970u, 2, 104.5f, 101f), (41027u, 4, 100.5f, 101f), (41040u, 1, 111f, 101f)
]);
