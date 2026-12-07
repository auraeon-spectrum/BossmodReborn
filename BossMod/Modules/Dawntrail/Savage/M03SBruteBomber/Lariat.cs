namespace BossMod.Dawntrail.Savage.M03SBruteBomber;

abstract class LariatOut(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, 10f);
sealed class OctupleLariatOut(BossModule module) : LariatOut(module, (uint)AID.OctupleLariatOutAOE);
sealed class QuadrupleLariatOut(BossModule module) : LariatOut(module, (uint)AID.QuadrupleLariatOutAOE);

abstract class LariatIn(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, new AOEShapeDonut(10f, 60f));
sealed class OctupleLariatIn(BossModule module) : LariatIn(module, (uint)AID.OctupleLariatInAOE);
sealed class QuadrupleLariatIn(BossModule module) : LariatIn(module, (uint)AID.QuadrupleLariatInAOE);

// TODO: generalize to a conal stack/spread with role-based targets
sealed class BlazingLariat(BossModule module) : Components.CastCounter(module, default)
{
    private Actor? _source;
    private bool _stack;

    private AOEShape ActiveShape => _stack ? _shapePairs : _shapeSpread;

    private readonly AOEShapeCone _shapeSpread = new(40f, 22.5f.Degrees());
    private readonly AOEShapeCone _shapePairs = new(40f, 10f.Degrees());

    // The cones go from the boss through every player (spread) or every pair, so the stock module only drew them: there was no
    // position logic at all. Spots from the Japanese macro; in 15 Japanese kills the physical ranged stands north-west for both,
    // 6 from the boss when the donut comes first (in) and 11.5 when the circle does (out).
    private static readonly M03SBruteBomberConfig _config = Service.Config.Get<M03SBruteBomberConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private bool _in;
    private DateTime _seen;
    private DateTime _resolve;
    private const double SeenReaction = 1d; // nobody moves the frame a cast bar appears

    private WPos? JapaneseSpot(PartyRolesConfig.Assignment assignment)
    {
        if (!_config.SpotsJP || _source == null || assignment == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }
        var dir = (_stack ? M03SBruteBomberConfig.Pairs : M03SBruteBomberConfig.Clock)[(int)assignment];
        return _source.Position + (_in ? 6.3f : 11.5f) * dir;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var spot = JapaneseSpot(assignment);
        if (spot != null && WorldState.CurrentTime >= _seen.AddSeconds(SeenReaction))
        {
            hints.AddGoalSpot(spot.Value, 1f, _resolve);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_source != null)
        {
            var pcDir = Angle.FromDirection(actor.Position - _source.Position);
            int match = 0, mismatch = 0;
            var party = Raid.WithoutSlot(false, true, true);
            var isSupport = actor.Class.IsSupport();
            for (var i = 0; i < party.Length; ++i)
            {
                var p = party[i];
                if (p == actor || !ActiveShape.Check(p.Position, _source.Position, pcDir))
                    continue;
                if (p.Class.IsSupport() == isSupport)
                    ++match;
                else
                    ++mismatch;
            }
            if (_stack)
            {
                hints.Add("Stack in pairs!", match != 0 || mismatch != 1);
            }
            else
            {
                hints.Add("Spread!", match + mismatch != 0);
            }
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
        => _source == null ? PlayerPriority.Irrelevant : player.Class.IsSupport() == pc.Class.IsSupport() ? PlayerPriority.Normal : PlayerPriority.Interesting;

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_source != null)
        {
            var pcDir = Angle.FromDirection(pc.Position - _source.Position);
            ActiveShape.Outline(Arena, _source.Position, pcDir, _stack ? Colors.Safe : default);
            var spot = JapaneseSpot(_roles[Raid.Members[pcSlot].ContentId]);
            if (spot != null)
            {
                Arena.ZoneCircleOutline(spot.Value, 1f, Colors.Safe);
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.OctupleLariatIn or (uint)AID.OctupleLariatOut or (uint)AID.QuadrupleLariatIn or (uint)AID.QuadrupleLariatOut)
        {
            _source = caster;
            _stack = spell.Action.ID is (uint)AID.QuadrupleLariatIn or (uint)AID.QuadrupleLariatOut;
            _in = spell.Action.ID is (uint)AID.OctupleLariatIn or (uint)AID.QuadrupleLariatIn;
            _seen = WorldState.CurrentTime;
            _resolve = Module.CastFinishAt(spell).AddSeconds(0.8d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.BlazingLariatSpread or (uint)AID.BlazingLariatPair)
        {
            ++NumCasts;
            _source = null;
        }
    }
}
