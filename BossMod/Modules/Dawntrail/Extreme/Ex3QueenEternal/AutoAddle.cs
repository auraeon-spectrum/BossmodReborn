namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

// 8 Japanese kills, 28 caster Addles, spread thinly: Virtual Shift 6, World Shatter 6, the rest 1-3 each.
// Only the casts used at least six times are covered.
sealed class Ex3AutoAddle(BossModule module) : Components.AutoAddle(module, [(uint)AID.VirtualShiftWind, (uint)AID.VirtualShiftEarth, (uint)AID.VirtualShiftIce, (uint)AID.WorldShatterP1, (uint)AID.WorldShatterP2]);
