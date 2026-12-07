namespace BossMod.Dawntrail.Savage.M12SLindwurm;

// Positions below were measured from 15 Japanese kills with exactly one Summoner (FF Logs, Heavyweight savage rankings).

// Act 2: the whole party waits stacked in the middle of the coil until their own tower; the towers themselves are assigned by GrotesquerieAct2.
// Order seen in all 15 kills matches that component (3rd, 4th, 1st, 2nd in line).
sealed class Act2Game8(BossModule module) : BossComponent(module)
{
    private readonly M12SLindwurmConfig _config = Service.Config.Get<M12SLindwurmConfig>();
    private bool _active;
    private BitMask _soaked;
    private BitMask _tethered;
    private DateTime _until;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.GrotesquerieAct2:
                _active = true;
                _soaked = default;
                _tethered = default;
                _until = WorldState.FutureTime(62d);
                break;
            case (uint)AID.Constrictor3:
                _active = false;
                break;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (_active && status.ID == (uint)SID.PoisonResistanceDownII)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
                _soaked.Set(slot);
        }
        if (_active && status.ID is (uint)SID.UnbreakableFlesh0 or (uint)SID.UnbreakableFlesh1)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
                _tethered.Set(slot);
        }
    }

    public override void Update()
    {
        if (_active && WorldState.CurrentTime > _until)
            _active = false;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        // only while still inside the ring: a player who left through the gap (tether break, outer towers) is not pulled back in.
        // The pull lasts until the player's own tether appears, not just until their tower: in 60 kills both ends of a pair stand
        // in the middle (0.5 apart) when the tether forms, and the one pair that was 8 apart at that moment never broke it.
        if (_config.Act2CentreGame8 && _active && !_tethered[slot] && (actor.Position - Arena.Center).LengthSq() < 81f)
            hints.GoalZones.Add(AIHints.GoalProximity(Arena.Center, 30f, 20f));
    }
}

// After the Act 3 towers: everyone but the tanks stacks in the middle for about 9s, then six players take a spread (Venomous Scourge).
// Spots at the spread: tanks north (92|108, 86), melee (92|108, 96.5), ranged south (R1 92,107 / R2 107,108), healers stay in the middle.
// West is the MT group (MT, M1, R1), east the OT group.
sealed class VenomousScourgeGame8(BossModule module) : BossComponent(module)
{
    private readonly M12SLindwurmConfig _config = Service.Config.Get<M12SLindwurmConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private DateTime _towers;

    private const double GatherFor = 9d; // split scourge lands 9.8s after the towers, venomous scourge 12.2s after
    private const double SpreadAt = 12.2d;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Metamitosis1:
                if (_towers == default || (WorldState.CurrentTime - _towers).TotalSeconds > 5d)
                    _towers = WorldState.CurrentTime;
                break;
            case (uint)AID.VenomousScourge:
                _towers = default;
                break;
        }
    }

    public override void Update()
    {
        if (_towers != default && (WorldState.CurrentTime - _towers).TotalSeconds > 15d)
            _towers = default;
    }

    private (WPos pos, float radius, DateTime deadline)? Spot(PartyRolesConfig.Assignment assignment)
    {
        if (!_config.Act3SpotsGame8 || _towers == default)
            return null;
        var spreading = (WorldState.CurrentTime - _towers).TotalSeconds >= GatherFor;
        var tank = assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT;
        if (!spreading)
            return tank || assignment == PartyRolesConfig.Assignment.Unassigned ? null : (Arena.Center, 2f, _towers.AddSeconds(GatherFor));
        WPos? pos = assignment switch
        {
            PartyRolesConfig.Assignment.MT => new(92f, 86.5f),
            PartyRolesConfig.Assignment.OT => new(108f, 86.5f),
            PartyRolesConfig.Assignment.M1 => new(92f, 96.5f),
            PartyRolesConfig.Assignment.M2 => new(108f, 96.5f),
            PartyRolesConfig.Assignment.R1 => new(92f, 107f),
            PartyRolesConfig.Assignment.R2 => new(107f, 108f),
            PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2 => Arena.Center,
            _ => null
        };
        return pos != null ? (pos.Value, 1f, _towers.AddSeconds(SpreadAt)) : null;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(assignment) is var spot && spot != null)
            hints.AddGoalSpot(spot.Value.pos, spot.Value.radius, spot.Value.deadline);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(_roles[Raid.Members[pcSlot].ContentId]) is var spot && spot != null)
            Arena.ZoneCircleOutline(spot.Value.pos, spot.Value.radius, Colors.Safe);
    }
}

// Curtain Call, after the five puddle drops (those are walked by Act1PuddlesGame8 with its own path).
// One role gets Bursting Grotesquerie (spread, must stay out of Ravenous Reach), the other Rotting Flesh (must be hit by it).
// Each group lines up north to south on its own side, about 9 from the centre line: MT/M1, OT/M2, H1/R1, H2/R2 (same row order as Act 1).
// Then everyone meets in the middle and breaks the chains by job group: tanks north-west, healers south-west, melee north-east,
// and both ranged south-east (the caster to the corner in 56 of 56 kills, the physical ranged due east-south-east in 55 of 56).
// The chained players leave the middle about 0.7s after the chain appears.
sealed class CurtainCallGame8(BossModule module) : BossComponent(module)
{
    private static readonly WDir[] _rows = [new(8.5f, 87.2f), new(10f, 96.5f), new(9.6f, 104.8f), new(8.8f, 113.2f)];
    private static readonly AOEShapeCone _reach = new(35f, 60f.Degrees());
    private static readonly WPos _chainBreakR2 = new(115f, 112f);
    private static readonly WPos _chainBreakR1 = new(114f, 104f);
    private const double ChainReaction = 0.7d; // the chain has to be on screen before anyone runs from it

    private readonly M12SLindwurmConfig _config = Service.Config.Get<M12SLindwurmConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private BitMask _bursting;
    private BitMask _rotting;
    private BitMask _chained;
    private readonly DateTime[] _chainedAt = new DateTime[PartyState.MaxPartySize];
    private bool _active;
    private bool _chains;
    private int _drops;
    private DateTime _lastDrop;
    private DateTime _resolveAt;
    private DateTime _chainsUntil;
    private DateTime _gatherUntil;
    private bool _reachSeen;
    private WPos _reachOrigin;
    private Angle _reachRotation;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.GrotesquerieCurtainCall:
                _active = true;
                _chains = true;
                _drops = 0;
                _lastDrop = default;
                _reachSeen = false;
                _resolveAt = Module.CastFinishAt(spell, 15d);
                _chainsUntil = Module.CastFinishAt(spell, 28d);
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
                if (_active)
                {
                    _reachSeen = true;
                    _reachOrigin = spell.LocXZ;
                    _reachRotation = spell.Rotation;
                    _resolveAt = Module.CastFinishAt(spell, 0.3d);
                }
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.RavenousReach1 && _active)
        {
            _active = false;
            _gatherUntil = WorldState.FutureTime(6.5d);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var slot = Raid.FindSlot(actor.InstanceID);
        if (slot < 0)
            return;
        switch (status.ID)
        {
            case (uint)SID.BurstingGrotesquerie:
                _bursting.Set(slot);
                break;
            case (uint)SID.RottingFlesh:
                _rotting.Set(slot);
                break;
            case (uint)SID.UnbreakableFlesh0:
                _chained.Set(slot);
                _chainedAt[slot] = WorldState.CurrentTime;
                break;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        var slot = Raid.FindSlot(actor.InstanceID);
        if (slot < 0)
            return;
        switch (status.ID)
        {
            case (uint)SID.BurstingGrotesquerie:
                _bursting.Clear(slot);
                break;
            case (uint)SID.RottingFlesh:
                _rotting.Clear(slot);
                break;
            case (uint)SID.UnbreakableFlesh0:
                _chained.Clear(slot);
                break;
        }
    }

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        if (_active && now > _resolveAt.AddSeconds(3d))
            _active = false;
        if (_chains && now > _chainsUntil)
            _chains = false;
    }

    private static int Row(PartyRolesConfig.Assignment assignment) => assignment switch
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
            return 0;
        var westHit = InReach(new(88f, 100f));
        var eastHit = InReach(new(112f, 100f));
        return westHit == eastHit ? 0 : westHit ? 1 : -1;
    }

    private (WPos pos, DateTime deadline)? Spot(int slot, PartyRolesConfig.Assignment assignment)
    {
        if (!_config.CurtainCallGame8)
            return null;
        if (_active && _drops >= 5 && (_bursting[slot] || _rotting[slot]))
        {
            var row = Row(assignment);
            var safe = SafeSide();
            if (row < 0 || safe == 0)
                return null;
            var side = _bursting[slot] ? safe : -safe;
            var pos = new WPos(100f + side * _rows[row].X, _rows[row].Z);
            // never send a spread player into the cone, or a Rotting Flesh player out of it
            return InReach(pos) == _rotting[slot] ? (pos, _resolveAt) : null;
        }
        if (_chains && !_active && _chained[slot] && WorldState.CurrentTime >= _chainedAt[slot].AddSeconds(ChainReaction))
        {
            if (assignment == PartyRolesConfig.Assignment.R2)
                return (_chainBreakR2, WorldState.FutureTime(2d));
            if (assignment == PartyRolesConfig.Assignment.R1)
                return (_chainBreakR1, WorldState.FutureTime(2d));
        }
        return null;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_active && Spot(slot, _roles[Raid.Members[slot].ContentId]) != null)
            hints.Add(_rotting[slot] ? "Game8: line up inside the cone" : "Game8: line up on the safe side", false);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(slot, assignment) is var spot && spot != null)
            hints.AddGoalSpot(spot.Value.pos, 1f, spot.Value.deadline);
        else if (_config.CurtainCallGame8 && _chains && (_chained[slot] ? WorldState.CurrentTime < _chainedAt[slot].AddSeconds(ChainReaction) : WorldState.CurrentTime < _gatherUntil))
            hints.GoalZones.Add(AIHints.GoalProximity(Arena.Center, 30f, 20f)); // meet in the middle before the chains appear
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(pcSlot, _roles[Raid.Members[pcSlot].ContentId]) is var spot && spot != null)
            Arena.ZoneCircleOutline(spot.Value.pos, 1f, Colors.Safe);
    }
}
