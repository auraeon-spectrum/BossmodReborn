namespace BossMod.Components;

[ConfigDisplay(Name = "Auto mitigation (Mana data center charts)", Order = 11)]
public sealed class AutoMitigationConfig : ConfigNode
{
    [PropertyDisplay("Caster in D4: Addle at the chart timings", tooltip: "Caster jobs only. Queues Addle through BossMod's own action queue at the mechanics the mitigation chart assigns to D4, if it is ready, the boss is in range and has no Addle on it. Works next to any rotation plugin.")]
    public bool Addle = true;

    [PropertyDisplay("Bard in D3: Troubadour at the chart timings", tooltip: "Bard only. Queues Troubadour at the mechanics the mitigation chart assigns to D3, if it is ready and not already running.")]
    public bool Troubadour = true;
}

// Chart-driven mitigation for the local player.
// Plan rows are (action id of an enemy cast, occurrence (0 = every time), kind, from, to):
//   kind 0 = Addle on whoever casts it (caster DPS jobs), kind 1 = Troubadour (Bard)
//   from/to = seconds relative to the end of that cast in which the action may be used; negative means the cast bar is still running
// Occurrences are counted per action over the whole fight, casts of the same action less than 2s apart count as one.
public class AutoMitigation(BossModule module, (uint aid, int occurrence, int kind, float from, float to)[] plan) : BossComponent(module)
{
    private static readonly AutoMitigationConfig _config = Service.Config.Get<AutoMitigationConfig>();
    private readonly Dictionary<uint, (int count, DateTime last)> _casts = [];
    private readonly List<(Actor source, DateTime finish, int kind, float from, float to)> _active = [];

    public override bool KeepOnPhaseChange => true;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster.Type is ActorType.Player or ActorType.Pet or ActorType.Chocobo or ActorType.Buddy)
        {
            return;
        }
        var aid = spell.Action.ID;
        var now = WorldState.CurrentTime;
        _casts.TryGetValue(aid, out var seen);
        if (seen.count != 0 && (now - seen.last).TotalSeconds <= 2d)
        {
            _casts[aid] = (seen.count, now);
            return;
        }
        var occurrence = seen.count + 1;
        _casts[aid] = (occurrence, now);
        for (var i = 0; i < plan.Length; ++i)
        {
            if (plan[i].aid == aid && (plan[i].occurrence == 0 || plan[i].occurrence == occurrence))
            {
                _active.Add((caster, Module.CastFinishAt(spell), plan[i].kind, plan[i].from, plan[i].to));
            }
        }
    }

    public override void Update()
    {
        if (_active.Count == 0)
        {
            return;
        }
        var now = WorldState.CurrentTime;
        for (var i = _active.Count - 1; i >= 0; --i)
        {
            if (now > _active[i].finish.AddSeconds(_active[i].to))
            {
                _active.RemoveAt(i);
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_active.Count == 0 || actor != Raid.Player())
        {
            return;
        }
        var now = WorldState.CurrentTime;
        for (var i = 0; i < _active.Count; ++i)
        {
            var e = _active[i];
            var dt = (now - e.finish).TotalSeconds;
            if (dt < e.from || dt > e.to)
            {
                continue;
            }
            if (e.kind == 0)
            {
                if (!_config.Addle || actor.Class is not (Class.SMN or Class.BLM or Class.RDM or Class.PCT or Class.ACN or Class.THM))
                {
                    continue;
                }
                var target = e.source.IsTargetable && !e.source.IsDeadOrDestroyed ? e.source : Module.PrimaryActor;
                if (!target.IsTargetable || target.IsDeadOrDestroyed || target.FindStatus((uint)ClassShared.SID.Addle) != null)
                {
                    continue;
                }
                if ((target.Position - actor.Position).Length() > 25f + target.HitboxRadius)
                {
                    continue;
                }
                hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.Addle), target, ActionQueue.Priority.Medium);
            }
            else if (_config.Troubadour && actor.Class == Class.BRD && actor.FindStatus((uint)BRD.SID.Troubadour) == null)
            {
                hints.ActionsToExecute.Push(ActionID.MakeSpell(BRD.AID.Troubadour), actor, ActionQueue.Priority.Medium);
            }
        }
    }
}
