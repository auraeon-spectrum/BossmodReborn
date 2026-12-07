namespace BossMod.Dawntrail.Savage.M03SBruteBomber;

sealed class BombarianSpecial(BossModule module) : Components.UniformStackSpread(module, 5f, 5f, 2, 2)
{
    public enum Mechanic { None, Spread, Pairs }

    public Mechanic CurMechanic;

    // Japanese macro: the spread is the same clock as the Lariat spread, the pairs are the same four diagonal pairs ("X pairs").
    // 15 Japanese kills: physical ranged north-west for both (6 spreads, 9 pairs). The centre circle (8) and the knockback (10)
    // come 3.6s before, so the spots sit just outside the circle and a knockback leaves everyone on their own line.
    private static readonly M03SBruteBomberConfig _config = Service.Config.Get<M03SBruteBomberConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private DateTime _knockbackAt;

    private WPos? JapaneseSpot(PartyRolesConfig.Assignment assignment, float radius)
    {
        if (!_config.SpotsJP || CurMechanic == Mechanic.None || assignment == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }
        return Arena.Center + radius * (CurMechanic == Mechanic.Pairs ? M03SBruteBomberConfig.Pairs : M03SBruteBomberConfig.Clock)[(int)assignment];
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var now = WorldState.CurrentTime;
        if (Spreads.Count != 0 || Stacks.Count != 0)
        {
            // after the knockback: 3.6s to settle on the own line
            var spot = JapaneseSpot(assignment, CurMechanic == Mechanic.Pairs ? 8.5f : 10f);
            if (spot == null)
            {
                base.AddAIHints(slot, actor, assignment, hints);
            }
            else
            {
                hints.AddGoalSpot(spot.Value, 1.5f, CurMechanic == Mechanic.Pairs ? Stacks.Ref(0).Activation : Spreads.Ref(0).Activation);
            }
        }
        else if (_knockbackAt != default && now >= _knockbackAt.AddSeconds(-5.5d) && now < _knockbackAt)
        {
            // the last in/out and raidwide are done: stand on the own line just outside the centre circle for the knockback
            var spot = JapaneseSpot(assignment, 8.8f);
            if (spot != null)
            {
                hints.AddGoalSpot(spot.Value, 1f, _knockbackAt);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        var settled = Spreads.Count != 0 || Stacks.Count != 0;
        var spot = JapaneseSpot(_roles[Raid.Members[pcSlot].ContentId], settled ? (CurMechanic == Mechanic.Pairs ? 8.5f : 10f) : 8.8f);
        if (spot != null && (settled || _knockbackAt != default && WorldState.CurrentTime >= _knockbackAt.AddSeconds(-5.5d)))
        {
            Arena.ZoneCircleOutline(spot.Value, 1f, Colors.Safe);
        }
    }

    public void Show(double delay)
    {
        switch (CurMechanic)
        {
            case Mechanic.Spread:
                AddSpreads(Raid.WithoutSlot(true, true, true), WorldState.FutureTime(delay));
                break;
            case Mechanic.Pairs:
                // TODO: can target any role
                var supports = Raid.WithoutSlot(true, true, true);
                for (var i = 0; i < supports.Length; ++i)
                {
                    var p = supports[i];
                    if (p.Class.IsSupport())
                        AddStack(p, WorldState.FutureTime(delay));
                }
                break;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (CurMechanic != Mechanic.None)
            hints.Add(CurMechanic.ToString());
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var mechanic = spell.Action.ID switch
        {
            (uint)AID.OctoboomBombarianSpecial => Mechanic.Spread,
            (uint)AID.QuadroboomBombarianSpecial => Mechanic.Pairs,
            _ => Mechanic.None
        };
        if (mechanic != Mechanic.None)
            CurMechanic = mechanic;
        if (spell.Action.ID == (uint)AID.BombarianSpecialKnockback)
            _knockbackAt = Module.CastFinishAt(spell);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.BombariboomSpread or (uint)AID.BombariboomPair)
        {
            Spreads.Clear();
            Stacks.Clear();
            CurMechanic = Mechanic.None;
        }
    }
}

sealed class BombarianSpecialRaidwide(BossModule module) : Components.CastCounterMulti(module, [(uint)AID.BombarianSpecialRaidwide1,
(uint)AID.BombarianSpecialRaidwide2, (uint)AID.BombarianSpecialRaidwide3, (uint)AID.BombarianSpecialRaidwide4,
(uint)AID.BombarianSpecialRaidwide5, (uint)AID.BombarianSpecialRaidwide6, (uint)AID.SpecialBombarianSpecialRaidwide1,
(uint)AID.SpecialBombarianSpecialRaidwide2, (uint)AID.SpecialBombarianSpecialRaidwide3,
(uint)AID.SpecialBombarianSpecialRaidwide4, (uint)AID.SpecialBombarianSpecialRaidwide5, (uint)AID.SpecialBombarianSpecialRaidwide6]);

abstract class SpecialOut(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, 10);
sealed class BombarianSpecialOut(BossModule module) : SpecialOut(module, (uint)AID.BombarianSpecialOut);
sealed class SpecialBombarianSpecialOut(BossModule module) : SpecialOut(module, (uint)AID.SpecialBombarianSpecialOut);

abstract class SpecialIn(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, new AOEShapeDonut(6, 40));
sealed class BombarianSpecialIn(BossModule module) : SpecialIn(module, (uint)AID.BombarianSpecialIn);
sealed class SpecialBombarianSpecialIn(BossModule module) : SpecialIn(module, (uint)AID.SpecialBombarianSpecialIn);

sealed class BombarianSpecialAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BombarianSpecialAOE, 8);
sealed class BombarianSpecialKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.BombarianSpecialKnockback, 10);
