namespace BossMod.Endwalker.Extreme.Ex3Endsigner;

[ConfigDisplay(Order = 0x0E3, Parent = typeof(EndwalkerConfig))]
public sealed class Ex3EndsingerConfig : ConfigNode
{
    [PropertyDisplay("Game8 spots (Japanese party finder)", tooltip: "Healer stacks: MT, H1, D1, D2 west (north when only the middle lane is safe), ST, H2, D3, D4 east (south). Despair Unforgotten: flares on the X (D1/MT north-west, D2/ST north-east, D3/H1 south-west, D4/H2 south-east), stack and donut in the middle, big circles on the three-row grid; in the replay tank flare north, DPS flare east, healer flare south, big circle west. Taken from the party macro only, not measured in logs. Needs party roles to be assigned.")]
    public bool Game8Assignments = true;
}

// Game8 macro for Extreme Endsinger (game8.jp/ff14/446913). No logged kills could be read (the reports are archived), so every distance
// here is chosen from the macro's layout, not measured. The stock components of this fight only write text; none gives a position.
// Not covered: the eight towers with the chains (the tower coordinates are not in the module and could not be measured).
sealed class EndsingerGame8(BossModule module) : BossComponent(module)
{
    private static readonly Ex3EndsingerConfig _config = Service.Config.Get<Ex3EndsingerConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();

    private static bool Tank(PartyRolesConfig.Assignment a) => a is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT;
    private static bool Healer(PartyRolesConfig.Assignment a) => a is PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2;

    // the X: D1/MT north-west, D2/ST north-east, D3/H1 south-west, D4/H2 south-east
    private static WDir Corner(PartyRolesConfig.Assignment a) => a switch
    {
        PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.M1 => new(-1f, -1f),
        PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M2 => new(1f, -1f),
        PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.R1 => new(-1f, 1f),
        _ => new(1f, 1f)
    };

    // big circles: D1 MT D2 / H1 ST H2 / D3 . D4
    private static WDir Grid(PartyRolesConfig.Assignment a) => a switch
    {
        PartyRolesConfig.Assignment.M1 => new(-12f, -12f),
        PartyRolesConfig.Assignment.MT => new(0f, -12f),
        PartyRolesConfig.Assignment.M2 => new(12f, -12f),
        PartyRolesConfig.Assignment.H1 => new(-12f, 0f),
        PartyRolesConfig.Assignment.OT => default,
        PartyRolesConfig.Assignment.H2 => new(12f, 0f),
        PartyRolesConfig.Assignment.R1 => new(-12f, 12f),
        _ => new(12f, 12f)
    };

    private WPos? Spot(int slot, PartyRolesConfig.Assignment a)
    {
        if (!_config.Game8Assignments || a == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }
        var c = Arena.Center;
        if (Module.FindComponent<Eironeia>() != null)
        {
            var first = a is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2;
            var elenchos = Module.FindComponent<Elenchos>();
            if (elenchos != null && elenchos.SidesUnsafe)
            {
                return c + new WDir(0f, first ? -8f : 8f); // only the middle lane is safe: north and south
            }
            var x = elenchos != null && elenchos.CenterUnsafe ? 12f : 8f;
            return c + new WDir(first ? -x : x, 0f);
        }
        if (Module.FindComponent<DespairUnforgotten>() is { } despair)
        {
            var (kind, index) = despair.Next(slot);
            switch (kind)
            {
                case 1: // donut
                case 4: // stack
                    return c;
                case 2: // big circle
                    return index < 3 ? c + Grid(a) : c + new WDir(-17f, 0f);
                case 3: // flare
                    if (index < 3)
                    {
                        return c + 12.5f * Corner(a);
                    }
                    return c + (Tank(a) ? new WDir(0f, -17f) : Healer(a) ? new WDir(0f, 17f) : new WDir(17f, 0f));
            }
        }
        return null;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(slot, assignment) is WPos spot)
        {
            hints.GoalZones.Add(AIHints.GoalProximity(spot, 30f, 20f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(pcSlot, _roles[Raid.Members[pcSlot].ContentId]) is WPos spot)
        {
            Arena.ZoneCircleOutline(spot, 1f, Colors.Safe);
        }
    }
}
