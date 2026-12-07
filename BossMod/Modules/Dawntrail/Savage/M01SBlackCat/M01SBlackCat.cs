namespace BossMod.Dawntrail.Savage.M01SBlackCat;

sealed class BiscuitMaker(BossModule module) : Components.TankSwap(module, (uint)AID.BiscuitMaker, (uint)AID.BiscuitMaker, (uint)AID.BiscuitMakerSecond, default, 2d);
// Stacks land on four (pairs) or two (light parties) players and the stock hints join whichever is nearest, so two pairs can end up
// on one marker. Spots from the Japanese macro; offsets from the boss by party role slot (MT, OT, H1, H2, M1, M2, R1, R2).
// 15 Japanese kills on FF Logs: pairs are tank + physical ranged north, tank + melee south, healer + melee west, healer + caster
// east, 5 from the boss (8 kills); light parties are 4.4 west and east with the physical ranged west (7 kills).
abstract class SwipeBoss(BossModule module, uint aid, float radius, int size, WDir[] offsets) : Components.StackWithCastTargets(module, aid, radius, size, size)
{
    private static readonly M01SBlackCatConfig _config = Service.Config.Get<M01SBlackCatConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private DateTime _seen;
    private WPos _origin;
    private const double SeenReaction = 1d; // nobody moves the frame the markers appear

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID == aid && _seen == default)
        {
            _seen = WorldState.CurrentTime;
            _origin = Module.PrimaryActor.Position;
        }
    }

    private WPos? JapaneseSpot(PartyRolesConfig.Assignment assignment)
    {
        if (!_config.SwipeSpotsJP || Stacks.Count == 0 || _seen == default || assignment == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }
        return _origin + offsets[(int)assignment];
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Stacks.Count == 0)
        {
            _seen = default;
        }
        var spot = JapaneseSpot(assignment);
        if (spot == null || WorldState.CurrentTime < _seen.AddSeconds(SeenReaction))
        {
            base.AddAIHints(slot, actor, assignment, hints);
            return;
        }
        hints.AddGoalSpot(spot.Value, 1.5f, Stacks.Ref(0).Activation);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        var spot = JapaneseSpot(_roles[Raid.Members[pcSlot].ContentId]);
        if (spot != null)
        {
            Arena.ZoneCircleOutline(spot.Value, 1f, Colors.Safe);
        }
    }
}
sealed class QuadrupleSwipeBoss(BossModule module) : SwipeBoss(module, (uint)AID.QuadrupleSwipeBossAOE, 4f, 2,
    [new(0f, -5.3f), new(0f, 4.4f), new(-5f, 0f), new(5f, 0f), new(-5f, 0f), new(0f, 4.4f), new(0f, -5.3f), new(5f, 0f)]);
sealed class DoubleSwipeBoss(BossModule module) : SwipeBoss(module, (uint)AID.DoubleSwipeBossAOE, 5f, 4,
    [new(-4.4f, 0f), new(4.4f, 0f), new(-4.4f, 0f), new(4.4f, 0f), new(-4.4f, 0f), new(4.4f, 0f), new(-4.4f, 0f), new(4.4f, 0f)]);
sealed class QuadrupleSwipeShade(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.QuadrupleSwipeShadeAOE, 4f, 2, 2);
sealed class DoubleSwipeShade(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.DoubleSwipeShadeAOE, 5f, 4, 4);
sealed class Nailchipper(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.NailchipperAOE, 5f);
sealed class TempestuousTear(BossModule module) : Components.LineStack(module, aidMarker: (uint)AID.TempestuousTearTargetSelect, (uint)AID.TempestuousTearAOE, 5d, 100f, 3f, 1, 4);
sealed class Overshadow(BossModule module) : Components.LineStack(module, aidMarker: (uint)AID.OvershadowTargetSelect, (uint)AID.OvershadowAOE, 5.1d, 100f, 2.5f, 7, 8);

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "Malediktus", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 986, NameID = 12686, PlanLevel = 100)]
public sealed class M01SBlackCat(WorldState ws, Actor primary) : Raid.M01NBlackCat.M01NBlackCat(ws, primary);
