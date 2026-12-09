namespace BossMod.Components;

[ConfigDisplay(Name = "Idle positions (from Japanese logs)", Order = 10)]
public sealed class IdleSpotsConfig : ConfigNode
{
    [PropertyDisplay("Between mechanics, show where Japanese Summoners stand (R2 slot unless the fight says otherwise)", tooltip: "Positions of Summoners in Japanese kills on FFLogs, sampled every 2.5 seconds after each enemy cast and used where the kills agree. Drawn on the arena as a small circle between mechanics, including stretches where the boss has no cast bar. Where the logs disagree no idle position is shown.")]
    public bool Enabled = true;

    [PropertyDisplay("Walk to the idle position automatically", tooltip: "Off: the idle position is only drawn and the character stays where you leave it between mechanics. On: movement also follows it. Either way it is only a preference: any mechanic position or dodge takes priority.")]
    public bool Move = false;

    [PropertyDisplay("Draw a thin line to the idle position", tooltip: "While no mechanic position or dodge is asked of you, the destination line points at the idle position instead, thinner and fainter than the line for a mechanic. Needs the destination line option of the radar to be on.")]
    public bool Line = true;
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
            hints.IdleSpot = _spot;
            if (_config.Move)
            {
                hints.GoalZones.Add(AIHints.GoalProximity(_spot.Value, 30f, 20f));
            }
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

// Idle positions on a clock. Table rows are (action id, occurrence, seconds, x, z), grouped by (action, occurrence) and sorted by seconds.
// When the n-th cast of the action starts, its clock starts; the row with the largest 'seconds' the clock has passed gives the spot (NaN = none).
// A cast with no rows is ignored, so the previous clock keeps running through casts the logs disagree about and through stretches with no cast bar.
// Row (0, 0, 0, x, z) is the position before the first cast. Occurrences are counted per action; casts of the same action less than 1.25s apart
// count as one (helpers casting together). Not 2s as in IdleSpots: puddles that repeat every 2s landed on either side of that line.
public class IdleSpotsTimed : BossComponent
{
    private static readonly IdleSpotsConfig _config = Service.Config.Get<IdleSpotsConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private readonly (uint aid, int occurrence, float dt, float x, float z)[] _table;
    private readonly PartyRolesConfig.Assignment _slotFor;
    private readonly Dictionary<(uint aid, int occurrence), (int start, int count)> _index = [];
    private readonly Dictionary<uint, (int count, DateTime last)> _casts = [];
    private int _start;
    private int _count;
    private DateTime _since;
    private WPos? _held;

    private const float Step = 2.5f;      // sampling step of the tables
    private const float MaxLead = 20f;    // how far ahead along a movement the target may run
    private const float Deadband = 2f;    // target shifts smaller than this are not worth a step

    public IdleSpotsTimed(BossModule module, (uint aid, int occurrence, float dt, float x, float z)[] table, PartyRolesConfig.Assignment slotFor = PartyRolesConfig.Assignment.R2) : base(module)
    {
        _table = table;
        _slotFor = slotFor;
        for (var i = 0; i < table.Length;)
        {
            var j = i + 1;
            while (j < table.Length && table[j].aid == table[i].aid && table[j].occurrence == table[i].occurrence)
            {
                ++j;
            }
            _index[(table[i].aid, table[i].occurrence)] = (i, j - i);
            i = j;
        }
        if (_index.TryGetValue((0u, 0), out var first))
        {
            (_start, _count) = first;
            _since = WorldState.CurrentTime;
        }
    }

    public override bool KeepOnPhaseChange => true;

    // party slot the table is for; Unassigned switches the table off
    protected virtual PartyRolesConfig.Assignment Slot => _slotFor;

    // The character only runs at full speed, so chasing every sample would turn a slow drift in the logs into step-stop-step.
    // Instead: rows that follow one another without a pause are one movement; head straight for the row up to MaxLead further
    // along it (a short repositioning becomes one run to its end, a long run stays a chase from sample to sample, which is
    // fluid at run speed), and ignore shifts under Deadband.
    public WPos? CurrentSpot()
    {
        if (_count == 0)
        {
            return _held = null;
        }
        var elapsed = (float)(WorldState.CurrentTime - _since).TotalSeconds;
        var end = _start + _count;
        var i = -1;
        for (var k = _start; k < end && _table[k].dt <= elapsed; ++k)
        {
            i = k;
        }
        if (i < 0 || float.IsNaN(_table[i].x))
        {
            return _held = null;
        }
        var path = 0f;
        while (i + 1 < end && !float.IsNaN(_table[i + 1].x) && _table[i + 1].dt - _table[i].dt <= Step + 0.01f)
        {
            var dx = _table[i + 1].x - _table[i].x;
            var dz = _table[i + 1].z - _table[i].z;
            var d = MathF.Sqrt(dx * dx + dz * dz);
            if (path + d > MaxLead)
            {
                break;
            }
            path += d;
            ++i;
        }
        var target = new WPos(_table[i].x, _table[i].z);
        if (_held == null || (target - _held.Value).LengthSq() >= Deadband * Deadband)
        {
            _held = target;
        }
        return _held;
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
        if (seen.count != 0 && (now - seen.last).TotalSeconds <= 1.25d)
        {
            _casts[aid] = (seen.count, now);
            return;
        }
        _casts[aid] = (seen.count + 1, now);
        if (_index.TryGetValue((aid, seen.count + 1), out var rows))
        {
            (_start, _count) = rows;
            _since = now;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!_config.Enabled || assignment == PartyRolesConfig.Assignment.Unassigned || assignment != Slot)
        {
            return;
        }
        var spot = CurrentSpot();
        if (spot != null)
        {
            hints.IdleSpot = spot;
            if (_config.Move)
            {
                hints.GoalZones.Add(AIHints.GoalProximity(spot.Value, 30f, 20f));
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var assignment = _roles[Raid.Members[pcSlot].ContentId];
        if (!_config.Enabled || assignment == PartyRolesConfig.Assignment.Unassigned || assignment != Slot)
        {
            return;
        }
        var spot = CurrentSpot();
        if (spot != null)
        {
            Arena.ZoneCircleOutline(spot.Value, 0.6f, Colors.Safe);
        }
    }
}
