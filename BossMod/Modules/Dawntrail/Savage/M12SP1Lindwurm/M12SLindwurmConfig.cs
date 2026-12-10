namespace BossMod.Dawntrail.Savage.M12SLindwurm;

[ConfigDisplay(Order = 0x15F, Parent = typeof(DawntrailConfig))]
public sealed class M12SLindwurmConfig : ConfigNode
{
    [PropertyDisplay("Mortal Slayer: Game8 order", tooltip: "MT group (MT, H1, M1, R1) west, ST group (OT, H2, M2, R2) east. Green orbs on a side: healer, melee, ranged, then the other side's ranged. Purple orbs: that side's tank, then the other tank. Shows your spot and turn; AI waits at the back, steps up for its own orb and goes back.")]
    public bool MortalSlayerGame8 = true;

    [PropertyDisplay("Act 1 puddle drops: Game8 group path", tooltip: "Stack in the north-west corner after the Act 1 cast and walk towards the middle with the party, dropping four sets of puddles. Follows the party if it is already moving as a group. Also used by AI.")]
    public bool Act1PuddlesGame8 = true;

    [PropertyDisplay("Act 1 spread/stack: Game8 spots", tooltip: "After the puddle drops, on the side Ravenous Reach leaves safe: the role with spread debuffs lines up north to south (MT/M1, OT/M2, H1/R1, H2/R2), the other role stacks along the north edge in the corner. No spot is given if the safe side cannot be read. Facing is yours: turn so your cone points away from the party. Also used by AI.")]
    public bool Act1SpotsGame8 = true;

    [PropertyDisplay("Slaughtershed: Game8 positions", tooltip: "Before the cast, tanks/healers gather at waymark A and DPS in the middle. The role with spread markers takes a fixed 2x2 grid in the larger safe corner (corner: H1/R1, north inner: MT/M1, wall lower: H2/R2, inner lower: OT/M2); the other role stacks in the smaller safe corner. Also used by AI.")]
    public bool SlaughtershedGame8 = true;

    [PropertyDisplay("Act 2: wait in the middle (Japanese logs)", tooltip: "Until your own tower, stay stacked in the middle of the coil with the party. Towers are still assigned by the debuffs. AI only.")]
    public bool Act2CentreGame8 = true;
    [PropertyDisplay("Act 2: break the tether through the coil's gap", tooltip: "When your number comes up and you are tethered to your partner: the alpha player waits just inside the ring on the side of the next gap and steps out through it, the beta player goes to the far side, about 7 from the middle. Tethers broke at about 20 apart in the recorded pulls. The ring itself is only avoided when the coil is about to turn, so the way out stays open.")]
    public bool Act2TetherBreak = true;

    [PropertyDisplay("Act 3: Japanese platform spots and the spread after the towers", tooltip: "On the north and south platforms DPS take the outer corner (96, 86 / 96, 106) and tanks/healers the inner one, the reverse of the default; east, west and all four corner platforms are unchanged. After the towers everyone but the tanks stacks in the middle, then spreads: tanks north, melee beside the middle, R1 south-west, R2 south-east, healers stay. Also used by AI.")]
    public bool Act3SpotsGame8 = true;

    [PropertyDisplay("Curtain Call: Japanese puddle path, line-up and chain break", tooltip: "Five puddle drops from the north-west corner. + pattern: east along the north edge, the fifth just north of the middle for tanks and healers and on the east arm for DPS. X pattern: from the corner platform along the boss's ring, down the west strip and into the middle. Then the Bursting group lines up on the safe side and the Rotting Flesh group inside Ravenous Reach, north to south MT/M1, OT/M2, H1/R1, H2/R2. Rotting Flesh players are no longer told to dodge the cone. R2 breaks the chain in the south-east corner. Also used by AI.")]
    public bool CurtainCallGame8 = true;
}
