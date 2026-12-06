namespace BossMod.Dawntrail.Savage.M12SLindwurm;

// Game8 (Nukemaru) positions for Slaughtershed:
// - during the cast, supports gather at waymark A and DD in the middle
// - the role with spread markers takes a fixed 2x2 grid in the larger safe corner, the other role stacks in the smaller one
sealed class SlaughtershedGame8(BossModule module) : BossComponent(module)
{
    private readonly M12SLindwurmConfig _config = Service.Config.Get<M12SLindwurmConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private BitMask _spreads;
    private bool _stackSeen;
    private DateTime _prepositionUntil;
    private DateTime _resolveAt;

    private const float LumpRadius = 12f;
    private static readonly WPos _center = new(100f, 100f);
    private static readonly WPos _defaultWaymarkA = new(100f, 91f);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.Slaughtershed1 or (uint)AID.Slaughtershed2)
        {
            _prepositionUntil = Module.CastFinishAt(spell);
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.DramaticLysis_Icon)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                _spreads.Set(slot);
            }
            _resolveAt = WorldState.FutureTime(5d);
        }
        else if (iconID == (uint)IconID.FourthWallFusion1_Icon)
        {
            _stackSeen = true;
            _resolveAt = WorldState.FutureTime(5d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.DramaticLysis4 or (uint)AID.FourthWallFusion1)
        {
            _spreads.Reset();
            _stackSeen = false;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!_config.SlaughtershedGame8)
        {
            return;
        }
        var target = TargetSpot(slot, assignment, out var deadline, out var radius);
        if (target != null)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(target.Value, radius), deadline);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (!_config.SlaughtershedGame8)
        {
            return;
        }
        var target = TargetSpot(pcSlot, _roles[Raid.Members[pcSlot].ContentId], out _, out var radius);
        if (target != null)
        {
            Arena.ZoneCircleOutline(target.Value, radius, Colors.Safe);
        }
    }

    private WPos? TargetSpot(int slot, PartyRolesConfig.Assignment assignment, out DateTime deadline, out float radius)
    {
        deadline = default;
        radius = 1.5f;
        if (assignment == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }

        if (_spreads != default || _stackSeen)
        {
            // +1: larger safe corner is west, -1: east, 0: can't tell (yet)
            var side = LargeSafeSide();
            if (side == 0)
            {
                return null;
            }
            deadline = _resolveAt;
            var spot = _spreads[slot] ? GridSpot(GridIndex(assignment), side > 0) : StackSpot(side < 0);
            return Blocked(spot) ? null : spot;
        }

        if (_prepositionUntil > WorldState.CurrentTime)
        {
            deadline = _prepositionUntil;
            radius = 2f;
            var support = assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2;
            if (!support)
            {
                return _center;
            }
            var a = WorldState.Waymarks[Waymark.A];
            return a != null ? new WPos(a.Value) : _defaultWaymarkA;
        }
        return null;
    }

    private int LargeSafeSide()
    {
        var westClear = GridClear(true);
        var eastClear = GridClear(false);
        return westClear == eastClear ? 0 : westClear ? 1 : -1;
    }

    private bool GridClear(bool west)
    {
        for (var i = 0; i < 4; ++i)
        {
            if (Blocked(GridSpot(i, west)))
            {
                return false;
            }
        }
        return true;
    }

    // inside a lump of flesh that is about to burst (or has been placed and will burst)
    private bool Blocked(WPos p)
    {
        var burst = Module.FindComponent<Burst>();
        if (burst != null)
        {
            var aoes = burst.ActiveAOEs(0, Module.PrimaryActor);
            for (var i = 0; i < aoes.Length; ++i)
            {
                if (aoes[i].Check(p))
                {
                    return true;
                }
            }
        }
        var lumps = Module.Enemies((uint)OID.Actor1ebf29);
        for (var i = 0; i < lumps.Count; ++i)
        {
            var l = lumps[i];
            if (!l.IsDestroyed && l.Position.InCircle(p, LumpRadius))
            {
                return true;
            }
        }
        return false;
    }

    private static int GridIndex(PartyRolesConfig.Assignment a) => a switch
    {
        PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.R1 => 0,
        PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.M1 => 1,
        PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.R2 => 2,
        _ => 3
    };

    // 0: corner, 1: north edge inner, 2: side wall lower, 3: inner lower; positions measured from the Game8 diagram on a 40x30 arena
    private static WPos GridSpot(int index, bool west)
    {
        var (x, z) = index switch
        {
            0 => (81.6f, 86.6f),
            1 => (88.9f, 86.6f),
            2 => (81.6f, 93.9f),
            _ => (88.9f, 93.9f)
        };
        return new(west ? x : 200f - x, z);
    }

    private static WPos StackSpot(bool west) => new(west ? 81.5f : 118.5f, 86.8f);
}
