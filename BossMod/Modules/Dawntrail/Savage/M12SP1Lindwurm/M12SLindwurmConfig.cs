namespace BossMod.Dawntrail.Savage.M12SLindwurm;

[ConfigDisplay(Order = 0x15F, Parent = typeof(DawntrailConfig))]
public sealed class M12SLindwurmConfig : ConfigNode
{
    [PropertyDisplay("Slaughtershed: Game8 positions", tooltip: "Before the cast, tanks/healers gather at waymark A and DPS in the middle. The role with spread markers takes a fixed 2x2 grid in the larger safe corner (corner: H1/R1, north inner: MT/M1, wall lower: H2/R2, inner lower: OT/M2); the other role stacks in the smaller safe corner. Also used by AI.")]
    public bool SlaughtershedGame8 = false;
}
