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

// First Smite of Gloom (radius 10 spread on everyone). In 6 Japanese kills the tanks took one half of the arena and the other six a 2x3 grid on the other half:
// melee north row (z 86), healers middle row (z ~100), ranged south row (z 114); columns at x 107/117 (party east, 4 kills) or 83/93 (party west, 2 kills).
// The caster was always in the eastern column and the physical ranged in the western one. Only the two ranged get a spot here.
sealed class SmiteOfGloomGame8(BossModule module) : BossComponent(module)
{
    private readonly Ex5NecronConfig _config = Service.Config.Get<Ex5NecronConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private bool _active;
    private bool _seen;
    private DateTime _resolveAt;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.SmiteOfGloom && !_seen)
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

    private WPos? Spot(PartyRolesConfig.Assignment assignment)
    {
        if (!_active || !_config.SmiteOfGloomGame8 || assignment is not (PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2))
        {
            return null;
        }
        int west = 0, east = 0;
        foreach (var member in Raid.WithoutSlot(false, true, true))
        {
            if (member.Role == Role.Tank)
            {
                if (member.Position.X < 100f)
                {
                    ++west;
                }
                else
                {
                    ++east;
                }
            }
        }
        if (west + east != 2 || west == east)
        {
            return null; // tanks are not together on one half: not the layout seen in the logs
        }
        var partyEast = west == 2;
        var r2 = assignment == PartyRolesConfig.Assignment.R2;
        return new(partyEast ? (r2 ? 117f : 107f) : (r2 ? 93f : 83f), 114f);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(assignment) is WPos spot)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(spot, 1.5f), _resolveAt);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(_roles[Raid.Members[pcSlot].ContentId]) is WPos spot)
        {
            Arena.ZoneCircleOutline(spot, 1.5f, Colors.Safe);
        }
    }
}
