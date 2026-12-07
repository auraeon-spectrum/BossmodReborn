namespace BossMod.Dawntrail.Savage.M12SLindwurm;

// Game8 (Mana data center) resolution of Mortal Slayer.
// MT group (MT, H1, M1, R1) stands west, ST group (OT, H2, M2, R2) stands east.
// Green orbs on a side are taken in the order healer > melee > ranged > the other side's ranged.
// Purple orbs on a side are taken in the order that side's tank > the other side's tank.
// Each orb hits the closest player, so the taker steps up to the north edge once the previous pair has gone off.
// Measured from recorded pulls: pairs spawn about 2.5s apart, the first pair goes off 0.4s after the cast, the rest 3s apart.
// Each hit is a radius 6 circle and leaves a debuff; a second hit kills. In 60 Japanese kills the Summoner is at z 98.9 three seconds before its
// orb (at the back) and on its bait position 1.1s before the hit.
// Own pulls 2026-12-07 23:01 and 23:06: the character stood one step behind the bait line (z 94.5) from the moment its orb had spawned.
// Once the taker before it was late, so the orb picked the character and the splash killed a player at the back; once the taker stood at z 92.5,
// 2.5 away, the splash gave the character the debuff, it could no longer take its own orb, and that orb went to the back row (three dead).
// So until every earlier pair has gone off, the player waits at the back with everyone else and only then steps up.
sealed class MortalSlayerGame8(BossModule module) : BossComponent(module)
{
    private record struct Orb(Actor Actor, bool Purple, bool West, int Wave, float SpawnX, bool Baited);

    private readonly M12SLindwurmConfig _config = Service.Config.Get<M12SLindwurmConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private readonly List<Orb> _orbs = [];
    private DateTime _firstHit;
    private DateTime _seenAt;
    private DateTime _lastSpawn;
    private int _wave;

    private const float BaitZ = 87f; // north wall of the arena is z=85. 60 Japanese kills, 962 orb hits: players are hit at z 87.6 (quartiles 86.8-89.4), the Summoner at 88.4
    private const float WaitZ = 99f;
    private const float PairGap = 7.5f; // orb hits are radius 6

    private bool Active => _firstHit != default;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.MortalSlayer0)
        {
            _orbs.Clear();
            _wave = 0;
            _lastSpawn = default;
            _seenAt = WorldState.CurrentTime;
            _firstHit = Module.CastFinishAt(spell, 0.4d);
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID is (uint)OID.Lindwurm5 or (uint)OID.Lindwurm6)
        {
            var now = WorldState.CurrentTime;
            if (_lastSpawn != default && (now - _lastSpawn).TotalSeconds > 1d)
            {
                ++_wave;
            }
            _lastSpawn = now;
            _orbs.Add(new(actor, actor.OID == (uint)OID.Lindwurm5, actor.Position.X < 100f, _wave, actor.Position.X, false));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.MortalSlayer1 or (uint)AID.MortalSlayer2)
        {
            var orbs = CollectionsMarshal.AsSpan(_orbs);
            for (var i = 0; i < orbs.Length; ++i)
            {
                if (orbs[i].Actor.InstanceID == caster.InstanceID)
                {
                    orbs[i].Baited = true;
                }
            }
        }
    }

    public override void Update()
    {
        if (!Active)
        {
            return;
        }
        var pending = _orbs.Count == 0;
        for (var i = 0; i < _orbs.Count; ++i)
        {
            pending |= !Gone(_orbs[i]);
        }
        if (!pending || WorldState.CurrentTime > _firstHit.AddSeconds(20d))
        {
            _firstHit = default;
            _orbs.Clear();
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!_config.MortalSlayerGame8 || !Active)
        {
            return;
        }
        var assignment = _roles[Raid.Members[slot].ContentId];
        var mine = MyOrb(assignment);
        if (mine < 0)
        {
            hints.Add("Game8: wait at the back for your orb", false);
        }
        else if (Gone(_orbs[mine]) || HasDebuff(actor))
        {
            hints.Add("Game8: done, stay at the back", false);
        }
        else
        {
            var o = _orbs[mine];
            hints.Add($"Game8: take {(o.Purple ? "purple" : "green")} orb, pair {o.Wave + 1}, {(o.West ? "west" : "east")}", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!_config.MortalSlayerGame8)
        {
            return;
        }
        var spot = Spot(actor, assignment, out var deadline, out var radius);
        if (spot != null)
        {
            hints.AddGoalSpot(spot.Value, radius, deadline);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (!_config.MortalSlayerGame8)
        {
            return;
        }
        var spot = Spot(pc, _roles[Raid.Members[pcSlot].ContentId], out _, out var radius);
        if (spot != null)
        {
            Arena.ZoneCircleOutline(spot.Value, radius, Colors.Safe);
        }
    }

    private static bool Gone(in Orb orb) => orb.Baited || orb.Actor.IsDestroyed;
    private static bool HasDebuff(Actor actor) => actor.FindStatus((uint)SID.PoisonResistanceDownII) != null;

    // who takes the orb at this index (orbs are kept in spawn order)
    private PartyRolesConfig.Assignment Taker(int index)
    {
        var o = _orbs[index];
        var k = 0;
        for (var i = 0; i < index; ++i)
        {
            if (_orbs[i].West == o.West && _orbs[i].Purple == o.Purple)
            {
                ++k;
            }
        }
        var w = o.West;
        if (o.Purple)
        {
            return k switch
            {
                0 => w ? PartyRolesConfig.Assignment.MT : PartyRolesConfig.Assignment.OT,
                1 => w ? PartyRolesConfig.Assignment.OT : PartyRolesConfig.Assignment.MT,
                _ => PartyRolesConfig.Assignment.Unassigned
            };
        }
        return k switch
        {
            0 => w ? PartyRolesConfig.Assignment.H1 : PartyRolesConfig.Assignment.H2,
            1 => w ? PartyRolesConfig.Assignment.M1 : PartyRolesConfig.Assignment.M2,
            2 => w ? PartyRolesConfig.Assignment.R1 : PartyRolesConfig.Assignment.R2,
            3 => w ? PartyRolesConfig.Assignment.R2 : PartyRolesConfig.Assignment.R1,
            _ => PartyRolesConfig.Assignment.Unassigned
        };
    }

    private int MyOrb(PartyRolesConfig.Assignment assignment)
    {
        if (assignment == PartyRolesConfig.Assignment.Unassigned)
        {
            return -1;
        }
        for (var i = 0; i < _orbs.Count; ++i)
        {
            if (Taker(i) == assignment)
            {
                return i;
            }
        }
        return -1;
    }

    // stand under the orb; if two orbs of one pair are on the same side, their takers stand PairGap apart
    private float BaitX(int index)
    {
        var o = _orbs[index];
        var lo = o.West ? 82f : 102f;
        var hi = o.West ? 98f : 118f;
        var x = Math.Clamp(o.SpawnX, lo + 2f, hi - 2f);
        for (var i = 0; i < _orbs.Count; ++i)
        {
            var p = _orbs[i];
            if (i == index || p.Wave != o.Wave || p.West != o.West)
            {
                continue;
            }
            var px = Math.Clamp(p.SpawnX, lo + 2f, hi - 2f);
            if (Math.Abs(x - px) < PairGap)
            {
                var mid = Math.Clamp((x + px) * 0.5f, lo + PairGap * 0.5f, hi - PairGap * 0.5f);
                var first = x < px || x == px && index < i;
                x = mid + (first ? -0.5f : 0.5f) * PairGap;
            }
            break;
        }
        return x;
    }

    // Two orbs of a pair on the same side: the other taker does not stand on this component's grid (own pull 23:15: orbs at x 108.9 and 113.3,
    // the other taker stood at 110.1, 4.75 from the spot given here, inside its radius 6 hit; the stock danger circle around that player left
    // the spot unreachable and the character drifted to the middle instead). So if someone is already on the bait line within 7 of the spot,
    // the spot moves to 7 from that player, on its own side if there is room and on the other side if not.
    private float AwayFromNeighbour(Actor self, float x, bool west)
    {
        var lo = west ? 83f : 103f;
        var hi = west ? 97f : 117f;
        foreach (var p in Raid.WithoutSlot(false, true, true))
        {
            var px = p.Position.X;
            if (p == self || p.Position.Z > 93f || Math.Abs(px - x) >= 7f)
            {
                continue;
            }
            var near = x >= px ? px + 7f : px - 7f;
            var far = x >= px ? px - 7f : px + 7f;
            x = near >= lo && near <= hi ? near : Math.Clamp(far, lo, hi);
        }
        return x;
    }

    private WPos? Spot(Actor actor, PartyRolesConfig.Assignment assignment, out DateTime deadline, out float radius)
    {
        deadline = default;
        radius = 1.5f;
        if (!Active || assignment == PartyRolesConfig.Assignment.Unassigned || WorldState.CurrentTime < _seenAt.AddSeconds(1d))
        {
            return null; // the cast bar has to be up for a moment before anyone walks to their side
        }
        var mine = MyOrb(assignment);
        if (mine < 0)
        {
            // orb not out yet: wait at the back on the group's side
            var groupWest = assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.R1;
            deadline = _firstHit;
            radius = 2.5f;
            return new(groupWest ? 93f : 107f, WaitZ);
        }
        var o = _orbs[mine];
        if (Gone(o) || HasDebuff(actor))
        {
            // done (or hit by someone else's orb): stay at the back so a second orb cannot pick this player
            deadline = WorldState.FutureTime(1.5d);
            radius = 3f;
            return new(actor.Position.X < 100f ? 93f : 107f, WaitZ + 3f);
        }
        var ready = true;
        for (var i = 0; i < _orbs.Count; ++i)
        {
            ready &= _orbs[i].Wave >= o.Wave || Gone(_orbs[i]);
        }
        var hit = _firstHit.AddSeconds(3d * o.Wave);
        if (ready)
        {
            deadline = hit;
            radius = 1f;
            return new(AwayFromNeighbour(actor, BaitX(mine), o.West), BaitZ);
        }
        // not this player's turn yet: at the back on the orb's side, 3s (the time between pairs) is enough to step up from there
        deadline = hit.AddSeconds(-3d);
        radius = 2.5f;
        return new(o.West ? 93f : 107f, WaitZ + 1.5f);
    }
}
