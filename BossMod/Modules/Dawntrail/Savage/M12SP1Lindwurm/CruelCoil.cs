namespace BossMod.Dawntrail.Savage.M12SLindwurm;

sealed class CruelCoil(BossModule module) : BossComponent(module)
{
    // has mapeffect for 0x02 to 0x0A, with state 0x00010001 and 0x00040004
    // 0x0A 0x00010001 is a "reset", maybe boss still spinning around
    // 0x02-0x09 0x00010001 is the exit, with 0x03 = SE, 0x05 = SW, 0x07 = NW, 0x09 = NE?
    // savage uses cardinal exits
    private bool _active;
    private Angle _openingDir;
    private readonly AOEShapeDonut _skinsplitterDonut = new(8.75f, 14.25f); // donut AOE when coil rotates
    private static readonly AOEShapeCircle _centerTower = new(0.5f);
    private static readonly AOEShapeCircle _oppositeTower = new(1.75f);
    private static readonly float _oppositeTowerOffset = 7.25f;
    private static readonly AOEShapeDonut _ringForAI = new(8.2f, 14.25f); // starts 0.55 inside the ring, so the AI does not wait on its rim
    private DateTime _coilSeen; // last turn or gap; the ring is treated as present for 8s after it (it turns every 4.9s)

    private readonly DateTime[] _betaExpiry = new DateTime[8];
    private readonly bool[] _hasUnbreakableFlesh = new bool[8];
    // tether break (own recording 2026-12-07 plus the stock beta hint): the alpha end (Unbreakable Flesh 4753) leaves through the gap, the beta end (4755) goes to the far side
    private readonly M12SLindwurmConfig _config = Service.Config.Get<M12SLindwurmConfig>();
    private readonly bool[] _hasUnbreakableAlpha = new bool[8];
    private Angle _knownDir; // middle of the coil body at the last opening seen; the gap is opposite
    private bool _haveDir;
    private DateTime _nextSplit;
    private readonly DateTime[] _tetheredAt = new DateTime[8];
    private DateTime _gapShownAt;
    private const double TetherReaction = 0.8d; // 60 Japanese kills: a pair starts to separate 0.7-1.0s after its tether appears
    private const double GapReaction = 0.4d;    // and nobody can head for a gap that is not on screen yet
    private const double AlphaReturn = 1d;      // the alpha end is back inside the ring this long before the coil turns

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.UnbreakableFlesh0 && Raid.FindSlot(actor.InstanceID) is >= 0 and < 8 and var alphaSlot)
        {
            _hasUnbreakableAlpha[alphaSlot] = true;
        }
        var slot = Raid.FindSlot(actor.InstanceID);
        if (slot < 0 || slot >= 8)
            return;

        if (status.ID is (uint)SID.UnbreakableFlesh0 or (uint)SID.UnbreakableFlesh1)
            _tetheredAt[slot] = WorldState.CurrentTime;

        if (status.ID == (uint)SID.BondsOfFleshBeta)
            _betaExpiry[slot] = status.ExpireAt;
        else if (status.ID == (uint)SID.UnbreakableFlesh1)
            _hasUnbreakableFlesh[slot] = true;
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.UnbreakableFlesh0 && Raid.FindSlot(actor.InstanceID) is >= 0 and < 8 and var alphaSlot)
        {
            _hasUnbreakableAlpha[alphaSlot] = false;
        }
        var slot = Raid.FindSlot(actor.InstanceID);
        if (slot < 0 || slot >= 8)
            return;

        if (status.ID == (uint)SID.BondsOfFleshBeta)
            _betaExpiry[slot] = default;
        else if (status.ID == (uint)SID.UnbreakableFlesh1)
            _hasUnbreakableFlesh[slot] = false;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Skinsplitter0)
        {
            _nextSplit = WorldState.FutureTime(4.9d); // the coil turns every 5 s
            _coilSeen = WorldState.CurrentTime;
            _active = false;
            UpdateArena();
        }
        // constrictor ends the mechanic
        else if (spell.Action.ID == (uint)AID.Constrictor3)
        {
            _active = false;
            _coilSeen = default;
            Arena.Bounds = M12SLindwurm.DefaultBounds;
        }
    }

    public override void OnMapEffect(byte index, uint state)
    {
        // index 0x0A controls overall active state
        if (index == 0x0A)
        {
            if (state == 0x00010001u)
                _active = false;
            else if (state == 0x00040004u)
                _active = true;
        }

        // index 0x02-0x09 indicates opening direction (see the comment in the normal variant)
        if (index is >= 0x02 and <= 0x09 && state == 0x00010001u)
        {
            _active = true;
            _coilSeen = WorldState.CurrentTime;
            _gapShownAt = WorldState.CurrentTime;
            UpdateArena(index);
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (_active)
            _skinsplitterDonut.Draw(Arena, Arena.Center);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        // beta player tower indicators
        var betaExpiry = _betaExpiry[pcSlot];
        var hasUnbreakable = _hasUnbreakableFlesh[pcSlot];

        // when beta timer < 2.5s, draw small tower at center
        if (betaExpiry != default && (betaExpiry - WorldState.CurrentTime).TotalSeconds < 2.5f)
        {
            var isInside = _centerTower.Check(pc.Position, Arena.Center);
            var color = isInside ? Colors.Danger : Colors.Safe;
            _centerTower.Outline(Arena, Arena.Center, default, color);
        }
        // when player has Unbreakable Flesh and coil is active, draw tower at opposite end
        else if (hasUnbreakable && _active)
        {
            var towerPos = Arena.Center + _oppositeTowerOffset * _openingDir.ToDirection();
            var isInside = _oppositeTower.Check(pc.Position, towerPos);
            var color = isInside ? Colors.Danger : Colors.Safe;
            _oppositeTower.Outline(Arena, towerPos, default, color);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_active && _skinsplitterDonut.Check(actor.Position, Arena.Center))
            hints.Add("Get out of the snake coil!");

        var betaExpiry = _betaExpiry[slot];
        var hasUnbreakable = _hasUnbreakableFlesh[slot];

        if (betaExpiry != default && (betaExpiry - WorldState.CurrentTime).TotalSeconds < 2.5f)
        {
            if (!_centerTower.Check(actor.Position, Arena.Center))
                hints.Add("Go to center!");
        }
        else if (hasUnbreakable && _active)
        {
            var towerPos = Arena.Center + _oppositeTowerOffset * _openingDir.ToDirection();
            if (!_oppositeTower.Check(actor.Position, towerPos))
                hints.Add("Go to opposite tower!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_config.Act2TetherBreak && slot is >= 0 and < 8 && (_hasUnbreakableAlpha[slot] || _hasUnbreakableFlesh[slot]))
        {
            // 60 Japanese kills: the pair is stacked in the middle when the tether appears, starts to separate 0.7-1.0s later and the
            // tether breaks about 3s after it appeared at 19-20 apart, with the beta end 7.8 from the middle on the body side and the
            // alpha end 11.2 out, standing in the gap. Move only on what is on screen: the tether has been there for a moment and the
            // gap is showing. No heading for the side the gap will open on next - other players can see that nothing told you yet.
            // The alpha end must not go past the ring: the arena is 30 deep, so a north or south gap leaves 0.75 between ring and wall
            // (own pull 2026-12-07 17:38: sent to 14.7, stood 0.3 from the north wall and died on it).
            var now = WorldState.CurrentTime;
            if (!_active || !_haveDir || now < _tetheredAt[slot].AddSeconds(TetherReaction) || now < _gapShownAt.AddSeconds(GapReaction))
            {
                hints.GoalZones.Add(AIHints.GoalProximity(Arena.Center, 30f, 20f)); // stay stacked with the partner
            }
            else
            {
                // The tether normally resolves 2.3-3.2s after it appears, about a second before the coil turns. If it has not by then
                // (own pull 22:59: the partner stayed 5 away, it resolved after 4.0s, the same moment the coil turned, and the alpha end
                // died standing in the gap), the gap is given up: nothing in the ring survives the turn.
                var turning = _nextSplit != default && now >= _nextSplit.AddSeconds(-AlphaReturn);
                var spot = _hasUnbreakableAlpha[slot]
                    ? Arena.Center + (turning ? 7.4f : 11.2f) * (_knownDir + 180f.Degrees()).ToDirection()
                    : Arena.Center + _oppositeTowerOffset * _knownDir.ToDirection();
                hints.AddGoalSpot(spot, 1f);
            }
        }
        if (_active || _coilSeen != default && WorldState.CurrentTime < _coilSeen.AddSeconds(8d))
        {
            // The ring hurts when the coil turns: Skinsplitter hits 0.4s and 1.0s after the turn starts, and the next gap only shows 1.7s
            // after it. The stock code had no zone at all in between (own pull 2026-12-07 22:55: a tower was dropped under the character
            // when its beta tether resolved, it stepped off the tower outwards to 9.1 from the middle with nothing in the way, and the
            // second hit killed it). So: while a gap is showing, the ring may be crossed until the next turn; otherwise it is closed now.
            if (_active && _config.Act2TetherBreak && _nextSplit > WorldState.CurrentTime)
            {
                hints.AddForbiddenZone(_ringForAI, Arena.Center, default, _nextSplit);
            }
            else
            {
                hints.AddForbiddenZone(_ringForAI, Arena.Center);
            }
        }
    }

    private void UpdateArena(int openingIndex = 0)
    {
        if (openingIndex != 0)
        {
            _knownDir = ((openingIndex - 0x02) * -45f).Degrees();
            _haveDir = true;
        }
        _openingDir = (openingIndex == 0 ? 0f : (openingIndex - 0x02) * -45f).Degrees();
        var openingHalfAngle = (openingIndex == 0 ? 180f : 160f).Degrees();
        Arena.Bounds = new ArenaBoundsCustom(
            [new Rectangle(Arena.Center, 20f, 15f)],
            [new DonutSegmentV(Arena.Center, 9.5f, 13.5f, _openingDir, openingHalfAngle, 128)]);
    }
}
