namespace BossMod.Dawntrail.Savage.M12S2Lindwurm;

// Caster positions at each cast start in 8 Japanese kills; only rows where at least 80% of the kills agree within 4 units.
sealed class M12SP2IdleSpots(BossModule module) : Components.IdleSpots(module,
[
    (46341u, 1, 100.5f, 105f), (46376u, 2, 100f, 105f), (46345u, 1, 100.5f, 104f), (46322u, 1, 108.5f, 99.5f), (46323u, 1, 116.5f, 96.5f),
    (48303u, 1, 108f, 100.5f), (46345u, 2, 100.5f, 104f), (46368u, 3, 100.5f, 104.5f), (46373u, 3, 100.5f, 105f), (46188u, 1, 100.5f, 105.5f),
    (46388u, 1, 100.5f, 105.5f)
]);
