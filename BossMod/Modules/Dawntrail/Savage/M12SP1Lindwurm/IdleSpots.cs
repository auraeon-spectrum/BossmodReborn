namespace BossMod.Dawntrail.Savage.M12SLindwurm;

// Caster positions at each cast start in 8 Japanese kills; only rows where at least 80% of the kills agree within 4 units.
sealed class M12SP1IdleSpots(BossModule module) : Components.IdleSpots(module,
[
    (0u, 0, 100f, 101f), (46295u, 1, 100f, 101f), (48829u, 1, 86f, 87f), (46185u, 1, 86f, 87f), (46238u, 2, 92.5f, 97f),
    (46295u, 2, 100f, 100f), (48830u, 1, 100f, 100f), (46262u, 2, 100f, 100f), (47556u, 1, 101f, 101f), (48649u, 1, 101f, 101f),
    (46240u, 1, 96.5f, 106.5f), (46245u, 1, 96.5f, 106.5f), (46244u, 1, 96.5f, 106f), (46257u, 1, 101f, 99.5f), (47555u, 1, 101f, 100.5f),
    (46229u, 2, 100f, 100f), (47548u, 1, 99f, 97f), (47548u, 2, 100.5f, 99f)
]);
