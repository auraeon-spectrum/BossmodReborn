namespace BossMod.Endwalker.Extreme.Ex6Golbez;

[ConfigDisplay(Order = 0x0E6, Parent = typeof(EndwalkerConfig))]
public sealed class Ex6GolbezConfig : ConfigNode
{
    [PropertyDisplay("Game8 spots (Japanese party finder)", tooltip: "Four-player stacks (Immolating Shade, Void Blizzard, Void Tornado): MT group (MT, H1, D1, D3) and ST group never join each other's stack. Pair stacks (Void Aero, Abyssal Quasar): MT+D1, ST+D2, H1+D3, H2+D4. Burning Shade spread: the eight clock spots. Taken from the party macro only, not measured in logs. Needs party roles to be assigned.")]
    public bool Game8Assignments = true;
}

// Game8 macro for Extreme Golbez (game8.jp/ff14/529320, Hamukatsu with the newer Gale Sphere). Distances are chosen, not measured.
// The stacks only say which one is yours: where a group stands (west/east, outside/inside, north/south in a lane) follows the safe area.
// Not covered: Double Meteor towers and flares, Void Comet Rain, Gale Sphere 2 and 3, the triple slash.
sealed class GolbezGame8(BossModule module) : BossComponent(module)
{
    private static readonly Ex6GolbezConfig _config = Service.Config.Get<Ex6GolbezConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();

    public override void Update()
    {
        if (!_config.Game8Assignments)
        {
            return;
        }
        if (Module.FindComponent<ImmolatingShade>() is { } shade)
        {
            Game8Layout.RestrictStacks(Module, shade.Stacks, _roles, Game8Layout.SameGroup);
        }
        if (Module.FindComponent<VoidBlizzard>() is { } blizzard)
        {
            Game8Layout.RestrictStacks(Module, blizzard.Stacks, _roles, Game8Layout.SameGroup);
        }
        if (Module.FindComponent<VoidTornado>() is { } tornado)
        {
            Game8Layout.RestrictStacks(Module, tornado.Stacks, _roles, Game8Layout.SameGroup);
        }
        if (Module.FindComponent<VoidAero>() is { } aero)
        {
            Game8Layout.RestrictStacks(Module, aero.Stacks, _roles, Game8Layout.SameRolePair);
        }
        if (Module.FindComponent<AbyssalQuasar>() is { } quasar)
        {
            Game8Layout.RestrictStacks(Module, quasar.Stacks, _roles, Game8Layout.SameRolePair);
        }
    }

    private WPos? Spot(PartyRolesConfig.Assignment a)
        => _config.Game8Assignments && a != PartyRolesConfig.Assignment.Unassigned && Module.FindComponent<BurningShade>() is { } burning && burning.Spreads.Count != 0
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
