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
//   Sunrise Sabbath                  own cannon: the east one, then the north one 6/6; stand 2.6 towards the middle line and 1.6 towards the wall with towers
//                                    east and west (5 kills), 1.4 outwards and 2.6 towards the middle with towers north and south (1 kill); tower: east or north 5/5
// Phase 1, pattern mechanics:
//   Electrope Edge 1                 one quarter of the arena is safe and the spots turn with it. In the north-west quarter: pairs (95.2, 84.2) with a healer 8/8,
//                                    spread (99, 81.2) 7/7; each quarter turn clockwise turns the spot with it
//   Lightning Cage                   not exploding: the shared safe cell (stock). Exploding: of the two cells of the own count, the right one seen from the
//                                    shared cell into the arena 15/15 (three: 9, two: 6)
//   spread between the cage sets     north edge of the safe half: (90, 83) west 5 kills, (110, 83) east 2 kills (111.8 and 117.1 there). Pairs: no rule found
//   Ion Cluster                      at the beams 6.2 north or south of the boss in the beam that is safe for the own charge; then by debuff, from the boss:
//                                    Roundhouse 3 towards the middle and 2.1 along, Spinning 2.9 and 2.5, Collider 5.4 along, Remote / Proximate 4.5 along (45 samples)
// Not here: Sword Quiver (2 of the 15 kills reach it), pairs between the cage sets.
sealed class M04SRangedSpots(BossModule module) : BossComponent(module)
{
    private static readonly M04SWickedThunderConfig _config = Service.Config.Get<M04SWickedThunderConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private DateTime _spreadUntil;
    private DateTime _blazeUntil;
    private int _blazeHits;
    private DateTime _mustardUntil;
    private WPos? _nearFarSpot;
    private readonly List<WPos> _cells = [];
    private WPos? _next;           // the spot after the current one, where the fight has already shown it
    private DateTime _towerSoon;   // Flame Slash is out, the towers are not up yet
    private bool _exact;           // the current spot decides who takes a bait: it has to be stood on exactly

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
            case (uint)AID.FlameSlashAOE:
                _towerSoon = Module.CastFinishAt(spell, 8d);
                break;
            case (uint)AID.RainingSwordsAOE:
                _towerSoon = default; // the tower logic takes over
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

    private static bool In(ReadOnlySpan<Components.GenericAOEs.AOEInstance> aoes, WPos p)
    {
        for (var i = 0; i < aoes.Length; ++i)
        {
            if (aoes[i].Check(p))
            {
                return true;
            }
        }
        return false;
    }

    private static WPos Safe(ReadOnlySpan<Components.GenericAOEs.AOEInstance> aoes, WPos first, WPos second) => In(aoes, first) ? second : first;

    private static bool Cardinal(WPos p) => MathF.Abs(p.X - 100f) < 3f || MathF.Abs(p.Z - 165f) < 3f;

    private static WPos MidnightPairs(Components.GenericAOEs.AOEInstance clone)
    {
        var donut = clone.Shape is AOEShapeDonut;
        return Cardinal(clone.Origin) == donut ? new(100f, donut ? 177.6f : 178f) : new(90.5f, 174.3f);
    }

    private static WPos MidnightSpread(Components.GenericAOEs.AOEInstance clone)
    {
        var cardinal = Cardinal(clone.Origin);
        return clone.Shape is AOEShapeDonut ? (cardinal ? new(97f, 178f) : new(93f, 176.9f)) : (cardinal ? new(94.1f, 177.6f) : new(95.4f, 178f));
    }

    // soft: a place to lean towards while something else (the exaflares) decides where it is safe
    // bait: it is this player's turn to take a bait there (a host marks the spot)
    private (WPos spot, float radius, bool soft, bool bait)? Spot(int slot, Actor actor, PartyRolesConfig.Assignment a)
    {
        _next = null;
        _exact = false;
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
            // the two nearest and the two farthest take the baits, so a yalm more or less changes who is hit: own recording 11 Dec, standing at 10.7
            // instead of 12.4 on an "out" drew the near bait of hit 1 in 2 of 2 pulls where that hit was near
            _exact = true;
            if (hunt.AOEs.Count >= 2)
            {
                var after = hunt.AOEs[1];
                var lateAfter = hunt.AOEs.Count <= 3;
                _next = after.Origin + (after.Shape is AOEShapeDonut ? (lateAfter ? 9.4f : 8.5f) : (lateAfter ? 14.3f : 12.4f)) * new WDir(-0.70711f, -0.70711f);
            }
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

        if (Module.FindComponent<LightningCage>() is { Active: true } cage && cage.CellsFor(slot, _cells, out var wait))
        {
            var cell = _cells[0];
            if (_cells.Count > 1)
            {
                // the two cells of a count lie left and right of the line from the shared cell into the arena: the ranged takes the right one
                var into = new WPos(100f, 100f) - wait;
                var right = new WDir(-into.Z, into.X);
                var one = _cells[0] - wait;
                var two = _cells[1] - wait;
                cell = one.X * right.X + one.Z * right.Z >= two.X * right.X + two.Z * right.Z ? _cells[0] : _cells[1];
            }
            return (cell, 2f, false, false);
        }

        if (Module.FindComponent<ElectropeEdgeStar>() is { } star && Module.FindComponent<ElectropeEdgeSidewiseSpark>() is { } spark)
        {
            var cleave = spark.ActiveAOEs(slot, actor);
            var pairs = star.Stacks.Count != 0;
            if (cleave.Length != 0 && (pairs || star.Spreads.Count != 0))
            {
                var c = new WPos(100f, 100f);
                if (Module.FindComponent<LightningCage>() == null)
                {
                    // Electrope Edge 1: one quarter of the arena is left; the spots turn with it
                    var mines = Module.FindComponent<ElectropeEdgeSpark2>() is { } big ? big.ActiveAOEs(slot, actor) : default;
                    if (mines.Length != 0)
                    {
                        var probe = new WDir(-7f, -7f);
                        var own = pairs ? new WDir(-4.8f, -15.8f) : new WDir(-1f, -18.8f);
                        for (var quarter = 0; quarter < 4; ++quarter)
                        {
                            if (!In(cleave, c + probe) && !In(mines, c + probe))
                            {
                                return (c + own, 1.5f, false, false);
                            }
                            probe = new(-probe.Z, probe.X);
                            own = new(-own.Z, own.X);
                        }
                    }
                }
                else if (!pairs)
                {
                    // between the two cage sets: half the arena is left
                    return (In(cleave, new(90f, 100f)) ? new WPos(110f, 83f) : new WPos(90f, 83f), 1.5f, false, false);
                }
            }
        }

        if (Module.FindComponent<ElectronStream>() is { } stream)
        {
            var beams = stream.ActiveAOEs(slot, actor);
            if (beams.Length == 2)
            {
                // stand in the beam that is not dangerous for the own charge
                var boss = Module.PrimaryActor.Position;
                var north = boss + new WDir(0f, -6.2f);
                var bad = false;
                for (var i = 0; i < beams.Length; ++i)
                {
                    bad |= beams[i].Risky && beams[i].Check(north);
                }
                return (bad ? boss + new WDir(0f, 6.2f) : north, 1.5f, false, false);
            }
        }
        if (Module.FindComponent<ElectronStreamCurrent>() is { } current && current.StatusOf(slot) is var debuff && debuff != 0u)
        {
            var boss = Module.PrimaryActor.Position;
            var inward = boss.X < 100f ? 1f : -1f;
            var half = actor.Position.Z < boss.Z ? -1f : 1f;
            var off = debuff switch
            {
                (uint)SID.RoundhouseConductor => new WDir(3f * inward, 2.1f * half),
                (uint)SID.SpinningConductor => new WDir(2.9f * inward, 2.5f * half),
                (uint)SID.ColliderConductor => new WDir(0f, 5.4f * half),
                _ => new WDir(0f, 4.5f * half)
            };
            return (boss + off, 1f, false, false);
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
            var se = new WDir(0.70711f, 0.70711f);
            var sse = new WDir(0.38268f, 0.92388f);
            var onSe = !In(field.ActiveAOEs(slot, actor), c + r * se);
            if (set is < 4 or 5)
            {
                // the cones turn by half a lane each time, so the lane after this one is the other one
                var rAfter = set switch
                {
                    0 => 12.4f,
                    1 => 13.5f,
                    2 => 14.8f,
                    3 => 15.3f,
                    _ => r
                };
                _next = c + rAfter * (onSe ? sse : se);
            }
            return (c + r * (onSe ? se : sse), 1.5f, false, false);
        }

        if (now < _blazeUntil)
        {
            return (new WPos(80.7f, 165f), 2f, true, false);
        }
        if (now < _mustardUntil)
        {
            return (new WPos(85f, 165.3f), 1.5f, false, false);
        }
        if (now < _towerSoon)
        {
            return (new WPos(85f, 176f), 2f, true, false); // where the ranged's tower will stand
        }

        if (Module.FindComponent<SunriseSabbathElectronStream>() is { Cannons.Count: > 0 } cannons && !cannons.ForbiddenPlayers[slot] && Module.FindComponent<SunriseSabbath>() is { } sunrise)
        {
            // which two cannons are this player's is the stock module's call (same sign as its own mark); of the two, the ranged took the east one, then the north one (6/6)
            Actor? own = null;
            foreach (var (cannon, positron) in cannons.Cannons)
            {
                if (positron == sunrise.Positron[slot] && (own == null || cannon.Position.X > own.Position.X + 1f || MathF.Abs(cannon.Position.X - own.Position.X) <= 1f && cannon.Position.Z < own.Position.Z))
                {
                    own = cannon;
                }
            }
            if (own != null)
            {
                var sx = own.Position.X > 100f ? 1f : -1f;
                var sz = own.Position.Z > 165f ? 1f : -1f;
                var eastWest = Module.FindComponent<SunriseSabbathSoaringSoulpress>() is not { Towers.Count: > 0 } press || MathF.Abs(press.Towers[0].Position.X - 100f) > 5f;
                return (own.Position + (eastWest ? new WDir(-2.6f * sx, 1.6f * sz) : new WDir(1.4f * sx, -2.6f * sz)), 1.2f, false, true);
            }
        }

        if (Module.FindComponent<MidnightSabbath>() is { AOEs.Count: > 0 } sabbath && Module.FindComponent<ConcentratedScatteredBurst>() is { } bursts)
        {
            // both sets of clones stand from the start, so the second spot is known while the first is still to come
            var clone = sabbath.AOEs[0];
            var second = sabbath.AOEs.Count > 4;
            if (bursts.Stacks.Count != 0)
            {
                if (second && bursts.NumFinishedSpreads == 0)
                {
                    _next = MidnightSpread(sabbath.AOEs[4]);
                }
                return (MidnightPairs(clone), 1.5f, false, false);
            }
            if (bursts.Spreads.Count != 0)
            {
                if (second && bursts.NumFinishedStacks == 0)
                {
                    _next = MidnightPairs(sabbath.AOEs[4]);
                }
                return (MidnightSpread(clone), 1.5f, false, false);
            }
        }
        return null;
    }

    // Towers: closing the others to the ranged's slot leaves the tower logic one answer (and a host one beacon).
    // Raining Swords: the south-west tower. Sunrise Sabbath: of the two towers open to the slot, the east one, or the north one (5/5).
    public override void Update()
    {
        if (!_config.RangedSpotsJP)
        {
            return;
        }
        var swords = Module.FindComponent<RainingSwords>();
        var press = Module.FindComponent<SunriseSabbathSoaringSoulpress>();
        if (swords == null && press == null)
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
        if (swords != null && swords.Towers.Count != 0)
        {
            var towers = CollectionsMarshal.AsSpan(swords.Towers);
            var own = new WPos(85f, 176f);
            var found = false;
            for (var i = 0; i < towers.Length; ++i)
            {
                found |= (towers[i].Position - own).LengthSq() < 9f;
            }
            for (var i = 0; found && i < towers.Length; ++i)
            {
                if ((towers[i].Position - own).LengthSq() >= 9f)
                {
                    towers[i].ForbiddenSoakers.Set(slot);
                }
            }
        }
        if (press != null && press.Towers.Count == 2)
        {
            var towers = CollectionsMarshal.AsSpan(press.Towers);
            if (!towers[0].ForbiddenSoakers[slot] && !towers[1].ForbiddenSoakers[slot])
            {
                var first = towers[0].Position.X > towers[1].Position.X + 1f || MathF.Abs(towers[0].Position.X - towers[1].Position.X) <= 1f && towers[0].Position.Z < towers[1].Position.Z;
                towers[first ? 1 : 0].ForbiddenSoakers.Set(slot);
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(slot, actor, assignment) is { } s)
        {
            hints.NextSpot = _next;
            hints.RoleSpotExact = _exact;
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
