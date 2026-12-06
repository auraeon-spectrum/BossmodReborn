namespace BossMod.Components;

[ConfigDisplay(Name = "Auto Addle (from Japanese logs)", Order = 9)]
public sealed class AutoAddleConfig : ConfigNode
{
    [PropertyDisplay("Use Addle on the raidwides Japanese casters use it on", tooltip: "Caster jobs only. Works next to any rotation plugin: the action is queued through BossMod's own action queue when the listed raidwide starts casting, Addle is ready, the boss is in range and nobody else's Addle is already on it. The list of casts per fight comes from caster Addle timings in Japanese kills on FFLogs.")]
    public bool Enabled = true;
}

// Uses Addle on the boss while one of the listed raidwide casts is in progress.
public class AutoAddle(BossModule module, uint[] aids, float maxRemaining = 10f) : BossComponent(module)
{
    private static readonly AutoAddleConfig _config = Service.Config.Get<AutoAddleConfig>();
    private Actor? _source;
    private DateTime _resolveAt;

    public override bool KeepOnPhaseChange => true;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (Array.IndexOf(aids, spell.Action.ID) >= 0)
        {
            _source = caster;
            _resolveAt = Module.CastFinishAt(spell);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_source == null || !_config.Enabled || actor != Raid.Player())
        {
            return;
        }
        if (actor.Class is not (Class.SMN or Class.BLM or Class.RDM or Class.PCT or Class.ACN or Class.THM))
        {
            return;
        }
        var remaining = (_resolveAt - WorldState.CurrentTime).TotalSeconds;
        if (remaining < 0d || remaining > maxRemaining)
        {
            return;
        }
        var target = _source.IsTargetable && !_source.IsDeadOrDestroyed ? _source : Module.PrimaryActor;
        if (!target.IsTargetable || target.IsDeadOrDestroyed || target.FindStatus((uint)ClassShared.SID.Addle) != null)
        {
            return;
        }
        if ((target.Position - actor.Position).Length() > 25f + target.HitboxRadius)
        {
            return;
        }
        hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.Addle), target, ActionQueue.Priority.Medium);
    }
}
