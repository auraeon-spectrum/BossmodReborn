namespace BossMod.Dawntrail.Ultimate.FRU;

// 4 Japanese kills, 31 caster Addles. Phases 1-3 only so far: Burnished Glory 3, Diamond Dust 2, Light Rampant 2 (+2 on the Banish right after it),
// Ultimate Relativity 2, Shockwave Pulsar 2+. Phases 4 and 5 still have to be read from the logs.
sealed class FRUAutoAddle(BossModule module) : Components.AutoAddle(module, [(uint)AID.BurnishedGlory, (uint)AID.DiamondDust, (uint)AID.LightRampant, (uint)AID.UltimateRelativity, (uint)AID.ShockwavePulsar]);
