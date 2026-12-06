namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

[ConfigDisplay(Order = 0x010, Parent = typeof(DawntrailConfig))]
sealed class Ex3QueenEternalConfig() : ConfigNode()
{
    [PropertyDisplay("Absolute Authority: ignore flares, stack together")]
    public bool AbsoluteAuthorityIgnoreFlares = true;

    [PropertyDisplay("Fixed bridge spots for West/East tethers", tooltip: "West/East stretch tethers without crossing is typically used on EU/NA partyfinder, the other option is usually used by JP")]
    [PropertyCombo("No crossing", "Cross (JP)")]
    public bool SideTethersCrossStrategy = false;

    [PropertyDisplay("West/East tethers: fixed corner by role (DPS north-east, tanks and healers south-west)", tooltip: "Everyone starts in the middle; when the second set of tethers appears, DPS run north-east and tanks/healers run south-west. Overrides the bridge spot option above, and lets AI move to the spot.")]
    public bool SideTethersByRole = false;
}
