namespace BossMod.Dawntrail.Savage.M03SBruteBomber;

abstract class Proximity(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, 20);  // TODO: verify falloff
sealed class OctoboomDiveProximity(BossModule module) : Proximity(module, (uint)AID.OctoboomDiveProximityAOE);
sealed class QuadroboomDiveProximity(BossModule module) : Proximity(module, (uint)AID.QuadroboomDiveProximityAOE);

abstract class DiveKB(BossModule module, uint aid) : Components.SimpleKnockbacks(module, aid, 25);
sealed class OctoboomDiveKnockback(BossModule module) : DiveKB(module, (uint)AID.OctoboomDiveKnockbackAOE);
sealed class QuadroboomDiveKnockback(BossModule module) : DiveKB(module, (uint)AID.QuadroboomDiveKnockbackAOE);

class Diveboom(BossModule module) : Components.UniformStackSpread(module, 5f, 5f, 2, 2)
{
    // Japanese macro (Octoboom: MT * ST / D1 D2 / D3 H1 H2 D4; Quadroboom: MT/D1, D2/ST near, D3/H1, H2/D4 far), measured in 15 Japanese kills
    // from the landing point with 'forward' towards the arena centre: tanks 2 forward and 7.5 to the side, melee 7.5 / 4, healers 26.5 / 4.5,
    // ranged 21 / 12.5; pairs 4.5 / 4.3 near and 26.5 / 5.3 far (22 after a knockback). MT team on the right of 'forward', ST team on the left.
    private static readonly M03SBruteBomberConfig _config = Service.Config.Get<M03SBruteBomberConfig>();
    private WPos _origin;
    private bool _dive;
    private bool _pairs;
    private bool _knockback;
    private DateTime _seen;
    private DateTime _hitAt;

    private WPos? JapaneseSpot(int slot, PartyRolesConfig.Assignment a)
    {
        if (!_config.SpotsJP || !_dive || a == PartyRolesConfig.Assignment.Unassigned)
            return null;
        var forward = Arena.Center - _origin;
        forward = forward.LengthSq() < 9f ? new WDir(default, -1f) : forward.Normalized();
        var near = M03SBruteBomberConfig.Melee(a);
        var tank = a is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT;
        var healer = a is PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2;
        var (ahead, side) = _pairs
            ? (near ? (_knockback ? 5f : 4.5f, 4.3f) : (_knockback ? 22f : 26.5f, 5.3f))
            : tank ? (2f, 7.5f) : near ? (7.5f, 4f) : healer ? (26.5f, 4.5f) : (21f, 12.5f);
        if (!M03SBruteBomberConfig.MTTeam(a))
            side = -side;
        return _origin + ahead * forward + side * forward.OrthoR();
    }

    // In the knockback version nobody in the 15 kills rides it: every role is on its spot from about 7s into the 8s cast and stays there,
    // so they all use Arm's Length or Surecast. Do the same from 3.5s before it lands.
    private void PressImmunity(int slot, Actor actor, AIHints hints)
    {
        if (!_knockback || WorldState.CurrentTime >= _hitAt || WorldState.CurrentTime < _hitAt.AddSeconds(-3.5d))
            return;
        var immune = (Module.FindComponent<OctoboomDiveKnockback>()?.IsImmune(slot, _hitAt) ?? false) || (Module.FindComponent<QuadroboomDiveKnockback>()?.IsImmune(slot, _hitAt) ?? false);
        if (!immune)
            hints.ActionsToExecute.Push(actor.Class.GetClassCategory() is ClassCategory.Healer or ClassCategory.Caster ? ActionDefinitions.Surecast : ActionDefinitions.Armslength, actor, ActionQueue.Priority.High);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var spot = JapaneseSpot(slot, assignment);
        if (spot != null && WorldState.CurrentTime >= _seen.AddSeconds(1d))
        {
            PressImmunity(slot, actor, hints);
            hints.AddGoalSpot(spot.Value, 1.2f, WorldState.CurrentTime < _hitAt ? _hitAt : _hitAt.AddSeconds(3.3d));
            return;
        }
        base.AddAIHints(slot, actor, assignment, hints);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.OctoboomDiveProximityAOE or (uint)AID.OctoboomDiveKnockbackAOE or (uint)AID.QuadroboomDiveProximityAOE or (uint)AID.QuadroboomDiveKnockbackAOE)
        {
            _dive = true;
            _origin = spell.LocXZ;
            _pairs = spell.Action.ID is (uint)AID.QuadroboomDiveProximityAOE or (uint)AID.QuadroboomDiveKnockbackAOE;
            _knockback = spell.Action.ID is (uint)AID.OctoboomDiveKnockbackAOE or (uint)AID.QuadroboomDiveKnockbackAOE;
            _seen = WorldState.CurrentTime;
            _hitAt = Module.CastFinishAt(spell);
        }
        switch (spell.Action.ID)
        {
            case (uint)AID.OctoboomDiveProximityAOE:
            case (uint)AID.OctoboomDiveKnockbackAOE:
                AddSpreads(Raid.WithoutSlot(true, true, true), Module.CastFinishAt(spell));
                break;
            case (uint)AID.QuadroboomDiveProximityAOE:
            case (uint)AID.QuadroboomDiveKnockbackAOE:
                // TODO: can target any role
                var supports = Raid.WithoutSlot(true, true, true);
                for (var i = 0; i < supports.Length; ++i)
                {
                    var p = supports[i];
                    if (p.Class.IsSupport())
                        AddStack(p, Module.CastFinishAt(spell));
                }
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.DiveboomSpread or (uint)AID.DiveboomPair)
        {
            _dive = false;
            Spreads.Clear();
            Stacks.Clear();
        }
    }
}
