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

    public static bool IsSupport(PartyRolesConfig.Assignment a) => a is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2;

    // floor tile index (0 = NNE, clockwise) of a tile-shaped tower
    public static int TileIndex(Angle rotation) => (int)MathF.Round((157.5f - rotation.Deg) / 45f) & 7;

    // third bloom: the inner tile between the two red inner tiles, which the macro treats as north; -1 if the floor does not look like that
    public static int MidTile(FloorTiles tiles)
    {
        int a = -1, b = -1, count = 0;
        for (var i = 0; i < 8; ++i)
        {
            if (tiles.InnerActiveTiles[i])
            {
                if (count == 0)
                {
                    a = i;
                }
                else
                {
                    b = i;
                }
                ++count;
            }
        }
        if (count != 2)
        {
            return -1;
        }
        return ((b - a) & 7) switch
        {
            2 => (a + 1) & 7,
            6 => (b + 1) & 7,
            _ => -1
        };
    }

    // numbered positions of the third bloom, clockwise offsets from the north tile: 0 = MT/D3, 1 = H2/D4, 2 = ST/D2, 3 = H1/D1
    private static readonly (PartyRolesConfig.Assignment, PartyRolesConfig.Assignment)[] _bloom3Pairs =
        [(PartyRolesConfig.Assignment.MT, PartyRolesConfig.Assignment.R1), (PartyRolesConfig.Assignment.H2, PartyRolesConfig.Assignment.R2), (PartyRolesConfig.Assignment.OT, PartyRolesConfig.Assignment.M2), (PartyRolesConfig.Assignment.H1, PartyRolesConfig.Assignment.M1)];
    // fourth bloom wedge: 0 = inner clockwise (MT/D1), 1 = inner counterclockwise (ST/D2), 2 = outer clockwise (H1/D3), 3 = outer counterclockwise (H2/D4)
    private static readonly (PartyRolesConfig.Assignment, PartyRolesConfig.Assignment)[] _bloom4Pairs =
        [(PartyRolesConfig.Assignment.MT, PartyRolesConfig.Assignment.M1), (PartyRolesConfig.Assignment.OT, PartyRolesConfig.Assignment.M2), (PartyRolesConfig.Assignment.H1, PartyRolesConfig.Assignment.R1), (PartyRolesConfig.Assignment.H2, PartyRolesConfig.Assignment.R2)];

    private static BitMask Pair(PartyRolesConfig.Assignment[] assignments, (PartyRolesConfig.Assignment, PartyRolesConfig.Assignment) pair)
    {
        BitMask mask = default;
        for (var i = 0; i < assignments.Length; ++i)
        {
            if (assignments[i] == pair.Item1 || assignments[i] == pair.Item2)
            {
                mask.Set(i);
            }
        }
        return mask;
    }

    // only applied when every tower ends up with exactly one player and no player has two towers; otherwise the towers stay as they were
    private static void Apply(Span<Components.GenericTowers.Tower> towers, ReadOnlySpan<BitMask> allowed)
    {
        BitMask all = default;
        for (var i = 0; i < 4; ++i)
        {
            if (allowed[i].NumSetBits() != 1)
            {
                return;
            }
            all |= allowed[i];
        }
        if (all.NumSetBits() != 4)
        {
            return;
        }
        for (var i = 0; i < 4; ++i)
        {
            towers[i].ForbiddenSoakers = ~allowed[i];
        }
    }

    // rose markers (Emblazon) of the third and fourth bloom: one tile per marked player
    //   third bloom   north tile MT/D3, 3 tiles clockwise H2/D4, opposite ST/D2, 3 tiles counterclockwise H1/D1   (every role, 15/15 kills)
    //   fourth bloom  wedge seen with the centre on top: inner D1/MT left, D2/ST right, outer D3/H1 left, D4/H2 right; left = clockwise   (27/28)
    public static void AssignRoseTiles(BossModule module, Span<Components.GenericTowers.Tower> towers, BitMask rose, bool? mechanic, int midTile, WDir wedge)
    {
        if (!Config.Game8Assignments || mechanic == true || towers.Length != 4)
        {
            return;
        }
        var assignments = Roles.AssignmentsPerSlot(module.WorldState.Party);
        if (assignments.Length != 8)
        {
            return;
        }
        Span<BitMask> allowed = stackalloc BitMask[4];
        for (var i = 0; i < 4; ++i)
        {
            ref var t = ref towers[i];
            if (mechanic == null)
            {
                var idx = midTile < 0 ? -1 : ((TileIndex(t.Rotation) - midTile) & 7) switch
                {
                    0 => 0,
                    3 => 1,
                    4 => 2,
                    5 => 3,
                    _ => -1
                };
                if (idx < 0)
                {
                    return;
                }
                allowed[i] = Pair(assignments, _bloom3Pairs[idx]) & rose;
            }
            else
            {
                if (wedge == default)
                {
                    return;
                }
                var inner = ReferenceEquals(t.Shape, FloorTiles.DonutSIn);
                var clockwise = (t.Rotation - wedge.ToAngle()).Normalized().Rad < 0f;
                allowed[i] = Pair(assignments, _bloom4Pairs[(inner ? 0 : 2) + (clockwise ? 0 : 1)]) & rose;
            }
        }
        Apply(towers, allowed);
    }

    // towers of the third bloom, taken by the four players without a rose marker: outer tiles at the north tile and every second tile from it
    //   north MT/D3, 2 tiles clockwise H2/D4, opposite ST/D2, 2 tiles counterclockwise H1/D1   (D4 9/9, D3 8/9, D1 9/9, healers 6/6)
    public static void AssignBloomTowers(BossModule module, Span<Components.GenericTowers.Tower> towers, BitMask rose, int midTile)
    {
        if (!Config.Game8Assignments || midTile < 0 || towers.Length != 4)
        {
            return;
        }
        var assignments = Roles.AssignmentsPerSlot(module.WorldState.Party);
        if (assignments.Length != 8)
        {
            return;
        }
        Span<BitMask> allowed = stackalloc BitMask[4];
        for (var i = 0; i < 4; ++i)
        {
            var idx = ((TileIndex(towers[i].Rotation) - midTile) & 7) switch
            {
                0 => 0,
                2 => 1,
                4 => 2,
                6 => 3,
                _ => -1
            };
            if (idx < 0)
            {
                return;
            }
            allowed[i] = Pair(assignments, _bloom3Pairs[idx]) & ~rose;
        }
        Apply(towers, allowed);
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

// Third and fourth Roseblood Bloom of the Game8 macro, measured in the same 15 kills (all of them end before the fifth bloom).
//   third bloom   before the markers everyone waits on their own rose tile; marked players drop the rose there and then step to the clean inner tile
//                 next to it (D4/H2 one tile counterclockwise, D1/H1 one tile clockwise: D4 6/6, D1 6/6, H2 7/9, H1 5/9); the other four take the towers
//   fourth bloom  unmarked players spread with Thunder III on the outer ring 112.5 degrees from the wedge centre (D4/H2 counterclockwise, D3/H1 clockwise,
//                 MT opposite on the inner ring), then all eight gather south of the centre at (100, 105.5) whichever side the wedge was on,
//                 and when the chains appear tanks/healers go west and DPS east to break them and take the stack there
sealed class RosebloodGame8(BossModule module) : BossComponent(module)
{
    private readonly FloorTiles _tiles = module.FindComponent<FloorTiles>()!;
    private int _bloom;
    private int _icons;
    private BitMask _rose;
    private int _mid = -1;
    private WDir _wedge;
    private bool _dropped;
    private bool _spreadDone;
    private bool _chained;

    private void Reset(int bloom)
    {
        _bloom = bloom;
        _icons = 0;
        _rose = default;
        _mid = -1;
        _wedge = default;
        _dropped = _spreadDone = _chained = false;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Roseblood3RdBloom:
                Reset(3);
                break;
            case (uint)AID.Roseblood4ThBloom:
                Reset(4);
                break;
            case (uint)AID.Roseblood5ThBloom:
                Reset(0);
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.EncirclingThorns && _bloom == 4)
        {
            _spreadDone = true;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID != (uint)IconID.Emblazon || _bloom == 0)
        {
            return;
        }
        if (_icons++ == 0)
        {
            if (_bloom == 3)
            {
                _mid = Ex4Game8.MidTile(_tiles);
            }
            else if (FloorTiles.Find4ConnectedInactiveTiles(_tiles.InnerActiveTiles, _tiles.OuterActiveTiles, out var inner, out _))
            {
                _wedge = FloorTiles.GetWedgeCenterAngle(inner[0], inner[1]);
            }
        }
        _rose.Set(Raid.FindSlot(targetID));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Emblazon:
                _dropped = true;
                break;
            case (uint)AID.AlexandrianThunderIIISpread:
                if (_bloom == 4 && _icons != 0)
                {
                    _spreadDone = true;
                }
                break;
            case (uint)AID.ExplosionDonutSectorTower:
                if (_bloom == 3)
                {
                    Reset(0);
                }
                break;
            case (uint)AID.AlexandrianBanishIII:
                Reset(0);
                break;
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.ThornyVine && _bloom == 4)
        {
            _chained = true;
        }
    }

    private WPos? Spot(int slot, PartyRolesConfig.Assignment a)
    {
        if (!Ex4Game8.Config.Game8Assignments || _bloom == 0 || a == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }
        if (_bloom == 3)
        {
            if (_icons == 0)
            {
                // waiting for the markers: own rose tile
                var mid = Ex4Game8.MidTile(_tiles);
                if (mid < 0)
                {
                    return null;
                }
                var own = a switch
                {
                    PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.R1 => 0,
                    PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.R2 => 3,
                    PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M2 => 4,
                    _ => 5
                };
                return Arena.Center + 6f * FloorTiles.TileDirections[(mid + own) & 7];
            }
            if (_mid < 0 || !_dropped || !_rose[slot])
            {
                return null;
            }
            // rose dropped: leave the tile so the tower next to it is not triggered
            return a switch
            {
                PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.R2 => Arena.Center + 5.8f * FloorTiles.TileDirections[(_mid + 2) & 7],
                PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 => Arena.Center + 5.8f * FloorTiles.TileDirections[(_mid + 6) & 7],
                _ => null
            };
        }
        if (_wedge == default || _icons < 4)
        {
            return null;
        }
        if (!_spreadDone)
        {
            if (_rose[slot])
            {
                return null; // the rose tiles are assigned through the towers
            }
            var wedge = _wedge.ToAngle();
            return a switch
            {
                PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.R2 => Arena.Center + 13.5f * (wedge + 112.5f.Degrees()).ToDirection(),
                PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.R1 => Arena.Center + 13.5f * (wedge - 112.5f.Degrees()).ToDirection(),
                PartyRolesConfig.Assignment.MT => Arena.Center - 6f * _wedge,
                _ => null
            };
        }
        if (!_chained)
        {
            return Arena.Center + new WDir(0f, 5.5f);
        }
        var north = _wedge.Z < 0f;
        return Arena.Center + (Ex4Game8.IsSupport(a) ? new WDir(-13f, north ? -0.5f : 2f) : new WDir(13.5f, north ? -1.5f : 2f));
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Spot(slot, Ex4Game8.Roles[Raid.Members[slot].ContentId]) != null)
        {
            hints.Add(_bloom == 4 && _spreadDone ? _chained ? "Game8: break the chain, tanks/healers west, DPS east" : "Game8: gather south of the centre" : "Game8: go to the marked spot", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(slot, assignment) is WPos spot)
        {
            hints.GoalZones.Add(AIHints.GoalProximity(spot, 30f, 20f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(pcSlot, Ex4Game8.Roles[Raid.Members[pcSlot].ContentId]) is WPos spot)
        {
            Arena.ZoneCircleOutline(spot, 1f, Colors.Safe);
        }
    }
}
