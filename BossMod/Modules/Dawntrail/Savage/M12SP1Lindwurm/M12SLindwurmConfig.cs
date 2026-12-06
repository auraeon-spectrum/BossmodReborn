namespace BossMod.Dawntrail.Savage.M12SLindwurm;

[ConfigDisplay(Order = 0x15F, Parent = typeof(DawntrailConfig))]
public sealed class M12SLindwurmConfig : ConfigNode
{
    [PropertyDisplay("Mortal Slayer: Game8 order", tooltip: "MT group (MT, H1, M1, R1) west, ST group (OT, H2, M2, R2) east. Green orbs on a side: healer, melee, ranged, then the other side's ranged. Purple orbs: that side's tank, then the other tank. Shows your spot and turn; AI waits at the back, steps up for its own orb and goes back.")]
    public bool MortalSlayerGame8 = false;

    [PropertyDisplay("Act 1 puddle drops: Game8 group path", tooltip: "Stack in the north-west corner after the Act 1 cast and walk towards the middle with the party, dropping four sets of puddles. Follows the party if it is already moving as a group. Also used by AI.")]
    public bool Act1PuddlesGame8 = false;

    [PropertyDisplay("Act 1 spread/stack: Game8 spots", tooltip: "After the puddle drops, on the side Ravenous Reach leaves safe: the role with spread debuffs lines up north to south (MT/M1, OT/M2, H1/R1, H2/R2), the other role stacks along the north edge in the corner. No spot is given if the safe side cannot be read. Facing is yours: turn so your cone points away from the party. Also used by AI.")]
    public bool Act1SpotsGame8 = false;

    [PropertyDisplay("Slaughtershed: Game8 positions", tooltip: "Before the cast, tanks/healers gather at waymark A and DPS in the middle. The role with spread markers takes a fixed 2x2 grid in the larger safe corner (corner: H1/R1, north inner: MT/M1, wall lower: H2/R2, inner lower: OT/M2); the other role stacks in the smaller safe corner. Also used by AI.")]
    public bool SlaughtershedGame8 = false;
}
