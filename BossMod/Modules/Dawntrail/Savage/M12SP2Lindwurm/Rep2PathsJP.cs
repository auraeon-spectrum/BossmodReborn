namespace BossMod.Dawntrail.Savage.M12S2Lindwurm;

// Replication 2 movement per role, from 70 Japanese kills with one Summoner (FF Logs).
// Every player in those kills was given the role this module would give the clone they held (clones numbered clockwise, the one on
// relative north = east counted last), and their position was sampled every 2s after the Firefall Splash cast starts.
// Rows are (from, to, x, z) in seconds after that cast start; a row exists only where 80% of the 70 players with that role were within
// 3 units of each other. Stack holders never agreed, so they have no rows and keep the module's own behaviour.
// These are preferences for AI movement: hazards and the module's own mechanic positions take priority.
sealed class Rep2PathsJP(BossModule module) : BossComponent(module)
{
    private static readonly (float from, float to, float x, float z)[] _tail = [(26f, 40f, 108f, 100f), (42f, 42f, 109f, 93.5f), (44f, 44f, 108.5f, 95f), (46f, 46f, 108f, 104.5f), (48f, 52f, 109f, 107f)];
    private static readonly (float from, float to, float x, float z)[] _boss = [(0f, 0f, 101.5f, 100f), (4f, 8f, 112f, 100f), (14f, 16f, 108.5f, 104.5f), .. _tail];
    private static readonly (float from, float to, float x, float z)[] _none = [(8f, 8f, 81.5f, 100f), (14f, 16f, 108f, 95f), .. _tail];
    private static readonly (float from, float to, float x, float z)[] _cone1 = [(8f, 8f, 118f, 105.5f), (12f, 16f, 110f, 103.5f), (32f, 42f, 117f, 105.5f), (44f, 48f, 118f, 106f)];
    private static readonly (float from, float to, float x, float z)[] _cone2 = [(6f, 8f, 117.5f, 93.5f), (14f, 14f, 109.5f, 96.5f), (32f, 48f, 117f, 94f)];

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
            Replication2Role.Defam1 or Replication2Role.Defam2 => _tail,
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
