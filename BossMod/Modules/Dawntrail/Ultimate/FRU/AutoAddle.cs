namespace BossMod.Dawntrail.Ultimate.FRU;

// Mitigation plan from the Mana data center FRU chart (ffxiv.tuufless.com/mana/fru/mitigation), D4 and D3 columns.
// D4 Addle: Burnished Glory #1; Diamond Dust; Light Rampant; Shell Crusher (covers Shockwave Pulsar #1); Memory's End;
//           Crystallize Time (on the Oracle, who casts the raidwide); Akh Morn in phase 5.
// D3 Troubadour: Cyclonic Break (late in the cast bar); Burnished Glory #2; the Diamond Dust light-party stacks (Sinbound Holy);
//           Absolute Zero; Ultimate Relativity fire #2/#3; Darklit Dragonsong; Crystallize Time Hallowed Wings; Polarizing Strikes.
// Rows: (cast, occurrence (0 = every time), 0 Addle / 1 Troubadour, usable from, usable to) in seconds relative to the end of the cast.
sealed class FRUMitigation(BossModule module) : Components.AutoMitigation(module,
[
    ((uint)AID.BurnishedGlory, 1, 0, -5f, 0f),
    ((uint)AID.DiamondDust, 0, 0, -5f, 0f),
    ((uint)AID.LightRampant, 0, 0, -5f, 0f),
    ((uint)AID.ShellCrusher, 1, 0, -3f, 1f),
    ((uint)AID.MemorysEnd, 0, 0, -6f, 0f),
    ((uint)AID.CrystallizeTimeOracle, 0, 0, -6f, 0f),
    ((uint)AID.AkhMornPandora, 0, 0, -6f, 0f),
    ((uint)AID.CyclonicBreakBossStack, 0, 1, -3.5f, 0f),
    ((uint)AID.CyclonicBreakBossSpread, 0, 1, -3.5f, 0f),
    ((uint)AID.BurnishedGlory, 2, 1, -5f, 0f),
    ((uint)AID.SinboundHoly, 0, 1, -5f, 0f),
    ((uint)AID.AbsoluteZero, 0, 1, -5f, 0f),
    ((uint)AID.UltimateRelativity, 0, 1, 17f, 21f),
    ((uint)AID.DarklitDragonsongUsurper, 0, 1, -5f, 0f),
    ((uint)AID.CrystallizeTimeHallowedWings1, 0, 1, -4f, 0f),
    ((uint)AID.PolarizingStrikes, 0, 1, -4f, 0f)
]);
