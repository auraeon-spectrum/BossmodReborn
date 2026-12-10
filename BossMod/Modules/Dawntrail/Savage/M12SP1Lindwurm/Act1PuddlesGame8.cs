namespace BossMod.Dawntrail.Savage.M12SLindwurm;

// Game8 (Mana data center) handling of the four Phagocyte Spotlight puddle drops at the start of Act 1.
// The party stacks in the north-west corner and walks towards the middle, dropping one set of puddles every 2s.
// Path and timings were measured from recorded pulls (first set 6.5s after the Grotesquerie: Act 1 cast ends).
// If most of the party is already moving as a group, follow the group instead of the fixed path.
sealed class Act1PuddlesGame8(BossModule module) : BossComponent(module)
{
    private static readonly WPos[] _pathAct1 = [new(86.7f, 86.9f), new(89f, 92.3f), new(94.2f, 96.9f), new(100.3f, 98.4f)];
    // Curtain Call (15 Japanese Summoner kills): five sets, from the north-west corner east along the north edge, then into the middle
    // only used when the arena pattern is not known
    private static readonly WPos[] _pathCurtain = [new(91f, 87f), new(96.5f, 87f), new(102f, 87f), new(107.5f, 91f), new(104f, 98f)];
    // + pattern (the north block stands): along the north edge, then inwards. The fifth set is dropped in two places:
    // tanks and healers just north of the middle, DPS on the east arm
    private static readonly WPos[] _pathCurtainCardinal = [new(90.5f, 86.5f), new(97.5f, 86.5f), new(104.5f, 86.5f), new(107.5f, 92f), new(100.8f, 94f)];
    private static readonly WPos _curtainCardinalLastDps = new(111.3f, 97.5f);
    // X pattern (the north block is gone): from the north-west corner platform along the boss's ring, down the west strip, into the middle
    private static readonly WPos[] _pathCurtainIntercardinal = [new(82.8f, 87.3f), new(88.8f, 87.5f), new(94.3f, 89.8f), new(93.3f, 96f), new(99.8f, 98f)];
    private WPos[] _path = _pathAct1;
    private bool _splitLast; // the last set of the path has its own spot for DPS

    private readonly M12SLindwurmConfig _config = Service.Config.Get<M12SLindwurmConfig>();
    private bool _active;
    private int _drops;
    private DateTime _gatherFrom;
    private DateTime _lastDrop;
    private DateTime _nextDrop;

    private const float GoalRadius = 1.5f;
    private const float GroupRadius = 4f;
    private const int GroupSize = 5;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.GrotesquerieCurtainCall:
                if (_config.CurtainCallGame8)
                {
                    _path = CurtainPath();
                    _active = true;
                    _drops = 0;
                    _lastDrop = default;
                    _gatherFrom = WorldState.CurrentTime;
                    _nextDrop = Module.CastFinishAt(spell, 1.3d);
                }
                break;
            case (uint)AID.GrotesquerieAct1:
                _path = _pathAct1;
                _splitLast = false;
                _active = true;
                _drops = 0;
                _lastDrop = default;
                _gatherFrom = Module.CastFinishAt(spell);
                _nextDrop = Module.CastFinishAt(spell, 6.5d);
                break;
            case (uint)AID.PhagocyteSpotlight0:
                var now = WorldState.CurrentTime;
                if (_lastDrop == default || (now - _lastDrop).TotalSeconds > 1d)
                {
                    ++_drops;
                    _lastDrop = now;
                    _nextDrop = now.AddSeconds(2d);
                    _active = _drops < _path.Length;
                }
                break;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_config.Act1PuddlesGame8 && Spot(slot, actor) != null)
        {
            hints.Add("Game8: drop puddles with the group", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!_config.Act1PuddlesGame8)
        {
            return;
        }
        var spot = Spot(slot, actor);
        if (spot != null)
        {
            hints.AddGoalSpot(spot.Value, GoalRadius, _nextDrop);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (!_config.Act1PuddlesGame8)
        {
            return;
        }
        var spot = Spot(pcSlot, pc);
        if (spot != null)
        {
            Arena.ZoneCircleOutline(spot.Value, GoalRadius, Colors.Safe);
        }
    }

    private WPos? Spot(int slot, Actor actor)
    {
        if (!_active || WorldState.CurrentTime < _gatherFrom)
        {
            return null;
        }
        var group = GroupCentre(actor);
        if (group != null && !InPuddle(slot, actor, group.Value))
        {
            return group;
        }
        return _splitLast && _drops == _path.Length - 1 && (actor.Role is Role.Melee or Role.Ranged) ? _curtainCardinalLastDps : _path[_drops];
    }

    // the arena is still broken the way Act 3 left it, and the path depends on which blocks stand
    private WPos[] CurtainPath()
    {
        _splitLast = false;
        switch (Module.FindComponent<GrotesquerieAct3>()?.CurrentPattern)
        {
            case GrotesquerieAct3.Pattern.CardinalSafe:
                _splitLast = true;
                return _pathCurtainCardinal;
            case GrotesquerieAct3.Pattern.IntercardinalSafe:
                return _pathCurtainIntercardinal;
            default:
                return _pathCurtain;
        }
    }

    // median position of the other players, if at least GroupSize of them are within GroupRadius of it
    private WPos? GroupCentre(Actor actor)
    {
        var party = Raid.WithoutSlot(false, true, true);
        Span<float> xs = stackalloc float[party.Length];
        Span<float> zs = stackalloc float[party.Length];
        var n = 0;
        for (var i = 0; i < party.Length; ++i)
        {
            if (party[i] != actor)
            {
                xs[n] = party[i].Position.X;
                zs[n++] = party[i].Position.Z;
            }
        }
        if (n < GroupSize)
        {
            return null;
        }
        xs = xs[..n];
        zs = zs[..n];
        xs.Sort();
        zs.Sort();
        var centre = new WPos((xs[(n - 1) / 2] + xs[n / 2]) * 0.5f, (zs[(n - 1) / 2] + zs[n / 2]) * 0.5f);
        var near = 0;
        for (var i = 0; i < party.Length; ++i)
        {
            if (party[i] != actor && (party[i].Position - centre).LengthSq() <= GroupRadius * GroupRadius)
            {
                ++near;
            }
        }
        return near >= GroupSize ? centre : null;
    }

    private bool InPuddle(int slot, Actor actor, WPos pos)
    {
        var puddles = Module.FindComponent<PhagocyteSpotlight0>();
        if (puddles == null)
        {
            return false;
        }
        var aoes = puddles.ActiveAOEs(slot, actor);
        for (var i = 0; i < aoes.Length; ++i)
        {
            if (aoes[i].Check(pos))
            {
                return true;
            }
        }
        return false;
    }
}
