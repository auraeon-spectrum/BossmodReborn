namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

sealed class Aeroquell(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.Aeroquell, 5f, 4)
{
    // Game8: the two healers are targeted; MT/H1/M1/R1 stack north-west, OT/H2/M2/R2 south-east (same in 7 of 7 Japanese kills)
    private WPos? Game8Spot(PartyRolesConfig.Assignment assignment)
    {
        if (!EarthGame8.Config.WindStacksGame8 || Stacks.Count == 0)
        {
            return null;
        }
        var side = EarthGame8.Side(assignment);
        return side < 0 ? new(95f, 88.5f) : side > 0 ? new(105f, 96.5f) : null;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Game8Spot(assignment) is WPos spot)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(spot, 1f), Stacks[0].Activation);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (Game8Spot(EarthGame8.Roles[Raid.Members[pcSlot].ContentId]) is WPos spot)
        {
            Arena.ZoneCircleOutline(spot, 1f, Colors.Safe);
        }
    }
}
sealed class AeroquellTwister(BossModule module) : Components.Voidzone(module, 5f, GetTwister)
{
    private static List<Actor> GetTwister(BossModule module) => module.Enemies((uint)OID.Twister);
}
sealed class MissingLink(BossModule module) : Components.Chains(module, (uint)TetherID.MissingLink, default, 25f);

sealed class WindOfChange(BossModule module) : Components.GenericKnockback(module, (uint)AID.WindOfChange)
{
    private readonly Angle[] _directions = new Angle[PartyState.MaxPartySize];
    private DateTime _activation;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (_directions[slot] != default)
        {
            return new Knockback[1] { new(actor.Position, 20f, _activation, null, _directions[slot], Kind.DirForward, ignoreImmunes: true) };
        }
        return [];
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var dir = status.ID switch
        {
            (uint)SID.WestWindOfChange => 90f.Degrees(),
            (uint)SID.EastWindOfChange => -90f.Degrees(),
            _ => default
        };
        if (dir != default && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            _directions[slot] = dir;
            _activation = status.ExpireAt;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            if (Raid.FindSlot(spell.MainTargetID) is var slot && slot >= 0)
            {
                _directions[slot] = default;
            }
        }
    }
}

// Game8 flow for the wind platform after the party stacks (macro: stacks MT group top-left / ST group bottom-right, chains D top-right / TH bottom-left).
// Seen in a recorded JP party pull and in Japanese kills on FFLogs: everyone gathers at (100, 93) until the chains appear,
// DPS then run north-east and tanks/healers south-west to break them, and the knockback is taken in the north row (DPS) or south row (tanks/healers).
sealed class WindGame8(BossModule module) : BossComponent(module)
{
    private bool _prepos; // platform has changed, stacks not out yet: wait on the light party's stack spot (where the other seven idled in a recorded pull)
    private bool _gather;
    private BitMask _chained;
    private BitMask _rowPending;
    private DateTime _chainsAt;

    private static readonly WPos _middle = new(100f, 93f);
    private const float RowNorth = 82f;
    private const float RowSouth = 103f;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Aeroquell:
                _prepos = false;
                _gather = true;
                break;
            case (uint)AID.WindOfChange:
                var slot = Raid.FindSlot(spell.MainTargetID);
                if (slot >= 0)
                {
                    _rowPending.Clear(slot);
                }
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.VirtualShiftWind)
        {
            _prepos = true;
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.MissingLink)
        {
            _gather = false;
            _chainsAt = WorldState.CurrentTime;
            Mark(ref _chained, source.InstanceID, tether.Target, true);
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.MissingLink)
        {
            Mark(ref _chained, source.InstanceID, tether.Target, false);
            Mark(ref _rowPending, source.InstanceID, tether.Target, true);
        }
    }

    private void Mark(ref BitMask mask, ulong a, ulong b, bool value)
    {
        var sa = Raid.FindSlot(a);
        var sb = Raid.FindSlot(b);
        if (sa >= 0)
        {
            mask[sa] = value;
        }
        if (sb >= 0)
        {
            mask[sb] = value;
        }
    }

    // returns a point to stand on, or a row (z) to stay in, or neither
    private (WPos? point, float? row) Goal(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (!EarthGame8.Config.WindFlowGame8)
        {
            return (null, null);
        }
        var dps = actor.Role is Role.Melee or Role.Ranged;
        var row = dps ? RowNorth : RowSouth;
        if (_chained[slot])
        {
            // if the chain has not broken after 6s just hold the row, so the side cleaves can still be dodged
            return (WorldState.CurrentTime - _chainsAt).TotalSeconds < 6d ? (dps ? new WPos(111f, 82f) : new WPos(90f, 103f), null) : (null, row);
        }
        if (_rowPending[slot])
        {
            // 15 Japanese Summoner kills: once the chain is gone everyone returns to the middle of their row (x = 100, reached about 4s later)
            // and takes Wind of Change from there, ending at x 92 or 108-111. Staying where the chain broke would be knocked off the far end.
            return (new WPos(100f, row), null);
        }
        if (_gather)
        {
            return (_middle, null);
        }
        if (_prepos && EarthGame8.Config.WindStacksGame8)
        {
            var side = EarthGame8.Side(assignment);
            if (side != 0)
            {
                return (side < 0 ? new WPos(95f, 88.5f) : new WPos(105f, 96.5f), null);
            }
        }
        return (null, null);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var (point, row) = Goal(slot, actor, assignment);
        if (point != null)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(point.Value, 1.5f), WorldState.FutureTime(2d));
        }
        else if (row != null)
        {
            hints.AddForbiddenZone(new SDInvertedRect(new WPos(100f, row.Value), new WDir(1f, default), 20f, 20f, 1.5f), WorldState.FutureTime(2d));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var (point, row) = Goal(pcSlot, pc, EarthGame8.Roles[Raid.Members[pcSlot].ContentId]);
        if (point != null)
        {
            Arena.ZoneCircleOutline(point.Value, 1.5f, Colors.Safe);
        }
        else if (row != null)
        {
            Arena.AddLine(new(90f, row.Value), new(110f, row.Value), Colors.Safe);
        }
    }
}
