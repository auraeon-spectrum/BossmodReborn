namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

[ConfigDisplay(Order = 0x010, Parent = typeof(DawntrailConfig))]
sealed class Ex3QueenEternalConfig() : ConfigNode()
{
    [PropertyDisplay("Absolute Authority: ignore flares, stack together")]
    public bool AbsoluteAuthorityIgnoreFlares = true;

    [PropertyDisplay("Fixed bridge spots for West/East tethers", tooltip: "West/East stretch tethers without crossing is typically used on EU/NA partyfinder, the other option is usually used by JP")]
    [PropertyCombo("No crossing", "Cross (JP)")]
    public bool SideTethersCrossStrategy = false;

    [PropertyDisplay("Rush tethers: AI gathers in the middle, then runs to the fixed spot", tooltip: "Everyone waits on the middle strip until tethered, then runs to the spot drawn for their pillar (set the option above to 'Cross (JP)' for JP parties). Measured from a Japanese kill: both sets of tethers resolve together, about 12s after the first set appears.")]
    public bool RushAISpots = false;

    [PropertyDisplay("Meteor Impact: Game8 rocks", tooltip: "Only melee and tanks place rocks on the platforms (both rounds). Healers and ranged hover in the gap between the platforms so their rocks fall. Changes the hint and moves AI into the gap.")]
    public bool MeteorImpactGame8 = false;
}
