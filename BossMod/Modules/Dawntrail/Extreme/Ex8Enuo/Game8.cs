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
    private enum Mode { None, Meltdown, Dense, Airy, Holy, TwoLines, DeepFreeze }

    private static readonly Ex8EnuoConfig _config = Service.Config.Get<Ex8EnuoConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private Mode _mode;

    public override bool KeepOnPhaseChange => true;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Meltdown2:
                _mode = Mode.Meltdown;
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
        var c = Arena.Center;
        switch (_mode)
        {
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
                return c + 13.5f * (180f - compass).Degrees().ToDirection();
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
            hints.GoalZones.Add(AIHints.GoalProximity(spot, 30f, 20f));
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
