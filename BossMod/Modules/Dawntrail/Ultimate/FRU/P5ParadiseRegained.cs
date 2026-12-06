namespace BossMod.Dawntrail.Ultimate.FRU;

sealed class P5ParadiseRegainedTowers(BossModule module) : Components.GenericTowers(module, (uint)AID.WingsDarkAndLightExplosion)
{
    private readonly FRUConfig _config = Service.Config.Get<FRUConfig>();
    private WDir _relSouth; // direction of the first tower
    private bool? _darkFirst;
    private int _cleaves;

    // The stock module moves only the tanks here. Japanese parties (27 kills, both Paradise Regained casts, angles counted from the first tower):
    //   healers   stand in the first tower, then walk round to the far side behind the ranged tower
    //   ranged    wait a quarter turn from the first tower on the side the first wing does not hit (clockwise if the dark wing is first, counterclockwise if
    //             the light wing is first), and step into the tower one third of a turn round on that side once the first cleave has gone off (106 of 132 soaks)
    //   melee     wait with the ranged, then cross behind the boss to the tower on the other side
    // Times: ranged at the waiting spot from 3 s before the first cleave, in their tower 2 to 4 s after it, whether it is the second or the third tower.
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!_config.JapaneseOverrides || _relSouth == default)
        {
            return;
        }
        var south = Angle.FromDirection(_relSouth);
        var side = _darkFirst == true ? 1f : -1f; // +1: positions are clockwise of the first tower (BMR angles decrease clockwise)
        WPos? spot = null;
        switch (assignment)
        {
            case PartyRolesConfig.Assignment.H1:
            case PartyRolesConfig.Assignment.H2:
                if (NumCasts == 0)
                {
                    spot = Arena.Center + 7f * south.ToDirection();
                }
                else if (_darkFirst != null)
                {
                    spot = Arena.Center + 10f * (south - side * 145f.Degrees()).ToDirection();
                }
                break;
            case PartyRolesConfig.Assignment.R1:
            case PartyRolesConfig.Assignment.R2:
                if (_darkFirst != null)
                {
                    spot = _cleaves == 0 ? Arena.Center + 7.5f * (south - side * 90f.Degrees()).ToDirection() : Arena.Center + 7f * (south - side * 120f.Degrees()).ToDirection();
                }
                break;
            case PartyRolesConfig.Assignment.M1:
            case PartyRolesConfig.Assignment.M2:
                if (_darkFirst != null)
                {
                    spot = _cleaves == 0 ? Arena.Center + 7f * (south - side * 90f.Degrees()).ToDirection() : Arena.Center + 7f * (south + side * 135f.Degrees()).ToDirection();
                }
                break;
        }
        if (spot != null)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(spot.Value, 1.5f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (!_config.JapaneseOverrides || _relSouth == default || _darkFirst == null)
        {
            return;
        }
        var assignment = Service.Config.Get<PartyRolesConfig>()[Raid.Members[pcSlot].ContentId];
        var south = Angle.FromDirection(_relSouth);
        var side = _darkFirst == true ? 1f : -1f;
        if (assignment is PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2)
        {
            Arena.ZoneCircleOutline(_cleaves == 0 ? Arena.Center + 7.5f * (south - side * 90f.Degrees()).ToDirection() : Arena.Center + 7f * (south - side * 120f.Degrees()).ToDirection(), 1f, Colors.Safe);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.WingsDarkAndLightDL or (uint)AID.WingsDarkAndLightLD)
        {
            _darkFirst = spell.Action.ID == (uint)AID.WingsDarkAndLightDL;
        }
    }

    public override void OnMapEffect(byte index, uint state)
    {
        if (index is >= 51 and <= 53 && state == 0x00020001u)
        {
            var dir = index switch
            {
                51 => -120f.Degrees(),
                52 => 120f.Degrees(),
                _ => default
            };
            var forbidden = Raid.WithSlot(true, true, true).WhereActor(p => p.Role == Role.Tank).Mask(); // TODO: assignments
            if (_relSouth == default)
            {
                _relSouth = dir.ToDirection();
            }
            Towers.Add(new(Arena.Center + 7f * dir.ToDirection(), 3f, 2, 2, forbidden, WorldState.FutureTime(9.5d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.WingsDarkAndLightCleaveLight or (uint)AID.WingsDarkAndLightCleaveDark)
        {
            ++_cleaves;
        }
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            if (Towers.Count == 0)
            {
                ReportError($"Unexpected expolosion @ {caster.Position}");
            }
            else
            {
                if (!Towers[0].Position.AlmostEqual(caster.Position, 1))
                    ReportError($"Unexpected position: {caster.Position} instead of {Towers[0].Position}");
                Towers.RemoveAt(0);
            }
        }
    }
}

sealed class P5ParadiseRegainedBaits(BossModule module) : Components.GenericBaitAway(module)
{
    private readonly WDir _relSouth = module.FindComponent<P5ParadiseRegainedTowers>() is var towers && towers?.Towers.Count > 0 ? towers.Towers[0].Position - module.Center : default;
    private Actor? _source;
    private Actor? _firstTarget;
    private AOEShapeCone? _curCleave;
    private DateTime _activation;
    private bool _tetherClosest;

    private readonly AOEShapeCone _shapeCleaveL = new(100f, 120f.Degrees(), 60f.Degrees());
    private readonly AOEShapeCone _shapeCleaveD = new(100f, 120f.Degrees(), -60f.Degrees());
    private readonly AOEShapeCircle _shapeTether = new(4);

    public override void Update()
    {
        CurrentBaits.Clear();
        if (_source != null && _curCleave != null)
        {
            var cleaveTarget = NumCasts == 0 ? _firstTarget : WorldState.Actors.Find(_source.TargetID);
            if (cleaveTarget != null)
                CurrentBaits.Add(new(_source, cleaveTarget, _curCleave, _activation));
            var tetherTarget = _tetherClosest ? Raid.WithoutSlot(false, true, true).Closest(_source.Position) : Raid.WithoutSlot(false, true, true).Farthest(_source.Position);
            if (tetherTarget != null)
                CurrentBaits.Add(new(tetherTarget, tetherTarget, _shapeTether, _activation)); // +0.7s?
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!ForbiddenPlayers[slot] && CurrentBaits.Count == 2 && _source != null && _firstTarget != null)
        {
            var isFirstTank = actor == _firstTarget;
            if (_source.TargetID == _firstTarget.InstanceID)
                hints.Add(isFirstTank ? "Pass aggro!" : "Taunt!"); // TODO: can a tank bait both cleaves with invuln?

            var firstTankShouldBaitTether = NumCasts > 0; // TODO: can a tank bait cleave+tether with invuln?
            var shouldBaitTether = isFirstTank == firstTankShouldBaitTether;
            if (shouldBaitTether && CurrentBaits[1].Target != actor)
                hints.Add(_tetherClosest ? "Go closer!" : "Go farther!");
        }

        base.AddHints(slot, actor, hints);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!ForbiddenPlayers[slot])
        {
            // just go to the next safespot
            hints.AddForbiddenZone(new SDInvertedCircle(Arena.Center + SafeOffset(slot, actor), 1f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);

        var safeOffset = SafeOffset(pcSlot, pc);
        if (safeOffset != default)
        {
            Arena.ZoneCircleOutline(Arena.Center + safeOffset, 1f, Colors.Safe);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        (var shape, var closest) = spell.Action.ID switch
        {
            (uint)AID.WingsDarkAndLightDL => (_shapeCleaveD, true),
            (uint)AID.WingsDarkAndLightLD => (_shapeCleaveL, false),
            _ => (null, false)
        };
        if (shape != null)
        {
            ForbiddenPlayers = Raid.WithSlot(true, true, true).WhereActor(p => p.Role != Role.Tank).Mask();
            _source = caster;
            _firstTarget = WorldState.Actors.Find(caster.TargetID);
            _curCleave = shape;
            _activation = Module.CastFinishAt(spell, 0.3d);
            _tetherClosest = closest;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var nextShape = spell.Action.ID switch
        {
            (uint)AID.WingsDarkAndLightCleaveLight => _shapeCleaveD,
            (uint)AID.WingsDarkAndLightCleaveDark => _shapeCleaveL,
            _ => null
        };
        if (nextShape != null)
        {
            ++NumCasts;
            _curCleave = nextShape;
            _activation = WorldState.FutureTime(3.7d);
            _tetherClosest = !_tetherClosest;
        }
    }

    private WDir SafeOffset(int slot, Actor player)
    {
        if (_relSouth == default || _curCleave == null)
            return default; // not initialized properly

        var southDir = Angle.FromDirection(_relSouth);
        if (ForbiddenPlayers[slot])
        {
            return default; // TODO: implement hints for non-tanks
        }
        else if (player == _firstTarget)
        {
            if (NumCasts == 0)
            {
                // bait cleave, so that south is safe
                return 7f * (southDir + 2f * _curCleave.DirectionOffset).ToDirection();
            }
            else
            {
                // bait tether across south
                return (_tetherClosest ? 2f : 10f) * (southDir + 180f.Degrees()).ToDirection();
            }
        }
        else
        {
            if (NumCasts > 0)
            {
                // bait cleave, so that north is safe
                return 7f * (southDir - _curCleave.DirectionOffset).ToDirection();
            }
            else if (_tetherClosest)
            {
                // bait tether at south
                return 2f * southDir.ToDirection();
            }
            else
            {
                // bait tether at max melee at 45 degrees
                return 10f * (southDir + 0.75f * _curCleave.DirectionOffset).ToDirection();
            }
        }
    }
}
