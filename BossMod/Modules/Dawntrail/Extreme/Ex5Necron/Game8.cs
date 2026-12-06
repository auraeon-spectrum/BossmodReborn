namespace BossMod.Dawntrail.Extreme.Ex5Necron;

[ConfigDisplay(Order = 0x012, Parent = typeof(DawntrailConfig))]
public sealed class Ex5NecronConfig : ConfigNode
{
    [PropertyDisplay("Mass Macabre first towers: tanks and melee north, healers and ranged south", tooltip: "Same split in 6 of 6 Japanese kills on FFLogs. Only applied when the party has four of each.")]
    public bool MassMacabreGame8 = true;

    [PropertyDisplay("Smite of Gloom: Game8 spread spots for the two ranged", tooltip: "The six non-tanks spread on the half the tanks are not on (2 columns x 3 rows): ranged take the south row, R1 the west column and R2 the east column. No spot is given unless both tanks are on the same half. Also used by AI.")]
    public bool SmiteOfGloomGame8 = true;
}

// Caster positions at each cast start in 8 Japanese kills; only rows where at least 80% of the kills agree within 4 units.
sealed class Ex5IdleSpots(BossModule module) : Components.IdleSpots(module,
[
    (44551u, 1, 106f, 109.5f), (44597u, 1, 104.5f, 111f), (44567u, 2, 104.5f, 111f), (44592u, 2, 100f, 100.5f), (44604u, 1, 100f, 100f),
    (44571u, 1, 101f, 102.5f), (44569u, 1, 104f, 105.5f), (44569u, 2, 105.5f, 104.5f), (44573u, 2, 103.5f, 105.5f), (44569u, 3, 103.5f, 106f),
    (44572u, 2, 103.5f, 105.5f), (44569u, 5, 100f, 100.5f), (44571u, 3, 100f, 100f), (44575u, 1, 100f, 100.5f), (44579u, 1, 100.5f, 103.5f),
    (44564u, 1, 105.5f, 97.5f), (44610u, 1, 105.5f, 98f), (45167u, 1, 108f, 98.5f), (44599u, 1, 100.5f, 101f), (44595u, 1, 100f, 105.5f)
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
