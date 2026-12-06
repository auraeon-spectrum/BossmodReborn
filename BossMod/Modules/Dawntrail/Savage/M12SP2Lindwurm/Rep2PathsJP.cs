namespace BossMod.Dawntrail.Savage.M12S2Lindwurm;

// Replication 2 movement per role, from 70 Japanese kills with one Summoner (FF Logs).
// Each player's role was read from the instance number of their own clone's tether (the same instance takes the same mechanic in 67-70
// of the 70 kills), and their position was sampled every 2s around the Firefall Splash cast start.
// Rows are (from, to, x, z) in seconds after that cast start; a row exists only where 80% of the 70 players with that role were within
// 3 units of each other. These are preferences for AI movement: hazards and the module's own mechanic positions take priority.
sealed class Rep2PathsJP(BossModule module) : BossComponent(module)
{
    private static readonly (float from, float to, float x, float z)[] _tail = [(26f, 40f, 108f, 100f), (42f, 42f, 109f, 93.5f), (44f, 44f, 108.5f, 95f), (46f, 46f, 108f, 104.5f), (48f, 52f, 109f, 107f)];
    private static readonly (float from, float to, float x, float z)[] _boss = [(0f, 0f, 102.5f, 100f), (4f, 8f, 112f, 100f), (14f, 16f, 108.5f, 104.5f), .. _tail];
    private static readonly (float from, float to, float x, float z)[] _none = [(8f, 8f, 81.5f, 100f), (14f, 16f, 108f, 95f), .. _tail];
    private static readonly (float from, float to, float x, float z)[] _cone1 = [(6f, 8f, 117.5f, 106f), (12f, 16f, 110f, 103.5f), (26f, 42f, 117f, 105.5f), (44f, 50f, 118f, 106f)];
    private static readonly (float from, float to, float x, float z)[] _cone2 = [(6f, 8f, 117.5f, 93.5f), (12f, 16f, 110f, 96f), (24f, 26f, 116.5f, 95f), (28f, 42f, 117f, 94f), (44f, 50f, 118f, 93.5f)];
    private static readonly (float from, float to, float x, float z)[] _stack1 = [(8f, 8f, 119f, 102.5f), (12f, 16f, 109f, 105f), (24f, 40f, 115f, 103f), (42f, 50f, 118.5f, 102.5f)];
    private static readonly (float from, float to, float x, float z)[] _stack2 = [(6f, 8f, 118.5f, 97f), (12f, 16f, 109f, 95f), (24f, 40f, 115.5f, 97f), (42f, 52f, 118.5f, 97f)];
    private static readonly (float from, float to, float x, float z)[] _defam1 = [(6f, 8f, 100f, 118.5f), (12f, 16f, 108f, 105.5f), .. _tail];
    private static readonly (float from, float to, float x, float z)[] _defam2 = [(8f, 8f, 99.5f, 81f), (12f, 16f, 107.5f, 94.5f), .. _tail];

    private const float Lead = 3f; // start walking this long before the first sample of a row

    private readonly M12S2LindwurmConfig _config = Service.Config.Get<M12S2LindwurmConfig>();
    private readonly Replication2Role?[] _roles = new Replication2Role?[PartyState.MaxPartySize];
    private DateTime _start;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.FirefallSplashCast)
        {
            return;
        }
        _start = WorldState.CurrentTime;
        var staging = Module.FindComponent<Replication2Staging>();
        for (var i = 0; i < _roles.Length; ++i)
        {
            _roles[i] = staging?.PlayersBySlot[i]?.WantedRole;
        }
    }

    private WPos? Goal(int slot)
    {
        if (!_config.Rep2JapanesePaths || _start == default || slot < 0 || slot >= _roles.Length)
        {
            return null;
        }
        var t = (float)(WorldState.CurrentTime - _start).TotalSeconds;
        if (t > 56f)
        {
            return null;
        }
        var rows = _roles[slot] switch
        {
            Replication2Role.Boss => _boss,
            Replication2Role.None => _none,
            Replication2Role.Cone1 => _cone1,
            Replication2Role.Cone2 => _cone2,
            Replication2Role.Stack1 => _stack1,
            Replication2Role.Stack2 => _stack2,
            Replication2Role.Defam1 => _defam1,
            Replication2Role.Defam2 => _defam2,
            _ => null
        };
        if (rows == null)
        {
            return null;
        }
        for (var i = 0; i < rows.Length; ++i)
        {
            if (t >= rows[i].from - Lead && t <= rows[i].to + 0.5f)
            {
                return new(rows[i].x, rows[i].z);
            }
        }
        return null;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Goal(slot) is WPos goal)
        {
            hints.GoalZones.Add(AIHints.GoalProximity(goal, 30f, 20f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Goal(pcSlot) is WPos goal)
        {
            Arena.ZoneCircleOutline(goal, 0.6f, Colors.Safe);
        }
    }
}
