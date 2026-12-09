namespace BossMod.Dawntrail.Savage.M03SBruteBomber;

[ConfigDisplay(Order = 0x114, Parent = typeof(DawntrailConfig))]
public sealed class M03SBruteBomberConfig : ConfigNode
{
    [PropertyDisplay("Lariat and Bombarian Special spreads and pairs: Japanese macro spots", tooltip: "Uses your party role slot. Spread: clock around the boss (MT north, ST south, H1 west, H2 east, D1 south-west, D2 south-east, D3 north-west, D4 north-east). Pairs: MT + D3 north-west, H2 + D4 north-east, H1 + D1 south-west, ST + D2 south-east. Off: the stock logic, which has no positions for the Lariat cones and spreads or stacks by where people stand for Bombarian Special.")]
    public bool SpotsJP = true;

    // Japanese party finder macro, checked against 15 Japanese kills on FF Logs (all 15 agree on both layouts).
    // Unit directions by party role slot: MT, OT, H1, H2, M1, M2, R1, R2.
    private const float S = 0.70710678f;
    public static readonly WDir[] Clock = [new(0f, -1f), new(0f, 1f), new(-1f, 0f), new(1f, 0f), new(-S, S), new(S, S), new(-S, -S), new(S, -S)];
    // Fuse or Foe (macro: D3 MT D4 / D1 * D2 / H1 ST H2; 15 kills agree within 2): offsets from the arena centre
    public static readonly WDir[] FuseOrFoe = [new(0f, -8f), new(0f, 8f), new(-10f, 10f), new(10f, 10f), new(-8f, 0f), new(8f, 0f), new(-10f, -10f), new(10f, -10f)];
    // MT team (left when facing the boss): MT, H1, D1, D3. Tanks and melee are the near group in the dives and take the north/west first tower.
    public static bool MTTeam(PartyRolesConfig.Assignment a) => a is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.R1;
    public static bool Melee(PartyRolesConfig.Assignment a) => a is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2;
    public static readonly WDir[] Pairs = [new(-S, -S), new(S, S), new(-S, S), new(S, -S), new(-S, S), new(S, S), new(-S, -S), new(S, -S)];
}
