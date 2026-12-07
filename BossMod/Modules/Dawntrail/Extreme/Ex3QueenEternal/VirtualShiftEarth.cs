namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

sealed class VirtualShiftEarth(BossModule module) : BossComponent(module)
{
    public BitMask Flying;

    public static readonly WPos Midpoint = new(100f, 94f);
    public static readonly WDir CenterOffset = new(8f, default);
    public static readonly WDir HalfExtent = new(4f, 8f);

    public int? AdjustArenaProjectionLayer(Actor actor)
    {
        if (Flying[Raid.FindSlot(actor.InstanceID)])
        {
            return 0;
        }
        return 1;
    }

    public static bool OnPlatform(WPos p)
    {
        var off = p - Midpoint;
        var offX = Math.Abs(off.X);
        off = new(offX, off.Z);
        off -= CenterOffset;
        off = off.Abs();
        return off.X <= HalfExtent.X && off.Z <= HalfExtent.Z;
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.GravitationalAnomaly)
        {
            Flying.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.GravitationalAnomaly)
        {
            Flying.Clear(Raid.FindSlot(actor.InstanceID));
        }
    }
}

abstract class LawsOfEarthBurst(BossModule module) : Components.GenericTowers(module, (uint)AID.LawsOfEarthBurst)
{
    private readonly VirtualShiftEarth? _virtualShift = module.FindComponent<VirtualShiftEarth>();

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_virtualShift != null && _virtualShift.Flying[slot])
        {
            var count = Towers.Count;
            var towers = CollectionsMarshal.AsSpan(Towers);
            for (var i = 0; i < count; ++i)
            {
                if (!towers[i].ForbiddenSoakers[slot])
                {
                    hints.Add("Go to ground!");
                    break;
                }
            }
        }
        base.AddHints(slot, actor, hints);
    }

    // hardcode tower positions; technically they are shown by envcontrols
    protected void AddTowers(DateTime activation, WPos center, params ReadOnlySpan<WDir> offsets)
    {
        if (offsets.Length == 0)
        {
            Towers.Add(new(center, 2f, activation: activation));
        }
        else
        {
            AddTowers(activation, center + offsets[0], offsets[1..]);
            AddTowers(activation, center - offsets[0], offsets[1..]);
        }
    }
}

sealed class LawsOfEarthBurst1 : LawsOfEarthBurst
{
    public LawsOfEarthBurst1(BossModule module) : base(module)
    {
        AddTowers(WorldState.FutureTime(5d), VirtualShiftEarth.Midpoint, VirtualShiftEarth.CenterOffset, new(default, 6f), new(2f, default));
        if (EarthGame8.Config.TowersGame8)
        {
            EarthGame8.AssignFirstTowers(Raid, Towers);
        }
    }
}

sealed class LawsOfEarthBurst2 : LawsOfEarthBurst
{
    public LawsOfEarthBurst2(BossModule module) : base(module)
    {
        AddTowers(WorldState.FutureTime(8.8d), VirtualShiftEarth.Midpoint, VirtualShiftEarth.CenterOffset, new(default, 5f));
    }

    private bool _game8Assigned;

    public override void Update()
    {
        base.Update();
        // once both defamations and both cone tethers are known, hand the four towers to the four free players
        if (!_game8Assigned && EarthGame8.Config.TowersGame8 && Towers.Count != 0 && Towers[0].ForbiddenSoakers.NumSetBits() == 4)
        {
            _game8Assigned = true;
            EarthGame8.AssignSecondTowers(Raid, Towers, Towers[0].ForbiddenSoakers);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.GravityPillar)
        {
            var towers = CollectionsMarshal.AsSpan(Towers);
            var len = towers.Length;
            for (var i = 0; i < len; ++i)
            {
                towers[i].ForbiddenSoakers[Raid.FindSlot(spell.TargetID)] = true;
            }
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.GravityRay)
        {
            var towers = CollectionsMarshal.AsSpan(Towers);
            var len = towers.Length;
            for (var i = 0; i < len; ++i)
            {
                towers[i].ForbiddenSoakers[Raid.FindSlot(source.InstanceID)] = true;
            }
        }
    }
}

sealed class GravityPillar(BossModule module) : Components.BaitAwayCast(module, (uint)AID.GravityPillar, 10f);

// note: the tethers appear before target is created; the target is at the same location as the boss
sealed class GravityRay(BossModule module) : Components.BaitAwayTethers(module, new AOEShapeCone(50f, 30f.Degrees()), (uint)TetherID.GravityRay, (uint)AID.GravityRay) // TODO: verify angle
{
    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == TID)
        {
            CurrentBaits.Add(new(Module.PrimaryActor, source, Shape));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == TID)
        {
            var count = CurrentBaits.Count - 1;
            for (var i = count; i >= 0; --i)
            {
                if (CurrentBaits[i].Target == source)
                {
                    CurrentBaits.RemoveAt(i);
                }
            }
        }
    }
}

// TODO: figure out how failure conditions work:
// - if someone is dead, can someone else place 2 meteors?
// - what if meteors are split 3-5 between platforms?
// - how meteor overlap works?
sealed class MeteorImpact(BossModule module) : Components.CastCounter(module, default)
{
    private BitMask _activeMeteors;
    private BitMask _meteorsAbovePlatforms;
    private int _numPlacedMeteors;
    private readonly Ex3QueenEternalConfig _config = Service.Config.Get<Ex3QueenEternalConfig>();
    private static readonly WPos _gapSpot = new(100f, 96f); // between the two platforms; where healers and ranged stand in Japanese kills

    private static bool PlacesRocks(Actor actor) => actor.Role is Role.Tank or Role.Melee;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        // Game8: healers and ranged never place rocks, they hover in the gap for both rounds
        if (_config.MeteorImpactGame8 && !PlacesRocks(actor))
        {
            var spot = EarthGame8.ViaHoverPad(Module, slot, actor, _gapSpot);
            hints.AddForbiddenZone(new SDInvertedCircle(spot, spot == _gapSpot ? 2.5f : 1f), WorldState.FutureTime(2d));
        }
    }

    public bool Active => _activeMeteors != default;

    public override void Update()
    {
        var party = Raid.WithSlot(false, true, true);
        var len = party.Length;
        _meteorsAbovePlatforms = default;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var p = ref party[i];
            if (_activeMeteors[p.Item1] && VirtualShiftEarth.OnPlatform(p.Item2.Position))
            {
                _meteorsAbovePlatforms.Set(p.Item1);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!_activeMeteors[slot])
            return;

        var shouldBeAbovePlatform = _config.MeteorImpactGame8 ? PlacesRocks(actor) : _numPlacedMeteors < 8;
        if (!shouldBeAbovePlatform && _meteorsAbovePlatforms[slot] && Module.FindComponent<VirtualShiftEarth>() is { } shift && !shift.Flying[slot])
            hints.Add("Get the hover buff in the middle of the platform first!");
        if (_meteorsAbovePlatforms[slot] != shouldBeAbovePlatform)
            hints.Add(shouldBeAbovePlatform ? "Fly above platform!" : "GTFO from platform!");

        var showHint = false;
        var origin = actor.Position;
        if (_meteorsAbovePlatforms[slot])
        {
            var partyWithoutSlot = Raid.WithoutSlot(false, true, true);
            var lenPWithoutSlot = partyWithoutSlot.Length;
            for (var i = 0; i < lenPWithoutSlot; ++i)
            {
                var p = partyWithoutSlot[i];
                if (p == actor)
                    continue;
                if (p.Position.InCircle(origin, 4f))
                {
                    showHint = true;
                    break;
                }
            }
        }
        else
        {
            var partyWithSlot = Raid.WithSlot(true, true, true);
            var len = partyWithSlot.Length;
            for (var i = 0; i < len; ++i)
            {
                ref readonly var p = ref partyWithSlot[i];
                if (_meteorsAbovePlatforms[p.Item1] && p.Item2.Position.InCircle(origin, 4f))
                {
                    showHint = true;
                    break;
                }
            }
        }
        if (showHint)
            hints.Add("Spread!");

        // TODO: don't overlap with previous meteors?..
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor) => _activeMeteors[playerSlot] ? PlayerPriority.Interesting : PlayerPriority.Irrelevant;

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var partyWithSlot = Raid.WithSlot(true, true, true);
        var len = partyWithSlot.Length;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var p = ref partyWithSlot[i];
            if (_meteorsAbovePlatforms[p.Item1])
            {
                Arena.ZoneCircleOutline(p.Item2.Position, 4f);
            }
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.MeteorImpact)
        {
            _activeMeteors.Set(Raid.FindSlot(actor.InstanceID));
            NumCasts = 0;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.MeteorImpactPlatform or (uint)AID.MeteorImpactFall)
        {
            _activeMeteors = default; // assume all meteors fall at the same time
            ++NumCasts;
            if (spell.Action.ID == (uint)AID.MeteorImpactPlatform)
                ++_numPlacedMeteors;
        }
    }
}

// TODO: how targeting / safe zones really work? what if <8 meteors are placed?
sealed class WeightyBlow(BossModule module) : Components.CastCounter(module, (uint)AID.WeightyBlowAOE)
{
    private readonly VirtualShiftEarth? _virtualShift = module.FindComponent<VirtualShiftEarth>();
    private readonly List<Actor> _boulders = [];
    private readonly List<Actor> _placed = [];                  // every rock that landed on a platform, also after it is destroyed
    private readonly List<(Actor rock, DateTime at)> _hit = []; // rocks a blow has reached
    private bool _activeBaits;
    private DateTime _castAt;

    private const float HalfWidth = 1.5f;
    private const float Reaction = 1f; // after the cast bar appears
    private const float MoveOn = 0.5f; // after a blow has reached the rock
    private const float Behind = 2.7f; // 15 Japanese kills: the Summoner stood straight south of the rock, 2.2 to 3.1 from its centre

    // Macro: start north-west, go clockwise. 15 Japanese Summoner kills: every platform went NW, NE, SE, SW, hits 5.1 / 8.2 / 11.3 / 14.4s
    // after the cast starts, players at the first rock by 2.5s and walking on right after each hit.
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var spot = Spot(actor, assignment);
        if (spot != null)
        {
            hints.AddGoalSpot(spot.Value, 1f, _castAt.AddSeconds(5.1d + 3.1d * (NumCasts / 2)));
        }
    }

    private WPos? Spot(Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (!_activeBaits || !EarthGame8.Config.WeightyBlowGame8 || WorldState.CurrentTime < _castAt.AddSeconds(Reaction))
        {
            return null;
        }
        var side = EarthGame8.Side(assignment);
        var west = !VirtualShiftEarth.OnPlatform(actor.Position) && side != 0 ? side < 0 : actor.Position.X < 100f;
        var rock = PartyRock(actor, west, NextRock(west));
        return rock == null ? null : HideSpot(rock);
    }

    private bool Spent(Actor rock, DateTime now)
    {
        for (var i = 0; i < _hit.Count; ++i)
        {
            if (_hit[i].rock == rock && now >= _hit[i].at.AddSeconds(MoveOn))
            {
                return true;
            }
        }
        return false;
    }

    // first rock left on this platform, counted clockwise from north-west around the middle of the rocks that landed there
    private Actor? NextRock(bool west)
    {
        float cx = 0f, cz = 0f;
        var n = 0;
        for (var i = 0; i < _placed.Count; ++i)
        {
            var p = _placed[i].Position;
            if ((p.X < 100f) == west)
            {
                cx += p.X;
                cz += p.Z;
                ++n;
            }
        }
        if (n == 0)
        {
            return null;
        }
        cx /= n;
        cz /= n;
        var now = WorldState.CurrentTime;
        Actor? best = null;
        var bestKey = float.MaxValue;
        for (var i = 0; i < _boulders.Count; ++i)
        {
            var b = _boulders[i];
            var p = b.Position;
            if ((p.X < 100f) != west || Spent(b, now))
            {
                continue;
            }
            // degrees clockwise from due west: NW rock about 55, NE 125, SE 235, SW 305
            var key = (MathF.Atan2(p.X - cx, cz - p.Z) * (180f / MathF.PI) + 450f) % 360f;
            if (key < bestKey)
            {
                bestKey = key;
                best = b;
            }
        }
        return best;
    }

    // the rock left on this platform that a position is next to
    private Actor? RockAt(WPos pos, bool west, DateTime now)
    {
        Actor? best = null;
        var bestSq = 4.5f * 4.5f;
        for (var i = 0; i < _boulders.Count; ++i)
        {
            var b = _boulders[i];
            if ((b.Position.X < 100f) != west || Spent(b, now))
            {
                continue;
            }
            var d = (b.Position - pos).LengthSq();
            if (d < bestSq)
            {
                bestSq = d;
                best = b;
            }
        }
        return best;
    }

    // Everyone on a platform has to hide behind the same rock, or two rocks are lost to one blow.
    // If at least two of the others already stand at a different rock and nobody is at the macro's one, go with them.
    private Actor? PartyRock(Actor actor, bool west, Actor? mine)
    {
        if (mine == null)
        {
            return null;
        }
        var now = WorldState.CurrentTime;
        var party = Raid.WithoutSlot(false, true, true);
        Actor? other = null;
        int atMine = 0, atOther = 0;
        for (var i = 0; i < _boulders.Count; ++i)
        {
            var b = _boulders[i];
            if ((b.Position.X < 100f) != west || Spent(b, now))
            {
                continue;
            }
            var n = 0;
            for (var j = 0; j < party.Length; ++j)
            {
                if (party[j] != actor && RockAt(party[j].Position, west, now) == b)
                {
                    ++n;
                }
            }
            if (b == mine)
            {
                atMine = n;
            }
            else if (n > atOther)
            {
                atOther = n;
                other = b;
            }
        }
        return atOther >= 2 && atMine == 0 ? other : mine;
    }

    // straight south of the rock (the blows come from the north), kept on the platform
    private static WPos HideSpot(Actor rock)
    {
        var cx = rock.Position.X < 100f ? 92f : 108f;
        return new(Math.Clamp(rock.Position.X, cx - 3.5f, cx + 3.5f), Math.Clamp(rock.Position.Z + Behind, 86.5f, 101.5f));
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!_activeBaits)
        {
            return;
        }

        if (_virtualShift != null && _virtualShift.Flying[slot])
        {
            hints.Add("Go to ground!");
        }

        var origin = BaitSource(actor);
        var count = _boulders.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_boulders[i].Position.InRect(origin, actor.Position - origin, HalfWidth))
            {
                return;
            }
        }
        hints.Add("Hide behind boulder!");
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        Arena.Actors(_boulders, Colors.Object, true);
        var hide = Spot(pc, EarthGame8.Roles[Raid.Members[pcSlot].ContentId]);
        if (hide != null)
        {
            Arena.ZoneCircleOutline(hide.Value, 1f, Colors.Safe);
        }
        if (_activeBaits)
        {
            var origin = BaitSource(pc);
            var offset = pc.Position - origin;
            var len = offset.Length();
            Arena.AddRect(origin, offset / len, len, 0, HalfWidth, Colors.Safe);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.WeightyBlow)
        {
            _activeBaits = true;
            _castAt = WorldState.CurrentTime;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.MeteorImpactPlatform:
                _boulders.Add(caster);
                _placed.Add(caster);
                break;
            case (uint)AID.WeightyBlowDestroy:
                _boulders.Remove(caster);
                break;
            case (uint)AID.WeightyBlowAOE:
                ++NumCasts;
                if (WorldState.Actors.Find(spell.MainTargetID) is Actor rock)
                {
                    _hit.Add((rock, WorldState.CurrentTime));
                }
                break;
        }
    }

    private WPos BaitSource(Actor player) => new(player.PosRot.X < 100f ? 92f : 108f, 79.5f);
}
