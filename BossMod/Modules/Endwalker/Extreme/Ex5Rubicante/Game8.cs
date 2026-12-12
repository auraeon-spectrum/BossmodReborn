namespace BossMod.Endwalker.Extreme.Ex5Rubicante;

[ConfigDisplay(Order = 0x0E5, Parent = typeof(EndwalkerConfig))]
public sealed class Ex5RubicanteConfig : ConfigNode
{
    [PropertyDisplay("Game8 spots (Japanese party finder)", tooltip: "Fourfold Flame: MT group (MT, H1, D1, D3) and ST group never join each other's stack. Twinfold Flame: pairs are MT+D1, ST+D2, H1+D3, H2+D4. Inferno spread: the eight clock spots. Taken from the party macro only, not measured in logs. Needs party roles to be assigned.")]
    public bool Game8Assignments = true;
}

// Game8 macro for Extreme Rubicante (game8.jp/ff14/507079). Distances are chosen, not measured.
// The group stacks and pairs only say which stack is yours: during Arch Inferno the groups keep walking with the flames, so a fixed spot
// would be wrong after the first seconds. Not covered: Flamespire Brand (cross pairs, then the row spread), the dice, the add tethers.
sealed class RubicanteGame8(BossModule module) : BossComponent(module)
{
    private static readonly Ex5RubicanteConfig _config = Service.Config.Get<Ex5RubicanteConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();

    public override void Update()
    {
        if (!_config.Game8Assignments)
        {
            return;
        }
        if (Module.FindComponent<FourfoldFlame>() is { } fours)
        {
            Game8Layout.RestrictStacks(Module, fours.Stacks, _roles, Game8Layout.SameGroup);
        }
        if (Module.FindComponent<TwinfoldFlame>() is { } twos)
        {
            Game8Layout.RestrictStacks(Module, twos.Stacks, _roles, Game8Layout.SameRolePair);
        }
    }

    private WPos? Spot(PartyRolesConfig.Assignment a)
        => _config.Game8Assignments && a != PartyRolesConfig.Assignment.Unassigned && Module.FindComponent<InfernoSpread>() is { } inferno && inferno.Spreads.Count != 0
            ? Game8Layout.Clock(Arena.Center, a, 9f)
            : null;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(assignment) is WPos spot)
        {
            hints.GoalZones.Add(AIHints.GoalProximity(spot, 30f, 20f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(_roles[Raid.Members[pcSlot].ContentId]) is WPos spot)
        {
            Arena.ZoneCircleOutline(spot, 1f, Colors.Safe);
        }
    }
}
