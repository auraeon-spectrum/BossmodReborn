namespace BossMod.Dawntrail.Savage.M03SBruteBomber;

sealed class FinalFusedownSelfDestruct(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [];

    private static readonly AOEShapeCircle _shape = new(8);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
            return [];
        var max = count > 4 ? 4 : count;
        return CollectionsMarshal.AsSpan(_aoes)[..max];
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var delay = status.ID switch
        {
            (uint)SID.FinalFusedownFutureSelfDestructShort => 12.2d,
            (uint)SID.FinalFusedownFutureSelfDestructLong => 17.2d,
            _ => default
        };
        if (delay > 0)
        {
            _aoes.Add(new(_shape, actor.Position.Quantized(), default, WorldState.FutureTime(delay)));
            SortHelpers.SortAOEByActivation(_aoes);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.FinalFusedownSelfDestructShort or (uint)AID.FinalFusedownSelfDestructLong)
        {
            ++NumCasts;
            if (_aoes.Count != 0)
                _aoes.RemoveAt(0);
        }
    }
}

sealed class FinalFusedownExplosion(BossModule module) : Components.GenericStackSpread(module, true)
{
    public int NumCasts;
    private readonly List<Spread> _spreads1 = [];
    private readonly List<Spread> _spreads2 = [];
    private static readonly M03SBruteBomberConfig _config = Service.Config.Get<M03SBruteBomberConfig>();
    private bool _fuseOrFoe;
    private DateTime _seen;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FuseOrFoe)
            _fuseOrFoe = true;
        else if (spell.Action.ID == (uint)AID.FinalFusedown)
            _fuseOrFoe = false;
    }

    // Japanese parties (15 kills): in Fuse or Foe everyone holds the macro spot for both explosions; in Final Fusedown the four players
    // whose fuse is not the one going off wait in the centre (all eight roles, within 2).
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (!_config.SpotsJP || assignment == PartyRolesConfig.Assignment.Unassigned || Spreads.Count == 0)
            return;
        if (_seen == default)
            _seen = WorldState.CurrentTime;
        if (WorldState.CurrentTime < _seen.AddSeconds(1d))
            return;
        var deadline = Spreads[0].Activation;
        if (_fuseOrFoe)
        {
            hints.AddGoalSpot(Arena.Center + M03SBruteBomberConfig.FuseOrFoe[(int)assignment], 1.2f, deadline);
            return;
        }
        var count = Spreads.Count;
        for (var i = 0; i < count; ++i)
            if (Spreads[i].Target == actor)
                return;
        hints.AddGoalSpot(Arena.Center, 2f, deadline);
    }

    public void Show() => Spreads = _spreads1;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        (var list, var delay) = status.ID switch
        {
            (uint)SID.FinalFusedownFutureExplosionShort => (_spreads1, 12.2d),
            (uint)SID.FinalFusedownFutureExplosionLong => (_spreads2, 17.2d),
            _ => (null, default)
        };
        list?.Add(new(actor, 6f, WorldState.FutureTime(delay)));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.FinalFusedownExplosionShort:
                ++NumCasts;
                Spreads = _spreads2;
                break;
            case (uint)AID.FinalFusedownExplosionLong:
                ++NumCasts;
                Spreads.Clear();
                break;
        }
    }
}
