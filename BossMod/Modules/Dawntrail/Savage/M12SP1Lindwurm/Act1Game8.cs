namespace BossMod.Dawntrail.Savage.M12SLindwurm;

// Game8 (Mana data center) positions for the first resolution of Act 1 (spreads, 4-player stack and directed cones all go off together,
// right after Ravenous Reach). Everything happens on the side Ravenous Reach leaves safe; that side and which role spreads both vary.
// Offsets below are distances from the north-south centre line towards the safe side, measured from 14 Japanese kills
// (safe side west/east and tank+healer/DPS spread were all seen; the spots were the same in every kill once mirrored).
//   spread, north to south: MT/M1 (4, 86.5)  OT/M2 (10, 95.5)  H1/R1 (13, 105)  H2/R2 (7, 113)
//   stack, along the north edge: MT/M1 (13.5, 86)  OT/M2 (15.5, 86)  H1/R1 (18.5, 86)  H2/R2 (17, 88.8)
// Facing is handled by DirectedGrotesquerieAct1, which turns the character until its own cone crosses no party member.
sealed class Act1Game8(BossModule module) : BossComponent(module)
{
    private static readonly WDir[] _spread = [new(4f, 86.5f), new(10f, 95.5f), new(13f, 105f), new(7f, 113f)];
    private static readonly WDir[] _stack = [new(13.5f, 86f), new(15.5f, 86f), new(18.5f, 86f), new(17f, 88.8f)];
    private static readonly AOEShapeCone _reach = new(35f, 60f.Degrees());

    private readonly M12SLindwurmConfig _config = Service.Config.Get<M12SLindwurmConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private BitMask _spreading;
    private bool _active;
    private int _drops;
    private DateTime _lastDrop;
    private DateTime _resolveAt;
    private bool _reachSeen;
    private WPos _reachOrigin;
    private Angle _reachRotation;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.GrotesquerieAct1:
                _active = true;
                _drops = 0;
                _lastDrop = default;
                _reachSeen = false;
                _resolveAt = Module.CastFinishAt(spell, 18.5d);
                break;
            case (uint)AID.PhagocyteSpotlight0:
                var now = WorldState.CurrentTime;
                if (_lastDrop == default || (now - _lastDrop).TotalSeconds > 1d)
                {
                    ++_drops;
                    _lastDrop = now;
                }
                break;
            case (uint)AID.RavenousReach1:
                _reachSeen = true;
                _reachOrigin = spell.LocXZ;
                _reachRotation = spell.Rotation;
                _resolveAt = Module.CastFinishAt(spell, 0.3d);
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.DramaticLysis0 or (uint)AID.FourthWallFusion0)
        {
            _active = false;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.BurstingGrotesquerie)
        {
            _spreading.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.BurstingGrotesquerie)
        {
            _spreading.Clear(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void Update()
    {
        if (_active && WorldState.CurrentTime > _resolveAt.AddSeconds(3d))
        {
            _active = false;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_config.Act1SpotsGame8 && Spot(slot, _roles[Raid.Members[slot].ContentId]) != null)
        {
            hints.Add(_spreading[slot] ? "Game8: spread spot, cone away from party" : "Game8: stack in the corner, cone away from party", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!_config.Act1SpotsGame8)
        {
            return;
        }
        var spot = Spot(slot, assignment);
        if (spot != null)
        {
            hints.AddGoalSpot(spot.Value, 1f, _resolveAt);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (!_config.Act1SpotsGame8)
        {
            return;
        }
        var spot = Spot(pcSlot, _roles[Raid.Members[pcSlot].ContentId]);
        if (spot != null)
        {
            Arena.ZoneCircleOutline(spot.Value, 1f, Colors.Safe);
        }
    }

    private static int Index(PartyRolesConfig.Assignment assignment) => assignment switch
    {
        PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.M1 => 0,
        PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M2 => 1,
        PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.R1 => 2,
        PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.R2 => 3,
        _ => -1
    };

    private bool InReach(WPos pos) => _reach.Check(pos, _reachOrigin, _reachRotation);

    // +1 if east is safe, -1 if west is safe, 0 if Ravenous Reach does not look like either case seen in logs
    private int SafeSide()
    {
        if (!_reachSeen)
        {
            return 0;
        }
        var westHit = InReach(new(88f, 100f));
        var eastHit = InReach(new(112f, 100f));
        return westHit == eastHit ? 0 : westHit ? 1 : -1;
    }

    private WPos? Spot(int slot, PartyRolesConfig.Assignment assignment)
    {
        // the puddle drops come first; positions matter only once the last set has been dropped
        if (!_active || _drops < 4 || _spreading.None())
        {
            return null;
        }
        var index = Index(assignment);
        var side = SafeSide();
        if (index < 0 || side == 0)
        {
            return null;
        }
        var offset = (_spreading[slot] ? _spread : _stack)[index];
        var pos = new WPos(100f + side * offset.X, offset.Z);
        return InReach(pos) ? null : pos;
    }
}
