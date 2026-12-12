namespace BossMod.Endwalker.Extreme.Ex7Zeromus;

[ConfigDisplay(Order = 0x0E7, Parent = typeof(EndwalkerConfig))]
public sealed class Ex7ZeromusConfig : ConfigNode
{
    [PropertyDisplay("Game8 spots (Japanese party finder)", tooltip: "Big Bang / Big Crunch spread: two columns, MT group (MT, D1, D3, H1 from the front) west, ST group east. Flare towers: tanks and melee take the north-west one, healers and ranged the south-east one. Branding Flare pairs: MT+D1 north-west, ST+D2 north-east, H1+D3 south-west, H2+D4 south-east, and nobody joins another pair's stack. Dark Divides (with the chains): DPS north, tanks and healers south. Taken from the party macro only, not measured in logs. Needs party roles to be assigned.")]
    public bool Game8Assignments = true;
}

// Game8 macro for Extreme Zeromus (game8.jp/ff14/557945, Hamukatsu). Distances are chosen, not measured.
// Not covered: Meteor Impact (the west-to-east pair order), the Dark Matter tankbusters with Forked Lightning, the chasing circles.
sealed class ZeromusGame8(BossModule module) : BossComponent(module)
{
    private static readonly Ex7ZeromusConfig _config = Service.Config.Get<Ex7ZeromusConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();

    private static bool Front(PartyRolesConfig.Assignment a) => a is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2;
    private static bool DPS(PartyRolesConfig.Assignment a) => a is PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2 or PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2;

    // basic spread: MT ST / D1 D2 / D3 D4 / H1 H2
    private static WDir Basic(PartyRolesConfig.Assignment a) => a switch
    {
        PartyRolesConfig.Assignment.MT => new(-6f, -9f),
        PartyRolesConfig.Assignment.OT => new(6f, -9f),
        PartyRolesConfig.Assignment.M1 => new(-6f, -3f),
        PartyRolesConfig.Assignment.M2 => new(6f, -3f),
        PartyRolesConfig.Assignment.R1 => new(-6f, 3f),
        PartyRolesConfig.Assignment.R2 => new(6f, 3f),
        PartyRolesConfig.Assignment.H1 => new(-6f, 9f),
        _ => new(6f, 9f)
    };

    // pairs MT/D1 north-west, ST/D2 north-east, H1/D3 south-west, H2/D4 south-east
    private static WDir PairCorner(PartyRolesConfig.Assignment a) => Game8Layout.RolePair(a) switch
    {
        0 => new(-7f, -7f),
        1 => new(7f, -7f),
        2 => new(-7f, 7f),
        _ => new(7f, 7f)
    };

    public override void Update()
    {
        if (!_config.Game8Assignments)
        {
            return;
        }
        if (Module.FindComponent<SparklingBrandingFlare>() is { } brand)
        {
            Game8Layout.RestrictStacks(Module, brand.Stacks, _roles, Game8Layout.SameRolePair);
        }
        if (Module.FindComponent<FlareTowers>() is { } flare && flare.Towers.Count == 2)
        {
            var assignments = _roles.AssignmentsPerSlot(WorldState.Party);
            if (assignments.Length == PartyState.MaxPartySize)
            {
                var towers = CollectionsMarshal.AsSpan(flare.Towers);
                var northWest = towers[0].Position.X + towers[0].Position.Z <= towers[1].Position.X + towers[1].Position.Z ? 0 : 1;
                BitMask front = default;
                BitMask back = default;
                for (var slot = 0; slot < assignments.Length; ++slot)
                {
                    if (Front(assignments[slot]))
                    {
                        front.Set(slot);
                    }
                    else
                    {
                        back.Set(slot);
                    }
                }
                towers[northWest].ForbiddenSoakers = back;
                towers[1 - northWest].ForbiddenSoakers = front;
            }
        }
    }

    private WPos? Spot(PartyRolesConfig.Assignment a)
    {
        if (!_config.Game8Assignments || a == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }
        var c = Arena.Center;
        if (Module.FindComponent<SparklingBrandingFlare>() is { } brand && brand.Stacks.Count != 0)
        {
            return c + PairCorner(a);
        }
        if (Module.FindComponent<BigBangSpread>() is { } bang && bang.Spreads.Count != 0 || Module.FindComponent<BigCrunchSpread>() is { } crunch && crunch.Spreads.Count != 0)
        {
            return c + Basic(a);
        }
        if (Module.FindComponent<DarkDivides>() is { } divides && divides.Spreads.Count != 0)
        {
            var x = a is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.M1 ? -3f : a is PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M2 ? 3f
                : a is PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.R1 ? -9f : 9f;
            return c + new WDir(x, DPS(a) ? -10f : 10f);
        }
        return null;
    }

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
