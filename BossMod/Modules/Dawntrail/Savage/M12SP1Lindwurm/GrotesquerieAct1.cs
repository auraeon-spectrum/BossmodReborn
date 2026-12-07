namespace BossMod.Dawntrail.Savage.M12SLindwurm;

sealed class BurstingGrotesquerieAct1(BossModule module) : Components.UniformStackSpread(module, default, 6f)
{
    private const float ShowThreshold = 6f;
    private readonly List<Actor> _targets = [];

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.BurstingGrotesquerie)
            _targets.Add(actor);
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.BurstingGrotesquerie)
        {
            _targets.Remove(actor);
            for (var i = Spreads.Count - 1; i >= 0; --i)
            {
                if (Spreads[i].Target == actor)
                    Spreads.RemoveAt(i);
            }
        }
    }

    public override void Update()
    {
        foreach (var actor in _targets)
        {
            var status = actor.FindStatus((uint)SID.BurstingGrotesquerie);
            if (status == null)
                continue;

            var remaining = (status.Value.ExpireAt - WorldState.CurrentTime).TotalSeconds;
            if (remaining <= ShowThreshold && remaining > 0 && !HasSpread(actor))
                AddSpread(actor, status.Value.ExpireAt);
        }
        base.Update();
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.DramaticLysis0)
        {
            var id = spell.MainTargetID;
            for (var i = Spreads.Count - 1; i >= 0; --i)
            {
                if (Spreads[i].Target.InstanceID == id)
                    Spreads.RemoveAt(i);
            }
            for (var i = _targets.Count - 1; i >= 0; --i)
            {
                if (_targets[i].InstanceID == id)
                    _targets.RemoveAt(i);
            }
        }
    }

    private bool HasSpread(Actor actor)
    {
        var count = Spreads.Count;
        for (var i = 0; i < count; ++i)
        {
            if (Spreads[i].Target == actor)
                return true;
        }
        return false;
    }
}

sealed class SharedGrotesquerieAct1(BossModule module) : Components.UniformStackSpread(module, 6f, default, 4, 4)
{
    private const float ShowThreshold = 6f;
    private Actor? _target;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.SharedGrotesquerie)
            _target = actor;
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.SharedGrotesquerie && _target == actor)
        {
            _target = null;
            Stacks.Clear();
        }
    }

    public override void Update()
    {
        if (_target != null)
        {
            var status = _target.FindStatus((uint)SID.SharedGrotesquerie);
            if (status != null)
            {
                var remaining = (status.Value.ExpireAt - WorldState.CurrentTime).TotalSeconds;
                if (remaining <= ShowThreshold && remaining > 0 && Stacks.Count == 0)
                    AddStack(_target, status.Value.ExpireAt); // only one shared target is tracked, so any existing stack is this one
            }
        }
        base.Update();
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.FourthWallFusion0)
        {
            Stacks.Clear();
            _target = null;
        }
    }
}

sealed class DirectedGrotesquerieAct1(BossModule module) : Components.GenericBaitAway(module, centerAtTarget: true)
{
    private const int ForwardDir = 0x40C;
    private const int LeftDir = 0x40F;
    private const float ShowThreshold = 6f;

    private record struct PendingCone(Actor Actor, ushort DirectionExtra);
    private readonly List<PendingCone> _pending = [];

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID._Gen_Direction)
        {
            var extra = status.Extra;
            if (extra is >= ForwardDir and <= LeftDir)
                _pending.Add(new(actor, extra));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID._Gen_Direction)
        {
            for (var i = _pending.Count - 1; i >= 0; --i)
            {
                if (_pending[i].Actor == actor)
                    _pending.RemoveAt(i);
            }
            for (var i = CurrentBaits.Count - 1; i >= 0; --i)
            {
                if (CurrentBaits[i].Target == actor)
                    CurrentBaits.RemoveAt(i);
            }
        }
    }

    public override void Update()
    {
        foreach (var pending in _pending)
        {
            var status = pending.Actor.FindStatus((uint)SID.DirectedGrotesquerie);
            if (status == null)
                continue;

            var remaining = (status.Value.ExpireAt - WorldState.CurrentTime).TotalSeconds;
            if (remaining <= ShowThreshold && remaining > 0 && !HasBait(pending.Actor))
            {
                var rotation = ((pending.DirectionExtra - ForwardDir) * -90f).Degrees();
                AOEShapeCone cone = new(60f, 15f.Degrees(), rotation);
                CurrentBaits.Add(new(pending.Actor, pending.Actor, cone, status.Value.ExpireAt));
            }
        }
    }

    private bool HasBait(Actor actor)
    {
        var count = CurrentBaits.Count;
        for (var i = 0; i < count; ++i)
        {
            if (CurrentBaits[i].Target == actor)
                return true;
        }
        return false;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.HemorrhagicProjection0 or (uint)AID.HemorrhagicProjection1 or (uint)AID.HemorrhagicProjection2)
        {
            CurrentBaits.Clear();
            _pending.Clear();
        }
    }

    // The cone leaves at a fixed offset from the way the player faces (forward, right, back or left). Forbid every facing that would
    // lay it across a party member, so the facing logic (the same one that turns away from gazes) turns the character until the cone
    // hits nobody. Same approach as the stock Replication 2 cones in phase 2.
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var count = _pending.Count;
        for (var i = 0; i < count; ++i)
        {
            var pending = _pending[i];
            if (pending.Actor != actor)
            {
                continue;
            }
            var status = actor.FindStatus((uint)SID.DirectedGrotesquerie);
            if (status == null)
            {
                return;
            }
            var offset = ((pending.DirectionExtra - ForwardDir) * -90f).Degrees();
            var forbidden = new ArcList(actor.Position, 60f);
            var raid = Raid.WithoutSlot(true, true, true);
            var rlen = raid.Length;
            for (var j = 0; j < rlen; ++j)
            {
                var ally = raid[j];
                if (ally != actor)
                {
                    forbidden.ForbidInfiniteCone(actor.Position, actor.AngleTo(ally) - offset, 28f.Degrees());
                }
            }
            var segments = forbidden.Forbidden.Segments;
            var slen = segments.Count;
            for (var j = 0; j < slen; ++j)
            {
                var (from, to) = segments[j];
                hints.ForbiddenDirections.Add((((to + from) * 0.5f).Radians(), ((to - from) * 0.5f).Radians(), status.Value.ExpireAt));
            }
            return;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (ActiveBaitsOn(actor).Count > 0)
            hints.Add("Bait away!", false);
    }
}
