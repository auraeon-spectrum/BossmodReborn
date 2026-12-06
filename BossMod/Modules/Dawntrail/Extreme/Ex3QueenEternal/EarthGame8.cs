namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

// Game8 (Mana data center) assignments for the earth platform phase, taken from Japanese kills on FFLogs.
// West platform: MT, H1, M1, R1. East platform: OT, H2, M2, R2 (the two ranged stood on these sides in every kill checked).
// Laws of Earth (8 towers): north row melee outside / tanks inside, south row ranged outside / healers inside (identical in all 8 kills).
// Gravitational Empire: the four players without a defamation or cone tether soak the 4 towers on their own platform,
// priority melee > tank > ranged > healer for the north tower; defamations and cones go off the platform on their own side.
static class EarthGame8
{
    public static readonly Ex3QueenEternalConfig Config = Service.Config.Get<Ex3QueenEternalConfig>();
    public static readonly PartyRolesConfig Roles = Service.Config.Get<PartyRolesConfig>();

    public static readonly WPos PadWest = new(92f, 94f);
    public static readonly WPos PadEast = new(108f, 94f);

    // A spot off the platforms can only be reached while hovering, and the hover buff is picked up in the middle of a platform
    // (seen in a recorded pull: every gain was within about 2.5 of a platform centre; it is lost on coming back over a platform).
    // So a grounded player is sent through the pad of the platform they are standing on first.
    public static WPos ViaHoverPad(BossModule module, int slot, Actor actor, WPos spot)
    {
        if (VirtualShiftEarth.OnPlatform(spot))
        {
            return spot;
        }
        var shift = module.FindComponent<VirtualShiftEarth>();
        if (shift == null || shift.Flying[slot])
        {
            return spot;
        }
        return actor.Position.X < 100f ? PadWest : PadEast;
    }

    // -1 west, +1 east, 0 unknown
    public static int Side(PartyRolesConfig.Assignment a) => a switch
    {
        PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.R1 => -1,
        PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.M2 or PartyRolesConfig.Assignment.R2 => 1,
        _ => 0
    };

    public static int Priority(PartyRolesConfig.Assignment a) => a switch
    {
        PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2 => 0,
        PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT => 1,
        PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2 => 2,
        PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2 => 3,
        _ => -1
    };

    public static WPos FirstTower(PartyRolesConfig.Assignment a) => a switch
    {
        PartyRolesConfig.Assignment.M1 => new(90f, 88f),
        PartyRolesConfig.Assignment.MT => new(94f, 88f),
        PartyRolesConfig.Assignment.OT => new(106f, 88f),
        PartyRolesConfig.Assignment.M2 => new(110f, 88f),
        PartyRolesConfig.Assignment.R1 => new(90f, 100f),
        PartyRolesConfig.Assignment.H1 => new(94f, 100f),
        PartyRolesConfig.Assignment.H2 => new(106f, 100f),
        PartyRolesConfig.Assignment.R2 => new(110f, 100f),
        _ => default
    };

    private static void Restrict(List<Components.GenericTowers.Tower> towers, WPos position, int slot)
    {
        var span = CollectionsMarshal.AsSpan(towers);
        for (var i = 0; i < span.Length; ++i)
        {
            if (span[i].Position.AlmostEqual(position, 0.5f))
            {
                span[i].ForbiddenSoakers = new BitMask(~(1ul << slot));
            }
        }
    }

    // every player gets exactly one tower; does nothing unless all eight roles are assigned
    public static void AssignFirstTowers(PartyState raid, List<Components.GenericTowers.Tower> towers)
    {
        var party = raid.WithSlot(true, true, true);
        if (party.Length != 8)
        {
            return;
        }
        for (var i = 0; i < party.Length; ++i)
        {
            if (FirstTower(Roles[raid.Members[party[i].Item1].ContentId]) == default)
            {
                return;
            }
        }
        for (var i = 0; i < party.Length; ++i)
        {
            Restrict(towers, FirstTower(Roles[raid.Members[party[i].Item1].ContentId]), party[i].Item1);
        }
    }

    // flagged = players with a defamation or a cone tether; does nothing unless each platform is left with exactly two soakers
    public static void AssignSecondTowers(PartyState raid, List<Components.GenericTowers.Tower> towers, BitMask flagged)
    {
        Span<int> west = stackalloc int[8];
        Span<int> east = stackalloc int[8];
        int nw = 0, ne = 0;
        var party = raid.WithSlot(true, true, true);
        for (var i = 0; i < party.Length; ++i)
        {
            var slot = party[i].Item1;
            if (flagged[slot])
            {
                continue;
            }
            var side = Side(Roles[raid.Members[slot].ContentId]);
            if (side == 0)
            {
                return;
            }
            if (side < 0)
            {
                west[nw++] = slot;
            }
            else
            {
                east[ne++] = slot;
            }
        }
        if (nw != 2 || ne != 2)
        {
            return;
        }
        AssignPair(raid, towers, west[0], west[1], 92f);
        AssignPair(raid, towers, east[0], east[1], 108f);
    }

    private static void AssignPair(PartyState raid, List<Components.GenericTowers.Tower> towers, int a, int b, float x)
    {
        var pa = Priority(Roles[raid.Members[a].ContentId]);
        var pb = Priority(Roles[raid.Members[b].ContentId]);
        if (pa == pb)
        {
            return;
        }
        Restrict(towers, new(x, 89f), pa < pb ? a : b);
        Restrict(towers, new(x, 99f), pa < pb ? b : a);
    }
}

// spots for the defamation (Gravity Pillar) and cone tether (Gravity Ray) players during Gravitational Empire
sealed class GravitationalEmpireGame8(BossModule module) : BossComponent(module)
{
    private BitMask _pillars;
    private BitMask _rays;
    private DateTime _resolveAt;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.GravityPillar)
        {
            var slot = Raid.FindSlot(spell.TargetID);
            if (slot >= 0)
            {
                _pillars.Set(slot);
            }
            _resolveAt = Module.CastFinishAt(spell);
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.GravityRay)
        {
            var slot = Raid.FindSlot(source.InstanceID);
            if (slot >= 0)
            {
                _rays.Set(slot);
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var spot = Spot(slot, actor, assignment);
        if (spot != null)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(spot.Value, 1.5f), _resolveAt);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var spot = Spot(pcSlot, pc, EarthGame8.Roles[Raid.Members[pcSlot].ContentId]);
        if (spot != null)
        {
            Arena.ZoneCircleOutline(spot.Value, 1.5f, Colors.Safe);
        }
    }

    private WPos? Spot(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var spot = RawSpot(slot, assignment);
        return spot == null ? null : EarthGame8.ViaHoverPad(Module, slot, actor, spot.Value);
    }

    private WPos? RawSpot(int slot, PartyRolesConfig.Assignment assignment)
    {
        if (!EarthGame8.Config.GravitationalEmpireGame8)
        {
            return null;
        }
        var side = EarthGame8.Side(assignment);
        if (side == 0)
        {
            return null;
        }
        var prio = EarthGame8.Priority(assignment);
        if (_pillars[slot])
        {
            // defamation: ranged go south of their platform, everyone else off its outer edge
            return prio == 2 ? new(100f + side * 10f, 111.5f) : new(100f + side * 19.5f, 96f);
        }
        if (_rays[slot])
        {
            // cone tether: north of the platform; DPS outside, tanks and healers inside
            return new(100f + side * (prio is 0 or 2 ? 17.5f : 10f), 81f);
        }
        return null;
    }
}
