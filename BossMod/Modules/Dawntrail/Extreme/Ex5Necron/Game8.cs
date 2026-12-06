namespace BossMod.Dawntrail.Extreme.Ex5Necron;

[ConfigDisplay(Order = 0x012, Parent = typeof(DawntrailConfig))]
public sealed class Ex5NecronConfig : ConfigNode
{
    [PropertyDisplay("Mass Macabre first towers: tanks and melee north, healers and ranged south", tooltip: "Same split in 6 of 6 Japanese kills on FFLogs. Only applied when the party has four of each.")]
    public bool MassMacabreGame8 = true;

    [PropertyDisplay("Smite of Gloom: Game8 spread spots for the two ranged", tooltip: "The six non-tanks spread on the half the tanks are not on (2 columns x 3 rows): ranged take the south row, R1 the west column and R2 the east column. No spot is given unless both tanks are on the same half. Also used by AI.")]
    public bool SmiteOfGloomGame8 = true;

    [PropertyDisplay("Shockwave stacks: DPS stack on their own partner", tooltip: "Pairs (Fourfold): M1 with MT, M2 with OT, R1 with H1, R2 with H2. Light parties (Twofold): MT/H1/M1/R1 with MT, the rest with OT. In Japanese Summoner kills the Summoner in the R2 slot always shared with a healer on the east side. AI stands on the partner; no spot if the partner is not one of the targets.")]
    public bool ShockwaveGame8 = true;

    [PropertyDisplay("The End's Embrace: Game8 spread spots for the two ranged", tooltip: "Ranged take the inner south spots: R1 about (95, 104.5), R2 about (106, 106). Tanks and melee were north, healers on the outside south in the Japanese kills checked. Also used by AI.")]
    public bool TheEndsEmbraceGame8 = true;
}

// Where the Summoner stood still (at least 4s within 1.5 units) in Japanese kills on FFLogs, keyed by the enemy cast that had just started.
// Kept only when the stop shows up in at least 60% of the kills and 80% of those stops lie within 4 units of each other.
// 6 Summoner kills.
sealed class Ex5IdleSpots(BossModule module) : Components.IdleSpots(module,
[
    (0u, 0, 103f, 103f), (44592u, 1, 100.5f, 101.5f), (44556u, 2, 103f, 100f), (44592u, 2, 100.5f, 99f), (44575u, 1, 100f, 100f),
    (44564u, 1, 105.5f, 98.5f), (45168u, 1, 103f, 90.5f)
]);

// 8 Japanese kills: of the caster Addles tied to a raidwide, 6 were on Fear of Death; nothing else more than twice.
sealed class Ex5AutoAddle(BossModule module) : Components.AutoAddle(module, [(uint)AID.FearOfDeath]);

// First Smite of Gloom (radius 10 spread on everyone). In 6 Japanese kills and one recorded JP party pull the tanks took one half of the arena
// and the other six a 2x3 grid on the other half: melee north row (z 86), healers middle row (z ~100), ranged south row (z 114);
// columns at x 107/117 (party east) or 83/93 (party west). The caster was always in the eastern column, the physical ranged in the western one.
// Only the two ranged get a spot here.
// The party is in place several seconds before the 3.7s cast, so this starts with the boss cast before it (action 44565, about 8s earlier)
// and reads the side from where the other non-tanks are gathering (at least four of five on one half), or from both tanks sharing a half.
// The spots sit slightly outside the grid so that the stock "stay 10 away from everyone" rule does not block them.
sealed class SmiteOfGloomGame8(BossModule module) : BossComponent(module)
{
    private readonly Ex5NecronConfig _config = Service.Config.Get<Ex5NecronConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private bool _active;
    private bool _armedOnce;
    private bool _seen;
    private DateTime _resolveAt;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (_seen)
        {
            return;
        }
        if (spell.Action.ID == 44565u && !_armedOnce)
        {
            _armedOnce = true;
            _active = true;
            _resolveAt = WorldState.FutureTime(12d);
        }
        else if (spell.Action.ID == (uint)AID.SmiteOfGloom)
        {
            _active = true;
            _resolveAt = Module.CastFinishAt(spell);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.SmiteOfGloom)
        {
            _active = false;
            _seen = true;
        }
    }

    public override void Update()
    {
        if (_active && WorldState.CurrentTime > _resolveAt.AddSeconds(2d))
        {
            _active = false;
        }
    }

    // +1 party on the east half, -1 west, 0 not clear yet
    private int PartySide(Actor self)
    {
        int west = 0, east = 0, tanksWest = 0, tanksEast = 0;
        foreach (var member in Raid.WithoutSlot(false, true, true))
        {
            if (member == self)
            {
                continue;
            }
            var x = member.Position.X;
            if (member.Role == Role.Tank)
            {
                if (x < 100f)
                {
                    ++tanksWest;
                }
                else
                {
                    ++tanksEast;
                }
            }
            else if (x < 98f)
            {
                ++west;
            }
            else if (x > 102f)
            {
                ++east;
            }
        }
        if (west >= 4 && east == 0)
        {
            return -1;
        }
        if (east >= 4 && west == 0)
        {
            return 1;
        }
        if (tanksWest == 2 && tanksEast == 0)
        {
            return 1;
        }
        if (tanksEast == 2 && tanksWest == 0)
        {
            return -1;
        }
        return 0;
    }

    private WPos? Spot(Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (!_active || !_config.SmiteOfGloomGame8 || assignment is not (PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2))
        {
            return null;
        }
        var side = PartySide(actor);
        if (side == 0)
        {
            return null;
        }
        var r2 = assignment == PartyRolesConfig.Assignment.R2;
        return new(side > 0 ? (r2 ? 117.5f : 106.5f) : (r2 ? 94.5f : 83f), 114.5f);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(actor, assignment) is WPos spot)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(spot, 1f), _resolveAt);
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

// Shockwave cones are baited on tanks (two stacks of four) or on tanks and healers (four pairs). Stock logic lets a DPS join any of them.
// Japanese kills: pairs were always tank + melee and healer + ranged, the ranged on the same side as their healer.
sealed class ShockwaveGame8(BossModule module) : BossComponent(module)
{
    private readonly Ex5NecronConfig _config = Service.Config.Get<Ex5NecronConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();

    public override bool KeepOnPhaseChange => true;

    private (WPos pos, DateTime activation)? Partner(PartyRolesConfig.Assignment assignment)
    {
        if (!_config.ShockwaveGame8)
        {
            return null;
        }
        var baits = Module.FindComponent<Shockwave>()?.CurrentBaits;
        if (baits == null || baits.Count == 0)
        {
            return null;
        }
        var pairs = baits.Count > 2;
        var want = assignment switch
        {
            PartyRolesConfig.Assignment.M1 => PartyRolesConfig.Assignment.MT,
            PartyRolesConfig.Assignment.M2 => PartyRolesConfig.Assignment.OT,
            PartyRolesConfig.Assignment.R1 => pairs ? PartyRolesConfig.Assignment.H1 : PartyRolesConfig.Assignment.MT,
            PartyRolesConfig.Assignment.R2 => pairs ? PartyRolesConfig.Assignment.H2 : PartyRolesConfig.Assignment.OT,
            PartyRolesConfig.Assignment.H1 => pairs ? PartyRolesConfig.Assignment.Unassigned : PartyRolesConfig.Assignment.MT,
            PartyRolesConfig.Assignment.H2 => pairs ? PartyRolesConfig.Assignment.Unassigned : PartyRolesConfig.Assignment.OT,
            _ => PartyRolesConfig.Assignment.Unassigned
        };
        if (want == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }
        for (var i = 0; i < baits.Count; ++i)
        {
            var target = baits[i].Target;
            var slot = Raid.FindSlot(target.InstanceID);
            if (slot >= 0 && _roles[Raid.Members[slot].ContentId] == want)
            {
                return (target.Position, baits[i].Activation);
            }
        }
        return null;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Partner(assignment) is var partner && partner != null)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(partner.Value.pos, 1.5f), partner.Value.activation);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Partner(_roles[Raid.Members[pcSlot].ContentId]) is var partner && partner != null)
        {
            Arena.ZoneCircleOutline(partner.Value.pos, 1.5f, Colors.Safe);
        }
    }
}

// The End's Embrace (radius 3 spread). Japanese Summoner kills: tanks outer north, melee inner north, healers outer south, ranged inner south;
// the R2 Summoner stood at about (106, 104-110), the other ranged at about (95, 104). Only the two ranged get a spot here.
sealed class TheEndsEmbraceGame8(BossModule module) : BossComponent(module)
{
    private readonly Ex5NecronConfig _config = Service.Config.Get<Ex5NecronConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private bool _active;
    private int _count;
    private DateTime _resolveAt;

    public override bool KeepOnPhaseChange => true;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.TheEndsEmbraceVisual)
        {
            _active = true;
            ++_count;
            _resolveAt = Module.CastFinishAt(spell, 0.5d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.TheEndsEmbrace)
        {
            _active = false;
        }
    }

    public override void Update()
    {
        if (_active && WorldState.CurrentTime > _resolveAt.AddSeconds(3d))
        {
            _active = false;
        }
    }

    // 15 Japanese Summoner kills. First time: fixed spots (R2 104.5, 107). Second time the party forms one east-west row,
    // north (z 92.5, 10 kills) or south (z 103.5, 4 kills) of the middle, R1 at x 93 and R2 at x 107; the row is read from the party.
    private WPos? Spot(PartyRolesConfig.Assignment assignment, Actor actor)
    {
        if (!_active || !_config.TheEndsEmbraceGame8 || assignment is not (PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2))
        {
            return null;
        }
        var r2 = assignment == PartyRolesConfig.Assignment.R2;
        if (_count <= 1)
        {
            return r2 ? new WPos(104.5f, 107f) : new WPos(95f, 104.5f);
        }
        int north = 0, south = 0;
        foreach (var p in Raid.WithoutSlot(false, true, true))
        {
            if (p == actor)
            {
                continue;
            }
            if (p.Position.Z < 98f)
            {
                ++north;
            }
            else
            {
                ++south;
            }
        }
        if (Math.Abs(north - south) < 3)
        {
            return null;
        }
        return new WPos(r2 ? 107f : 93f, north > south ? 92.5f : 103.5f);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(assignment, actor) is WPos spot)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(spot, 1.5f), _resolveAt);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(_roles[Raid.Members[pcSlot].ContentId], pc) is WPos spot)
        {
            Arena.ZoneCircleOutline(spot, 1.5f, Colors.Safe);
        }
    }
}
