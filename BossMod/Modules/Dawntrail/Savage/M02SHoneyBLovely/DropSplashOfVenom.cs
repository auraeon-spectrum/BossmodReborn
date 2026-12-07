namespace BossMod.Dawntrail.Savage.M02SHoneyBLovely;

sealed class DropSplashOfVenom(BossModule module) : Components.UniformStackSpread(module, 6f, 6f, 2, 2)
{
    public enum Mechanic { None, Pairs, Spread }

    public Mechanic NextMechanic;
    public DateTime Activation;

    // Japanese party finder macro ("Basic Spreads"), checked against 15 Japanese kills on FF Logs. The physical ranged (D3) there:
    //   spread after Tempting Twist  north-west, 17-18.5 from the middle
    //   spread after Honey Beeline   (95.2, 85.2), top of the west column
    //   pairs after Tempting Twist   (90, 90) with a tank
    //   pairs after Honey Beeline    (95.7, 95.4) with a tank
    // The stock hints spread and stack by where people stand, which sent a Bard to D2's corner twice (own pulls 2026-12-07 19:39, 19:42).
    // Tables are indexed by party role slot: MT, OT, H1, H2, M1, M2, R1, R2.
    public enum Dodge { None, Twist, Beeline }
    private Dodge _dodge;
    private DateTime _dodgeSeen;  // when the donut / line cast bar appeared
    private DateTime _dodgeAt;    // when it resolves; the spreads or pairs follow 4.5s later
    private static readonly M02SHoneyBLovelyConfig _config = Service.Config.Get<M02SHoneyBLovelyConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private const double SeenReaction = 1d;    // nobody drifts to their side the frame a cast bar appears
    private const double ResolveReaction = 0.4d;
    // Spread after Tempting Twist: eight poison clouds (8 radius) land with it, four around the middle and one on each cardinal 16 out,
    // so the only room is four pockets on the diagonals and every pocket has to hold two players. A spot in the middle of a pocket
    // leaves the second player nothing (own pull 19:53: the main tank stood 3.3 from it). Each pocket has two ends about 10 apart:
    // tanks take the north ends, healers the east/west ends of the southern pockets, DPS the other end (what the party did in that
    // pull, and one of the two arrangements in the 15 kills, where the two players of a pocket stand 7.8-14.3 apart, median 9.9).
    private static readonly WDir[] _spreadTwist = [new(-9f, -16.5f), new(9f, -16.5f), new(-16f, 9f), new(16f, 9f), new(-9f, 16.5f), new(9f, 16.5f), new(-16f, -9f), new(16f, -9f)];
    private static readonly WDir[] _spreadBeeline = [new(-4.5f, -5f), new(4.5f, -5f), new(-4.5f, 14f), new(4.5f, 14f), new(-4.5f, 4.6f), new(4.5f, 4.6f), new(-4.8f, -14.8f), new(4.8f, -14.8f)];
    private static readonly WDir[] _pairTwist = [new(-10f, -10f), new(10f, -10f), new(-10f, 10f), new(10f, 10f), new(-10f, 10f), new(10f, 10f), new(-10f, -10f), new(10f, -10f)];
    private static readonly WDir[] _pairBeeline = [new(-4.3f, -4.6f), new(4.3f, -4.6f), new(-4.4f, 4.8f), new(4.3f, 4.7f), new(-4.4f, 4.8f), new(4.3f, 4.7f), new(-4.3f, -4.6f), new(4.3f, -4.6f)];

    private WPos? JapaneseSpot(PartyRolesConfig.Assignment assignment)
    {
        if (!_config.VenomSpotsJP || _dodge == Dodge.None || NextMechanic == Mechanic.None || assignment == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }
        var table = NextMechanic == Mechanic.Spread
            ? (_dodge == Dodge.Twist ? _spreadTwist : _spreadBeeline)
            : (_dodge == Dodge.Twist ? _pairTwist : _pairBeeline);
        return Arena.Center + table[(int)assignment];
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var spot = JapaneseSpot(assignment);
        var now = WorldState.CurrentTime;
        if (spot == null || now < _dodgeSeen.AddSeconds(SeenReaction))
        {
            base.AddAIHints(slot, actor, assignment, hints);
            return;
        }
        if (now < _dodgeAt.AddSeconds(ResolveReaction))
        {
            // while the donut / line is still coming, lean towards the own spot; their own danger zones keep the character out of them
            hints.GoalZones.Add(AIHints.GoalProximity(spot.Value, 30f, 20f));
        }
        else
        {
            hints.AddGoalSpot(spot.Value, NextMechanic == Mechanic.Pairs ? 1.5f : 1f, Activation);
        }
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

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (NextMechanic != Mechanic.None)
            hints.Add(NextMechanic.ToString());
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.SplashOfVenom:
            case (uint)AID.SpreadLove:
                NextMechanic = Mechanic.Spread;
                break;
            case (uint)AID.DropOfVenom:
            case (uint)AID.DropOfLove:
                NextMechanic = Mechanic.Pairs;
                break;
            case (uint)AID.TemptingTwistAOE:
            case (uint)AID.TemptingTwistBeatAOE:
                _dodge = Dodge.Twist;
                _dodgeSeen = WorldState.CurrentTime;
                _dodgeAt = Module.CastFinishAt(spell);
                break;
            case (uint)AID.HoneyBeelineAOE:
            case (uint)AID.HoneyBeelineBeatAOE:
                _dodge = Dodge.Beeline;
                _dodgeSeen = WorldState.CurrentTime;
                _dodgeAt = Module.CastFinishAt(spell);
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.TemptingTwistAOE:
            case (uint)AID.HoneyBeelineAOE:
            case (uint)AID.TemptingTwistBeatAOE:
            case (uint)AID.HoneyBeelineBeatAOE:
                switch (NextMechanic)
                {
                    case Mechanic.Pairs:
                        // note: it's random whether dd or supports are hit, select supports arbitrarily
                        Activation = WorldState.FutureTime(4.5f);
                        var supports = Raid.WithoutSlot(true, true, true);
                        for (var i = 0; i < supports.Length; ++i)
                        {
                            var p = supports[i];
                            if (p.Class.IsSupport())
                                AddStack(p, Activation);
                        }
                        break;
                    case Mechanic.Spread:
                        Activation = WorldState.FutureTime(4.5f);
                        AddSpreads(Raid.WithoutSlot(true, true, true), Activation);
                        break;
                }
                break;
            case (uint)AID.SplashOfVenomAOE:
            case (uint)AID.DropOfVenomAOE:
            case (uint)AID.SpreadLoveAOE:
            case (uint)AID.DropOfLoveAOE:
                Spreads.Clear();
                Stacks.Clear();
                NextMechanic = Mechanic.None;
                _dodge = Dodge.None;
                break;
        }
    }
}

abstract class Twist(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, new AOEShapeDonut(7f, 30f));
sealed class TemptingTwist(BossModule module) : Twist(module, (uint)AID.TemptingTwistAOE);
sealed class TemptingTwistBeat(BossModule module) : Twist(module, (uint)AID.TemptingTwistBeatAOE);

abstract class Beeline(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, new AOEShapeRect(60f, 7f));
sealed class HoneyBeeline(BossModule module) : Beeline(module, (uint)AID.HoneyBeelineAOE);
sealed class HoneyBeelineBeat(BossModule module) : Beeline(module, (uint)AID.HoneyBeelineBeatAOE);

abstract class Splinter(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, 8f);
sealed class PoisonCloudSplinter(BossModule module) : Splinter(module, (uint)AID.PoisonCloudSplinter);
sealed class SweetheartSplinter(BossModule module) : Splinter(module, (uint)AID.SweetheartSplinter);
