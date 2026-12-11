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

    [PropertyDisplay("Weighty Blow: AI hides behind the rocks clockwise from north-west", tooltip: "Macro: start north-west, go clockwise. The order is worked out from the rocks that actually landed on your platform, and the character moves on half a second after each blow (15 Japanese kills: north-west, north-east, south-east, south-west in all of them). If two or more of the others on your platform already hide behind a different rock, it goes with them.")]
    public bool WeightyBlowGame8 = true;

    [PropertyDisplay("Absolute Authority: party macro (flares leave the stack, fixed pairs)", tooltip: "Flare players leave the stack toward their pair's corner (D1/MT north-west, D2/ST north-east, D3/H1 south-west, D4/H2 south-east) even when 'ignore flares' above is on, and the two-player stack afterwards is taken with that partner. Taken from the macro only: none of the 15 Japanese kills checked reached this mechanic.")]
    public bool AbsoluteAuthorityGame8 = true;

    [PropertyDisplay("Coronation: Game8 spots for the terminal tethers", tooltip: "Each terminal starts on the middle of an edge and ends up between its two players. The player on its right-hand tether stays on that edge's middle, the player on its left-hand tether takes the corner clockwise from it (north > north-east, east > south-east, south > south-west, west > north-west). Also used by AI.")]
    public bool CoronationGame8 = true;
}
