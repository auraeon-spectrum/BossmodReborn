namespace BossMod.Dawntrail.Extreme.Ex6GuardianArkveld;

sealed class GuardianResonanceTowers(BossModule module) : Components.GenericTowers(module)
{
    private BitMask forbidden = GetTanks(module);
    private bool aoesStarted, aoesEnded;
    private DateTime _towersAt;
    private DateTime _firstPuddleAt;

    // Game8 macro: small towers D3 north-west, D4 north-east, D2 south-east, D1 south-west, "basic spread or clockwise from it";
    // tank towers MT north or west, ST south or east; healers are backup.
    // 30 tower sets in 15 Japanese kills: 4 small towers at 38/168/235/342 degrees (tank towers east/west) or 78/135/251/309 (tank towers north/south),
    // clockwise from north. Summoner at 38 or 78 in 25 of 29, physical ranged at 342 or 309, melee at the other two.
    // The Summoner stood in the middle until the first puddles (+3s), dropped the next two on the way and entered the tower at about +10s.
    private static float Clock(WPos p) => (MathF.Atan2(p.X - 100f, 100f - p.Z) * (180f / MathF.PI) + 360f) % 360f;

    // index of the tower this role takes, -1 if none
    private int OwnTower(PartyRolesConfig.Assignment a)
    {
        var count = Towers.Count;
        if (a is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT)
        {
            for (var i = 0; i < count; ++i)
            {
                if (Towers[i].ActorID == 4ul)
                {
                    var c = Clock(Towers[i].Position);
                    var northOrWest = c is >= 225f or < 45f;
                    if (northOrWest == (a == PartyRolesConfig.Assignment.MT))
                    {
                        return i;
                    }
                }
            }
            return -1;
        }
        var home = a switch
        {
            PartyRolesConfig.Assignment.R1 => 315f,
            PartyRolesConfig.Assignment.R2 => 45f,
            PartyRolesConfig.Assignment.M2 => 135f,
            PartyRolesConfig.Assignment.M1 => 225f,
            _ => -1f
        };
        if (home < 0f)
        {
            return -1;
        }
        var best = -1;
        var bestKey = float.MaxValue;
        for (var i = 0; i < count; ++i)
        {
            if (Towers[i].ActorID != 2ul)
            {
                continue;
            }
            // degrees clockwise from the home spot, with 20 degrees of slack the other way
            var key = (Clock(Towers[i].Position) - home + 380f) % 360f;
            if (key < bestKey)
            {
                bestKey = key;
                best = i;
            }
        }
        return best;
    }

    // one owner per tower; left as it was unless every tower gets exactly one
    private void ApplyGame8()
    {
        if (!Ex6Game8.Config.TowersGame8)
        {
            return;
        }
        var count = Towers.Count;
        Span<int> owner = stackalloc int[count];
        owner.Fill(-1);
        var party = Raid.WithSlot(true, true, true);
        for (var i = 0; i < party.Length; ++i)
        {
            var t = OwnTower(Ex6Game8.Roles[Raid.Members[party[i].Item1].ContentId]);
            if (t < 0)
            {
                continue;
            }
            if (owner[t] >= 0)
            {
                return;
            }
            owner[t] = party[i].Item1;
        }
        for (var i = 0; i < count; ++i)
        {
            if (owner[i] < 0)
            {
                return;
            }
        }
        var towers = CollectionsMarshal.AsSpan(Towers);
        for (var i = 0; i < count; ++i)
        {
            towers[i].ForbiddenSoakers = new BitMask(~(1ul << owner[i]));
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (!Ex6Game8.Config.TowersGame8 || Towers.Count == 0 || aoesEnded)
        {
            return;
        }
        var now = WorldState.CurrentTime;
        if (!aoesStarted)
        {
            // first puddles are dropped together in the middle
            if (now >= _towersAt.AddSeconds(Ex6Game8.Reaction))
            {
                hints.AddGoalSpot(Arena.Center, 2f, WorldState.FutureTime(2d));
            }
            return;
        }
        if (now < _firstPuddleAt.AddSeconds(0.5d))
        {
            return;
        }
        // then wait next to the own tower: outside its keep-out ring (radius + 4.5, so the last puddle leaves room to stand in it) and within radius + 7
        var t = OwnTower(assignment);
        if (t >= 0)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(Towers[t].Position, Towers[t].ActorID + 7f), WorldState.FutureTime(2d));
        }
    }

    private static BitMask GetTanks(BossModule module)
    {
        var party = module.Raid.WithSlot(true, false, false);
        var len = party.Length;
        BitMask forbidden = default;
        for (var i = 0; i < len; ++i)
        {
            ref var p = ref party[i];
            if (p.Item2.Role == Role.Tank)
            {
                forbidden.Set(p.Item1);
            }
        }
        return forbidden;
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Towers.Count != 0)
        {
            hints.Add("Bait 3 AOEs before going into the towers!");
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var id = spell.Action.ID;
        var radius = spell.Action.ID switch
        {
            (uint)AID.GuardianResonanceTower1 => 4f,
            (uint)AID.GuardianResonanceTower2 => 2f,
            _ => default
        };
        if (radius > 0f)
        {
            if (Towers.Count == 0)
            {
                _towersAt = WorldState.CurrentTime;
            }
            var loc = spell.LocXZ;
            Towers.Add(new(loc, radius, forbiddenSoakers: radius == 2f ? forbidden : ~forbidden, activation: Module.CastFinishAt(spell), actorID: (ulong)radius,
            shapeDistance: new SDCircle(loc, radius + 4.5f), invertedShapeDistance: new SDInvertedCircle(loc, radius)));
        }
        else if (id == (uint)AID.GuardianResonanceAOE)
        {
            if (!aoesStarted)
            {
                aoesStarted = true;
                _firstPuddleAt = WorldState.CurrentTime;
                var towers = CollectionsMarshal.AsSpan(Towers);
                var f = ~(BitMask)default;
                var len = towers.Length;
                for (var i = 0; i < len; ++i)
                {
                    towers[i].ForbiddenSoakers = f;
                }
            }
            else if (!aoesEnded && Towers.Count != 0 && (Towers.Ref(0).Activation - WorldState.CurrentTime).TotalSeconds < 4d)
            {
                var towers = CollectionsMarshal.AsSpan(Towers);
                var len = towers.Length;
                for (var i = 0; i < len; ++i)
                {
                    ref var t = ref towers[i];
                    t.ForbiddenSoakers = t.ActorID == 2ul ? forbidden : ~forbidden;
                }
                aoesEnded = true;
                ApplyGame8();
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.GuardianResonanceTower1)
        {
            ++NumCasts;
        }
    }
}
