namespace BossMod.Dawntrail.Extreme.Ex8Enuo;

// Where the Summoner stood still (at least 4s within 1.5 units) in Japanese kills on FFLogs, keyed by the enemy cast that had just started.
// Kept only when the stop shows up in at least 60% of the kills and 80% of those stops lie within 4 units of each other.
// 6 Summoner kills. Waymarks in those kills: A (100,88) B (112,100) C (100,113) D (88,100), 1 (91,91) 2 (109,91) 3 (109,109) 4 (91,109).
sealed class Ex8IdleSpots(BossModule module) : Components.IdleSpots(module,
[
    (0u, 0, 100.5f, 107f), (50032u, 1, 107f, 100f), (49978u, 1, 101f, 103f), (50033u, 1, 106.5f, 100f), (50010u, 1, 92.5f, 93.5f),
    (50046u, 1, 103.5f, 101f), (50047u, 1, 103f, 103.5f), (50033u, 2, 107f, 101f), (48475u, 2, 101f, 100.5f), (50033u, 3, 107.5f, 100f),
    // from the 15-kill pass (85% within 3 units): Meltdown gather, Lightless World, second Vacuum
    (50040u, 1, 100f, 100f), (50029u, 1, 100.5f, 89.5f), (49994u, 2, 102.5f, 101.5f)
]);

// 6 Summoner kills: Addle went on Lightless World 5, Dimension Zero 5, Meteorain 4, Almagest 3; nothing else more than twice.
sealed class Ex8AutoAddle(BossModule module) : Components.AutoAddle(module, [(uint)AID.Meteorain, (uint)AID.Almagest, (uint)AID.LightlessWorldCastbar, (uint)AID.DimensionZeroCastbar]);

[ConfigDisplay(Order = 0x180, Parent = typeof(DawntrailConfig))]
public sealed class Ex8EnuoConfig : ConfigNode
{
    [PropertyDisplay("Game8 assignments (Japanese party finder)", tooltip: "Meltdown spread on the eight clock spots (MT N, ST S, H1 W, H2 E, D1 SW, D2 SE, D3 NW, D4 NE). Dense Emptiness and Shrouded Holy: MT group west, ST group east. Airy Emptiness pairs: MT+D3 north, ST+D2 south, H1+D1 west, H2+D4 east. Two-line Naught Grows: stand with your own group's healer. Orbs: counted clockwise from the tanks' big orb, melee take the next one, ranged the opposite one, healers the last one. Add phase towers: healers and ranged west, tanks and melee east. Checked against 15 Japanese kills with one Summoner. Needs party roles to be assigned.")]
    public bool Game8Assignments = true;
}

// Game8 macro for Extreme Enuo (game8.jp/ff14/782325), positions measured in 15 Japanese kills with one Summoner.
//   Meltdown spread    tanks N/S, healers W/E, melee SW/SE, physical ranged NW 14/14, Summoner NE 13/15 (radius 12-16)
//   Dense Emptiness    Summoner east 15/15 with a healer, a melee and a tank; physical ranged west 14/14
//   Airy Emptiness     Summoner east with a healer 13/15; physical ranged north with a tank 14/14; melee west and south
//   Shrouded Holy      Summoner east 14/15, physical ranged west 12/14
//   Deep Freeze        tanks take the flares north, the Summoner stood south at about (100, 112)
// All of these are preferences: the mechanic's own stack/spread rules still decide what is allowed.
sealed class EnuoGame8(BossModule module) : BossComponent(module)
{
    private enum Mode { None, MeltdownGather, Meltdown, Dense, Airy, Holy, TwoLines, DeepFreeze }

    private static readonly Ex8EnuoConfig _config = Service.Config.Get<Ex8EnuoConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private Mode _mode;
    private DateTime _deadline;

    public override bool KeepOnPhaseChange => true;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Meltdown:
                // own recording 2026-12-07: waiting 7 south of the middle with a north-east spot meant crossing five puddles when the chains came off.
                // Gather in the middle like Game8 says, but already on the own side, so the way out is straight.
                _mode = Mode.MeltdownGather;
                _deadline = Module.CastFinishAt(spell);
                break;
            case (uint)AID.Meltdown2:
                _mode = Mode.Meltdown;
                _deadline = Module.CastFinishAt(spell);
                break;
            case (uint)AID.DenseEmptiness:
                _mode = Mode.Dense;
                break;
            case (uint)AID.AiryEmptiness:
                _mode = Mode.Airy;
                break;
            case (uint)AID.ShroudedHolyTargets:
                _mode = Mode.Holy;
                break;
            case (uint)AID.DeepFreeze:
                _mode = Mode.DeepFreeze;
                break;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.NaughtGrowsWildChargeDouble)
        {
            _mode = Mode.TwoLines;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var done = spell.Action.ID switch
        {
            (uint)AID.Meltdown2 => Mode.Meltdown,
            (uint)AID.DenseEmptiness1 => Mode.Dense,
            (uint)AID.AiryEmptiness1 => Mode.Airy,
            (uint)AID.ShroudedHolyTargets => Mode.Holy,
            (uint)AID.DeepFreeze => Mode.DeepFreeze,
            (uint)AID.ReturnToNothing or (uint)AID.GreatReturnToNothing => Mode.TwoLines,
            _ => Mode.None
        };
        if (done != Mode.None && done == _mode)
        {
            _mode = Mode.None;
        }
    }

    private static bool MainTankGroup(PartyRolesConfig.Assignment a) => a is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.R1;

    private WPos? Spot(Actor actor, PartyRolesConfig.Assignment a)
    {
        if (!_config.Game8Assignments || _mode == Mode.None || a == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }
        if (_mode == Mode.MeltdownGather && WorldState.CurrentTime > _deadline.AddSeconds(3d))
        {
            return null; // no spread followed
        }
        var c = Arena.Center;
        switch (_mode)
        {
            case Mode.MeltdownGather:
            case Mode.Meltdown:
                // compass degrees, clockwise from north
                var compass = a switch
                {
                    PartyRolesConfig.Assignment.MT => 0f,
                    PartyRolesConfig.Assignment.OT => 180f,
                    PartyRolesConfig.Assignment.H1 => 270f,
                    PartyRolesConfig.Assignment.H2 => 90f,
                    PartyRolesConfig.Assignment.M1 => 225f,
                    PartyRolesConfig.Assignment.M2 => 135f,
                    PartyRolesConfig.Assignment.R1 => 315f,
                    _ => 45f
                };
                return c + (_mode == Mode.MeltdownGather ? 2.5f : 13.5f) * (180f - compass).Degrees().ToDirection();
            case Mode.Dense:
            case Mode.Holy:
                return c + new WDir(MainTankGroup(a) ? -6f : 6f, 0f);
            case Mode.Airy:
                return a switch
                {
                    PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.R1 => c + new WDir(0f, -6f),
                    PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M2 => c + new WDir(0f, 6f),
                    PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 => c + new WDir(-6f, 0f),
                    _ => c + new WDir(6f, 0f)
                };
            case Mode.TwoLines:
                // each light party lines up behind its tank on its own healer; the healers pick the sides (MT group on the boss's left)
                var healer = MainTankGroup(a) ? PartyRolesConfig.Assignment.H1 : PartyRolesConfig.Assignment.H2;
                if (a == healer)
                {
                    return null;
                }
                foreach (var (slot, member) in Raid.WithSlot(false, true, true))
                {
                    if (_roles[Raid.Members[slot].ContentId] == healer)
                    {
                        var away = member.Position - Module.PrimaryActor.Position;
                        return away.LengthSq() > 1f ? member.Position + 1.5f * away.Normalized() : member.Position;
                    }
                }
                return null;
            case Mode.DeepFreeze:
                return a == PartyRolesConfig.Assignment.R2 ? c + new WDir(0f, 12f) : null;
        }
        return null;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(actor, assignment) is WPos spot)
        {
            if (_mode is Mode.MeltdownGather or Mode.Meltdown)
            {
                // be there by the end of the cast, and go as soon as the way is clear
                hints.AddGoalSpot(spot, _mode == Mode.MeltdownGather ? 1.5f : 2f, _deadline);
            }
            else
            {
                hints.GoalZones.Add(AIHints.GoalProximity(spot, 30f, 20f));
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(pc, _roles[Raid.Members[pcSlot].ContentId]) is WPos spot)
        {
            Arena.ZoneCircleOutline(spot, 1f, Colors.Safe);
        }
    }
}

// Naught Hunts (the chase). Game8: the first targets circle clockwise, the next targets counterclockwise on the far side, the middle is safe for everyone else.
// 15 Japanese kills: first targets clockwise 59/60 at about 15 from the middle; the players the voids jump to wait 135 degrees counterclockwise of the player
// they take over from (43/59, 90 degrees in 14) and run counterclockwise 58/60; everyone else within 6 of the middle. The stock component only avoids the circles.
sealed class NaughtHuntsGame8(BossModule module) : BossComponent(module)
{
    private readonly Ex8EnuoConfig _config = Service.Config.Get<Ex8EnuoConfig>();
    private BitMask _first;   // chased now, clockwise
    private BitMask _second;  // announced by the jump tether, then chased counterclockwise
    private readonly Actor?[] _takesOverFrom = new Actor?[PartyState.MaxPartySize];
    private bool _secondRunning;
    private DateTime _groupAt;
    private DateTime _until;

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        var now = WorldState.CurrentTime;
        if (tether.ID == (uint)TetherID.NaughtHuntFirst)
        {
            var slot = Raid.FindSlot(tether.Target);
            if (slot < 0)
            {
                return;
            }
            if (_second[slot])
            {
                // the void has jumped to the announced players
                _secondRunning = true;
                _first = default;
                _until = now.AddSeconds(12d);
            }
            else
            {
                if ((now - _groupAt).TotalSeconds > 3d)
                {
                    _first = default;
                    _second = default;
                    _secondRunning = false;
                }
                _first.Set(slot);
                _until = now.AddSeconds(18d);
            }
            _groupAt = now;
        }
        else if (tether.ID == (uint)TetherID.NaughtHuntJump)
        {
            var next = Raid.FindSlot(tether.Target);
            if (next >= 0)
            {
                _second.Set(next);
                _takesOverFrom[next] = source;
                if (_until < now.AddSeconds(18d))
                {
                    _until = now.AddSeconds(18d);
                }
            }
        }
    }

    public override void Update()
    {
        if ((_first.Any() || _second.Any()) && WorldState.CurrentTime > _until)
        {
            _first = default;
            _second = default;
            _secondRunning = false;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!_config.Game8Assignments || _first.None() && _second.None())
        {
            return;
        }
        var c = Arena.Center;
        if (Spot(slot, actor) is { } spot)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(spot, 2f));
        }
        else
        {
            hints.GoalZones.Add(AIHints.GoalProximity(c, 30f, 20f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_config.Game8Assignments && (_first.Any() || _second.Any()) && Spot(pcSlot, pc) is { } spot)
        {
            Arena.ZoneCircleOutline(spot, 2f, Colors.Safe);
        }
    }

    private WPos? Spot(int slot, Actor actor)
    {
        var c = Arena.Center;
        var off = actor.Position - c;
        var r = off.Length();
        if (_first[slot] || _second[slot] && _secondRunning)
        {
            // run the ring: aim 35 degrees ahead at 15 from the middle (a clockwise run is a falling angle here)
            var clockwise = _first[slot];
            Angle cur;
            if (r > 2f)
            {
                cur = Angle.FromDirection(off);
            }
            else
            {
                // in the middle: go away from the other chased player, north-east if they are in the middle too
                cur = 135f.Degrees();
                foreach (var (s, p) in Raid.WithSlot(false, true, true))
                {
                    if (s != slot && (_first[s] || _second[s]) && (p.Position - c).LengthSq() > 9f)
                    {
                        cur = Angle.FromDirection(c - p.Position);
                        break;
                    }
                }
            }
            var lead = r < 8f ? cur : cur + (clockwise ? -35f : 35f).Degrees();
            return c + 15f * lead.ToDirection();
        }
        if (_second[slot] && _takesOverFrom[slot] is { } first && (first.Position - c).LengthSq() > 16f)
        {
            // announced as the next target: wait 135 degrees counterclockwise of the player being chased now
            return c + 14f * (Angle.FromDirection(first.Position - c) + 135f.Degrees()).ToDirection();
        }
        return null;
    }
}
