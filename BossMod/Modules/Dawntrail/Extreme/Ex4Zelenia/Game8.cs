namespace BossMod.Dawntrail.Extreme.Ex4Zelenia;

// Game8 macro for Extreme Zelenia (game8.jp/ff14/678687), checked against 15 Japanese kills with one Summoner:
//   first towers      NW D3+MT, NE D4+ST, SW D1+H1, SE D2+H2   (caster NE 8/8, physical ranged NW 10/10, tanks NW/NE, melee and healers south)
//   Escelons' Fall    MT NNW, ST NNE, H1 WNW, H2 ENE, D3 WSW, D4 ESE, D1 SSW, D2 SSE   (same in the logs for every role)
//   add phase         tanks/healers west, DPS east   (Summoner east 15/15)
static class Ex4Game8
{
    public static readonly Ex4ZeleniaConfig Config = Service.Config.Get<Ex4ZeleniaConfig>();
    public static readonly PartyRolesConfig Roles = Service.Config.Get<PartyRolesConfig>();

    // players who must NOT take the tower at this position (everyone but the pair it belongs to); empty if roles are not set up
    public static BitMask TowerPairMask(BossModule module, WPos tower)
    {
        BitMask mask = default;
        if (!Config.Game8Assignments)
        {
            return mask;
        }
        var assignments = Roles.AssignmentsPerSlot(module.WorldState.Party);
        if (assignments.Length != 8)
        {
            return mask;
        }
        var north = tower.Z < module.Center.Z;
        var west = tower.X < module.Center.X;
        var (a, b) = north
            ? west ? (PartyRolesConfig.Assignment.MT, PartyRolesConfig.Assignment.R1) : (PartyRolesConfig.Assignment.OT, PartyRolesConfig.Assignment.R2)
            : west ? (PartyRolesConfig.Assignment.H1, PartyRolesConfig.Assignment.M1) : (PartyRolesConfig.Assignment.H2, PartyRolesConfig.Assignment.M2);
        for (var i = 0; i < assignments.Length; ++i)
        {
            if (assignments[i] != a && assignments[i] != b)
            {
                mask.Set(i);
            }
        }
        return mask;
    }

    // add phase: towers on the west half belong to tanks/healers, on the east half to DPS
    public static BitMask SideMask(BossModule module, WPos tower)
    {
        BitMask mask = default;
        if (!Config.Game8Assignments)
        {
            return mask;
        }
        var east = tower.X > module.Center.X;
        foreach (var (slot, actor) in module.Raid.WithSlot(true, true, true))
        {
            if (actor.Class.IsSupport() == east)
            {
                mask.Set(slot);
            }
        }
        return mask;
    }
}

// Escelons' Fall: four rounds of cones on the four nearest or four farthest players; nobody may take two rounds in a row.
// Everyone keeps their own direction for the whole mechanic and only steps in or out. Tanks/healers start inside the target ring,
// so they take round 1 if it is "near" and the DPS take it if it is "far"; after that the two groups alternate.
sealed class EscelonsFallGame8(BossModule module) : BossComponent(module)
{
    private readonly List<bool> _near = [];
    private int _casts;

    private const float Inside = 4f;   // Summoner radius while inside: 3-5
    private const float Outside = 8.5f; // while outside: 7-9

    public override bool KeepOnPhaseChange => true;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.EscelonsFallVisual1)
        {
            _near.Clear();
            _casts = 0;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.EscelonsFall)
        {
            if (status.Extra == 0x2F6)
            {
                _near.Add(true);
            }
            else if (status.Extra == 0x2F7)
            {
                _near.Add(false);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.EscelonsFall)
        {
            ++_casts;
        }
    }

    private WPos? Spot(PartyRolesConfig.Assignment assignment)
    {
        var round = _casts >> 2;
        if (!Ex4Game8.Config.Game8Assignments || _near.Count == 0 || round >= _near.Count)
        {
            return null;
        }
        // compass degrees, clockwise from north
        float? compass = assignment switch
        {
            PartyRolesConfig.Assignment.MT => 337.5f,
            PartyRolesConfig.Assignment.OT => 22.5f,
            PartyRolesConfig.Assignment.H1 => 292.5f,
            PartyRolesConfig.Assignment.H2 => 67.5f,
            PartyRolesConfig.Assignment.R1 => 247.5f,
            PartyRolesConfig.Assignment.R2 => 112.5f,
            PartyRolesConfig.Assignment.M1 => 202.5f,
            PartyRolesConfig.Assignment.M2 => 157.5f,
            _ => null
        };
        if (compass == null)
        {
            return null;
        }
        var support = assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2;
        var takerIsSupport = (round & 1) == 0 == _near[0];
        var inside = _near[round] == (support == takerIsSupport);
        var dir = (180f - compass.Value).Degrees().ToDirection();
        return Arena.Center + (inside ? Inside : Outside) * dir;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Spot(Ex4Game8.Roles[Raid.Members[slot].ContentId]) != null)
        {
            hints.Add("Game8: keep your direction, step in or out to the marked spot", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(assignment) is WPos spot)
        {
            hints.GoalZones.Add(AIHints.GoalProximity(spot, 30f, 20f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(Ex4Game8.Roles[Raid.Members[pcSlot].ContentId]) is WPos spot)
        {
            Arena.ZoneCircleOutline(spot, 1f, Colors.Safe);
        }
    }
}
