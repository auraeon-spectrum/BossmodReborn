namespace BossMod.Dawntrail.Savage.M12SLindwurm;

// 8 Japanese kills, 30 caster Addles: 17 on The Fixer, 7 on Slaughtershed, 1 elsewhere, 5 not tied to a raidwide.
sealed class M12SP1AutoAddle(BossModule module) : Components.AutoAddle(module, [(uint)AID.TheFixer, (uint)AID.Slaughtershed1, (uint)AID.Slaughtershed2]);
