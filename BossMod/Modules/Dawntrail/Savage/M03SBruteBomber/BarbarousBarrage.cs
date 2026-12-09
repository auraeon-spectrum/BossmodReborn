namespace BossMod.Dawntrail.Savage.M03SBruteBomber;

sealed class BarbarousBarrageTowers(BossModule module) : Components.GenericTowers(module)
{
    public enum State { None, NextNS, NextEW, NextCorners, NextCenter, Done }

    public State CurState;
    private State _first;
    private static readonly M03SBruteBomberConfig _config = Service.Config.Get<M03SBruteBomberConfig>();

    // Japanese macro: first towers north/west = tanks and melee, south/east = healers and ranged; second towers by team, MT team on the
    // left when looking from the first tower at the boss. 15 kills: D3 south 8 / east 5 then north-west 7 / south-west 7, D4 north-east 6 / north-west 6.
    // Stand 3 from the middle of the first tower towards the own corner (the guide: outer part of the tower), then just inside the corner tower.
    // Checked on all eight roles in 20 tower sets: first and second tower 160/160 each, players stand 2.7 off the middle within 30 degrees of their corner.
    // The centre tower is left to the stock hints: its knockback is used to get behind the boss for Murderous Mist.
    private WPos? JapaneseSpot(PartyRolesConfig.Assignment a)
    {
        if (!_config.SpotsJP || a == PartyRolesConfig.Assignment.Unassigned || _first == State.None)
            return null;
        var melee = M03SBruteBomberConfig.Melee(a);
        var first = _first == State.NextNS ? new WDir(default, melee ? -11f : 11f) : new WDir(melee ? -11f : 11f, default);
        var facing = -first.Normalized();
        var left = facing.OrthoL();
        var corner = 11f * facing + 11f * (M03SBruteBomberConfig.MTTeam(a) ? left : -left);
        return CurState switch
        {
            State.NextNS or State.NextEW => Arena.Center + first + 3f * (corner - first).Normalized(),
            State.NextCorners => Arena.Center + corner - 0.5f * corner.Normalized(),
            _ => null
        };
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var spot = JapaneseSpot(assignment);
        if (spot != null && Towers.Count != 0)
        {
            hints.AddGoalSpot(spot.Value, 0.6f, Towers[0].Activation);
            return;
        }
        base.AddAIHints(slot, actor, assignment, hints);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        // draw next towers to aim knockback
        if (CurState != State.None)
        {
            var positions = TowerPositions(CurState == State.NextNS ? State.NextCorners : CurState + 1);
            var count = positions.Count;
            for (var i = 0; i < count; ++i)
                Arena.ZoneCircleOutline(positions[i], 4f, Colors.Object);
        }
    }

    public override void OnMapEffect(byte index, uint state)
    {
        if (CurState == State.None && index is 0x0E or 0x0F)
            SetState(index == 0x0E ? State.NextNS : State.NextEW, 4, 10.1d);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.BarbarousBarrageExplosion4:
                SetState(State.NextCorners, 2, 3d);
                break;
            case (uint)AID.BarbarousBarrageExplosion2:
                SetState(State.NextCenter, 8, 3d);
                break;
            case (uint)AID.BarbarousBarrageExplosion8:
                SetState(State.Done, 1, default);
                break;
        }
    }

    private void SetState(State state, int soakers, double activation)
    {
        if (CurState != state)
        {
            CurState = state;
            if (state is State.NextNS or State.NextEW)
                _first = state;
            Towers.Clear();
            var positions = TowerPositions(state);
            var count = positions.Count;
            for (var i = 0; i < count; ++i)
                Towers.Add(new(positions[i], 4f, soakers, soakers, default, WorldState.FutureTime(activation)));
        }
    }

    private List<WPos> TowerPositions(State state)
    {
        List<WPos> towers = [with(4)];
        var pos = Arena.Center;
        switch (state)
        {
            case State.NextNS:
                towers.Add(pos + new WDir(default, -11f));
                towers.Add(pos + new WDir(default, +11f));
                break;
            case State.NextEW:
                towers.Add(pos + new WDir(-11f, default));
                towers.Add(pos + new WDir(+11f, default));
                break;
            case State.NextCorners:
                towers.Add(pos + new WDir(-11f, -11f));
                towers.Add(pos + new WDir(-11f, +11f));
                towers.Add(pos + new WDir(+11f, -11f));
                towers.Add(pos + new WDir(+11f, +11f));
                break;
            case State.NextCenter:
                towers.Add(pos);
                break;
        }
        return towers;
    }
}

sealed class BarbarousBarrageKnockback(BossModule module) : Components.GenericKnockback(module)
{
    private readonly BarbarousBarrageTowers? _towers = module.FindComponent<BarbarousBarrageTowers>();
    private static readonly AOEShapeCircle _shape = new(4f);
    private readonly List<Knockback> _sources = [];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (_towers != null)
        {
            var towers = _towers.Towers;
            var count = towers.Count;
            _sources.Clear();
            for (var i = 0; i < count; ++i)
            {
                var t = towers[i];
                var dist = t.MinSoakers switch
                {
                    4 => 23f,
                    2 => 19f,
                    8 => 15f,
                    _ => default
                };
                _sources.Add(new(t.Position, dist, t.Activation, _shape));
            }
            return CollectionsMarshal.AsSpan(_sources);
        }
        return [];
    }
}

sealed class BarbarousBarrageMurderousMist(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BarbarousBarrageMurderousMist, new AOEShapeCone(40f, 135f.Degrees()));

sealed class BarbarousBarrageLariatCombo(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [];
    public static readonly Angle a90 = 90.Degrees();
    private static readonly AOEShapeRect _shape = new(70, 17);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoes.Count != 0 ? CollectionsMarshal.AsSpan(_aoes)[..1] : [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var (off1, off2) = spell.Action.ID switch
        {
            (uint)AID.BarbarousBarrageLariatComboFirstRR => (-a90, -a90),
            (uint)AID.BarbarousBarrageLariatComboFirstRL => (-a90, a90),
            (uint)AID.BarbarousBarrageLariatComboFirstLR => (a90, -a90),
            (uint)AID.BarbarousBarrageLariatComboFirstLL => (a90, a90),
            _ => default
        };
        if (off1 != default)
        {
            var from = caster.Position;
            var to = spell.LocXZ;
            var offset = 0.6667f * (to - from);
            var dir1 = Angle.FromDirection(offset);
            var dir2 = dir1 + 180.Degrees();
            _aoes.Add(new(_shape, from - offset + 12f * (dir1 + off1).ToDirection(), dir1, Module.CastFinishAt(spell, 1.2f)));
            _aoes.Add(new(_shape, to + offset + 12f * (dir2 + off2).ToDirection(), dir2, Module.CastFinishAt(spell, 5.6f)));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.BarbarousBarrageLariatComboFirstRAOE or (uint)AID.BarbarousBarrageLariatComboFirstLAOE or (uint)AID.BarbarousBarrageLariatComboSecondRAOE or (uint)AID.BarbarousBarrageLariatComboSecondLAOE)
        {
            if (NumCasts < _aoes.Count && !spell.LocXZ.AlmostEqual(_aoes[NumCasts].Origin, 2f))
                ReportError($"Unexpected AOE: {spell.Location} vs {_aoes[NumCasts].Origin}");
            ++NumCasts;
            if (_aoes.Count != 0)
                _aoes.RemoveAt(0);
        }
    }
}
