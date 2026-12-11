namespace BossMod.Dawntrail.Savage.M04SWickedThunder;

[ConfigDisplay(Order = 0x116, Parent = typeof(DawntrailConfig))]
public sealed class M04SWickedThunderConfig : ConfigNode
{
    [PropertyDisplay("Japanese party finder spots for the first physical ranged (R1 / D3)", tooltip: "Where the one physical ranged stood in 15 Japanese kills: Witch Hunt on the north-west diagonal, Electrope Transplant in the south-east lane, west stack for the exaflares, west spread for Mustard Bomb, the south-west tower, and the Midnight Sabbath spots.")]
    public bool RangedSpotsJP = true;
}

// Spots of the one physical ranged (Bard, Machinist or Dancer) in 15 Japanese kills on FF Logs (BossmodReborn-tools/m4s_r1.py, m4s_r2.py, m4s_r3.py).
// Phase 1, arena middle (100, 100):
//   Electrifying Witch Hunt spread   north row: (95.2, 86.6) when the middle strip is safe 8/8, (82, 86.5) when the sides are 7/7
//   Witch Hunt near/far              has to be near: (95.2, 95.2) 3 kills, (83.5, 96.5) when the middle strip is hit (1 kill);
//                                    has to be far: (95.2, 82.7) 4 kills or (82, 83.5) 7 kills, whichever strip is safe
//   Widening/Narrowing Witch Hunt    north-west diagonal 15/15 on all four hits (a beacon marks the hit whose far bait is the ranged's); radius 8.5 (in) / 12.4 (out) on hits 1-2,
//                                    9.4 (in) / 14.3 (out) on hits 3-4, where the ranged take the far bait (12 of 15 kills)
//   Electrope Transplant             south-east lane, on the safe one of compass 135 and 157.5; radius 11.2, 12.4, 13.5, 14.8, 15.3 for cones 1-5
//                                    (the Conduction Point lands there), then 7.2 for Forked Fissures, or 12 behind the tank after taking a point (22 + 8 of 30)
// Phase 2, arena middle (100, 165):
//   Wicked Blaze (exaflares)         west stack (80.7, 165) 15/15 for the first two hits
//   Mustard Bomb spread              (85, 165.3) 30/30
//   Raining Swords                   the tower at (85, 176) 15/15
//   Midnight Sabbath pairs           (90.5, 174.3) with cannons on the cardinals 8/8, (100, 178) with cannons on the diagonals 4/4,
//                                    (100, 177.6) with donuts on the cardinals 3/3; donuts on the diagonals: no kill, taken as (90.5, 174.3)
//   Midnight Sabbath spread          cannons cardinal (94.1, 177.6), cannons diagonal (95.4, 178), donuts cardinal (97, 178), donuts diagonal (93, 176.9)
// Not here: Electrope Edge, Lightning Cage, Ion Cluster, Sunrise Sabbath, Sword Quiver (positions there follow the pattern of the pull).
sealed class M04SRangedSpots(BossModule module) : BossComponent(module)
{
    private static readonly M04SWickedThunderConfig _config = Service.Config.Get<M04SWickedThunderConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private DateTime _spreadUntil;
    private DateTime _blazeUntil;
    private int _blazeHits;
    private DateTime _mustardUntil;
    private WPos? _nearFarSpot;

    public override bool KeepOnPhaseChange => true;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.ElectrifyingWitchHunt:
                _spreadUntil = Module.CastFinishAt(spell, 1d);
                break;
            case (uint)AID.WickedBlaze:
                _blazeUntil = Module.CastFinishAt(spell, 5d);
                _blazeHits = 0;
                break;
            case (uint)AID.MustardBomb:
                _mustardUntil = Module.CastFinishAt(spell, 3d);
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.ElectrifyingWitchHuntAOE:
                _spreadUntil = default;
                break;
            case (uint)AID.WickedBlazeAOE:
                if (++_blazeHits >= 4) // two stacks, hit twice each
                {
                    _blazeUntil = default;
                }
                break;
            case (uint)AID.KindlingCauldron:
            case (uint)AID.MustardBombFirst:
                _mustardUntil = default;
                break;
        }
    }

    private static WPos Safe(ReadOnlySpan<Components.GenericAOEs.AOEInstance> aoes, WPos first, WPos second)
    {
        for (var i = 0; i < aoes.Length; ++i)
        {
            if (aoes[i].Check(first))
            {
                return second;
            }
        }
        return first;
    }

    // soft: a place to lean towards while something else (the exaflares) decides where it is safe
    // bait: it is this player's turn to take a bait there (a host marks the spot)
    private (WPos spot, float radius, bool soft, bool bait)? Spot(int slot, Actor actor, PartyRolesConfig.Assignment a)
    {
        if (!_config.RangedSpotsJP || a != PartyRolesConfig.Assignment.R1)
        {
            return null;
        }
        var now = WorldState.CurrentTime;

        if (Module.FindComponent<WideningNarrowingWitchHunt>() is { AOEs.Count: > 0 } hunt)
        {
            var next = hunt.AOEs[0];
            var late = hunt.AOEs.Count <= 2; // hits 3 and 4: the ranged take the far bait
            var r = next.Shape is AOEShapeDonut ? (late ? 9.4f : 8.5f) : (late ? 14.3f : 12.4f);
            // hits 3 and 4: the melee take the near bait and the ranged the far one, on whichever of the two hits it falls (hit 3 in 5 kills, hit 4 in 7)
            var bait = late && Module.FindComponent<WideningNarrowingWitchHuntBait>() is { CurMechanic: WideningNarrowingWitchHuntBait.Mechanic.Far };
            return (next.Origin + r * new WDir(-0.70711f, -0.70711f), 1f, false, bait);
        }

        var resolve = Module.FindComponent<ElectrifyingWitchHuntResolve>();
        var nearFar = resolve != null && resolve.CurMechanic != ElectrifyingWitchHuntResolve.Mechanic.None;
        if (!nearFar)
        {
            _nearFarSpot = null;
        }
        if (Module.FindComponent<ElectrifyingWitchHuntBurst>() is { } burst)
        {
            var strips = burst.ActiveAOEs(slot, actor);
            if (strips.Length != 0)
            {
                if (nearFar)
                {
                    // those without the Forked Lightning debuff take the bait; everyone else does the opposite
                    var near = !resolve!.ForbidBait[slot] == (resolve.CurMechanic == ElectrifyingWitchHuntResolve.Mechanic.Near);
                    _nearFarSpot = near ? Safe(strips, new(95.2f, 95.2f), new(83.5f, 96.5f)) : Safe(strips, new(95.2f, 82.7f), new(82f, 83.5f));
                }
                else if (now < _spreadUntil)
                {
                    return (Safe(strips, new(95.2f, 86.6f), new(82f, 86.5f)), 1.5f, false, false);
                }
            }
        }
        if (nearFar && _nearFarSpot is { } nf)
        {
            return (nf, 1.5f, false, !resolve!.ForbidBait[slot]);
        }

        if (Module.FindComponent<FulminousField>() is { Active: true } field)
        {
            var set = field.NumCasts / 8;
            var r = set switch
            {
                0 => 11.2f,
                1 => 12.4f,
                2 => 13.5f,
                3 => 14.8f,
                4 => 15.3f,
                _ => Module.FindComponent<ForkedFissures>() is { } fissures && fissures.PlayerRoles[slot] == Components.GenericWildCharge.PlayerRole.TargetNotFirst ? 12f : 7.2f
            };
            var c = new WPos(100f, 100f);
            return (Safe(field.ActiveAOEs(slot, actor), c + r * new WDir(0.70711f, 0.70711f), c + r * new WDir(0.38268f, 0.92388f)), 1.5f, false, false);
        }

        if (now < _blazeUntil)
        {
            return (new WPos(80.7f, 165f), 2f, true, false);
        }
        if (now < _mustardUntil)
        {
            return (new WPos(85f, 165.3f), 1.5f, false, false);
        }

        if (Module.FindComponent<MidnightSabbath>() is { AOEs.Count: > 0 } sabbath && Module.FindComponent<ConcentratedScatteredBurst>() is { } bursts)
        {
            var clone = sabbath.AOEs[0];
            var donut = clone.Shape is AOEShapeDonut;
            var cardinal = MathF.Abs(clone.Origin.X - 100f) < 3f || MathF.Abs(clone.Origin.Z - 165f) < 3f;
            if (bursts.Stacks.Count != 0)
            {
                return (cardinal == donut ? new WPos(100f, donut ? 177.6f : 178f) : new WPos(90.5f, 174.3f), 1.5f, false, false);
            }
            if (bursts.Spreads.Count != 0)
            {
                return (donut ? (cardinal ? new WPos(97f, 178f) : new WPos(93f, 176.9f)) : (cardinal ? new WPos(94.1f, 177.6f) : new WPos(95.4f, 178f)), 1.5f, false, false);
            }
        }
        return null;
    }

    // Raining Swords: the ranged's tower is the south-west one; closing the other seven to that slot leaves the tower logic one answer
    public override void Update()
    {
        if (!_config.RangedSpotsJP || Module.FindComponent<RainingSwords>() is not { Towers.Count: > 0 } swords)
        {
            return;
        }
        var slot = -1;
        foreach (var (i, _) in Raid.WithSlot(true, true, true))
        {
            if (_roles[Raid.Members[i].ContentId] == PartyRolesConfig.Assignment.R1)
            {
                slot = i;
            }
        }
        if (slot < 0)
        {
            return;
        }
        var towers = CollectionsMarshal.AsSpan(swords.Towers);
        var own = new WPos(85f, 176f);
        var found = false;
        for (var i = 0; i < towers.Length; ++i)
        {
            found |= (towers[i].Position - own).LengthSq() < 9f;
        }
        if (!found)
        {
            return;
        }
        for (var i = 0; i < towers.Length; ++i)
        {
            if ((towers[i].Position - own).LengthSq() >= 9f)
            {
                towers[i].ForbiddenSoakers.Set(slot);
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(slot, actor, assignment) is { } s)
        {
            if (s.bait)
            {
                hints.Beacons.Add(s.spot);
            }
            if (s.soft)
            {
                hints.GoalZones.Add(AIHints.GoalProximity(s.spot, 30f, 20f));
            }
            else
            {
                hints.AddGoalSpot(s.spot, s.radius);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(pcSlot, pc, _roles[Raid.Members[pcSlot].ContentId]) is { } s)
        {
            Arena.ZoneCircleOutline(s.spot, 1f, Colors.Safe);
        }
    }
}
