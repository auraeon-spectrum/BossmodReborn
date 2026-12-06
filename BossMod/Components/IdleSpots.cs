namespace BossMod.Components;

[ConfigDisplay(Name = "Idle positions (from Japanese logs)", Order = 10)]
public sealed class IdleSpotsConfig : ConfigNode
{
    [PropertyDisplay("Between mechanics, wait where Japanese Summoners stand still (R2 only)", tooltip: "For the R2/D4 slot. Each time an enemy cast starts, AI heads for the place where Summoners in Japanese kills on FFLogs stopped and stood still after that cast, if that place was the same across kills. It is only a preference: any mechanic position or dodge takes priority, and where the logs disagree no idle position is used.")]
    public bool Enabled = true;
}

// Idle positions between mechanics for one party slot (R2, the caster slot, unless a table says otherwise; FRU also has a Bard table for R1).
// Table rows are (action id, occurrence, x, z): when the n-th cast of that action starts, wait at (x, z) until the next cast starts.
// Row (0, 0, x, z) is the position before the first cast. A cast with no row clears the idle position.
// Occurrences are counted per action, casts of the same action less than 2s apart count as one (several helpers casting together).
public class IdleSpots(BossModule module, (uint aid, int occurrence, float x, float z)[] table, PartyRolesConfig.Assignment slotFor = PartyRolesConfig.Assignment.R2) : BossComponent(module)
{
    private static readonly IdleSpotsConfig _config = Service.Config.Get<IdleSpotsConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private readonly Dictionary<uint, (int count, DateTime last)> _casts = [];
    private WPos? _spot = Find(table, 0u, 0);

    public override bool KeepOnPhaseChange => true;

    private static WPos? Find((uint aid, int occurrence, float x, float z)[] table, uint aid, int occurrence)
    {
        for (var i = 0; i < table.Length; ++i)
        {
            if (table[i].aid == aid && table[i].occurrence == occurrence)
            {
                return new(table[i].x, table[i].z);
            }
        }
        return null;
    }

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
        _casts[aid] = (seen.count + 1, now);
        _spot = Find(table, aid, seen.count + 1);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_config.Enabled && _spot != null && assignment == slotFor)
        {
            hints.GoalZones.Add(AIHints.GoalProximity(_spot.Value, 30f, 20f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_config.Enabled && _spot != null && _roles[Raid.Members[pcSlot].ContentId] == slotFor)
        {
            Arena.ZoneCircleOutline(_spot.Value, 0.6f, Colors.Safe);
        }
    }
}
