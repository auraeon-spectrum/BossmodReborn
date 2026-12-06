namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

[ConfigDisplay(Order = 0x010, Parent = typeof(DawntrailConfig))]
sealed class Ex3QueenEternalConfig() : ConfigNode()
{
    [PropertyDisplay("Absolute Authority: ignore flares, stack together")]
    public bool AbsoluteAuthorityIgnoreFlares = true;

    [PropertyDisplay("Fixed bridge spots for West/East tethers", tooltip: "West/East stretch tethers without crossing is typically used on EU/NA partyfinder, the other option is usually used by JP")]
    [PropertyCombo("No crossing", "Cross (JP)")]
    public bool SideTethersCrossStrategy = true;

    [PropertyDisplay("Rush tethers: AI gathers in the middle, then runs to the fixed spot", tooltip: "Everyone waits on the middle strip until tethered, then runs to the spot drawn for their pillar (set the option above to 'Cross (JP)' for JP parties). Measured from a Japanese kill: both sets of tethers resolve together, about 12s after the first set appears.")]
    public bool RushAISpots = true;

    [PropertyDisplay("Meteor Impact: Game8 rocks", tooltip: "Only melee and tanks place rocks on the platforms (both rounds). Healers and ranged hover in the gap between the platforms so their rocks fall. Changes the hint and moves AI into the gap.")]
    public bool MeteorImpactGame8 = true;

    [PropertyDisplay("Earth towers: Game8 assignments", tooltip: "Laws of Earth (8 towers): north row melee outside, tanks inside; south row ranged outside, healers inside; MT/H1/M1/R1 west, OT/H2/M2/R2 east. Gravitational Empire (4 towers): the two free players on each platform take north/south by melee > tank > ranged > healer. Needs all party roles assigned; otherwise towers stay open to anyone.")]
    public bool TowersGame8 = true;

    [PropertyDisplay("Wind party stacks: Game8 sides", tooltip: "Aeroquell 4-player stacks: MT/H1/M1/R1 north-west, OT/H2/M2/R2 south-east. Also used by AI.")]
    public bool WindStacksGame8 = true;

    [PropertyDisplay("Wind chains and knockback: Game8 flow", tooltip: "After the party stacks everyone gathers in the middle; when the chains appear DPS run north-east and tanks/healers south-west; after the chain breaks DPS take the knockback in the north row and tanks/healers in the south row. Also used by AI.")]
    public bool WindFlowGame8 = true;

    [PropertyDisplay("Gravitational Empire: Game8 spots for defamation and cone tether", tooltip: "Defamation: ranged go south of their own platform, others off its outer edge. Cone tether: north of your own platform, DPS outside, tanks and healers inside. Also used by AI.")]
    public bool GravitationalEmpireGame8 = true;
}
